namespace SquadLegends.Battle
{
    /// <summary>
    /// 모든 유닛에 공통인 전투 규칙 상수. 유닛·스킬별 수치는 여기 두지 않고 데이터 에셋에 둔다.
    /// (4단계 밸런싱에서 자주 바뀌면 BattleConfig 에셋으로 옮긴다.)
    /// </summary>
    public static class BattleRules
    {
        /// <summary>이동 중 더 알맞은 대상을 다시 찾는 간격 (초). 매 프레임 찾지 않는다.</summary>
        public const float RetargetInterval = 0.5f;

        public const float UltimateGaugeMax = 100f;
        public const float UltimateGainPerBasicAttack = 10f;
        public const float UltimateGainPerHitTaken = 4f;

        /// <summary>공속 버프가 아무리 쌓여도 이보다 빨리 공격하지 않는다.</summary>
        public const float MinAttackInterval = 0.1f;

        /// <summary>전투 시작 시 일반 스킬 쿨다운을 이 비율만큼 채운 상태로 시작한다 (개전 직후 스킬 난사 방지).</summary>
        public const float InitialSkillCooldownRatio = 0.5f;

        /// <summary>
        /// 남은 시간 비교 허용 오차 (초). 0.1을 다섯 번 빼도 0.5가 정확히 0이 되지 않는 float 오차 때문에
        /// 공격·버프·지연 타격이 한 틱씩 늦어져 공속이 수치보다 느려지는 것을 막는다.
        /// </summary>
        public const float TimeEpsilon = 0.0001f;

        /// <summary>피해 감소 공식 계수: 받는 피해 = 위력 × K / (K + 방어력). 방어력 100이면 절반.</summary>
        public const float DefenseScale = 100f;
    }
}
