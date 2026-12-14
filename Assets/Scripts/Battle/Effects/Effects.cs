using System;
using SquadLegends.Battle.Buffs;
using UnityEngine;

namespace SquadLegends.Battle.Effects
{
    [Serializable, EffectLabel("피해")]
    public sealed class DamageEffect : IEffect
    {
        [Tooltip("위력 = 시전자 공격력 × 이 값. 방어력·치명타가 적용된다")]
        [SerializeField, Min(0f)] private float attackRatio = 1f;

        public float AttackRatio => attackRatio;

        public DamageEffect() { }
        public DamageEffect(float attackRatio) => this.attackRatio = attackRatio;

        public void Apply(in EffectContext context, BattleUnit target)
            => context.DealDamage(target, context.Caster.Attack * attackRatio);
    }

    [Serializable, EffectLabel("회복")]
    public sealed class HealEffect : IEffect
    {
        [Tooltip("회복량 = 시전자 공격력 × 이 값")]
        [SerializeField, Min(0f)] private float attackRatio = 2f;

        public HealEffect() { }
        public HealEffect(float attackRatio) => this.attackRatio = attackRatio;

        public void Apply(in EffectContext context, BattleUnit target)
            => context.Heal(target, context.Caster.Attack * attackRatio);
    }

    [Serializable, EffectLabel("버프·디버프")]
    public sealed class ApplyBuffEffect : IEffect
    {
        [SerializeField] private BuffDefinition buff = new BuffDefinition();

        public BuffDefinition Buff => buff;

        public ApplyBuffEffect() { }
        public ApplyBuffEffect(BuffDefinition buff) => this.buff = buff;

        public void Apply(in EffectContext context, BattleUnit target) => context.ApplyBuff(target, buff);
    }

    [Serializable, EffectLabel("넉백")]
    public sealed class KnockbackEffect : IEffect
    {
        [Tooltip("시전 위치에서 멀어지는 방향으로 밀어내는 거리 (미터)")]
        [SerializeField, Min(0f)] private float distance = 1f;

        public KnockbackEffect() { }
        public KnockbackEffect(float distance) => this.distance = distance;

        public void Apply(in EffectContext context, BattleUnit target) => context.Knockback(target, distance);
    }

    /// <summary>시전자가 죽는다 (자폭). 대상이 여럿이어도 한 번만 일어난다.</summary>
    [Serializable, EffectLabel("시전자 희생")]
    public sealed class SacrificeCasterEffect : IEffect
    {
        public void Apply(in EffectContext context, BattleUnit target)
        {
            if (context.Caster.IsAlive) context.Kill(context.Caster);
        }
    }
}
