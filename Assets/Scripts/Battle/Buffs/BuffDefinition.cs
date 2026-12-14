using System;
using SquadLegends.Battle.Stats;
using UnityEngine;

namespace SquadLegends.Battle.Buffs
{
    /// <summary>같은 버프가 이미 걸려 있을 때 다시 걸면 어떻게 할지.</summary>
    public enum BuffStackRule
    {
        /// <summary>지속 시간만 처음으로 되돌린다.</summary>
        Refresh,

        /// <summary>중첩을 하나 올리고(최대치까지) 지속 시간을 되돌린다. 수치는 중첩 수만큼 곱해진다.</summary>
        Stack,

        /// <summary>이미 걸려 있으면 아무것도 하지 않는다.</summary>
        Ignore
    }

    /// <summary>
    /// 버프·디버프 하나의 정의. 스킬 효과(<see cref="Effects.ApplyBuffEffect"/>) 안에 직접 적는다.
    /// 같은 버프인지는 <see cref="Id"/>로 판단하므로, 다른 스킬이 같은 Id를 쓰면 서로 중첩 규칙을 공유한다.
    /// </summary>
    [Serializable]
    public sealed class BuffDefinition
    {
        [SerializeField] private string id = "buff";
        [SerializeField, Min(0.05f)] private float duration = 3f;
        [SerializeField] private BuffStackRule stackRule = BuffStackRule.Refresh;
        [SerializeField, Min(1)] private int maxStacks = 1;
        [SerializeField] private StatModifierSpec[] modifiers = Array.Empty<StatModifierSpec>();

        [Tooltip("걸린 동안 이동·공격·스킬을 못 한다")]
        [SerializeField] private bool stun;

        [Tooltip("걸린 동안 이 버프를 건 유닛만 기본 공격한다")]
        [SerializeField] private bool taunt;

        public string Id => id;
        public float Duration => duration;
        public BuffStackRule StackRule => stackRule;
        public int MaxStacks => maxStacks;
        public StatModifierSpec[] Modifiers => modifiers;
        public bool Stun => stun;
        public bool Taunt => taunt;

        public BuffDefinition() { }

        public BuffDefinition(
            string id,
            float duration,
            BuffStackRule stackRule = BuffStackRule.Refresh,
            int maxStacks = 1,
            StatModifierSpec[] modifiers = null,
            bool stun = false,
            bool taunt = false)
        {
            this.id = id;
            this.duration = duration;
            this.stackRule = stackRule;
            this.maxStacks = Mathf.Max(1, maxStacks);
            this.modifiers = modifiers ?? Array.Empty<StatModifierSpec>();
            this.stun = stun;
            this.taunt = taunt;
        }
    }
}
