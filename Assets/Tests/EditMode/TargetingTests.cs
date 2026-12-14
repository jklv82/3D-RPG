using NUnit.Framework;
using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.Targeting;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    public class TargetingTests
    {
        [Test]
        public void LowestHp_PicksWeakestEnemy_EvenIfFarther()
        {
            var battle = new BattleManager();
            BattleUnit seeker = battle.Spawn("Archer", Team.Hero, MakeStats(), Vector3.zero);
            battle.Spawn("Near", Team.Monster, Dummy(maxHp: 100f), new Vector3(2f, 0f, 0f));
            BattleUnit weak = battle.Spawn("Weak", Team.Monster, Dummy(maxHp: 30f), new Vector3(8f, 0f, 0f));

            Assert.AreSame(weak, TargetSelectors.LowestHp.Select(seeker, battle.Units));
        }

        [Test]
        public void BackRowFirst_PrefersBackRow_ThenFallsBackToNearest()
        {
            var battle = new BattleManager();
            BattleUnit seeker = battle.Spawn("Ranged", Team.Monster, MakeStats(), Vector3.zero);
            BattleUnit front = battle.Spawn("Front", Team.Hero, Dummy(), new Vector3(2f, 0f, 0f));
            BattleUnit back = battle.Spawn("Back", Team.Hero, Dummy(), new Vector3(6f, 0f, 0f), new UnitLoadout(FormationRow.Back));

            Assert.AreSame(back, TargetSelectors.BackRowFirst.Select(seeker, battle.Units));

            ((IBattleContext)battle).Kill(back, null);
            Assert.AreSame(front, TargetSelectors.BackRowFirst.Select(seeker, battle.Units), "뒷줄이 없으면 가장 가까운 적");
        }

        [Test]
        public void Taunt_OverridesUnitRule()
        {
            var battle = new BattleManager();
            BattleUnit seeker = battle.Spawn("Monster", Team.Monster, MakeStats(), Vector3.zero, new UnitLoadout(targetRule: TargetRule.BackRowFirst));
            battle.Spawn("Back", Team.Hero, Dummy(), new Vector3(3f, 0f, 0f), new UnitLoadout(FormationRow.Back));
            BattleUnit tank = battle.Spawn("Tank", Team.Hero, Dummy(), new Vector3(9f, 0f, 0f));

            ((IBattleContext)battle).ApplyBuff(tank, seeker, new BuffDefinition("taunt", 3f, taunt: true));

            Assert.AreSame(tank, TargetSelectors.SelectBasicTarget(seeker, battle.Units));
        }

        [Test]
        public void DeadTaunter_IsIgnored()
        {
            var battle = new BattleManager();
            BattleUnit seeker = battle.Spawn("Monster", Team.Monster, MakeStats(), Vector3.zero);
            BattleUnit near = battle.Spawn("Near", Team.Hero, Dummy(), new Vector3(2f, 0f, 0f));
            BattleUnit tank = battle.Spawn("Tank", Team.Hero, Dummy(), new Vector3(9f, 0f, 0f));

            ((IBattleContext)battle).ApplyBuff(tank, seeker, new BuffDefinition("taunt", 3f, taunt: true));
            tank.ApplyDamage(tank.Hp);

            Assert.AreSame(near, TargetSelectors.SelectBasicTarget(seeker, battle.Units));
        }
    }
}
