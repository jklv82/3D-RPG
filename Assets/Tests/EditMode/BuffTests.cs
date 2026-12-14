using System.Collections.Generic;
using NUnit.Framework;
using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.States;
using SquadLegends.Battle.Stats;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    public class BuffTests
    {
        private static BuffDefinition AttackUp(BuffStackRule rule, int maxStacks = 3)
            => new BuffDefinition("attack_up", 5f, rule, maxStacks,
                new[] { new StatModifierSpec(StatType.Attack, ModifierType.PercentAdd, 0.1f) });

        private static (StatBlock stats, BuffContainer buffs) NewContainer()
        {
            var stats = new StatBlock(MakeStats(attack: 100f));
            return (stats, new BuffContainer(stats));
        }

        [Test]
        public void Refresh_ResetsDuration_WithoutStacking()
        {
            var (stats, buffs) = NewContainer();
            BuffDefinition buff = AttackUp(BuffStackRule.Refresh);

            buffs.Apply(buff, null);
            buffs.Tick(3f, new List<ActiveBuff>());
            ActiveBuff active = buffs.Apply(buff, null);

            Assert.AreEqual(5f, active.Remaining, 0.001f);
            Assert.AreEqual(1, active.Stacks);
            Assert.AreEqual(110f, stats[StatType.Attack], 0.001f);
        }

        [Test]
        public void Stack_AddsStacksUpToMax_AndScalesModifier()
        {
            var (stats, buffs) = NewContainer();
            BuffDefinition buff = AttackUp(BuffStackRule.Stack, maxStacks: 3);

            for (int i = 0; i < 4; i++) buffs.Apply(buff, null);

            Assert.AreEqual(1, buffs.Buffs.Count);
            Assert.AreEqual(3, buffs.Buffs[0].Stacks);
            Assert.AreEqual(130f, stats[StatType.Attack], 0.001f);
        }

        [Test]
        public void Ignore_KeepsFirstApplication()
        {
            var (_, buffs) = NewContainer();
            BuffDefinition buff = AttackUp(BuffStackRule.Ignore);

            buffs.Apply(buff, null);
            buffs.Tick(3f, new List<ActiveBuff>());
            ActiveBuff second = buffs.Apply(buff, null);

            Assert.IsNull(second);
            Assert.AreEqual(2f, buffs.Buffs[0].Remaining, 0.001f);
        }

        [Test]
        public void Expiry_RemovesModifiers()
        {
            var (stats, buffs) = NewContainer();
            buffs.Apply(AttackUp(BuffStackRule.Refresh), null);
            var expired = new List<ActiveBuff>();

            buffs.Tick(5f, expired);

            Assert.AreEqual(1, expired.Count);
            Assert.AreEqual(0, buffs.Buffs.Count);
            Assert.AreEqual(100f, stats[StatType.Attack], 0.001f);
        }

        [Test]
        public void Stun_StopsAttacking_UntilItExpires()
        {
            var battle = new BattleManager();
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, MakeStats(attack: 10f), Vector3.zero);
            BattleUnit dummy = battle.Spawn("Dummy", Team.Monster, Dummy(), new Vector3(1f, 0f, 0f));

            battle.RunFor(0.5f);
            Assert.AreEqual(990f, dummy.Hp, 0.001f);

            ((IBattleContext)battle).ApplyBuff(null, hero, new BuffDefinition("stun", 2f, stun: true));
            battle.RunFor(1.5f);
            Assert.AreEqual(UnitStateId.Stunned, hero.State);
            Assert.AreEqual(990f, dummy.Hp, 0.001f, "기절 중에는 쿨다운이 끝나도 공격하지 않는다");

            battle.RunFor(1.5f);
            Assert.AreNotEqual(UnitStateId.Stunned, hero.State);
            Assert.AreEqual(980f, dummy.Hp, 0.001f, "기절이 풀리면 다시 공격한다");
        }

        [Test]
        public void Taunt_ForcesTargetToTaunter()
        {
            var battle = new BattleManager();
            BattleUnit taunter = battle.Spawn("Tank", Team.Hero, Dummy(), new Vector3(5f, 0f, 0f));
            battle.Spawn("Near", Team.Hero, Dummy(), new Vector3(0f, 0f, 1.5f));
            BattleUnit monster = battle.Spawn("Monster", Team.Monster, MakeStats(attack: 0f, moveSpeed: 0f), new Vector3(0f, 0f, 3f));

            ((IBattleContext)battle).ApplyBuff(taunter, monster, new BuffDefinition("taunt", 3f, taunt: true));
            battle.RunFor(0.3f);

            Assert.AreSame(taunter, monster.Target, "가까운 영웅이 있어도 도발한 영웅을 노린다");
        }
    }
}
