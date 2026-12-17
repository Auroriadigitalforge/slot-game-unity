using System;
using NUnit.Framework;
using SlotGame.Core;
using SlotGame.Data;
using UnityEngine;

namespace SlotGame.Tests
{
    public class SlotEngineTests
    {
        private SymbolData _cherry;
        private SymbolData _bell;
        private SymbolData _bar;
        private SymbolData _seven;
        private SymbolData[] _pool;

        [SetUp]
        public void SetUp()
        {
            _cherry = CreateSymbol("cherry", "Cherry", 3, 48, false);
            _bell = CreateSymbol("bell", "Golden Bell", 5, 28, false);
            _bar = CreateSymbol("bar", "Triple BAR", 8, 16, false);
            _seven = CreateSymbol("seven", "Lucky 7", 15, 8, true);
            _pool = new[] { _cherry, _bell, _bar, _seven };
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_cherry);
            UnityEngine.Object.DestroyImmediate(_bell);
            UnityEngine.Object.DestroyImmediate(_bar);
            UnityEngine.Object.DestroyImmediate(_seven);
        }

        [Test]
        public void EvaluateWin_ReturnsTrue_OnlyWhenAllReelsMatch()
        {
            SlotEngine engine = new SlotEngine(_pool, new System.Random(42));

            Assert.IsTrue(engine.EvaluateWin(new[] { _cherry, _cherry, _cherry }));
            Assert.IsTrue(engine.EvaluateWin(new[] { _seven, _seven, _seven }));
            Assert.IsFalse(engine.EvaluateWin(new[] { _cherry, _cherry, _bell }));
            Assert.IsFalse(engine.EvaluateWin(new[] { _seven, _bar, _seven }));
            Assert.IsFalse(engine.EvaluateWin(Array.Empty<SymbolData>()));
        }

        [Test]
        public void CalculatePayout_AppliesStreakMultiplierAndResetsOnLoss()
        {
            SlotEngine engine = new SlotEngine(_pool, new System.Random(100));

            SpinOutcome firstWin = engine.CalculatePayout(new[] { _bell, _bell, _bell }, betAmount: 20, currentWinStreak: 0);
            Assert.IsTrue(firstWin.IsWin);
            Assert.AreEqual(1, firstWin.StreakMultiplier);
            Assert.AreEqual(100, firstWin.FinalPayout);
            Assert.AreEqual(1, firstWin.NextWinStreak);
            Assert.IsFalse(firstWin.AwardedFreeSpin);

            SpinOutcome secondWin = engine.CalculatePayout(new[] { _bell, _bell, _bell }, betAmount: 20, currentWinStreak: 1);
            Assert.AreEqual(2, secondWin.StreakMultiplier);
            Assert.AreEqual(200, secondWin.FinalPayout);
            Assert.AreEqual(2, secondWin.NextWinStreak);

            SpinOutcome thirdWin = engine.CalculatePayout(new[] { _seven, _seven, _seven }, betAmount: 20, currentWinStreak: 2);
            Assert.AreEqual(3, thirdWin.StreakMultiplier);
            Assert.AreEqual(20 * 15 * 3, thirdWin.FinalPayout);
            Assert.IsTrue(thirdWin.AwardedFreeSpin);

            SpinOutcome loss = engine.CalculatePayout(new[] { _cherry, _bell, _seven }, betAmount: 20, currentWinStreak: 2);
            Assert.IsFalse(loss.IsWin);
            Assert.AreEqual(0, loss.FinalPayout);
            Assert.AreEqual(0, loss.NextWinStreak);
        }

        [Test]
        public void RollReel_RespectsWeightedDistribution()
        {
            SlotEngine engine = new SlotEngine(_pool, new System.Random(12345));
            int cherryCount = 0;
            int sevenCount = 0;
            const int samples = 5000;

            for (int i = 0; i < samples; i++)
            {
                SymbolData rolled = engine.RollReel();
                if (rolled == _cherry) cherryCount++;
                if (rolled == _seven) sevenCount++;
            }

            // Cherry has weight 48/100, Seven has weight 8/100
            Assert.Greater(cherryCount, 2100);
            Assert.Less(cherryCount, 2700);
            Assert.Greater(sevenCount, 250);
            Assert.Less(sevenCount, 550);
        }

        private static SymbolData CreateSymbol(string id, string label, int mult, int weight, bool freeSpin)
        {
            SymbolData s = ScriptableObject.CreateInstance<SymbolData>();
            s.Configure(id, label, null, mult, weight, freeSpin);
            return s;
        }
    }
}
