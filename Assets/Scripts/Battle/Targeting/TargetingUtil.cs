namespace SquadLegends.Battle.Targeting
{
    /// <summary>선택기들이 함께 쓰는 판정.</summary>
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
