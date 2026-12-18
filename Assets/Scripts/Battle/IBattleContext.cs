using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.Skills;
using UnityEngine;

namespace SquadLegends.Battle
{
    /// <summary>
    /// 상태(<see cref="States.IUnitState"/>)와 효과(<see cref="Effects.IEffect"/>)가 전투에 요청할 수 있는 동작만 모은 인터페이스.
    /// 스폰·승패 판정 같은 <see cref="BattleManager"/>의 나머지 기능에는 손댈 수 없다.
    /// </summary>
    internal interface IBattleContext
    {
        BattleEvents Events { get; }

        /// <summary>기본 공격 대상을 고른다 (도발 우선). 없으면 null.</summary>
        BattleUnit FindTarget(BattleUnit seeker);

        void BasicAttack(BattleUnit attacker, BattleUnit target);

        /// <returns>맞을 대상이 있어서 실제로 시전했으면 true</returns>
        bool TryCastSkill(BattleUnit caster, SkillData skill);

        /// <param name="skill">기본 공격이면 null</param>
        void DealDamage(BattleUnit attacker, BattleUnit target, float power, SkillData skill);

        void Heal(BattleUnit source, BattleUnit target, float amount);
        void ApplyBuff(BattleUnit source, BattleUnit target, BuffDefinition buff);
        void Knockback(BattleUnit target, Vector3 origin, float distance);

        /// <summary>피해 계산 없이 바로 죽인다 (자폭).</summary>
        void Kill(BattleUnit target);
    }
}
