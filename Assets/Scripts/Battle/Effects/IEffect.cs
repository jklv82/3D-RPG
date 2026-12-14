using System;
using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.Skills;
using UnityEngine;

namespace SquadLegends.Battle.Effects
{
    /// <summary>
    /// 스킬이 맞힌 대상 하나에게 일어나는 일. 스킬은 효과 목록을 위에서부터 차례로 적용한다.
    /// 새 효과는 이 인터페이스를 구현한 [Serializable] 클래스를 하나 추가하면 SkillData 인스펙터의 "효과 추가" 메뉴에 나타난다.
    /// </summary>
    public interface IEffect
    {
        void Apply(in EffectContext context, BattleUnit target);
    }

    /// <summary>인스펙터 "효과 추가" 메뉴와 목록에 보일 이름.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class EffectLabelAttribute : Attribute
    {
        public string Label { get; }
        public EffectLabelAttribute(string label) => Label = label;
    }

    /// <summary>
    /// 효과가 전투에 요청할 수 있는 동작 목록. 효과는 유닛의 체력이나 위치를 직접 바꾸지 못하고 반드시 이 통로를 거친다.
    /// 그래서 피해·회복·사망 이벤트가 빠짐없이 발행되고, 방어력·치명타 계산도 한 곳(<see cref="DamageCalculator"/>)에서만 일어난다.
    /// </summary>
    public readonly struct EffectContext
    {
        private readonly IBattleContext battle;

        public BattleUnit Caster { get; }
        public SkillData Skill { get; }

        /// <summary>시전 순간 시전자의 위치. 넉백 방향의 기준.</summary>
        public Vector3 Origin { get; }

        internal EffectContext(IBattleContext battle, BattleUnit caster, SkillData skill, Vector3 origin)
        {
            this.battle = battle;
            Caster = caster;
            Skill = skill;
            Origin = origin;
        }

        public void DealDamage(BattleUnit target, float power) => battle.DealDamage(Caster, target, power, Skill);
        public void Heal(BattleUnit target, float amount) => battle.Heal(Caster, target, amount);
        public void ApplyBuff(BattleUnit target, BuffDefinition buff) => battle.ApplyBuff(Caster, target, buff);
        public void Knockback(BattleUnit target, float distance) => battle.Knockback(target, Origin, distance);
        public void Kill(BattleUnit target) => battle.Kill(target, Caster);
    }
}
