using System;
using System.Collections.Generic;
using NUnit.Framework;
using SquadLegends.Battle;
using SquadLegends.Battle.Stats;
using SquadLegends.Battle.Targeting;
using SquadLegends.Meta;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Tests
{
    public class GrowthTests
    {
        private UnitData warrior;
        private UnitData archer;
        private EquipmentTable equipment;
        private PlayerProgress progress;
        private HeroGrowth growth;

        [SetUp]
        public void SetUp()
        {
            warrior = UnitData.Create("Warrior", MakeStats(maxHp: 500f, attack: 20f), FormationRow.Front, TargetRule.Nearest);
            archer = UnitData.Create("Archer", MakeStats(maxHp: 300f, attack: 30f), FormationRow.Back, TargetRule.LowestHp);
            equipment = EquipmentTable.CreateDefault();
            var levelRules = new HeroLevelRules(maxLevel: 5, hpGrowth: 0.1f, attackGrowth: 0.1f, defenseGrowth: 0f,
                baseCost: 100, costGrowth: 0.5f);
            GameConfig config = GameConfig.Create(new[] { warrior, archer }, null, equipment, levelRules);
            progress = new PlayerProgress();
            growth = new HeroGrowth(config, progress);
        }

        private EquipmentItem GiveItem(EquipmentSlot slot, EquipmentGrade grade = EquipmentGrade.Common, int itemLevel = 1,
            StatModifierSpec sub = default)
        {
            var item = new EquipmentItem(progress.TakeNextItemId(), slot, grade, itemLevel, sub);
            progress.AddItem(item);
            return item;
        }

        // ───── 수치 공식 ─────

        [Test]
        public void WithModifiers_UsesSameFormulaAsBuffs()
        {
            UnitStats stats = MakeStats(attack: 100f).WithModifiers(new List<StatModifierSpec>
            {
                new StatModifierSpec(StatType.Attack, ModifierType.Flat, 20f),
                new StatModifierSpec(StatType.Attack, ModifierType.PercentAdd, 0.1f),
                new StatModifierSpec(StatType.Attack, ModifierType.PercentAdd, 0.2f),
                new StatModifierSpec(StatType.Attack, ModifierType.PercentMult, 0.5f)
            });

            // (100 + 20) × (1 + 0.3) × 1.5
            Assert.AreEqual(234f, stats.Attack, 0.01f);
        }

        [Test]
        public void WithModifiers_KeepsStatsInValidRange()
        {
            UnitStats stats = MakeStats(attackInterval: 1f).WithModifiers(new List<StatModifierSpec>
            {
                new StatModifierSpec(StatType.AttackInterval, ModifierType.PercentAdd, -5f),
                new StatModifierSpec(StatType.CritChance, ModifierType.Flat, 3f)
            });

            Assert.AreEqual(BattleRules.MinAttackInterval, stats.AttackInterval, 0.0001f);
            Assert.AreEqual(1f, stats.CritChance);
        }

        // ───── 레벨 ─────

        [Test]
        public void LevelRules_CostGrowsAndStopsAtMax()
        {
            var rules = new HeroLevelRules(maxLevel: 3, hpGrowth: 0.1f, attackGrowth: 0.1f, defenseGrowth: 0f, baseCost: 100, costGrowth: 0.5f);

            Assert.AreEqual(100, rules.CostToNext(1));
            Assert.AreEqual(150, rules.CostToNext(2));
            Assert.AreEqual(-1, rules.CostToNext(3), "최대 레벨이면 더 올릴 수 없다");
            Assert.AreEqual(250, rules.TotalCostTo(3));
        }

        [Test]
        public void LevelUp_SpendsGoldAndRaisesStats()
        {
            progress.AddGold(100);

            Assert.IsTrue(growth.TryLevelUp(warrior));

            Assert.AreEqual(2, growth.LevelOf(warrior));
            Assert.AreEqual(0, progress.Gold);
            Assert.AreEqual(550f, growth.StatsOf(warrior).MaxHp, 0.01f);
            Assert.AreEqual(22f, growth.StatsOf(warrior).Attack, 0.01f);
            Assert.AreEqual(1, growth.LevelOf(archer), "다른 영웅 레벨은 그대로");
        }

        [Test]
        public void LevelUp_WithoutEnoughGold_ChangesNothing()
        {
            progress.AddGold(99);

            Assert.IsFalse(growth.TryLevelUp(warrior));
            Assert.AreEqual(1, growth.LevelOf(warrior));
            Assert.AreEqual(99, progress.Gold);
        }

        [Test]
        public void LevelUp_StopsAtMaxLevel()
        {
            progress.AddGold(100000);
            for (int i = 0; i < 10; i++) growth.TryLevelUp(warrior);

            Assert.AreEqual(5, growth.LevelOf(warrior));
            Assert.AreEqual(-1, growth.LevelUpCost(warrior));
            Assert.IsFalse(growth.CanLevelUp(warrior));
        }

        // ───── 장비 ─────

        [Test]
        public void Equip_AddsMainStatAndSubOption()
        {
            EquipmentItem sword = GiveItem(EquipmentSlot.Weapon,
                sub: new StatModifierSpec(StatType.Attack, ModifierType.PercentAdd, 0.1f));

            growth.Equip(warrior, sword);

            float main = equipment.MainValue(sword);
            Assert.AreEqual((20f + main) * 1.1f, growth.StatsOf(warrior).Attack, 0.01f);
        }

        [Test]
        public void Equip_ItemOwnedByAnotherHero_MovesIt()
        {
            EquipmentItem sword = GiveItem(EquipmentSlot.Weapon);
            growth.Equip(warrior, sword);

            growth.Equip(archer, sword);

            Assert.IsNull(growth.EquippedItem(warrior, EquipmentSlot.Weapon), "장비 한 개는 한 명만 낀다");
            Assert.AreSame(sword, growth.EquippedItem(archer, EquipmentSlot.Weapon));
            Assert.AreEqual(archer.Id, progress.OwnerOf(sword.Id));
        }

        [Test]
        public void Enhance_RaisesMainStatAndCost_UntilMax()
        {
            EquipmentItem armor = GiveItem(EquipmentSlot.Armor);
            progress.AddGold(1000000);
            float before = equipment.MainValue(armor);
            int firstCost = growth.EnhanceCost(armor);

            Assert.IsTrue(growth.TryEnhance(armor));

            Assert.AreEqual(1, armor.Enhance);
            Assert.Greater(equipment.MainValue(armor), before);
            Assert.Greater(growth.EnhanceCost(armor), firstCost);

            while (growth.TryEnhance(armor)) { }
            Assert.AreEqual(equipment.MaxEnhance, armor.Enhance);
            Assert.AreEqual(-1, growth.EnhanceCost(armor));
        }

        [Test]
        public void HigherGrade_AndHigherItemLevel_AreStronger()
        {
            var common = new EquipmentItem(1, EquipmentSlot.Weapon, EquipmentGrade.Common, 1, default);
            var epic = new EquipmentItem(2, EquipmentSlot.Weapon, EquipmentGrade.Epic, 1, default);
            var lateCommon = new EquipmentItem(3, EquipmentSlot.Weapon, EquipmentGrade.Common, 10, default);

            Assert.Greater(equipment.MainValue(epic), equipment.MainValue(common));
            Assert.Greater(equipment.MainValue(lateCommon), equipment.MainValue(common));
        }

        [Test]
        public void Roll_SameSeed_SameItem()
        {
            EquipmentItem a = equipment.Roll(1, 5, new Random(42));
            EquipmentItem b = equipment.Roll(1, 5, new Random(42));

            Assert.AreEqual(a.Slot, b.Slot);
            Assert.AreEqual(a.Grade, b.Grade);
            Assert.AreEqual(a.SubOption.stat, b.SubOption.stat);
            Assert.AreEqual(a.SubOption.value, b.SubOption.value);
        }

        [Test]
        public void RollGrade_LaterStages_DropMoreEpics()
        {
            var random = new Random(7);
            int early = 0;
            int late = 0;
            for (int i = 0; i < 2000; i++)
            {
                if (equipment.RollGrade(1, random) == EquipmentGrade.Epic) early++;
                if (equipment.RollGrade(20, random) == EquipmentGrade.Epic) late++;
            }

            Assert.Greater(late, early * 2);
        }

        [Test]
        public void DescribeOption_ShowsAttackIntervalAsAttackSpeed()
        {
            string text = equipment.DescribeOption(new StatModifierSpec(StatType.AttackInterval, ModifierType.PercentAdd, -0.05f));

            Assert.AreEqual("공격 속도 +5%", text);
        }

        // ───── 방치 보상 ─────

        [Test]
        public void IdleReward_GrowsWithTime_AndCapsAtMax()
        {
            var rules = new IdleRewardRules(maxHours: 8f, goldPerMinuteRatio: 0.01f, minMinutes: 1f);
            var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            IdleRewardResult hour = IdleReward.Calculate(rules, 1000, start, start.AddHours(1));
            IdleRewardResult day = IdleReward.Calculate(rules, 1000, start, start.AddHours(24));

            Assert.AreEqual(600, hour.Gold);
            Assert.IsFalse(hour.IsCapped);
            Assert.AreEqual(4800, day.Gold, "8시간까지만 쌓인다");
            Assert.IsTrue(day.IsCapped);
        }

        [Test]
        public void IdleReward_NothingForShortAbsence_ClockRollback_OrNoClear()
        {
            var rules = new IdleRewardRules(8f, 0.01f, 1f);
            var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.AreEqual(0, IdleReward.Calculate(rules, 1000, start, start.AddSeconds(30)).Gold);
            Assert.AreEqual(0, IdleReward.Calculate(rules, 1000, start, start.AddHours(-3)).Gold, "시계를 되돌리면 보상 없음");
            Assert.AreEqual(0, IdleReward.Calculate(rules, 0, start, start.AddHours(3)).Gold, "깬 스테이지가 없으면 보상 없음");
        }

        [Test]
        public void PendingIdleReward_AccumulatesUntilClaimed()
        {
            progress.AddPendingIdleReward(new IdleRewardResult(100, 10f, false));
            progress.AddPendingIdleReward(new IdleRewardResult(50, 5f, false));

            Assert.AreEqual(150, progress.ClaimIdleReward());
            Assert.AreEqual(150, progress.Gold);
            Assert.AreEqual(0, progress.PendingIdleGold);
        }
    }
}
