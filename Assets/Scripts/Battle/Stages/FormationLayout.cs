using UnityEngine;

namespace SquadLegends.Battle.Stages
{
    /// <summary>
    /// 전장 배치 규칙. 영웅은 앞줄·뒷줄로 서고, 웨이브는 "지금 가장 앞에 선 영웅"보다 일정 거리 앞에 나타난다.
    /// 그래서 웨이브를 깰수록 파티가 앞으로 전진하고, 카메라는 파티를 따라간다.
    /// </summary>
    public static class FormationLayout
    {
        public const float HeroFrontZ = -3f;
        public const float HeroBackZ = -5.5f;
        public const float Spacing = 1.5f;

        /// <summary>가장 앞선 영웅에서 웨이브 첫 줄까지 거리</summary>
        public const float WaveDistance = 7f;
        public const float WaveRowGap = 1.5f;
        public const int WaveColumns = 5;

        /// <summary>보스는 웨이브 첫 줄보다 이만큼 더 뒤에 선다 (몸집이 커서)</summary>
        public const float BossExtraDistance = 1.5f;

        public static Vector3 HeroPosition(FormationRow row, int indexInRow, int countInRow)
            => new Vector3(CenteredX(indexInRow, countInRow), 0f, row == FormationRow.Front ? HeroFrontZ : HeroBackZ);

        /// <summary>웨이브의 index번째 몬스터 위치. 한 줄에 최대 <see cref="WaveColumns"/>마리씩 뒤로 쌓는다.</summary>
        public static Vector3 MonsterPosition(int index, int total, float frontZ, float centerX)
        {
            int row = index / WaveColumns;
            int countInRow = Mathf.Min(WaveColumns, total - row * WaveColumns);
            float x = centerX + CenteredX(index % WaveColumns, countInRow);
            return new Vector3(x, 0f, frontZ + WaveDistance + row * WaveRowGap);
        }

        public static Vector3 BossPosition(float frontZ, float centerX)
            => new Vector3(centerX, 0f, frontZ + WaveDistance + BossExtraDistance);

        private static float CenteredX(int index, int count) => (index - (count - 1) * 0.5f) * Spacing;
    }
}
