using System.Collections.Generic;

namespace SquadLegends.Battle.Targeting
{
    /// <summary>현재 체력이 가장 낮은 적. 같으면 가까운 쪽. 마무리 일격형(궁수).</summary>
    public sealed class LowestHpEnemySelector : ITargetSelector
    {
        public BattleUnit Select(BattleUnit seeker, IReadOnlyList<BattleUnit> candidates)
        {
            BattleUnit best = null;
            float bestHp = float.MaxValue;
            float bestSqrDistance = float.MaxValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                BattleUnit candidate = candidates[i];
                if (!TargetingUtil.IsLivingEnemy(seeker, candidate)) continue;

                float sqrDistance = TargetingUtil.SqrDistanceXZ(seeker, candidate);
                bool lower = candidate.Hp < bestHp;
                bool tieButCloser = candidate.Hp == bestHp && sqrDistance < bestSqrDistance;
                if (!lower && !tieButCloser) continue;

                best = candidate;
                bestHp = candidate.Hp;
                bestSqrDistance = sqrDistance;
            }

            return best;
        }
    }
}
