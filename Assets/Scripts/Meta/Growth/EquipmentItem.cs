using System;
using SquadLegends.Battle.Stats;
using UnityEngine;

namespace SquadLegends.Meta
{
    public enum EquipmentSlot
    {
        Weapon,
        Armor
    }

    /// <summary>일반 · 희귀 · 영웅</summary>
    public enum EquipmentGrade
    {
        Common,
        Rare,
        Epic
    }

    /// <summary>
    /// 장비 한 개 (플레이어가 가진 실물). 주 능력치 값은 저장하지 않고 표(<see cref="EquipmentTable"/>)에서 계산한다:
    /// 밸런스를 고쳐도 이미 가진 장비에 반영되고, 저장 파일이 작아진다. 저장하는 것은 굴려서 정해진 것(등급·부가 옵션)뿐이다.
    /// JsonUtility로 저장되므로 필드 이름을 바꾸면 저장 버전을 올리고 이전 처리를 넣는다.
    /// </summary>
    [Serializable]
    public sealed class EquipmentItem
    {
        [SerializeField] private int id;
        [SerializeField] private EquipmentSlot slot;
        [SerializeField] private EquipmentGrade grade;
        [Tooltip("얻은 스테이지. 주 능력치가 이 값으로 커진다")]
        [SerializeField] private int itemLevel = 1;
        [SerializeField] private int enhance;
        [SerializeField] private StatType subStat;
        [SerializeField] private ModifierType subType;
        [SerializeField] private float subValue;

        public int Id => id;
        public EquipmentSlot Slot => slot;
        public EquipmentGrade Grade => grade;
        public int ItemLevel => itemLevel;
        public int Enhance => enhance;
        public StatModifierSpec SubOption => new StatModifierSpec(subStat, subType, subValue);

        public EquipmentItem(int id, EquipmentSlot slot, EquipmentGrade grade, int itemLevel, StatModifierSpec subOption, int enhance = 0)
        {
            this.id = id;
            this.slot = slot;
            this.grade = grade;
            this.itemLevel = Mathf.Max(1, itemLevel);
            this.enhance = Mathf.Max(0, enhance);
            subStat = subOption.stat;
            subType = subOption.type;
            subValue = subOption.value;
        }

        internal void IncreaseEnhance() => enhance++;
    }
}
