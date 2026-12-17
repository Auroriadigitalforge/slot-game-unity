using System;
using SlotGame.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Controls the modal popup panel (popup.png + Yes_No_Btn.png + close X button)
    /// used for celebratory Win announcements and Out-of-Coins balance reset prompts.
    /// </summary>
    public class WinPopupController : MonoBehaviour
    {
        [Header("Popup Elements")]
        [SerializeField] private GameObject rootOverlay;
        [SerializeField] private RectTransform popupCard;
        [SerializeField] private Animator popupAnimator;

        [Header("Text & Icon")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text subText;
        [SerializeField] private Image symbolPreviewImage;

        [Header("Action Buttons")]
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;
        [SerializeField] private Button closeXButton;

        private static readonly int PopInTrigger = Animator.StringToHash("PopIn");

        private Action _onYesCallback;
        private Action _onNoCallback;

        public bool IsVisible => rootOverlay != null && rootOverlay.activeSelf;

        private void Awake()
        {
            if (yesButton != null)
            {
                yesButton.onClick.AddListener(HandleYesClicked);
            }

            if (noButton != null)
            {
                noButton.onClick.AddListener(HandleNoClicked);
            }

            if (closeXButton != null)
            {
                closeXButton.onClick.AddListener(HandleNoClicked);
            }

            if (rootOverlay != null)
            {
                rootOverlay.SetActive(false);
            }
        }

        /// <summary>
        /// Displays a win celebration popup asking if the player wants to spin again immediately.
        /// </summary>
        public void ShowWin(
            SymbolData winningSymbol,
            int payout,
            int streakMultiplier,
            bool awardedFreeSpin,
            Action onSpinAgain,
            Action onClose = null)
        {
            string symbolName = winningSymbol != null ? winningSymbol.DisplayName : "Match";
            bool isJackpot = winningSymbol != null && winningSymbol.GrantsFreeSpin;

            if (titleText != null)
            {
                titleText.text = isJackpot ? "JACKPOT!" : "YOU WIN!";
                titleText.color = isJackpot
                    ? new Color(1f, 0.84f, 0.18f, 1f)
                    : new Color(0.45f, 1f, 0.58f, 1f);
            }

            if (messageText != null)
            {
                messageText.text = $"+{payout:N0} COINS!\nSpin again?";
            }

            if (subText != null)
            {
                string bonusNote = streakMultiplier > 1 ? $"  •  {streakMultiplier}x STREAK BONUS!" : string.Empty;
                string freeSpinNote = awardedFreeSpin ? "  •  +1 FREE SPIN!" : string.Empty;
                subText.text = $"3x {symbolName} ({winningSymbol?.PayoutMultiplier ?? 1}x){bonusNote}{freeSpinNote}";
            }

            if (symbolPreviewImage != null)
            {
                symbolPreviewImage.gameObject.SetActive(winningSymbol != null && winningSymbol.Sprite != null);
                if (winningSymbol != null)
                {
                    symbolPreviewImage.sprite = winningSymbol.Sprite;
                    symbolPreviewImage.preserveAspect = true;
                }
            }

            OpenPopup(onSpinAgain, onClose);
        }

        /// <summary>
        /// Displays the insufficient-funds reset prompt when the player's balance drops below minimum bet.
        /// </summary>
        public void ShowOutOfCoins(int refillAmount, Action onRefill, Action onDecline = null)
        {
            if (titleText != null)
            {
                titleText.text = "OUT OF COINS";
                titleText.color = new Color(1f, 0.45f, 0.42f, 1f);
            }

            if (messageText != null)
            {
                messageText.text = $"Your balance is too low to spin.\nRefill {refillAmount:N0} coins?";
            }

            if (subText != null)
            {
                subText.text = "Select YES to reset your balance or NO to close.";
            }

            if (symbolPreviewImage != null)
            {
                symbolPreviewImage.gameObject.SetActive(false);
            }

            OpenPopup(onRefill, onDecline);
        }

        public void Hide()
        {
            _onYesCallback = null;
            _onNoCallback = null;

            if (rootOverlay != null)
            {
                rootOverlay.SetActive(false);
            }
        }

        private void OpenPopup(Action onYes, Action onNo)
        {
            _onYesCallback = onYes;
            _onNoCallback = onNo;

            if (rootOverlay != null)
            {
                rootOverlay.SetActive(true);
            }

            if (popupCard != null)
            {
                popupCard.localScale = Vector3.one;
            }

            if (popupAnimator != null && popupAnimator.runtimeAnimatorController != null)
            {
                popupAnimator.ResetTrigger(PopInTrigger);
                popupAnimator.SetTrigger(PopInTrigger);
            }
        }

        private void HandleYesClicked()
        {
            Action callback = _onYesCallback;
            Hide();
            callback?.Invoke();
        }

        private void HandleNoClicked()
        {
            Action callback = _onNoCallback;
            Hide();
            callback?.Invoke();
        }
    }
}
