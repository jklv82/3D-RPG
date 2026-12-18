using System.Collections.Generic;
using NUnit.Framework;
using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.Effects;
using SquadLegends.Battle.Skills;
using SquadLegends.Battle.Stats;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    public class BossTests
    {
        private static SkillData Pattern(string name)
            => SkillData.Create(name, new IEffect[] { new DamageEffect(0f) },
                targetRule: SkillTargetRule.Self, shape: AreaShape.Circle, center: AreaCenter.Caster, radius: 10f);

        private static BossBehaviour Behaviour(float interval = 1f, float enrageRatio = 0.5f, float enragedScale = 0.5f)
            => new BossBehaviour(
                new[] { Pattern("A"), Pattern("B"), Pattern("C") }, interval, enrageRatio,
                new BuffDefinition("enrage", 9999f,
                    modifiers: new[] { new StatModifierSpec(StatType.Attack, ModifierType.PercentAdd, 1f) }),
                enragedScale);

        private static BattleUnit SpawnBoss(BattleManager battle, BossBehaviour behaviour, float maxHp = 1000f)
            => battle.Spawn("Golem", Team.Monster, MakeStats(maxHp: maxHp, attack: 10f, attackRange: 0.1f, moveSpeed: 0f),
                new Vector3(0f, 0f, 3f), new UnitLoadout(boss: behaviour));

        [Test]
        public void Patterns_RotateInOrder()
        {
            var battle = new BattleManager();
            battle.Spawn("Hero", Team.Hero, Dummy(), Vector3.zero);
            SpawnBoss(battle, Behaviour(interval: 1f));
            var casts = new List<string>();
            battle.Events.SkillCast += cast => casts.Add(cast.Skill.DisplayName);

            // 첫 패턴은 간격의 절반(0.5초) 뒤, 이후 1초마다
            battle.RunFor(3.6f);

            CollectionAssert.AreEqual(new[] { "A", "B", "C", "A" }, casts);
        }

        [Test]
        public void Enrage_TriggersOnceBelowThreshold()
        {
            var battle = new BattleManager();
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, Dummy(), Vector3.zero);
            BattleUnit boss = SpawnBoss(battle, Behaviour(enrageRatio: 0.5f), maxHp: 100f);
            int enraged = 0;
            battle.Events.UnitEnraged += _ => enraged++;
            var context = (IBattleContext)battle;

            context.DealDamage(hero, boss, 40f, null);
            Assert.IsFalse(boss.IsEnraged);

            context.DealDamage(hero, boss, 20f, null);
            Assert.IsTrue(boss.IsEnraged, "체력 40% ≤ 50%");
            Assert.AreEqual(20f, boss.Attack, 0.001f, "분노 버프: 공격력 +100%");

            context.DealDamage(hero, boss, 10f, null);
            Assert.AreEqual(1, enraged, "분노는 한 번만");
        }

        [Test]
        public void Enraged_ShortensPatternInterval()
        {
            var battle = new BattleManager();
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, Dummy(), Vector3.zero);
            BattleUnit boss = SpawnBoss(battle, Behaviour(interval: 2f, enrageRatio: 0.9f, enragedScale: 0.5f), maxHp: 100f);
            ((IBattleContext)battle).DealDamage(hero, boss, 50f, null);
            int casts = 0;
            battle.Events.SkillCast += _ => casts++;

            // 첫 패턴 1초 뒤, 이후 분노로 1초(2 × 0.5)마다 → 4.05초 동안 1.0, 2.0, 3.0, 4.0
            battle.RunFor(4.1f);

            Assert.AreEqual(4, casts);
        }
    }
}
