using System;
using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.Skills;
using SquadLegends.Battle.States;
using UnityEngine;

namespace SquadLegends.Battle
{
    /// <summary>
    /// 전투 코어가 바깥(연출·UI·분석)에 알리는 유일한 통로.
    /// 전투 코어는 누가 구독하는지 모르고, 구독자가 없어도 전투는 똑같이 진행된다.
    /// </summary>
    public sealed class BattleEvents
    {
        public event Action<BattleUnit> UnitSpawned;
        public event Action<BattleUnit, UnitStateId> UnitStateChanged;

        /// <summary>기본 공격이 나간 순간 (공격 모션 재생용). 피해는 <see cref="UnitDamaged"/>로 따로 온다.</summary>
        public event Action<BattleUnit, BattleUnit> UnitAttacked;

        /// <summary>스킬이 시전된 순간. 지연·다단히트 스킬의 피해는 나중에 <see cref="UnitDamaged"/>로 온다.</summary>
        public event Action<SkillCastEvent> SkillCast;

        public event Action<DamageEvent> UnitDamaged;
        public event Action<HealEvent> UnitHealed;
        public event Action<BattleUnit, ActiveBuff> BuffApplied;
        public event Action<BattleUnit, ActiveBuff> BuffRemoved;

        /// <summary>궁극기 게이지가 가득 찬 순간 (초상화 빛나기, 자동 궁극기 꺼져 있을 때 안내).</summary>
        public event Action<BattleUnit> UltimateReady;

        /// <summary>보스가 분노한 순간 (연출·HUD 표시).</summary>
        public event Action<BattleUnit> UnitEnraged;

        public event Action<BattleUnit> UnitDied;
        public event Action<Team> BattleEnded;

        internal void RaiseUnitSpawned(BattleUnit unit) => UnitSpawned?.Invoke(unit);
        internal void RaiseUnitStateChanged(BattleUnit unit, UnitStateId state) => UnitStateChanged?.Invoke(unit, state);
        internal void RaiseUnitAttacked(BattleUnit attacker, BattleUnit target) => UnitAttacked?.Invoke(attacker, target);
        internal void RaiseSkillCast(in SkillCastEvent cast) => SkillCast?.Invoke(cast);
        internal void RaiseUnitDamaged(in DamageEvent damage) => UnitDamaged?.Invoke(damage);
        internal void RaiseUnitHealed(in HealEvent heal) => UnitHealed?.Invoke(heal);
        internal void RaiseBuffApplied(BattleUnit unit, ActiveBuff buff) => BuffApplied?.Invoke(unit, buff);
        internal void RaiseBuffRemoved(BattleUnit unit, ActiveBuff buff) => BuffRemoved?.Invoke(unit, buff);
        internal void RaiseUltimateReady(BattleUnit unit) => UltimateReady?.Invoke(unit);
        internal void RaiseUnitEnraged(BattleUnit unit) => UnitEnraged?.Invoke(unit);
        internal void RaiseUnitDied(BattleUnit unit) => UnitDied?.Invoke(unit);
        internal void RaiseBattleEnded(Team winner) => BattleEnded?.Invoke(winner);
    }

    public readonly struct DamageEvent
    {
        public readonly BattleUnit Attacker;
        public readonly BattleUnit Target;
        public readonly float Amount;
        public readonly bool IsCritical;

        /// <summary>기본 공격이면 null</summary>
        public readonly SkillData Skill;

        public DamageEvent(BattleUnit attacker, BattleUnit target, float amount, bool isCritical = false, SkillData skill = null)
        {
            Attacker = attacker;
            Target = target;
            Amount = amount;
            IsCritical = isCritical;
            Skill = skill;
        }
    }

    public readonly struct HealEvent
    {
        public readonly BattleUnit Source;
        public readonly BattleUnit Target;
        public readonly float Amount;

        public HealEvent(BattleUnit source, BattleUnit target, float amount)
        {
            Source = source;
            Target = target;
            Amount = amount;
        }
    }

    public readonly struct SkillCastEvent
    {
        public readonly BattleUnit Caster;
        public readonly SkillData Skill;
        public readonly BattleUnit PrimaryTarget;
        public readonly bool IsUltimate;

        /// <summary>원형 범위의 중심</summary>
        public readonly Vector3 Center;

        /// <summary>시전 순간 시전자의 위치. 직선 범위의 시작점</summary>
        public readonly Vector3 Origin;

        /// <summary>직선 범위가 뻗는 방향</summary>
        public readonly Vector3 Direction;

        public SkillCastEvent(BattleUnit caster, SkillData skill, BattleUnit primaryTarget, bool isUltimate,
            Vector3 origin, Vector3 center, Vector3 direction)
        {
            Caster = caster;
            Skill = skill;
            PrimaryTarget = primaryTarget;
            IsUltimate = isUltimate;
            Origin = origin;
            Center = center;
            Direction = direction;
        }
    }
}
