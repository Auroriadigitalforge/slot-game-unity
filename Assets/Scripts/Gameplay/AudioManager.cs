using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Lightweight audio controller for slot spin, reel stop, button click, and win SFX.
    /// Gracefully handles missing AudioClips or muted state without errors.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Audio Source")]
        [SerializeField] private AudioSource sfxSource;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip spinStartClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip jackpotClip;
        [SerializeField] private AudioClip buttonClickClip;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (sfxSource == null)
            {
                sfxSource = GetComponent<AudioSource>();
            }
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            if (sfxSource != null)
            {
                sfxSource.mute = IsMuted;
            }
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (sfxSource != null)
            {
                sfxSource.mute = IsMuted;
            }
        }

        public void PlaySpinStart() => PlayOneShot(spinStartClip, 0.75f);
        public void PlayReelStop() => PlayOneShot(reelStopClip, 0.70f);
        public void PlayButtonClick() => PlayOneShot(buttonClickClip, 0.60f);

        public void PlayWin(bool isJackpot)
        {
            AudioClip clip = isJackpot && jackpotClip != null ? jackpotClip : winClip;
            PlayOneShot(clip, 0.85f);
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (IsMuted || sfxSource == null || clip == null)
            {
                return;
            }

            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
