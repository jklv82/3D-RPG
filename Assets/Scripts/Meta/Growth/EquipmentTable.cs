using System;
using System.Collections.Generic;
using SquadLegends.Battle.Stages;
using SquadLegends.Battle.Stats;
using UnityEngine;

namespace SquadLegends.Meta
{
    /// <summary>
    /// 장비 규칙: 슬롯별 주 능력치, 등급별 배율·드롭 확률, 부가 옵션 후보, 강화 비용.
    /// 장비 한 개는 "슬롯 + 등급 + 얻은 스테이지 + 강화 + 부가 옵션 1개"로 정해지고, 실제 수치는 여기서 계산한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Squad Legends/Equipment Table", fileName = "EquipmentTable")]
    public sealed class EquipmentTable : ScriptableObject
    {
        [Serializable]
        public sealed class GradeRule
        {
            public EquipmentGrade grade;
            public string label = "일반";
            public Color color = Color.white;
            [Tooltip("주 능력치 배율")]
            [Min(0f)] public float mainMultiplier = 1f;
            [Tooltip("부가 옵션 값 배율")]
            [Min(0f)] public float subMultiplier = 1f;
            [Min(0f)] public float enhanceCostMultiplier = 1f;
            [Tooltip("1스테이지 드롭 가중치")]
            [Min(0f)] public float baseWeight = 1f;
            [Tooltip("스테이지가 1 오를 때마다 더하는 가중치 (음수면 줄어든다)")]
            public float weightPerStage;
        }

        [Serializable]
        public sealed class SlotRule
        {
            public EquipmentSlot slot;
            public string label = "무기";
            [Tooltip("등급 순서(일반·희귀·영웅)대로 장비 이름")]
            public string[] namesByGrade = Array.Empty<string>();
            public StatType mainStat = StatType.Attack;
            [Tooltip("1스테이지 일반 등급 +0의 주 능력치 (고정값)")]
            [Min(0f)] public float mainBase = 5f;
        }

        [Serializable]
        public sealed class SubOptionRule
        {
            public string label = "공격력";
            public StatType stat = StatType.Attack;
            public ModifierType type = ModifierType.PercentAdd;
            [Tooltip("일반 등급 기준 최소·최대 (퍼센트는 0.05 = 5%)")]
            public float min = 0.03f;
            public float max = 0.08f;
        }

        [SerializeField] private GradeRule[] grades = Array.Empty<GradeRule>();
        [SerializeField] private SlotRule[] slots = Array.Empty<SlotRule>();
        [SerializeField] private SubOptionRule[] subOptions = Array.Empty<SubOptionRule>();

        [Header("성장")]
        [Tooltip("얻은 스테이지가 1 높을 때마다 주 능력치 증가율 (복리)")]
        [SerializeField, Min(0f)] private float itemLevelGrowth = 0.07f;
        [Tooltip("강화 1회당 주 능력치 증가 (기본값 대비, 0.1 = +10%)")]
        [SerializeField, Min(0f)] private float enhanceMainBonus = 0.12f;
        [SerializeField, Min(0)] private int maxEnhance = 10;

        [Header("강화 비용 (골드)")]
        [SerializeField, Min(1)] private int enhanceBaseCost = 30;
        [Tooltip("강화 단계가 1 오를 때마다 비용 증가율 (복리)")]
        [SerializeField, Min(0f)] private float enhanceCostGrowth = 0.2f;
        [Tooltip("장비 스테이지가 1 오를 때마다 비용 증가율 (복리)")]
        [SerializeField, Min(0f)] private float enhanceCostItemLevelGrowth = 0.08f;

        [Header("드롭")]
        [Tooltip("스테이지를 깼을 때 장비가 나올 확률")]
        [SerializeField, Range(0f, 1f)] private float dropChanceOnClear = 0.7f;

        public int MaxEnhance => maxEnhance;
        public float DropChanceOnClear => dropChanceOnClear;

        public GradeRule Grade(EquipmentGrade grade)
        {
            for (int i = 0; i < grades.Length; i++)
            {
                if (grades[i].grade == grade) return grades[i];
            }
            throw new InvalidOperationException($"장비 표에 {grade} 등급 규칙이 없다.");
        }

        public SlotRule Slot(EquipmentSlot slot)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].slot == slot) return slots[i];
            }
            throw new InvalidOperationException($"장비 표에 {slot} 슬롯 규칙이 없다.");
        }

        public string NameOf(EquipmentItem item)
        {
            string[] names = Slot(item.Slot).namesByGrade;
            int index = (int)item.Grade;
            string baseName = index < names.Length ? names[index] : Slot(item.Slot).label;
            return item.Enhance > 0 ? $"{baseName} +{item.Enhance}" : baseName;
        }

        public float MainValue(EquipmentItem item)
        {
            SlotRule slot = Slot(item.Slot);
            return slot.mainBase
                   * Grade(item.Grade).mainMultiplier
                   * StageScaling.Growth(itemLevelGrowth, item.ItemLevel)
                   * (1f + enhanceMainBonus * item.Enhance);
        }

        /// <summary>주 능력치(고정값) + 부가 옵션을 Modifier로 붙인다.</summary>
        public void AppendModifiers(EquipmentItem item, List<StatModifierSpec> into)
        {
            into.Add(new StatModifierSpec(Slot(item.Slot).mainStat, ModifierType.Flat, MainValue(item)));
            into.Add(item.SubOption);
        }

        /// <summary>다음 강화 비용. 최대 강화면 -1.</summary>
        public int EnhanceCost(EquipmentItem item)
        {
            if (item.Enhance >= maxEnhance) return -1;
            return Mathf.RoundToInt(enhanceBaseCost
                                    * Grade(item.Grade).enhanceCostMultiplier
                                    * StageScaling.Growth(enhanceCostGrowth, item.Enhance + 1)
                                    * StageScaling.Growth(enhanceCostItemLevelGrowth, item.ItemLevel));
        }

        /// <summary>스테이지별 등급 가중치로 등급을 뽑는다. 높은 스테이지일수록 희귀·영웅이 잘 나온다.</summary>
        public EquipmentGrade RollGrade(int stage, System.Random random)
        {
            float total = 0f;
            for (int i = 0; i < grades.Length; i++) total += WeightOf(grades[i], stage);

            double pick = random.NextDouble() * total;
            for (int i = 0; i < grades.Length; i++)
            {
                pick -= WeightOf(grades[i], stage);
                if (pick < 0) return grades[i].grade;
            }
            return grades.Length > 0 ? grades[grades.Length - 1].grade : EquipmentGrade.Common;
        }

        /// <summary>장비 하나를 굴린다. 같은 시드면 같은 장비가 나온다 (테스트·시뮬레이터용).</summary>
        public EquipmentItem Roll(int id, int stage, System.Random random)
        {
            var slot = (EquipmentSlot)random.Next(0, slots.Length);
            EquipmentGrade grade = RollGrade(stage, random);

            SubOptionRule option = subOptions[random.Next(0, subOptions.Length)];
            float raw = Mathf.Lerp(option.min, option.max, (float)random.NextDouble()) * Grade(grade).subMultiplier;
            float value = RoundOption(option, raw);

            return new EquipmentItem(id, slot, grade, stage, new StatModifierSpec(option.stat, option.type, value));
        }

        /// <summary>"공격력 +12 · 치명타 확률 +5%" 형태 설명.</summary>
        public string Describe(EquipmentItem item)
        {
            SlotRule slot = Slot(item.Slot);
            string main = $"{StatLabel(slot.mainStat)} +{MainValue(item):0}";
            return $"{main} · {DescribeOption(item.SubOption)}";
        }

        public string DescribeOption(StatModifierSpec option)
        {
            string label = LabelOf(option);
            bool percent = option.type != ModifierType.Flat || option.stat == StatType.CritChance;
            // 공격 간격 -5%는 "공격 속도 +5%"로 보여준다 (플레이어에게는 빨라지는 쪽이 +)
            float shown = option.stat == StatType.AttackInterval ? -option.value : option.value;
            string sign = shown >= 0f ? "+" : "";
            return percent ? $"{label} {sign}{shown * 100f:0.#}%" : $"{label} {sign}{shown:0.#}";
        }

        public static string StatLabel(StatType stat)
        {
            switch (stat)
            {
                case StatType.MaxHp: return "체력";
                case StatType.Attack: return "공격력";
                case StatType.Defense: return "방어력";
                case StatType.AttackInterval: return "공격 간격";
                case StatType.CritChance: return "치명타 확률";
                case StatType.CritMultiplier: return "치명타 배율";
                case StatType.MoveSpeed: return "이동 속도";
                case StatType.AttackRange: return "사거리";
                default: return stat.ToString();
            }
        }

        private string LabelOf(StatModifierSpec option)
        {
            for (int i = 0; i < subOptions.Length; i++)
            {
                if (subOptions[i].stat == option.stat && subOptions[i].type == option.type) return subOptions[i].label;
            }
            return StatLabel(option.stat);
        }

        private static float WeightOf(GradeRule rule, int stage)
            => Mathf.Max(0f, rule.baseWeight + rule.weightPerStage * (Mathf.Max(1, stage) - 1));

        private static float RoundOption(SubOptionRule option, float value)
        {
            bool percent = option.type != ModifierType.Flat || option.stat == StatType.CritChance;
            return percent ? Mathf.Round(value * 1000f) / 1000f : Mathf.Round(value);
        }

        /// <summary>테스트·초기 데이터 생성기용.</summary>
        internal static EquipmentTable Create(GradeRule[] grades, SlotRule[] slots, SubOptionRule[] subOptions,
            float itemLevelGrowth = 0.07f, float enhanceMainBonus = 0.12f, int maxEnhance = 10,
            int enhanceBaseCost = 30, float enhanceCostGrowth = 0.2f, float enhanceCostItemLevelGrowth = 0.08f,
            float dropChanceOnClear = 0.7f)
        {
            var table = CreateInstance<EquipmentTable>();
            table.grades = grades;
            table.slots = slots;
            table.subOptions = subOptions;
            table.itemLevelGrowth = itemLevelGrowth;
            table.enhanceMainBonus = enhanceMainBonus;
            table.maxEnhance = maxEnhance;
            table.enhanceBaseCost = enhanceBaseCost;
            table.enhanceCostGrowth = enhanceCostGrowth;
            table.enhanceCostItemLevelGrowth = enhanceCostItemLevelGrowth;
            table.dropChanceOnClear = dropChanceOnClear;
            return table;
        }

        /// <summary>기본 규칙 세트 (초기 데이터 생성기와 테스트가 같은 값을 쓰게).</summary>
        internal static EquipmentTable CreateDefault() => Create(
            new[]
            {
                new GradeRule { grade = EquipmentGrade.Common, label = "일반", color = new Color(0.85f, 0.85f, 0.85f),
                    mainMultiplier = 1f, subMultiplier = 1f, enhanceCostMultiplier = 1f, baseWeight = 70f, weightPerStage = -2.5f },
                new GradeRule { grade = EquipmentGrade.Rare, label = "희귀", color = new Color(0.35f, 0.65f, 1f),
                    mainMultiplier = 1.5f, subMultiplier = 1.4f, enhanceCostMultiplier = 1.5f, baseWeight = 25f, weightPerStage = 1.2f },
                new GradeRule { grade = EquipmentGrade.Epic, label = "영웅", color = new Color(0.75f, 0.4f, 1f),
                    mainMultiplier = 2.2f, subMultiplier = 1.8f, enhanceCostMultiplier = 2.2f, baseWeight = 5f, weightPerStage = 0.5f }
            },
            new[]
            {
                new SlotRule { slot = EquipmentSlot.Weapon, label = "무기", namesByGrade = new[] { "낡은 검", "강철 검", "용맹의 검" },
                    mainStat = StatType.Attack, mainBase = 3f },
                new SlotRule { slot = EquipmentSlot.Armor, label = "방어구", namesByGrade = new[] { "가죽 갑옷", "사슬 갑옷", "수호자의 갑옷" },
                    mainStat = StatType.MaxHp, mainBase = 30f }
            },
            new[]
            {
                new SubOptionRule { label = "공격력", stat = StatType.Attack, type = ModifierType.PercentAdd, min = 0.03f, max = 0.07f },
                new SubOptionRule { label = "체력", stat = StatType.MaxHp, type = ModifierType.PercentAdd, min = 0.04f, max = 0.09f },
                new SubOptionRule { label = "방어력", stat = StatType.Defense, type = ModifierType.Flat, min = 3f, max = 8f },
                new SubOptionRule { label = "치명타 확률", stat = StatType.CritChance, type = ModifierType.Flat, min = 0.02f, max = 0.05f },
                new SubOptionRule { label = "공격 속도", stat = StatType.AttackInterval, type = ModifierType.PercentAdd, min = -0.03f, max = -0.07f }
            });
    }
}
