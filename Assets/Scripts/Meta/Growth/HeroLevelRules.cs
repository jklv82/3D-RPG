using System;
using System.Collections.Generic;
using SquadLegends.Battle.Stages;
using SquadLegends.Battle.Stats;
using UnityEngine;

namespace SquadLegends.Meta
{
    /// <summary>
    /// 영웅 레벨 규칙: 레벨마다 체력·공격력·방어력이 복리로 오르고, 다음 레벨 비용도 복리로 오른다.
    /// 몬스터 성장도 복리(<see cref="StageScaling.Growth"/>)라서, 두 곡선의 비율로 "스테이지당 필요한 레벨"이 정해진다.
    /// </summary>
    [Serializable]
    public sealed class HeroLevelRules
    {
        [SerializeField, Min(1)] private int maxLevel = 40;

        [Header("레벨당 능력치 성장 (0.1 = 10%, 복리)")]
        [SerializeField, Min(0f)] private float hpGrowth = 0.08f;
        [SerializeField, Min(0f)] private float attackGrowth = 0.08f;
        [SerializeField, Min(0f)] private float defenseGrowth = 0.03f;

        [Header("레벨업 비용 (골드)")]
        [Tooltip("1 → 2 레벨 비용")]
        [SerializeField, Min(1)] private int baseCost = 60;
        [Tooltip("레벨이 1 오를 때마다 비용 증가율 (복리)")]
        [SerializeField, Min(0f)] private float costGrowth = 0.075f;

        public int MaxLevel => maxLevel;

        public HeroLevelRules() { }

        public HeroLevelRules(int maxLevel, float hpGrowth, float attackGrowth, float defenseGrowth, int baseCost, float costGrowth)
        {
            this.maxLevel = Mathf.Max(1, maxLevel);
            this.hpGrowth = hpGrowth;
            this.attackGrowth = attackGrowth;
            this.defenseGrowth = defenseGrowth;
            this.baseCost = baseCost;
            this.costGrowth = costGrowth;
        }

        public int ClampLevel(int level) => Mathf.Clamp(level, 1, maxLevel);

        public bool IsMaxLevel(int level) => level >= maxLevel;

        /// <summary>지금 레벨에서 다음 레벨로 가는 비용. 최대 레벨이면 -1.</summary>
        public int CostToNext(int currentLevel)
        {
            if (IsMaxLevel(currentLevel)) return -1;
            return Mathf.RoundToInt(baseCost * StageScaling.Growth(costGrowth, ClampLevel(currentLevel)));
        }

        /// <summary>1레벨에서 목표 레벨까지 드는 총비용 (밸런스 계산용).</summary>
        public long TotalCostTo(int targetLevel)
        {
            long total = 0;
            for (int level = 1; level < ClampLevel(targetLevel); level++) total += CostToNext(level);
            return total;
        }

        /// <summary>레벨 성장을 PercentMult Modifier로 붙인다 (장비의 PercentAdd와 따로 곱해진다).</summary>
        public void AppendModifiers(int level, List<StatModifierSpec> into)
        {
            int clamped = ClampLevel(level);
            if (clamped <= 1) return;

            into.Add(new StatModifierSpec(StatType.MaxHp, ModifierType.PercentMult, StageScaling.Growth(hpGrowth, clamped) - 1f));
            into.Add(new StatModifierSpec(StatType.Attack, ModifierType.PercentMult, StageScaling.Growth(attackGrowth, clamped) - 1f));
            into.Add(new StatModifierSpec(StatType.Defense, ModifierType.PercentMult, StageScaling.Growth(defenseGrowth, clamped) - 1f));
        }
    }
}
