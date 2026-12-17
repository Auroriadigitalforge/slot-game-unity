using System;
using System.Collections;
using System.Collections.Generic;
using SlotGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Controls a single vertical slot reel inside a RectMask2D window.
    /// Spins a strip of symbol cells via coroutine, cycles random sprites during fast spin,
    /// and decelerates smoothly with Mathf.SmoothStep plus a slight overshoot bounce onto the RNG target.
    /// </summary>
    public class ReelController : MonoBehaviour
    {
        [Header("Reel Strip Layout")]
        [Tooltip("Parent RectTransform containing the 5 SymbolCell children.")]
        [SerializeField] private RectTransform stripContainer;

        [Tooltip("Ordered top-to-bottom symbol Image slots (index 2 is the center landing slot).")]
        [SerializeField] private Image[] cellImages = new Image[5];

        [Tooltip("Vertical distance in UI pixels between consecutive symbol cells.")]
        [SerializeField] private float cellSpacing = 98f;

        [Header("Spin Animation Tuning")]
        [Tooltip("High-speed vertical scroll velocity in UI pixels per second.")]
        [SerializeField] private float fastSpinSpeed = 1400f;

        [Tooltip("Duration of the smooth deceleration phase before landing.")]
        [SerializeField] private float decelerationDuration = 0.42f;

        [Tooltip("Duration of the subtle mechanical overshoot bounce after landing.")]
        [SerializeField] private float bounceDuration = 0.14f;

        [Tooltip("Overshoot distance in UI pixels during the stop bounce.")]
        [SerializeField] private float overshootPixels = 12f;

        [Header("Win Feedback")]
        [Tooltip("Optional Animator on the center SymbolCell for win pulse animations.")]
        [SerializeField] private Animator centerCellAnimator;

        private const int CenterIndex = 2;
        private static readonly int WinPulseTrigger = Animator.StringToHash("WinPulse");

        private IReadOnlyList<SymbolData> _symbolPool;
        private readonly System.Random _visualRng = new System.Random();
        private Coroutine _spinCoroutine;
        private Coroutine _pulseCoroutine;
        private float _currentScrollOffset;

        public bool IsSpinning { get; private set; }
        public SymbolData CurrentLandedSymbol { get; private set; }

        /// <summary>
        /// Initializes the reel with the active symbol pool and an initial resting symbol.
        /// </summary>
        public void Initialize(IReadOnlyList<SymbolData> symbolPool, SymbolData initialSymbol = null)
        {
            _symbolPool = symbolPool;

            if (_symbolPool == null || _symbolPool.Count == 0)
            {
                return;
            }

            if (initialSymbol == null)
            {
                initialSymbol = _symbolPool[0];
            }

            CurrentLandedSymbol = initialSymbol;

            for (int i = 0; i < cellImages.Length; i++)
            {
                if (cellImages[i] == null)
                {
                    continue;
                }

                SymbolData chosen = (i == CenterIndex) ? initialSymbol : GetRandomPoolSymbol();
                cellImages[i].sprite = chosen != null ? chosen.Sprite : null;
                cellImages[i].preserveAspect = true;
            }

            _currentScrollOffset = 0f;
            ApplyCellPositions(0f);
        }

        /// <summary>
        /// Starts spinning the reel for the specified duration and snaps onto targetSymbol.
        /// </summary>
        public void StartSpin(SymbolData targetSymbol, float totalSpinDuration, Action onStopped = null)
        {
            if (targetSymbol == null)
            {
                Debug.LogWarning($"[{name}] StartSpin called with null targetSymbol.");
                onStopped?.Invoke();
                return;
            }

            if (_spinCoroutine != null)
            {
                StopCoroutine(_spinCoroutine);
            }

            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }

            ResetCenterScale();
            _spinCoroutine = StartCoroutine(SpinRoutine(targetSymbol, totalSpinDuration, onStopped));
        }

        /// <summary>
        /// Plays a celebratory pulse on the center winning symbol.
        /// </summary>
        public void PlayWinPulse()
        {
            if (centerCellAnimator != null && centerCellAnimator.runtimeAnimatorController != null)
            {
                centerCellAnimator.SetTrigger(WinPulseTrigger);
            }

            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
            }

            _pulseCoroutine = StartCoroutine(WinPulseRoutine());
        }

        private IEnumerator SpinRoutine(SymbolData targetSymbol, float totalSpinDuration, Action onStopped)
        {
            IsSpinning = true;
            CurrentLandedSymbol = targetSymbol;

            // Phase 1: Brief upward anticipation nudge (mechanical lever feel)
            const float anticipationTime = 0.06f;
            float elapsed = 0f;
            while (elapsed < anticipationTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / anticipationTime);
                float nudge = Mathf.Sin(t * Mathf.PI) * 8f;
                ApplyCellPositions(-nudge);
                yield return null;
            }

            // Phase 2: Fast continuous downward spin cycling random sprites
            float decelTime = Mathf.Min(decelerationDuration, Mathf.Max(0.25f, totalSpinDuration * 0.45f));
            float fastDuration = Mathf.Max(0.25f, totalSpinDuration - anticipationTime - decelTime - bounceDuration);

            elapsed = 0f;
            while (elapsed < fastDuration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                AdvanceStrip(fastSpinSpeed * dt, injectTarget: false, targetSymbol: null);
                yield return null;
            }

            // Phase 3: SmoothStep deceleration over exactly 3 remaining cell steps
            // so the RNG target symbol enters at top and lands cleanly at CenterIndex (y = 0).
            int remainingWraps = 3;
            float startOffset = _currentScrollOffset;
            float totalDecelDistance = (remainingWraps * cellSpacing) - startOffset;
            float traveled = 0f;

            elapsed = 0f;
            while (elapsed < decelTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / decelTime);
                float easedT = Mathf.SmoothStep(0f, 1f, t);

                float targetTraveled = totalDecelDistance * easedT;
                float delta = targetTraveled - traveled;
                traveled = targetTraveled;

                AdvanceStripWithTargetQueue(delta, ref remainingWraps, targetSymbol);
                yield return null;
            }

            // Snap any tiny floating-point remainder
            float finalDelta = totalDecelDistance - traveled;
            if (finalDelta > 0.0001f)
            {
                AdvanceStripWithTargetQueue(finalDelta, ref remainingWraps, targetSymbol);
            }

            // Guarantee exact center sprite and zero offset
            _currentScrollOffset = 0f;
            if (cellImages.Length > CenterIndex && cellImages[CenterIndex] != null)
            {
                cellImages[CenterIndex].sprite = targetSymbol.Sprite;
            }
            ApplyCellPositions(0f);

            // Phase 4: Subtle overshoot bounce downward then spring back to 0
            elapsed = 0f;
            while (elapsed < bounceDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / bounceDuration);
                float bounceOffset = Mathf.Sin(t * Mathf.PI) * overshootPixels;
                ApplyCellPositions(bounceOffset);
                yield return null;
            }

            ApplyCellPositions(0f);
            IsSpinning = false;
            _spinCoroutine = null;
            onStopped?.Invoke();
        }

        private void AdvanceStrip(float deltaPixels, bool injectTarget, SymbolData targetSymbol)
        {
            _currentScrollOffset += deltaPixels;
            while (_currentScrollOffset >= cellSpacing)
            {
                _currentScrollOffset -= cellSpacing;
                ShiftCellsDown(injectTarget ? targetSymbol : GetRandomPoolSymbol());
            }

            ApplyCellPositions(_currentScrollOffset);
        }

        private void AdvanceStripWithTargetQueue(float deltaPixels, ref int remainingWraps, SymbolData targetSymbol)
        {
            _currentScrollOffset += deltaPixels;
            while (_currentScrollOffset >= cellSpacing)
            {
                _currentScrollOffset -= cellSpacing;
                remainingWraps--;

                // On wrap 1 of 3 (remainingWraps == 2), inject target at index 0.
                // Subsequent two wraps shift it: 0 -> 1 -> 2 (CenterIndex).
                SymbolData incoming = (remainingWraps == 2) ? targetSymbol : GetRandomPoolSymbol();
                ShiftCellsDown(incoming);
            }

            ApplyCellPositions(_currentScrollOffset);
        }

        private void ShiftCellsDown(SymbolData newTopSymbol)
        {
            for (int i = cellImages.Length - 1; i > 0; i--)
            {
                if (cellImages[i] != null && cellImages[i - 1] != null)
                {
                    cellImages[i].sprite = cellImages[i - 1].sprite;
                }
            }

            if (cellImages.Length > 0 && cellImages[0] != null && newTopSymbol != null)
            {
                cellImages[0].sprite = newTopSymbol.Sprite;
            }
        }

        private void ApplyCellPositions(float scrollOffset)
        {
            for (int i = 0; i < cellImages.Length; i++)
            {
                if (cellImages[i] == null)
                {
                    continue;
                }

                float baseY = (CenterIndex - i) * cellSpacing;
                RectTransform rt = cellImages[i].rectTransform;
                Vector2 pos = rt.anchoredPosition;
                pos.y = baseY - scrollOffset;
                rt.anchoredPosition = pos;
            }
        }

        private SymbolData GetRandomPoolSymbol()
        {
            if (_symbolPool == null || _symbolPool.Count == 0)
            {
                return null;
            }

            return _symbolPool[_visualRng.Next(0, _symbolPool.Count)];
        }

        private IEnumerator WinPulseRoutine()
        {
            if (cellImages.Length <= CenterIndex || cellImages[CenterIndex] == null)
            {
                yield break;
            }

            RectTransform centerRt = cellImages[CenterIndex].rectTransform;
            const float pulseDuration = 0.55f;
            float elapsed = 0f;

            while (elapsed < pulseDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / pulseDuration);
                float scale = 1f + Mathf.Sin(t * Mathf.PI * 2f) * 0.14f;
                if (scale < 1f)
                {
                    scale = 1f;
                }
                centerRt.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            ResetCenterScale();
            _pulseCoroutine = null;
        }

        private void ResetCenterScale()
        {
            if (cellImages.Length > CenterIndex && cellImages[CenterIndex] != null)
            {
                cellImages[CenterIndex].rectTransform.localScale = Vector3.one;
            }
        }
    }
}
