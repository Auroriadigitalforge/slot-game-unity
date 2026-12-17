using System;
using System.Collections.Generic;
using SlotGame.Data;

namespace SlotGame.Core
{
    /// <summary>
    /// Immutable result of evaluating a single 3-reel spin, including RNG symbols,
    /// win detection, win-streak bonus multiplier, and free-spin award state.
    /// </summary>
    public readonly struct SpinOutcome
    {
        public SymbolData[] Reels { get; }
        public bool IsWin { get; }
        public SymbolData WinningSymbol { get; }
        public int BasePayout { get; }
        public int StreakMultiplier { get; }
        public int FinalPayout { get; }
        public bool AwardedFreeSpin { get; }
        public int NextWinStreak { get; }

        public SpinOutcome(
            SymbolData[] reels,
            bool isWin,
            SymbolData winningSymbol,
            int basePayout,
            int streakMultiplier,
            int finalPayout,
            bool awardedFreeSpin,
            int nextWinStreak)
        {
            Reels = reels;
            IsWin = isWin;
            WinningSymbol = winningSymbol;
            BasePayout = basePayout;
            StreakMultiplier = streakMultiplier;
            FinalPayout = finalPayout;
            AwardedFreeSpin = awardedFreeSpin;
            NextWinStreak = nextWinStreak;
        }
    }

    /// <summary>
    /// Pure C# slot machine engine responsible for weighted RNG symbol rolling,
    /// 3-reel spin generation, win evaluation, and bonus payout calculation.
    /// Intentionally has zero UnityEngine.UI dependency for clean separation of concerns.
    /// </summary>
    public class SlotEngine
    {
        public const int DefaultReelCount = 3;
        public const int MaxStreakMultiplier = 3;

        private readonly List<SymbolData> _symbols = new List<SymbolData>();
        private readonly Random _rng;
        private int _totalWeight;

        /// <summary>
        /// Initializes the engine with the configured symbol pool and an optional Random instance
        /// (pass a seeded System.Random in unit tests for deterministic verification).
        /// </summary>
        public SlotEngine(IEnumerable<SymbolData> symbols, Random rng = null)
        {
            if (symbols == null)
            {
                throw new ArgumentNullException(nameof(symbols));
            }

            foreach (SymbolData symbol in symbols)
            {
                if (symbol != null && symbol.SpawnWeight > 0)
                {
                    _symbols.Add(symbol);
                    _totalWeight += symbol.SpawnWeight;
                }
            }

            if (_symbols.Count == 0 || _totalWeight <= 0)
            {
                throw new ArgumentException("SlotEngine requires at least one SymbolData with positive spawnWeight.", nameof(symbols));
            }

            // Use a unique GUID hash mixed with Environment.TickCount if no RNG is injected
            // so rapid consecutive sessions never collide on identical millisecond seeds.
            _rng = rng ?? new Random(Guid.NewGuid().GetHashCode() ^ Environment.TickCount);
        }

        public IReadOnlyList<SymbolData> Symbols => _symbols;
        public int TotalWeight => _totalWeight;

        /// <summary>
        /// Selects a single symbol using weighted cumulative-sum RNG.
        /// Each reel calls this independently so outcomes are fair and uncorrelated.
        /// </summary>
        public SymbolData RollReel()
        {
            // Sample integer in [0, _totalWeight - 1]
            int roll = _rng.Next(0, _totalWeight);
            int cumulativeWeight = 0;

            for (int i = 0; i < _symbols.Count; i++)
            {
                cumulativeWeight += _symbols[i].SpawnWeight;
                if (roll < cumulativeWeight)
                {
                    return _symbols[i];
                }
            }

            // Fallback guard (unreachable when _totalWeight equals sum of weights)
            return _symbols[_symbols.Count - 1];
        }

        /// <summary>
        /// Generates an independent array of RNG outcomes for all reels.
        /// </summary>
        public SymbolData[] SpinAllReels(int reelCount = DefaultReelCount)
        {
            if (reelCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reelCount), "Reel count must be positive.");
            }

            SymbolData[] results = new SymbolData[reelCount];
            for (int i = 0; i < reelCount; i++)
            {
                results[i] = RollReel();
            }

            return results;
        }

        /// <summary>
        /// Evaluates whether all active reel slots display the exact same symbol.
        /// </summary>
        public bool EvaluateWin(IReadOnlyList<SymbolData> reelResults)
        {
            if (reelResults == null || reelResults.Count == 0 || reelResults[0] == null)
            {
                return false;
            }

            string targetId = reelResults[0].SymbolId;
            if (string.IsNullOrEmpty(targetId))
            {
                return false;
            }

            for (int i = 1; i < reelResults.Count; i++)
            {
                if (reelResults[i] == null ||
                    !string.Equals(reelResults[i].SymbolId, targetId, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Computes the Win-Streak bonus multiplier for a winning spin:
        /// 1st win = 1x, 2nd consecutive win = 2x, 3rd+ consecutive win = 3x (capped).
        /// </summary>
        public static int GetStreakMultiplier(int previousWinStreak)
        {
            if (previousWinStreak <= 0)
            {
                return 1;
            }

            int multiplier = 1 + previousWinStreak;
            return multiplier > MaxStreakMultiplier ? MaxStreakMultiplier : multiplier;
        }

        /// <summary>
        /// Calculates the complete payout and bonus state for a given spin result and bet.
        /// </summary>
        public SpinOutcome CalculatePayout(
            SymbolData[] reelResults,
            int betAmount,
            int currentWinStreak)
        {
            if (betAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(betAmount), "Bet amount cannot be negative.");
            }

            bool isWin = EvaluateWin(reelResults);
            if (!isWin)
            {
                return new SpinOutcome(
                    reels: reelResults,
                    isWin: false,
                    winningSymbol: null,
                    basePayout: 0,
                    streakMultiplier: 1,
                    finalPayout: 0,
                    awardedFreeSpin: false,
                    nextWinStreak: 0);
            }

            SymbolData winningSymbol = reelResults[0];
            int basePayout = betAmount * winningSymbol.PayoutMultiplier;
            int streakMultiplier = GetStreakMultiplier(currentWinStreak);
            int finalPayout = basePayout * streakMultiplier;
            bool awardedFreeSpin = winningSymbol.GrantsFreeSpin;

            return new SpinOutcome(
                reels: reelResults,
                isWin: true,
                winningSymbol: winningSymbol,
                basePayout: basePayout,
                streakMultiplier: streakMultiplier,
                finalPayout: finalPayout,
                awardedFreeSpin: awardedFreeSpin,
                nextWinStreak: currentWinStreak + 1);
        }

        /// <summary>
        /// Convenience method: rolls all reels and evaluates the full SpinOutcome in one step.
        /// </summary>
        public SpinOutcome ExecuteSpin(int betAmount, int currentWinStreak, int reelCount = DefaultReelCount)
        {
            SymbolData[] reels = SpinAllReels(reelCount);
            return CalculatePayout(reels, betAmount, currentWinStreak);
        }
    }
}
