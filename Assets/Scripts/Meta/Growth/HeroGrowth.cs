using System.Collections.Generic;
using SquadLegends.Battle;

namespace SquadLegends.Meta
{
    /// <summary>
    /// 성장 규칙을 진행 상태에 적용하는 곳: 레벨업, 장비 장착·강화, 드롭, 최종 수치 계산.
    /// 골드 차감과 수치 변경이 항상 함께 일어나게 여기서만 한다 (화면은 이 클래스만 부른다).
    /// </summary>
    public sealed class HeroGrowth
    {
        private readonly GameConfig config;
        private readonly PlayerProgress progress;
        private readonly List<EquipmentItem> equippedScratch = new List<EquipmentItem>(2);

        public HeroGrowth(GameConfig config, PlayerProgress progress)
        {
            this.config = config;
            this.progress = progress;
        }

        public HeroLevelRules LevelRules => config.LevelRules;
        public EquipmentTable Equipment => config.EquipmentTable;

        // ───── 레벨 ─────

        public int LevelOf(UnitData hero) => LevelRules.ClampLevel(progress.LevelOf(hero.Id));

        /// <summary>다음 레벨 비용 (최대 레벨이면 -1).</summary>
        public int LevelUpCost(UnitData hero) => LevelRules.CostToNext(LevelOf(hero));

        public bool CanLevelUp(UnitData hero)
        {
            int cost = LevelUpCost(hero);
            return cost >= 0 && progress.Gold >= cost;
        }

        /// <returns>올렸으면 true (골드 부족·최대 레벨이면 false, 아무것도 바뀌지 않음)</returns>
        public bool TryLevelUp(UnitData hero)
        {
            int cost = LevelUpCost(hero);
            if (cost < 0 || !progress.TrySpendGold(cost)) return false;

            progress.SetLevel(hero.Id, LevelOf(hero) + 1);
            return true;
        }

        // ───── 수치 ─────

        public UnitStats StatsOf(UnitData hero) => StatsAt(hero, LevelOf(hero));

        /// <summary>장비는 지금 그대로, 레벨만 바꿨을 때 수치 (레벨업 미리보기).</summary>
        public UnitStats StatsAt(UnitData hero, int level)
        {
            equippedScratch.Clear();
            equippedScratch.Add(EquippedItem(hero, EquipmentSlot.Weapon));
            equippedScratch.Add(EquippedItem(hero, EquipmentSlot.Armor));
            return HeroStatCalculator.Compute(hero, level, LevelRules, Equipment, equippedScratch);
        }

        public int PowerOf(UnitData hero) => CombatPower.Of(StatsOf(hero));

        // ───── 장비 ─────

        public EquipmentItem EquippedItem(UnitData hero, EquipmentSlot slot)
            => progress.FindItem(progress.EquippedItemId(hero.Id, slot));

        /// <summary>장비를 낀다. 다른 영웅이 끼고 있던 장비면 그 영웅에게서 벗긴다 (장비 한 개는 한 명만).</summary>
        public void Equip(UnitData hero, EquipmentItem item)
        {
            if (item == null) return;

            string owner = progress.OwnerOf(item.Id);
            if (owner != null) progress.SetEquipped(owner, item.Slot, 0);
            progress.SetEquipped(hero.Id, item.Slot, item.Id);
        }

        public void Unequip(UnitData hero, EquipmentSlot slot) => progress.SetEquipped(hero.Id, slot, 0);

        /// <summary>다음 강화 비용 (최대 강화면 -1).</summary>
        public int EnhanceCost(EquipmentItem item) => Equipment.EnhanceCost(item);

        public bool TryEnhance(EquipmentItem item)
        {
            int cost = EnhanceCost(item);
            if (cost < 0 || !progress.TrySpendGold(cost)) return false;

            item.IncreaseEnhance();
            return true;
        }

        /// <summary>스테이지 클리어 드롭. 확률에 걸리지 않으면 null.</summary>
        public EquipmentItem RollDrop(int stage, System.Random random)
        {
            if (random.NextDouble() >= Equipment.DropChanceOnClear) return null;

            EquipmentItem item = Equipment.Roll(progress.TakeNextItemId(), stage, random);
            progress.AddItem(item);
            return item;
        }

        /// <summary>지금 장비보다 주 능력치가 높으면 바꿔 낀다 (밸런스 시뮬레이터의 "평범한 플레이어" 가정).</summary>
        public bool EquipIfBetter(UnitData hero, EquipmentItem item)
        {
            EquipmentItem current = EquippedItem(hero, item.Slot);
            if (current != null && Equipment.MainValue(current) >= Equipment.MainValue(item)) return false;

            Equip(hero, item);
            return true;
        }
    }
}
