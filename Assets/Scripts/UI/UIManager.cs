using System;
using System.Collections;
using System.Collections.Generic;
using SlotGame.Core;
using SlotGame.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Manages all 2D HUD labels, button interactability locks, cabinet lever animation state,
    /// paytable overlay, and WinPopup presentation.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("HUD Text Fields")]
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text betText;
        [SerializeField] private TMP_Text lastWinText;
        [SerializeField] private TMP_Text streakText;
        [SerializeField] private TMP_Text statusBannerText;

        [Header("Controls")]
        [SerializeField] private Button spinButton;
        [SerializeField] private TMP_Text spinButtonLabel;
        [SerializeField] private Button leverButton;
        [SerializeField] private Button betDownButton;
        [SerializeField] private Button betUpButton;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private TMP_Text muteButtonLabel;

        [Header("Cabinet Lever Visuals")]
        [SerializeField] private GameObject leverUpVisual;
        [SerializeField] private GameObject leverDownVisual;

        [Header("Overlays")]
        [SerializeField] private WinPopupController winPopup;
        [SerializeField] private GameObject paytableOverlay;
        [SerializeField] private Button closePaytableButton;
        [SerializeField] private TMP_Text paytableDetailsText;

        public event Action SpinRequested;
        public event Action BetIncreaseRequested;
        public event Action BetDecreaseRequested;
        public event Action MuteToggleRequested;

        private Coroutine _leverCoroutine;

        public bool IsBlockingPopupOpen =>
            (winPopup != null && winPopup.IsVisible) ||
            (paytableOverlay != null && paytableOverlay.activeSelf);

        private void Awake()
        {
            if (spinButton != null)
            {
                spinButton.onClick.AddListener(() => SpinRequested?.Invoke());
            }

            if (leverButton != null)
            {
                leverButton.onClick.AddListener(() => SpinRequested?.Invoke());
            }

            if (betUpButton != null)
            {
                betUpButton.onClick.AddListener(() => BetIncreaseRequested?.Invoke());
            }

            if (betDownButton != null)
            {
                betDownButton.onClick.AddListener(() => BetDecreaseRequested?.Invoke());
            }

            if (paytableButton != null)
            {
                paytableButton.onClick.AddListener(() => TogglePaytable(true));
            }

            if (closePaytableButton != null)
            {
                closePaytableButton.onClick.AddListener(() => TogglePaytable(false));
            }

            if (muteButton != null)
            {
                muteButton.onClick.AddListener(() => MuteToggleRequested?.Invoke());
            }

            if (paytableOverlay != null)
            {
                paytableOverlay.SetActive(false);
            }

            SetLeverState(isPulled: false);
        }

        /// <summary>
        /// Refreshes all HUD readouts and button states.
        /// </summary>
        public void UpdateHud(
            int balance,
            int currentBet,
            int lastWin,
            int winStreak,
            int freeSpins,
            bool isSpinning,
            bool canDecreaseBet,
            bool canIncreaseBet)
        {
            if (balanceText != null)
            {
                balanceText.text = $"BALANCE\n<color=#FFD54F>{balance:N0}</color>";
            }

            if (betText != null)
            {
                betText.text = $"BET\n<color=#FFFFFF>{currentBet:N0}</color>";
            }

            if (lastWinText != null)
            {
                string winColor = lastWin > 0 ? "#69F0AE" : "#B0BEC5";
                lastWinText.text = $"LAST WIN\n<color={winColor}>{lastWin:N0}</color>";
            }

            if (streakText != null)
            {
                int nextMultiplier = SlotEngine.GetStreakMultiplier(winStreak);
                if (freeSpins > 0)
                {
                    streakText.text = $"FREE SPINS: <color=#FFD54F>{freeSpins}</color>\nSTREAK: {winStreak} ({nextMultiplier}x NEXT)";
                }
                else if (winStreak > 0)
                {
                    streakText.text = $"WIN STREAK: <color=#FFD54F>{winStreak}</color>\nNEXT WIN: <color=#69F0AE>{nextMultiplier}x</color>";
                }
                else
                {
                    streakText.text = "WIN STREAK: 0\nNEXT WIN: 1x";
                }
            }

            if (spinButtonLabel != null)
            {
                if (isSpinning)
                {
                    spinButtonLabel.text = "SPINNING...";
                }
                else if (freeSpins > 0)
                {
                    spinButtonLabel.text = $"FREE SPIN ({freeSpins})";
                }
                else
                {
                    spinButtonLabel.text = "SPIN";
                }
            }

            if (spinButton != null)
            {
                spinButton.interactable = !isSpinning;
            }

            if (leverButton != null)
            {
                leverButton.interactable = !isSpinning;
            }

            if (betDownButton != null)
            {
                betDownButton.interactable = !isSpinning && canDecreaseBet;
            }

            if (betUpButton != null)
            {
                betUpButton.interactable = !isSpinning && canIncreaseBet;
            }
        }

        public void SetStatusMessage(string message, Color color)
        {
            if (statusBannerText == null)
            {
                return;
            }

            statusBannerText.text = message;
            statusBannerText.color = color;
        }

        /// <summary>
        /// Briefly pulls the cabinet lever down when a spin starts, then returns it upright.
        /// </summary>
        public void PlayLeverPullAnimation(float downDuration = 0.28f)
        {
            if (_leverCoroutine != null)
            {
                StopCoroutine(_leverCoroutine);
            }

            _leverCoroutine = StartCoroutine(LeverPullRoutine(downDuration));
        }

        public void PopulatePaytable(IReadOnlyList<SymbolData> symbols)
        {
            if (paytableDetailsText == null || symbols == null)
            {
                return;
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("<b>MATCH 3 SYMBOLS TO WIN!</b>\n");

            for (int i = 0; i < symbols.Count; i++)
            {
                SymbolData s = symbols[i];
                if (s == null)
                {
                    continue;
                }

                string bonus = s.GrantsFreeSpin ? "  <color=#FFD54F>(+1 FREE SPIN)</color>" : string.Empty;
                sb.AppendLine($"• <b>{s.DisplayName}</b>  —  <color=#69F0AE>{s.PayoutMultiplier}x Bet</color>{bonus}");
            }

            sb.AppendLine("\n<b>BONUS MECHANICS:</b>");
            sb.AppendLine("• <b>Win-Streak Multiplier:</b> 2x payout on 2nd consecutive win, 3x on 3rd+!");
            sb.AppendLine("• <b>Lucky 7 Free Spin:</b> 3x Lucky 7 grants +1 Free Spin token!");

            paytableDetailsText.text = sb.ToString();
        }

        public void TogglePaytable(bool visible)
        {
            if (paytableOverlay != null)
            {
                paytableOverlay.SetActive(visible);
            }
        }

        public void ShowWinPopup(
            SymbolData winningSymbol,
            int payout,
            int streakMultiplier,
            bool awardedFreeSpin,
            Action onSpinAgain,
            Action onClose = null)
        {
            if (winPopup != null)
            {
                winPopup.ShowWin(winningSymbol, payout, streakMultiplier, awardedFreeSpin, onSpinAgain, onClose);
            }
        }

        public void ShowOutOfCoinsPopup(int refillAmount, Action onRefill, Action onDecline = null)
        {
            if (winPopup != null)
            {
                winPopup.ShowOutOfCoins(refillAmount, onRefill, onDecline);
            }
        }

        public void UpdateMuteVisual(bool isMuted)
        {
            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = isMuted ? "SFX: OFF" : "SFX: ON";
            }
        }

        private IEnumerator LeverPullRoutine(float downDuration)
        {
            SetLeverState(isPulled: true);
            yield return new WaitForSeconds(downDuration);
            SetLeverState(isPulled: false);
            _leverCoroutine = null;
        }

        private void SetLeverState(bool isPulled)
        {
            if (leverUpVisual != null)
            {
                leverUpVisual.SetActive(!isPulled);
            }

            if (leverDownVisual != null)
            {
                leverDownVisual.SetActive(isPulled);
            }
        }
    }
}
