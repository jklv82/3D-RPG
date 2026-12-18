using NUnit.Framework;
using SquadLegends.Battle;
using SquadLegends.Battle.Targeting;
using SquadLegends.Meta;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Tests
{
    public class FormationTests
    {
        private static UnitData Hero(string name, FormationRow row)
            => UnitData.Create(name, MakeStats(), row, TargetRule.Nearest);

        [Test]
        public void Toggle_AddsUntilFull_AndRemoves()
        {
            var formation = new Formation(2);
            UnitData a = Hero("A", FormationRow.Front);
            UnitData b = Hero("B", FormationRow.Back);
            UnitData c = Hero("C", FormationRow.Back);

            Assert.IsTrue(formation.Toggle(a));
            Assert.IsTrue(formation.Toggle(b));
            Assert.IsFalse(formation.Toggle(c), "꽉 차면 더 넣지 못한다");
            Assert.IsTrue(formation.IsFull);

            Assert.IsTrue(formation.Toggle(a), "다시 누르면 뺀다");
            Assert.IsFalse(formation.Contains(a));
            Assert.IsTrue(formation.Toggle(c));
            CollectionAssert.AreEqual(new[] { b, c }, formation.Members);
        }

        [Test]
        public void Row_DefaultsToPreferred_AndCanBeToggled()
        {
            var formation = new Formation(3);
            UnitData archer = Hero("Archer", FormationRow.Back);
            formation.Toggle(archer);

            Assert.AreEqual(FormationRow.Back, formation.RowOf(archer));

            formation.ToggleRow(archer);

            Assert.AreEqual(FormationRow.Front, formation.RowOf(archer));
            Assert.AreEqual(FormationRow.Front, formation.ToSpawnSpecs()[0].Loadout.Row, "전투에 넘기는 파티에도 바꾼 줄이 반영된다");
        }

        [Test]
        public void CombatPower_GrowsWithStats()
        {
            int weak = CombatPower.Of(MakeStats(maxHp: 100f, attack: 10f));
            int strongerAttack = CombatPower.Of(MakeStats(maxHp: 100f, attack: 20f));
            int moreDefense = CombatPower.Of(MakeStats(maxHp: 100f, attack: 10f, defense: 50f));

            Assert.Greater(strongerAttack, weak);
            Assert.Greater(moreDefense, weak);
        }

        [Test]
        public void Progress_OnlyAllowsClearedPlusOne()
        {
            var progress = new PlayerProgress();
            progress.SelectStage(5, 20);
            Assert.AreEqual(1, progress.CurrentStage, "깬 스테이지가 없으면 1만");

            Assert.IsTrue(progress.RecordClear(1));
            Assert.IsFalse(progress.RecordClear(1), "같은 스테이지는 기록 갱신이 아니다");
            progress.SelectStage(5, 20);
            Assert.AreEqual(2, progress.CurrentStage);
        }
    }
}
