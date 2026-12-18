using System.Collections.Generic;

namespace SquadLegends.Battle.Targeting
{
    /// <summary>뒷줄 적 중 가장 가까운 유닛. 뒷줄이 없으면 가장 가까운 적. 원거리 몬스터용.</summary>
    public sealed class BackRowFirstSelector : ITargetSelector
    {
        public BattleUnit Select(BattleUnit seeker, IReadOnlyList<BattleUnit> candidates)
        {
            BattleUnit bestBack = null;
            BattleUnit bestAny = null;
            float bestBackSqr = float.MaxValue;
            float bestAnySqr = float.MaxValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                BattleUnit candidate = candidates[i];
                if (!TargetingUtil.IsLivingEnemy(seeker, candidate)) continue;

                float sqrDistance = TargetingUtil.SqrDistanceXZ(seeker, candidate);
                if (sqrDistance < bestAnySqr)
                {
                    bestAnySqr = sqrDistance;
                    bestAny = candidate;
                }
                if (candidate.Row == FormationRow.Back && sqrDistance < bestBackSqr)
                {
                    bestBackSqr = sqrDistance;
                    bestBack = candidate;
                }
            }

            return bestBack ?? bestAny;
        }
    }
}
