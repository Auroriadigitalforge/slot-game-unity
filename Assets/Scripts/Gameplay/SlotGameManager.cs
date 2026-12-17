using System.Collections;
using SlotGame.Core;
using SlotGame.Data;
using SlotGame.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Coordinates slot game state (balance, bet, win streak, free spins, spin lock),
    /// delegates RNG and payout math to SlotEngine, triggers staggered ReelController stops,
    /// and updates UIManager & AudioManager.
    /// </summary>
    public class SlotGameManager : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private int startingBalance = 1000;
        [SerializeField] private int[] betOptions = { 10, 20, 50, 100 };
        [SerializeField] private int defaultBetIndex = 1; // 20 coins
        [SerializeField] private float[] reelStopDelays = { 0.9f, 1.3f, 1.7f };

        [Header("Data & Scene References")]
        [SerializeField] private SymbolData[] symbols;
        [SerializeField] private ReelController[] reels;
        [SerializeField] private UIManager uiManager;
        [SerializeField] private AudioManager audioManager;

        private SlotEngine _engine;
        private int _balance;
        private int _betIndex;
        private int _lastWin;
        private int _winStreak;
        private int _freeSpins;
        private bool _isSpinning;
        private int _activeReelsRemaining;

        public int CurrentBet => betOptions != null && betOptions.Length > 0
            ? betOptions[Mathf.Clamp(_betIndex, 0, betOptions.Length - 1)]
            : 10;

        private void Awake()
        {
            if (betOptions == null || betOptions.Length == 0)
            {
                betOptions = new[] { 10, 20, 50, 100 };
            }

            _betIndex = Mathf.Clamp(defaultBetIndex, 0, betOptions.Length - 1);
            _balance = Mathf.Max(0, startingBalance);

            if (symbols != null && symbols.Length > 0)
            {
                _engine = new SlotEngine(symbols);
            }
            else
            {
                Debug.LogError("[SlotGameManager] No SymbolData assets assigned!");
            }
        }

        private void OnEnable()
        {
            if (uiManager != null)
            {
                uiManager.SpinRequested += HandleSpinRequested;
                uiManager.BetIncreaseRequested += HandleIncreaseBet;
                uiManager.BetDecreaseRequested += HandleDecreaseBet;
                uiManager.MuteToggleRequested += HandleToggleMute;
            }
        }

        private void OnDisable()
        {
            if (uiManager != null)
            {
                uiManager.SpinRequested -= HandleSpinRequested;
                uiManager.BetIncreaseRequested -= HandleIncreaseBet;
                uiManager.BetDecreaseRequested -= HandleDecreaseBet;
                uiManager.MuteToggleRequested -= HandleToggleMute;
            }
        }

        private void Start()
        {
            InitializeReels();

            if (uiManager != null)
            {
                uiManager.PopulatePaytable(symbols);
                uiManager.UpdateMuteVisual(audioManager != null && audioManager.IsMuted);
                uiManager.SetStatusMessage("Press SPIN or SPACE to play!", Color.white);
            }

            RefreshHud();
        }

        private void Update()
        {
            if (_isSpinning || (uiManager != null && uiManager.IsBlockingPopupOpen))
            {
                return;
            }

            if (IsSpacePressedThisFrame())
            {
                HandleSpinRequested();
            }
        }

        private void InitializeReels()
        {
            if (reels == null || symbols == null || symbols.Length == 0)
            {
                return;
            }

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null)
                {
                    SymbolData startSymbol = symbols[i % symbols.Length];
                    reels[i].Initialize(symbols, startSymbol);
                }
            }
        }

        private void HandleSpinRequested()
        {
            if (_isSpinning || _engine == null || reels == null || reels.Length == 0)
            {
                return;
            }

            bool usingFreeSpin = _freeSpins > 0;
            int bet = CurrentBet;

            if (!usingFreeSpin && _balance < bet)
            {
                if (_balance < betOptions[0])
                {
                    // Balance is below minimum possible bet -> prompt refill
                    audioManager?.PlayButtonClick();
                    uiManager?.ShowOutOfCoinsPopup(startingBalance, RefillBalance);
                    return;
                }

                // Player has enough for a lower bet, guide them or clamp down
                audioManager?.PlayButtonClick();
                uiManager?.SetStatusMessage("Balance too low for current bet — lower bet!", new Color(1f, 0.72f, 0.35f, 1f));
                return;
            }

            StartCoroutine(ExecuteSpinRoutine(usingFreeSpin, bet));
        }

        private IEnumerator ExecuteSpinRoutine(bool usingFreeSpin, int bet)
        {
            _isSpinning = true;

            if (usingFreeSpin)
            {
                _freeSpins--;
                uiManager?.SetStatusMessage("FREE SPIN IN PROGRESS!", new Color(1f, 0.85f, 0.25f, 1f));
            }
            else
            {
                _balance -= bet;
                uiManager?.SetStatusMessage("Spinning...", Color.white);
            }

            _lastWin = 0;
            RefreshHud();

            uiManager?.PlayLeverPullAnimation();
            audioManager?.PlaySpinStart();

            // Pure C# RNG determines all reel outcomes upfront before visual spin completes
            SpinOutcome outcome = _engine.ExecuteSpin(bet, _winStreak, reels.Length);
            _activeReelsRemaining = reels.Length;

            for (int i = 0; i < reels.Length; i++)
            {
                float delay = (reelStopDelays != null && i < reelStopDelays.Length)
                    ? reelStopDelays[i]
                    : 0.9f + (i * 0.4f);

                if (reels[i] != null)
                {
                    reels[i].StartSpin(outcome.Reels[i], delay, HandleSingleReelStopped);
                }
                else
                {
                    _activeReelsRemaining--;
                }
            }

            while (_activeReelsRemaining > 0)
            {
                yield return null;
            }

            // Apply win/loss outcome once all 3 reels have visually landed
            _winStreak = outcome.NextWinStreak;

            if (outcome.IsWin)
            {
                _balance += outcome.FinalPayout;
                _lastWin = outcome.FinalPayout;

                if (outcome.AwardedFreeSpin)
                {
                    _freeSpins++;
                }

                for (int i = 0; i < reels.Length; i++)
                {
                    reels[i]?.PlayWinPulse();
                }

                bool isJackpot = outcome.WinningSymbol != null && outcome.WinningSymbol.GrantsFreeSpin;
                audioManager?.PlayWin(isJackpot);

                string bonusTag = outcome.StreakMultiplier > 1 ? $" ({outcome.StreakMultiplier}x Streak!)" : string.Empty;
                uiManager?.SetStatusMessage($"WIN +{outcome.FinalPayout:N0}{bonusTag}", new Color(0.45f, 1f, 0.58f, 1f));
                RefreshHud();

                // Brief pause so the player sees the 3 matching symbols pulse before popup appears
                yield return new WaitForSeconds(0.40f);
                _isSpinning = false;
                RefreshHud();

                uiManager?.ShowWinPopup(
                    outcome.WinningSymbol,
                    outcome.FinalPayout,
                    outcome.StreakMultiplier,
                    outcome.AwardedFreeSpin,
                    onSpinAgain: HandleSpinRequested);
            }
            else
            {
                _lastWin = 0;
                uiManager?.SetStatusMessage("No match — spin again!", new Color(0.75f, 0.82f, 0.90f, 1f));
                _isSpinning = false;
                RefreshHud();

                if (_balance < betOptions[0] && _freeSpins == 0)
                {
                    yield return new WaitForSeconds(0.35f);
                    uiManager?.ShowOutOfCoinsPopup(startingBalance, RefillBalance);
                }
            }
        }

        private void HandleSingleReelStopped()
        {
            _activeReelsRemaining = Mathf.Max(0, _activeReelsRemaining - 1);
            audioManager?.PlayReelStop();
        }

        private void HandleIncreaseBet()
        {
            if (_isSpinning || _betIndex >= betOptions.Length - 1)
            {
                return;
            }

            _betIndex++;
            audioManager?.PlayButtonClick();
            RefreshHud();
        }

        private void HandleDecreaseBet()
        {
            if (_isSpinning || _betIndex <= 0)
            {
                return;
            }

            _betIndex--;
            audioManager?.PlayButtonClick();
            RefreshHud();
        }

        private void HandleToggleMute()
        {
            if (audioManager == null)
            {
                return;
            }

            audioManager.ToggleMute();
            uiManager?.UpdateMuteVisual(audioManager.IsMuted);
            audioManager.PlayButtonClick();
        }

        private void RefillBalance()
        {
            _balance = Mathf.Max(100, startingBalance);
            _winStreak = 0;
            _lastWin = 0;
            _betIndex = Mathf.Clamp(defaultBetIndex, 0, betOptions.Length - 1);
            audioManager?.PlayButtonClick();
            uiManager?.SetStatusMessage($"Balance refilled to {_balance:N0}!", new Color(0.45f, 1f, 0.58f, 1f));
            RefreshHud();
        }

        private void RefreshHud()
        {
            if (uiManager == null)
            {
                return;
            }

            uiManager.UpdateHud(
                balance: _balance,
                currentBet: CurrentBet,
                lastWin: _lastWin,
                winStreak: _winStreak,
                freeSpins: _freeSpins,
                isSpinning: _isSpinning,
                canDecreaseBet: _betIndex > 0,
                canIncreaseBet: _betIndex < betOptions.Length - 1);
        }

        private static bool IsSpacePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }
    }
}
