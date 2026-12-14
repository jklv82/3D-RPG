using System.Collections.Generic;
using SquadLegends.Battle.Targeting;
using UnityEngine;

namespace SquadLegends.Battle.Skills
{
    /// <summary>
    /// 스킬 범위 판정. 물리 엔진(Collider) 없이 XZ 평면 수학으로만 판정한다:
    /// 전투 코어가 씬 없이 돌아가야 하고, 몬스터 50마리 규모에서는 이쪽이 더 싸다.
    /// 유닛은 반지름이 있는 원으로 보고, 몸통이 범위에 걸치기만 해도 맞는다.
    /// </summary>
    public static class SkillArea
    {
        /// <summary>범위 안의 살아 있는 대상을 <paramref name="results"/>에 담는다 (먼저 비운다).</summary>
        public static void Collect(
            SkillData skill,
            Team casterTeam,
            BattleUnit primary,
            Vector3 origin,
            Vector3 center,
            Vector3 direction,
            IReadOnlyList<BattleUnit> units,
            List<BattleUnit> results)
        {
            results.Clear();
            Team team = skill.Affects == SkillTeam.Enemies ? casterTeam.Opponent() : casterTeam;

            if (skill.Shape == AreaShape.Single)
            {
                if (primary != null && primary.IsAlive && primary.Team == team) results.Add(primary);
                return;
            }

            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit unit = units[i];
                if (!unit.IsAlive || unit.Team != team) continue;

                if (Contains(skill, origin, center, direction, unit.Position, unit.BodyRadius)) results.Add(unit);
            }
        }

        public static bool Contains(SkillData skill, Vector3 origin, Vector3 center, Vector3 direction, Vector3 point, float bodyRadius)
        {
            switch (skill.Shape)
            {
                case AreaShape.WholeTeam:
                    return true;

                case AreaShape.Circle:
                {
                    float reach = skill.Radius + bodyRadius;
                    return SqrDistanceXZ(center, point) <= reach * reach;
                }

                case AreaShape.Line:
                {
                    // 직선의 시작점 기준 좌표: along = 진행 방향 거리, side = 옆으로 벗어난 거리
                    Vector3 local = point - origin;
                    local.y = 0f;
                    float along = Vector3.Dot(local, direction);
                    if (along < -bodyRadius || along > skill.LineLength + bodyRadius) return false;

                    float side = (local - direction * along).magnitude;
                    return side <= skill.LineWidth * 0.5f + bodyRadius;
                }

                default:
                    return false;
            }
        }

        /// <summary>XZ 평면 위 방향. 두 점이 겹치면 팀의 진격 방향(영웅은 +Z, 몬스터는 -Z)을 쓴다.</summary>
        public static Vector3 FlatDirection(Vector3 from, Vector3 to, Team team)
        {
            Vector3 direction = to - from;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return team == Team.Hero ? Vector3.forward : Vector3.back;
            return direction.normalized;
        }

        private static float SqrDistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }

    /// <summary>스킬의 주 대상 고르기.</summary>
    internal static class SkillTargeting
    {
        public static BattleUnit SelectPrimary(BattleUnit caster, SkillData skill, IReadOnlyList<BattleUnit> units)
        {
            switch (skill.TargetRule)
            {
                case SkillTargetRule.Self:
                    return caster;
                case SkillTargetRule.CurrentTarget:
                    return caster.HasLivingTarget && caster.Target.Team != caster.Team ? caster.Target : null;
                case SkillTargetRule.NearestEnemy:
                    return TargetSelectors.Nearest.Select(caster, units);
                case SkillTargetRule.LowestHpEnemy:
                    return TargetSelectors.LowestHp.Select(caster, units);
                case SkillTargetRule.BackRowEnemy:
                    return TargetSelectors.BackRowFirst.Select(caster, units);
                case SkillTargetRule.LowestHpAlly:
                    return LowestHpRatioInjuredAlly(caster, units);
                default:
                    return null;
            }
        }

        private static BattleUnit LowestHpRatioInjuredAlly(BattleUnit caster, IReadOnlyList<BattleUnit> units)
        {
            BattleUnit best = null;
            float bestRatio = 1f;

            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit unit = units[i];
                if (!unit.IsAlive || unit.Team != caster.Team) continue;

                float ratio = unit.HpRatio;
                if (ratio < bestRatio)
                {
                    bestRatio = ratio;
                    best = unit;
                }
            }

            return best;
        }
    }

    /// <summary>시전된 뒤 아직 남은 타격 (지연·다단히트). 범위는 시전 순간 위치로 고정한다.</summary>
    internal struct PendingSkillHit
    {
        public BattleUnit Caster;
        public SkillData Skill;
        public BattleUnit Primary;
        public Vector3 Origin;
        public Vector3 Center;
        public Vector3 Direction;
        public float Timer;
        public int HitsLeft;
    }
}
