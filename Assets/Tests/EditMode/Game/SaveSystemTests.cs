using System;
using NUnit.Framework;
using SquadLegends.Battle;
using SquadLegends.Battle.Stats;
using SquadLegends.Battle.Targeting;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.TestTools;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Tests
{
    public class SaveSystemTests
    {
        private MemorySaveStorage storage;
        private SaveSystem saveSystem;

        [SetUp]
        public void SetUp()
        {
            storage = new MemorySaveStorage();
            saveSystem = new SaveSystem(storage);
        }

        [Test]
        public void NoSave_StartsFresh()
        {
            PlayerProgress progress = saveSystem.Load();

            Assert.AreEqual(0, progress.Gold);
            Assert.AreEqual(1, progress.CurrentStage);
        }

        [Test]
        public void RoundTrip_KeepsEverything()
        {
            var progress = new PlayerProgress();
            progress.AddGold(1234);
            progress.RecordClear(3);
            progress.SelectStage(4, 20);
            progress.AutoUltimate = true;
            progress.SetLevel("Warrior", 7);

            var item = new EquipmentItem(progress.TakeNextItemId(), EquipmentSlot.Weapon, EquipmentGrade.Rare, 3,
                new StatModifierSpec(StatType.CritChance, ModifierType.Flat, 0.04f), enhance: 2);
            progress.AddItem(item);
            progress.SetEquipped("Warrior", EquipmentSlot.Weapon, item.Id);
            progress.SaveFormation(new System.Collections.Generic.List<FormationSaveData>
            {
                new FormationSaveData { heroId = "Archer", row = FormationRow.Front }
            });
            var seen = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
            progress.MarkSeen(seen);

            saveSystem.Save(progress);
            PlayerProgress loaded = saveSystem.Load();

            Assert.AreEqual(1234, loaded.Gold);
            Assert.AreEqual(3, loaded.HighestClearedStage);
            Assert.AreEqual(4, loaded.CurrentStage);
            Assert.IsTrue(loaded.AutoUltimate);
            Assert.AreEqual(7, loaded.LevelOf("Warrior"));
            Assert.AreEqual(seen, loaded.LastSeenUtc);

            EquipmentItem loadedItem = loaded.FindItem(loaded.EquippedItemId("Warrior", EquipmentSlot.Weapon));
            Assert.IsNotNull(loadedItem);
            Assert.AreEqual(EquipmentGrade.Rare, loadedItem.Grade);
            Assert.AreEqual(2, loadedItem.Enhance);
            Assert.AreEqual(3, loadedItem.ItemLevel);
            Assert.AreEqual(StatType.CritChance, loadedItem.SubOption.stat);
            Assert.AreEqual(0.04f, loadedItem.SubOption.value, 0.0001f);

            Assert.AreEqual("Archer", loaded.SavedFormation[0].heroId);
            Assert.AreEqual(FormationRow.Front, loaded.SavedFormation[0].row);
            Assert.AreEqual(item.Id + 1, loaded.TakeNextItemId(), "새 장비 id가 겹치지 않게 이어진다");
        }

        [Test]
        public void Save_WritesCurrentVersion()
        {
            saveSystem.Save(new PlayerProgress());

            StringAssert.Contains($"\"version\":{SaveSystem.CurrentVersion}", storage.Json);
        }

        [Test]
        public void CorruptSave_StartsFresh_AndKeepsOriginalAside()
        {
            storage.Json = "{ 이건 JSON이 아니다";
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("저장 파일을 읽지 못해"));

            PlayerProgress progress = saveSystem.Load();

            Assert.AreEqual(0, progress.Gold);
            Assert.AreEqual(1, storage.QuarantineCount);
        }

        [Test]
        public void NewerVersionSave_IsNotOverwrittenWithPartialData()
        {
            storage.Json = "{\"version\":99,\"gold\":500}";
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("새 저장"));

            PlayerProgress progress = saveSystem.Load();

            Assert.AreEqual(0, progress.Gold);
            Assert.AreEqual(1, storage.QuarantineCount);
        }

        [Test]
        public void VersionlessSave_IsMigrated()
        {
            storage.Json = "{\"gold\":321,\"highestClearedStage\":2}";

            PlayerProgress progress = saveSystem.Load();

            Assert.AreEqual(321, progress.Gold);
            Assert.AreEqual(2, progress.HighestClearedStage);
            Assert.AreEqual(1, progress.LevelOf("Anyone"), "없던 영웅은 1레벨");
        }

        [Test]
        public void Version1Save_KeepsProgress_AndStartsWithSoundOn()
        {
            storage.Json = "{\"version\":1,\"gold\":321,\"highestClearedStage\":5}";

            PlayerProgress progress = saveSystem.Load();

            Assert.AreEqual(321, progress.Gold);
            Assert.AreEqual(5, progress.HighestClearedStage);
            Assert.IsFalse(progress.Muted);
            Assert.AreEqual(0, storage.QuarantineCount);
        }

        [Test]
        public void Muted_IsSaved()
        {
            saveSystem.Save(new PlayerProgress { Muted = true });

            Assert.IsTrue(saveSystem.Load().Muted);
        }

        [Test]
        public void Formation_ExportImport_KeepsOrderAndRows()
        {
            UnitData a = UnitData.Create("A", MakeStats(), FormationRow.Front, TargetRule.Nearest);
            UnitData b = UnitData.Create("B", MakeStats(), FormationRow.Back, TargetRule.Nearest);
            var formation = new Formation(3);
            formation.Toggle(b);
            formation.Toggle(a);
            formation.ToggleRow(b);

            var restored = new Formation(3);
            bool ok = restored.Import(formation.Export(), id => id == "A" ? a : id == "B" ? b : null);

            Assert.IsTrue(ok);
            CollectionAssert.AreEqual(new[] { b, a }, restored.Members);
            Assert.AreEqual(FormationRow.Front, restored.RowOf(b));
        }
    }
}
