using System.Collections.Generic;

namespace SquadLegends.Battle.Targeting
{
    /// <summary>살아 있는 적 중 가장 가까운 유닛을 고른다. 거리가 같으면 먼저 생성된 유닛.</summary>
    public sealed class NearestEnemySelector : ITargetSelector
    {
        public BattleUnit Select(BattleUnit seeker, IReadOnlyList<BattleUnit> candidates)
        {
            BattleUnit best = null;
            float bestSqrDistance = float.MaxValue;

            // LINQ 없이 순회한다: 매 틱 호출되므로 GC 할당을 만들지 않는다.
            for (int i = 0; i < candidates.Count; i++)
            {
                BattleUnit candidate = candidates[i];
                if (!TargetingUtil.IsLivingEnemy(seeker, candidate)) continue;

                float sqrDistance = TargetingUtil.SqrDistanceXZ(seeker, candidate);
                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    best = candidate;
                }
            }

            return best;
        }
    }
}
