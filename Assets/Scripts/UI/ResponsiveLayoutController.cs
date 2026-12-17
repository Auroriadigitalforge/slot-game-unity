using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Dynamically adapts CanvasScaler, HUD layout, slot machine scale, control bar,
    /// and modal scaling across Desktop (16:9/21:9), Tablet (4:3/3:4), and Mobile (9:16/16:9).
    /// Also respects device safe-area insets on notched mobile screens.
    /// </summary>
    [ExecuteAlways]
    public class ResponsiveLayoutController : MonoBehaviour
    {
        [Header("Canvas")]
        [SerializeField] private Canvas rootCanvas;
        [SerializeField] private CanvasScaler canvasScaler;

        [Header("Top HUD Elements")]
        [SerializeField] private RectTransform balanceBox;
        [SerializeField] private RectTransform betBox;
        [SerializeField] private RectTransform lastWinBox;
        [SerializeField] private RectTransform streakBox;

        [Header("Center Stage")]
        [SerializeField] private RectTransform paytablePanel;
        [SerializeField] private RectTransform machineArtwork;
        [SerializeField] private RectTransform statusBanner;

        [Header("Bottom Controls")]
        [SerializeField] private RectTransform betDownButton;
        [SerializeField] private RectTransform betCaption;
        [SerializeField] private RectTransform betUpButton;
        [SerializeField] private RectTransform spinButton;
        [SerializeField] private RectTransform spinArrowIcon;
        [SerializeField] private RectTransform spinLabel;
        [SerializeField] private RectTransform paytableButton;
        [SerializeField] private RectTransform muteButton;

        [Header("Modal Wrappers")]
        [SerializeField] private RectTransform winPopupWrapper;
        [SerializeField] private RectTransform paytableModalCard;

        private int _lastWidth = -1;
        private int _lastHeight = -1;
        private Rect _lastSafeArea;

        private void OnEnable()
        {
            ApplyLayout(force: true);
        }

        private void Update()
        {
            if (Screen.width != _lastWidth ||
                Screen.height != _lastHeight ||
                Screen.safeArea != _lastSafeArea)
            {
                ApplyLayout(force: false);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplyLayout(force: false);
        }

        public void ApplyLayout(bool force)
        {
            if (rootCanvas == null || canvasScaler == null)
            {
                return;
            }

            int w = Mathf.Max(1, Screen.width);
            int h = Mathf.Max(1, Screen.height);
            Rect safe = Screen.safeArea;

            if (!force && w == _lastWidth && h == _lastHeight && safe == _lastSafeArea)
            {
                return;
            }

            _lastWidth = w;
            _lastHeight = h;
            _lastSafeArea = safe;

            float aspect = (float)w / h;
            bool isPortrait = aspect < 1.10f;
            bool isWideLandscape = aspect >= 1.45f;

            // 1. Update CanvasScaler for orientation
            if (isPortrait)
            {
                canvasScaler.referenceResolution = new Vector2(1080f, 1920f);
                canvasScaler.matchWidthOrHeight = aspect > 0.62f ? 1f : 0f;
            }
            else if (isWideLandscape)
            {
                canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
                canvasScaler.matchWidthOrHeight = aspect > 1.85f ? 1f : 0.5f;
            }
            else
            {
                canvasScaler.referenceResolution = new Vector2(1440f, 1080f);
                canvasScaler.matchWidthOrHeight = 0.5f;
            }

            Canvas.ForceUpdateCanvases();

            RectTransform canvasRt = rootCanvas.GetComponent<RectTransform>();
            float canvasW = canvasRt != null && canvasRt.rect.width > 10f ? canvasRt.rect.width : canvasScaler.referenceResolution.x;
            float canvasH = canvasRt != null && canvasRt.rect.height > 10f ? canvasRt.rect.height : canvasScaler.referenceResolution.y;

            // Convert pixel safe-area margins into canvas units
            float topInset = ((h - (safe.y + safe.height)) / h) * canvasH;
            float bottomInset = (safe.y / h) * canvasH;
            float topEdge = (canvasH * 0.5f) - topInset;
            float botEdge = (-canvasH * 0.5f) + bottomInset;

            if (isPortrait)
            {
                ApplyPortraitLayout(canvasW, canvasH, topEdge, botEdge);
            }
            else if (isWideLandscape)
            {
                ApplyWideLandscapeLayout(canvasW, canvasH, topEdge, botEdge);
            }
            else
            {
                ApplyCompactLandscapeLayout(canvasW, canvasH, topEdge, botEdge);
            }

            // Scale modals safely inside any viewport
            float modalScale = Mathf.Clamp(Mathf.Min((canvasW - 56f) / 860f, (canvasH - 96f) / 530f), 0.62f, 1.22f);
            SetScale(winPopupWrapper, modalScale);
            SetScale(paytableModalCard, modalScale);
        }

        private void ApplyWideLandscapeLayout(float canvasW, float canvasH, float topEdge, float botEdge)
        {
            float hudY = Mathf.Min(468f, topEdge - 66f);
            float hudScale = Mathf.Clamp((canvasW - 80f) / 1560f, 0.85f, 1.05f);

            SetRect(balanceBox, new Vector2(-565f * hudScale, hudY), new Vector2(350f, 98f), hudScale);
            SetRect(betBox, new Vector2(-190f * hudScale, hudY), new Vector2(280f, 98f), hudScale);
            SetRect(lastWinBox, new Vector2(185f * hudScale, hudY), new Vector2(350f, 98f), hudScale);
            SetRect(streakBox, new Vector2(580f * hudScale, hudY), new Vector2(360f, 98f), hudScale);

            if (paytablePanel != null)
            {
                paytablePanel.gameObject.SetActive(true);
                float ptScale = Mathf.Clamp((canvasH - 280f) / 540f, 0.82f, 1.02f);
                SetRect(paytablePanel, new Vector2(-Mathf.Min(625f, canvasW * 0.33f), 16f), new Vector2(430f, 520f), ptScale);
            }

            float availH = (hudY - 62f) - (botEdge + 165f);
            float machineScale = Mathf.Clamp(Mathf.Min((canvasW * 0.56f) / 720f, availH / 630f), 0.85f, 1.18f);
            SetRect(machineArtwork, new Vector2(95f, (hudY - 62f + botEdge + 165f) * 0.5f), new Vector2(617f, 624f), machineScale);

            float botY = Mathf.Max(-455f, botEdge + 72f);
            SetRect(statusBanner, new Vector2(95f, botY + 90f), new Vector2(780f, 44f), 1f);

            SetRect(betDownButton, new Vector2(-335f, botY), new Vector2(82f, 82f), 1f);
            SetRect(betCaption, new Vector2(-240f, botY), new Vector2(96f, 44f), 1f);
            SetRect(betUpButton, new Vector2(-145f, botY), new Vector2(82f, 82f), 1f);
            SetSpinButtonLayout(new Vector2(95f, botY), new Vector2(280f, 96f));
            SetRect(paytableButton, new Vector2(365f, botY), new Vector2(175f, 82f), 1f);
            SetRect(muteButton, new Vector2(560f, botY), new Vector2(175f, 82f), 1f);
        }

        private void ApplyCompactLandscapeLayout(float canvasW, float canvasH, float topEdge, float botEdge)
        {
            float hudY = Mathf.Min(468f, topEdge - 66f);
            float hudScale = Mathf.Clamp((canvasW - 64f) / 1400f, 0.78f, 0.96f);

            SetRect(balanceBox, new Vector2(-505f * hudScale, hudY), new Vector2(320f, 94f), hudScale);
            SetRect(betBox, new Vector2(-170f * hudScale, hudY), new Vector2(260f, 94f), hudScale);
            SetRect(lastWinBox, new Vector2(165f * hudScale, hudY), new Vector2(320f, 94f), hudScale);
            SetRect(streakBox, new Vector2(515f * hudScale, hudY), new Vector2(330f, 94f), hudScale);

            // Hide side paytable card on narrow 4:3 tablets (accessible via RULES button)
            if (paytablePanel != null)
            {
                paytablePanel.gameObject.SetActive(false);
            }

            float botY = Mathf.Max(-455f, botEdge + 72f);
            float topLimit = hudY - 60f;
            float botLimit = botY + 115f;
            float availH = topLimit - botLimit;
            float machineScale = Mathf.Clamp(Mathf.Min((canvasW - 80f) / 720f, availH / 630f), 0.75f, 1.12f);

            SetRect(machineArtwork, new Vector2(-28f * machineScale, (topLimit + botLimit) * 0.5f), new Vector2(617f, 624f), machineScale);
            SetRect(statusBanner, new Vector2(0f, botY + 86f), new Vector2(Mathf.Min(780f, canvasW - 80f), 44f), 1f);

            float ctrlScale = Mathf.Clamp((canvasW - 60f) / 1160f, 0.80f, 1f);
            SetRect(betDownButton, new Vector2(-410f * ctrlScale, botY), new Vector2(82f, 82f), ctrlScale);
            SetRect(betCaption, new Vector2(-315f * ctrlScale, botY), new Vector2(96f, 44f), ctrlScale);
            SetRect(betUpButton, new Vector2(-220f * ctrlScale, botY), new Vector2(82f, 82f), ctrlScale);
            SetSpinButtonLayout(new Vector2(10f * ctrlScale, botY), new Vector2(270f, 94f), ctrlScale);
            SetRect(paytableButton, new Vector2(265f * ctrlScale, botY), new Vector2(165f, 80f), ctrlScale);
            SetRect(muteButton, new Vector2(445f * ctrlScale, botY), new Vector2(165f, 80f), ctrlScale);
        }

        private void ApplyPortraitLayout(float canvasW, float canvasH, float topEdge, float botEdge)
        {
            if (paytablePanel != null)
            {
                paytablePanel.gameObject.SetActive(false);
            }

            // 2x2 HUD Grid at top
            float colOffset = Mathf.Min(235f, (canvasW - 64f) * 0.255f);
            float boxW = Mathf.Min(440f, (canvasW - 84f) * 0.48f);
            float row1Y = topEdge - 72f;
            float row2Y = topEdge - 178f;

            SetRect(balanceBox, new Vector2(-colOffset, row1Y), new Vector2(boxW, 92f), 1f);
            SetRect(betBox, new Vector2(colOffset, row1Y), new Vector2(boxW, 92f), 1f);
            SetRect(lastWinBox, new Vector2(-colOffset, row2Y), new Vector2(boxW, 92f), 1f);
            SetRect(streakBox, new Vector2(colOffset, row2Y), new Vector2(boxW, 92f), 1f);

            // 2-Row Mobile Bottom Dock
            float rowBot2Y = botEdge + 72f;
            float rowBot1Y = botEdge + 186f;
            float ctrlScale = Mathf.Clamp((canvasW - 56f) / 920f, 0.82f, 1.10f);

            SetRect(betDownButton, new Vector2(-345f * ctrlScale, rowBot1Y), new Vector2(92f, 92f), ctrlScale);
            SetRect(betCaption, new Vector2(-245f * ctrlScale, rowBot1Y), new Vector2(96f, 48f), ctrlScale);
            SetRect(betUpButton, new Vector2(-145f * ctrlScale, rowBot1Y), new Vector2(92f, 92f), ctrlScale);
            SetSpinButtonLayout(new Vector2(165f * ctrlScale, rowBot1Y), new Vector2(360f, 108f), ctrlScale);

            SetRect(paytableButton, new Vector2(-160f * ctrlScale, rowBot2Y), new Vector2(250f, 84f), ctrlScale);
            SetRect(muteButton, new Vector2(160f * ctrlScale, rowBot2Y), new Vector2(250f, 84f), ctrlScale);

            // Status Banner above dock
            float statusY = rowBot1Y + 86f;
            SetRect(statusBanner, new Vector2(0f, statusY), new Vector2(canvasW - 72f, 48f), 1f);

            // Center Slot Cabinet between HUD row 2 and StatusBanner
            float topLimit = row2Y - 58f;
            float botLimit = statusY + 34f;
            float availH = Mathf.Max(320f, topLimit - botLimit);
            float availW = canvasW - 44f;
            float machineScale = Mathf.Clamp(Mathf.Min(availW / 720f, availH / 630f), 0.72f, 1.42f);

            SetRect(machineArtwork, new Vector2(-28f * machineScale, (topLimit + botLimit) * 0.5f), new Vector2(617f, 624f), machineScale);
        }

        private void SetSpinButtonLayout(Vector2 pos, Vector2 size, float scale = 1f)
        {
            SetRect(spinButton, pos, size, scale);
            if (spinArrowIcon != null)
            {
                spinArrowIcon.anchoredPosition = new Vector2(-(size.x * 0.32f), 0f);
            }
            if (spinLabel != null)
            {
                spinLabel.anchoredPosition = new Vector2(16f, 0f);
                spinLabel.sizeDelta = new Vector2(size.x - 76f, size.y - 14f);
            }
        }

        private static void SetRect(RectTransform rt, Vector2 pos, Vector2 size, float scale)
        {
            if (rt == null)
            {
                return;
            }

            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localScale = new Vector3(scale, scale, 1f);
        }

        private static void SetScale(RectTransform rt, float scale)
        {
            if (rt != null)
            {
                rt.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
