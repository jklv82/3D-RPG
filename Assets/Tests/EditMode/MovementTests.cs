using NUnit.Framework;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    public class MovementTests
    {
        [Test]
        public void OverlappingUnits_ArePushedApart()
        {
            var battle = new BattleManager();
            BattleUnit a = battle.Spawn("A", Team.Hero, Dummy(), Vector3.zero);
            BattleUnit b = battle.Spawn("B", Team.Hero, Dummy(), Vector3.zero);
            battle.Spawn("Far", Team.Monster, Dummy(), new Vector3(0f, 0f, 50f));

            battle.RunFor(0.5f);

            float distance = Vector3.Distance(a.Position, b.Position);
            Assert.GreaterOrEqual(distance, a.BodyRadius + b.BodyRadius - 0.01f);
        }

        [Test]
        public void MovingUnit_SwitchesToCloserEnemy()
        {
            var battle = new BattleManager();
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, MakeStats(moveSpeed: 1f), Vector3.zero);
            BattleUnit far = battle.Spawn("Far", Team.Monster, Dummy(), new Vector3(0f, 0f, 20f));

            battle.RunFor(0.2f);
            Assert.AreSame(far, hero.Target);

            BattleUnit near = battle.Spawn("Near", Team.Monster, Dummy(), new Vector3(0f, 0f, 3f));
            battle.RunFor(BattleRules.RetargetInterval + 0.2f);

            Assert.AreSame(near, hero.Target, "이동 중에는 주기적으로 대상을 다시 고른다");
        }

        [Test]
        public void AttackInterval_IsNotSlowedByFloatError()
        {
            // 회귀 테스트: 0.5초 간격을 0.1초 틱으로 돌리면 float 오차로 0.6초마다 공격하던 문제
            var battle = new BattleManager();
            battle.Spawn("Hero", Team.Hero, MakeStats(attack: 10f, attackInterval: 0.5f), Vector3.zero);
            BattleUnit dummy = battle.Spawn("Dummy", Team.Monster, Dummy(), new Vector3(1f, 0f, 0f));

            battle.RunFor(5f);

            // 첫 공격 0.3초(대기→이동→공격 전환 2틱 뒤), 이후 0.5초마다: 0.3, 0.8, ..., 4.8 = 10회
            Assert.AreEqual(1000f - 10 * 10f, dummy.Hp, 0.001f);
        }
    }
}
