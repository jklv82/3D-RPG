using NUnit.Framework;
using SquadLegends.Battle.States;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    public class BattleManagerTests
    {
        [Test]
        public void Unit_OutOfRange_MovesTowardEnemy()
        {
            var battle = new BattleManager();
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, MakeStats(moveSpeed: 2f), Vector3.zero);
            battle.Spawn("Monster", Team.Monster, MakeStats(moveSpeed: 0f), new Vector3(10f, 0f, 0f));

            battle.RunFor(1f);

            Assert.AreEqual(UnitStateId.Move, hero.State);
            Assert.Greater(hero.Position.x, 1f, "영웅이 적 쪽으로 다가가야 한다");
            Assert.Less(hero.Position.x, 10f);
        }

        [Test]
        public void Unit_InRange_AttacksOncePerInterval()
        {
            var battle = new BattleManager();
            battle.Spawn("Hero", Team.Hero, MakeStats(attack: 10f, attackInterval: 1f), Vector3.zero);
            BattleUnit monster = battle.Spawn("Monster", Team.Monster, MakeStats(attack: 0f), new Vector3(1f, 0f, 0f));

            battle.RunFor(0.5f);
            Assert.AreEqual(90f, monster.Hp, 0.001f, "사거리 안이면 곧바로 첫 공격");

            battle.RunFor(0.5f);
            Assert.AreEqual(90f, monster.Hp, 0.001f, "쿨다운(1초) 동안은 다시 공격하지 않는다");

            battle.RunFor(1f);
            Assert.AreEqual(80f, monster.Hp, 0.001f, "쿨다운이 끝나면 두 번째 공격");
        }

        [Test]
        public void Unit_HpReachesZero_DiesAndRaisesEventOnce()
        {
            var battle = new BattleManager();
            battle.Spawn("Hero", Team.Hero, MakeStats(attack: 50f, attackInterval: 0.2f), Vector3.zero);
            BattleUnit monster = battle.Spawn("Monster", Team.Monster, MakeStats(maxHp: 60f, attack: 0f), new Vector3(1f, 0f, 0f));

            int diedCount = 0;
            battle.Events.UnitDied += unit => { if (unit == monster) diedCount++; };

            battle.RunFor(3f);

            Assert.IsFalse(monster.IsAlive);
            Assert.AreEqual(0f, monster.Hp, "체력은 0 아래로 내려가지 않는다");
            Assert.AreEqual(UnitStateId.Dead, monster.State);
            Assert.AreEqual(1, diedCount);
        }

        [Test]
        public void DeadUnits_AreRemovedFromList_SoWaveBattlesDoNotGrowIt()
        {
            var battle = new BattleManager { EndWhenMonstersDefeated = false };
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, MakeStats(attack: 50f, attackInterval: 0.2f), Vector3.zero);

            // 웨이브처럼 몬스터가 죽을 때마다 새로 나와도 목록은 살아 있는 수만큼만 유지된다
            for (int wave = 0; wave < 5; wave++)
            {
                BattleUnit monster = battle.Spawn("Monster", Team.Monster, MakeStats(maxHp: 60f, attack: 0f), new Vector3(1f, 0f, 0f));
                battle.RunFor(3f);
                Assert.IsFalse(monster.IsAlive);
                CollectionAssert.DoesNotContain(battle.Units, monster);
            }

            Assert.AreEqual(1, battle.Units.Count);
            Assert.AreSame(hero, battle.Units[0]);
        }

        [Test]
        public void DeadUnit_NeverAttacksAgain()
        {
            var battle = new BattleManager();
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, MakeStats(maxHp: 10f, attack: 5f), Vector3.zero);
            BattleUnit monster = battle.Spawn("Monster", Team.Monster, MakeStats(maxHp: 1000f, attack: 100f), new Vector3(1f, 0f, 0f));

            battle.RunFor(5f);

            Assert.IsFalse(hero.IsAlive);
            Assert.AreEqual(995f, monster.Hp, 0.001f, "영웅은 죽기 전 한 번만 공격했어야 한다");
        }

        [Test]
        public void Battle_EndsWithHeroWin_WhenAllMonstersDie()
        {
            var battle = new BattleManager();
            battle.Spawn("Hero", Team.Hero, MakeStats(maxHp: 500f, attack: 30f), Vector3.zero);
            battle.Spawn("Monster A", Team.Monster, MakeStats(maxHp: 50f, attack: 5f), new Vector3(3f, 0f, 0f));
            battle.Spawn("Monster B", Team.Monster, MakeStats(maxHp: 50f, attack: 5f), new Vector3(-3f, 0f, 2f));

            Team? endedWith = null;
            battle.Events.BattleEnded += winner => endedWith = winner;

            battle.RunUntilFinished();

            Assert.IsTrue(battle.IsFinished);
            Assert.AreEqual(Team.Hero, battle.Winner);
            Assert.AreEqual(Team.Hero, endedWith);
        }

        [Test]
        public void Battle_EndsWithMonsterWin_WhenAllHeroesDie()
        {
            var battle = new BattleManager();
            battle.Spawn("Hero", Team.Hero, MakeStats(maxHp: 20f, attack: 1f), Vector3.zero);
            battle.Spawn("Monster", Team.Monster, MakeStats(maxHp: 500f, attack: 10f), new Vector3(1f, 0f, 0f));

            battle.RunUntilFinished();

            Assert.AreEqual(Team.Monster, battle.Winner);
        }

        [Test]
        public void FinishedBattle_IgnoresFurtherTicks()
        {
            var battle = new BattleManager();
            battle.Spawn("Hero", Team.Hero, MakeStats(attack: 1000f), Vector3.zero);
            battle.Spawn("Monster", Team.Monster, MakeStats(attack: 0f), new Vector3(1f, 0f, 0f));
            battle.RunUntilFinished();

            float finishedAt = battle.ElapsedTime;
            battle.RunFor(5f);

            Assert.AreEqual(finishedAt, battle.ElapsedTime);
        }
    }
}
