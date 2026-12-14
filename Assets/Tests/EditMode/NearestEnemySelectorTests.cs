using NUnit.Framework;
using SquadLegends.Battle.Targeting;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    public class NearestEnemySelectorTests
    {
        [Test]
        public void Select_ReturnsNearestLivingEnemy_IgnoringAlliesAndDead()
        {
            var battle = new BattleManager();
            BattleUnit seeker = battle.Spawn("Hero", Team.Hero, MakeStats(), Vector3.zero);
            battle.Spawn("Ally", Team.Hero, MakeStats(), new Vector3(0.5f, 0f, 0f));
            BattleUnit deadEnemy = battle.Spawn("Dead", Team.Monster, MakeStats(maxHp: 1f), new Vector3(1f, 0f, 0f));
            BattleUnit nearEnemy = battle.Spawn("Near", Team.Monster, MakeStats(), new Vector3(3f, 0f, 0f));
            battle.Spawn("Far", Team.Monster, MakeStats(), new Vector3(8f, 0f, 0f));

            deadEnemy.ApplyDamage(1f);

            BattleUnit selected = new NearestEnemySelector().Select(seeker, battle.Units);

            Assert.AreSame(nearEnemy, selected);
        }

        [Test]
        public void Select_ReturnsNull_WhenNoEnemyAlive()
        {
            var battle = new BattleManager();
            BattleUnit seeker = battle.Spawn("Hero", Team.Hero, MakeStats(), Vector3.zero);
            BattleUnit enemy = battle.Spawn("Monster", Team.Monster, MakeStats(maxHp: 1f), Vector3.one);
            enemy.ApplyDamage(1f);

            Assert.IsNull(new NearestEnemySelector().Select(seeker, battle.Units));
        }
    }
}
