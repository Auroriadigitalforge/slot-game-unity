using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>
    /// ScriptableObject defining a single slot machine reel symbol, including its
    /// visual sprite, RNG spawn weight, payout multiplier, and optional bonus flag.
    /// </summary>
    [CreateAssetMenu(fileName = "SymbolData", menuName = "Slot Game/Symbol Data", order = 1)]
    public class SymbolData : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique identifier used for win comparisons (e.g., cherry, bell, bar, seven).")]
        [SerializeField] private string symbolId = "symbol";

        [Tooltip("Human-readable symbol name shown in paytable and win popups.")]
        [SerializeField] private string displayName = "Symbol";

        [Header("Visuals")]
        [Tooltip("2D sprite rendered inside reel cells and paytable entries.")]
        [SerializeField] private Sprite sprite;

        [Tooltip("Highlight tint used for win callouts.")]
        [SerializeField] private Color accentColor = Color.white;

        [Header("Economy & RNG")]
        [Tooltip("Multiplier applied to the active bet when all 3 reels match this symbol.")]
        [Min(1)]
        [SerializeField] private int payoutMultiplier = 2;

        [Tooltip("Relative probability weight used by SlotEngine weighted RNG (higher = more frequent).")]
        [Min(1)]
        [SerializeField] private int spawnWeight = 10;

        [Header("Bonus")]
        [Tooltip("If true, matching 3 of this symbol grants +1 Free Spin token.")]
        [SerializeField] private bool grantsFreeSpin;

        public string SymbolId => symbolId;
        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public Color AccentColor => accentColor;
        public int PayoutMultiplier => payoutMultiplier;
        public int SpawnWeight => spawnWeight;
        public bool GrantsFreeSpin => grantsFreeSpin;

        /// <summary>
        /// Configures fields programmatically (used by editor setup/tests).
        /// </summary>
        public void Configure(
            string id,
            string label,
            Sprite symbolSprite,
            int multiplier,
            int weight,
            bool freeSpin = false,
            Color? highlight = null)
        {
            symbolId = string.IsNullOrWhiteSpace(id) ? "symbol" : id.Trim().ToLowerInvariant();
            displayName = string.IsNullOrWhiteSpace(label) ? symbolId : label;
            sprite = symbolSprite;
            payoutMultiplier = Mathf.Max(1, multiplier);
            spawnWeight = Mathf.Max(1, weight);
            grantsFreeSpin = freeSpin;
            accentColor = highlight ?? Color.white;
        }

        private void OnValidate()
        {
            payoutMultiplier = Mathf.Max(1, payoutMultiplier);
            spawnWeight = Mathf.Max(1, spawnWeight);
            if (!string.IsNullOrEmpty(symbolId))
            {
                symbolId = symbolId.Trim().ToLowerInvariant();
            }
        }
    }
}
