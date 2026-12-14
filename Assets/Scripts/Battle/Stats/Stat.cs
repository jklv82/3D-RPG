using System.Collections.Generic;

namespace SquadLegends.Battle.Stats
{
    /// <summary>
    /// 기본값 + Modifier 목록으로 최종값을 계산하는 스탯 하나.
    /// 값은 매 프레임 읽히지만 Modifier는 버프가 걸리거나 풀릴 때만 바뀐다. 그래서 바뀐 뒤 처음 읽을 때만 다시 계산한다(dirty flag).
    /// </summary>
    public sealed class Stat
    {
        private readonly List<StatModifier> modifiers = new List<StatModifier>(4);
        private float baseValue;
        private float cachedValue;
        private bool isDirty = true;

        public Stat(float baseValue)
        {
            this.baseValue = baseValue;
        }

        public float BaseValue
        {
            get => baseValue;
            set
            {
                baseValue = value;
                isDirty = true;
            }
        }

        public float Value
        {
            get
            {
                if (isDirty)
                {
                    cachedValue = Calculate();
                    isDirty = false;
                    RecalculationCount++;
                }
                return cachedValue;
            }
        }

        public int ModifierCount => modifiers.Count;

        /// <summary>다시 계산한 횟수. dirty flag가 실제로 계산을 줄이는지 테스트에서 확인하는 용도.</summary>
        internal int RecalculationCount { get; private set; }

        public void AddModifier(in StatModifier modifier)
        {
            modifiers.Add(modifier);
            isDirty = true;
        }

        /// <returns>떼어 낸 Modifier 개수</returns>
        public int RemoveModifiersFromSource(object source)
        {
            int removed = 0;
            for (int i = modifiers.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(modifiers[i].Source, source)) continue;

                modifiers.RemoveAt(i);
                removed++;
            }

            if (removed > 0) isDirty = true;
            return removed;
        }

        private float Calculate()
        {
            float flat = 0f;
            float percentAdd = 0f;
            float percentMult = 1f;

            for (int i = 0; i < modifiers.Count; i++)
            {
                StatModifier modifier = modifiers[i];
                switch (modifier.Type)
                {
                    case ModifierType.Flat: flat += modifier.Value; break;
                    case ModifierType.PercentAdd: percentAdd += modifier.Value; break;
                    case ModifierType.PercentMult: percentMult *= 1f + modifier.Value; break;
                }
            }

            return (baseValue + flat) * (1f + percentAdd) * percentMult;
        }
    }
}
