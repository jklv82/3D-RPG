using System.Collections.Generic;
using SquadLegends.Battle.Targeting;

namespace SquadLegends.Battle.Skills
{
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
}
