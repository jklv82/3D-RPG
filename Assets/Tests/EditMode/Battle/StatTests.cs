using NUnit.Framework;
using SquadLegends.Battle.Stats;

namespace SquadLegends.Battle.Tests
{
    public class StatTests
    {
        [Test]
        public void Value_AppliesFlat_ThenPercentAdd_ThenPercentMult()
        {
            var a = new object();
            var b = new object();
            var stat = new Stat(100f);
            stat.AddModifier(new StatModifier(ModifierType.Flat, 20f, a));
            stat.AddModifier(new StatModifier(ModifierType.PercentAdd, 0.1f, a));
            stat.AddModifier(new StatModifier(ModifierType.PercentAdd, 0.2f, b));
            stat.AddModifier(new StatModifier(ModifierType.PercentMult, 0.5f, b));
            stat.AddModifier(new StatModifier(ModifierType.PercentMult, 0.1f, a));

            // (100 + 20) × (1 + 0.1 + 0.2) × (1 + 0.5) × (1 + 0.1)
            Assert.AreEqual(120f * 1.3f * 1.5f * 1.1f, stat.Value, 0.001f);
        }

        [Test]
        public void Value_RecalculatesOnlyAfterModifiersChange()
        {
            var stat = new Stat(50f);
            _ = stat.Value;
            _ = stat.Value;
            _ = stat.Value;
            Assert.AreEqual(1, stat.RecalculationCount, "바뀐 게 없으면 다시 계산하지 않는다");

            stat.AddModifier(new StatModifier(ModifierType.Flat, 10f, null));
            Assert.AreEqual(60f, stat.Value);
            _ = stat.Value;
            Assert.AreEqual(2, stat.RecalculationCount);
        }

        [Test]
        public void RemoveModifiersFromSource_RemovesOnlyThatSource()
        {
            var a = new object();
            var b = new object();
            var stat = new Stat(100f);
            stat.AddModifier(new StatModifier(ModifierType.Flat, 10f, a));
            stat.AddModifier(new StatModifier(ModifierType.PercentAdd, 0.5f, a));
            stat.AddModifier(new StatModifier(ModifierType.Flat, 5f, b));
            Assert.AreEqual(115f * 1.5f, stat.Value, 0.001f);

            int removed = stat.RemoveModifiersFromSource(a);

            Assert.AreEqual(2, removed);
            Assert.AreEqual(105f, stat.Value, 0.001f);
        }
    }
}
