using NUnit.Framework;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    public class DamageCalculatorTests
    {
        [Test]
        public void DefenseEqualToScale_HalvesDamage()
        {
            DamageResult result = DamageCalculator.Calculate(100f, BattleRules.DefenseScale, 0f, 1.5f, 0.5f);

            Assert.AreEqual(50f, result.Amount, 0.001f);
            Assert.IsFalse(result.IsCritical);
        }

        [Test]
        public void Crit_WhenRollBelowChance()
        {
            DamageResult crit = DamageCalculator.Calculate(100f, 0f, 0.3f, 2f, 0.29f);
            DamageResult normal = DamageCalculator.Calculate(100f, 0f, 0.3f, 2f, 0.3f);

            Assert.IsTrue(crit.IsCritical);
            Assert.AreEqual(200f, crit.Amount, 0.001f);
            Assert.IsFalse(normal.IsCritical);
            Assert.AreEqual(100f, normal.Amount, 0.001f);
        }

        [Test]
        public void ZeroCritChance_NeverCrits()
        {
            Assert.IsFalse(DamageCalculator.Calculate(100f, 0f, 0f, 2f, 0f).IsCritical);
        }

        [Test]
        public void NegativeDefense_TreatedAsZero()
        {
            Assert.AreEqual(100f, DamageCalculator.Calculate(100f, -50f, 0f, 1.5f, 0.5f).Amount, 0.001f);
        }

        [Test]
        public void SameSeed_ProducesSameBattle()
        {
            (float time, float hp) Run(int seed)
            {
                var battle = new BattleManager(seed);
                BattleUnit hero = battle.Spawn("Hero", Team.Hero, MakeStats(maxHp: 300f, attack: 12f, critChance: 0.5f, critMultiplier: 2f), Vector3.zero);
                battle.Spawn("A", Team.Monster, MakeStats(maxHp: 80f, attack: 6f, critChance: 0.5f), new Vector3(3f, 0f, 2f));
                battle.Spawn("B", Team.Monster, MakeStats(maxHp: 80f, attack: 6f, critChance: 0.5f), new Vector3(-3f, 0f, 2f));
                battle.RunUntilFinished();
                return (battle.ElapsedTime, hero.Hp);
            }

            Assert.AreEqual(Run(7), Run(7), "같은 시드면 결과가 같아야 시뮬레이터·버그 재현이 가능하다");
        }
    }
}
