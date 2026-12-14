using System;

namespace SquadLegends.Battle.Stats
{
    public enum StatType
    {
        MaxHp,
        Attack,
        Defense,
        AttackRange,
        AttackInterval,
        MoveSpeed,
        CritChance,
        CritMultiplier
    }

    /// <summary>
    /// 최종값 = (기본 + Σ고정) × (1 + Σ퍼센트합) × Π(1 + 퍼센트곱)
    /// </summary>
    public enum ModifierType
    {
        /// <summary>기본값에 더한다. 예: 장비 공격력 +20</summary>
        Flat,

        /// <summary>같은 종류끼리 더한 뒤 한 번에 곱한다. 예: +10%와 +20%는 ×1.3</summary>
        PercentAdd,

        /// <summary>하나씩 따로 곱한다. 예: +10%와 +20%는 ×1.1×1.2. 궁극기 같은 강한 효과용</summary>
        PercentMult
    }

    /// <summary>스탯 하나에 붙은 변화량. <see cref="Source"/>로 누가 붙였는지 기억해서, 그 출처가 끝날 때 한 번에 뗀다.</summary>
    public readonly struct StatModifier
    {
        public readonly ModifierType Type;
        public readonly float Value;
        public readonly object Source;

        public StatModifier(ModifierType type, float value, object source)
        {
            Type = type;
            Value = value;
            Source = source;
        }
    }

    /// <summary>데이터 에셋에 적는 Modifier (어느 스탯을, 어떤 방식으로, 얼마나). 퍼센트는 0.1 = 10%.</summary>
    [Serializable]
    public struct StatModifierSpec
    {
        public StatType stat;
        public ModifierType type;
        public float value;

        public StatModifierSpec(StatType stat, ModifierType type, float value)
        {
            this.stat = stat;
            this.type = type;
            this.value = value;
        }
    }
}
