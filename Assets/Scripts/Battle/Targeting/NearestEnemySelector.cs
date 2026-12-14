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

    internal static class TargetingUtil
    {
        public static bool IsLivingEnemy(BattleUnit seeker, BattleUnit candidate)
            => candidate.IsAlive && candidate.Team != seeker.Team;

        public static float SqrDistanceXZ(BattleUnit a, BattleUnit b)
        {
            float dx = a.Position.x - b.Position.x;
            float dz = a.Position.z - b.Position.z;
            return dx * dx + dz * dz;
        }
    }
}
