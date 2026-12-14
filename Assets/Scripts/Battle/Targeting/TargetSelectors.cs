using System;
using System.Collections.Generic;

namespace SquadLegends.Battle.Targeting
{
    /// <summary>기본 공격 대상을 고르는 규칙. 유닛 데이터에서 고른다.</summary>
    public enum TargetRule
    {
        Nearest,
        LowestHp,
        BackRowFirst
    }

    /// <summary>
    /// 규칙별 선택기. 선택기는 상태가 없으므로 규칙마다 하나만 만들어 모든 유닛이 공유한다.
    /// </summary>
    public static class TargetSelectors
    {
        public static readonly ITargetSelector Nearest = new NearestEnemySelector();
        public static readonly ITargetSelector LowestHp = new LowestHpEnemySelector();
        public static readonly ITargetSelector BackRowFirst = new BackRowFirstSelector();

        public static ITargetSelector For(TargetRule rule)
        {
            switch (rule)
            {
                case TargetRule.Nearest: return Nearest;
                case TargetRule.LowestHp: return LowestHp;
                case TargetRule.BackRowFirst: return BackRowFirst;
                default: throw new ArgumentOutOfRangeException(nameof(rule), rule, null);
            }
        }

        /// <summary>
        /// 기본 공격 대상. 도발에 걸려 있으면 유닛의 규칙과 상관없이 도발한 유닛이 우선이다.
        /// </summary>
        public static BattleUnit SelectBasicTarget(BattleUnit seeker, IReadOnlyList<BattleUnit> candidates)
        {
            BattleUnit taunter = seeker.TauntSource;
            if (taunter != null && taunter.IsAlive && taunter.Team != seeker.Team) return taunter;

            return For(seeker.TargetRule).Select(seeker, candidates);
        }
    }
}
