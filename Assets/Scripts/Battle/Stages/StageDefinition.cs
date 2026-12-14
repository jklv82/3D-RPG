using System.Collections.Generic;
using UnityEngine;

namespace SquadLegends.Battle.Stages
{
    public sealed class WaveDefinition
    {
        public IReadOnlyList<SpawnSpec> Spawns { get; }
        public bool IsBossWave { get; }

        public WaveDefinition(IReadOnlyList<SpawnSpec> spawns, bool isBossWave = false)
        {
            Spawns = spawns;
            IsBossWave = isBossWave;
        }
    }

    /// <summary>
    /// 스테이지 하나의 완성된 내용 (수치 공식이 이미 적용된 상태).
    /// <see cref="StageTable.Build"/>가 만들지만, 에셋 없이 직접 만들 수도 있어서 테스트·시뮬레이터가 쓰기 쉽다.
    /// </summary>
    public sealed class StageDefinition
    {
        public int StageNumber { get; }
        public IReadOnlyList<WaveDefinition> Waves { get; }
        public int ClearGold { get; }

        /// <summary>패배 시 보상 = 클리어 보상 × 이 비율 × (깬 웨이브 / 전체 웨이브)</summary>
        public float DefeatRewardRatio { get; }

        public StageDefinition(int stageNumber, IReadOnlyList<WaveDefinition> waves, int clearGold, float defeatRewardRatio = 0.25f)
        {
            StageNumber = stageNumber;
            Waves = waves;
            ClearGold = clearGold;
            DefeatRewardRatio = defeatRewardRatio;
        }

        /// <summary>
        /// 져도 깬 웨이브만큼 조금 받는다: 방치형에서 패배가 "아무것도 못 얻은 시간"이 되지 않게.
        /// </summary>
        public int RewardGold(bool cleared, int wavesCleared)
        {
            if (cleared) return ClearGold;
            if (Waves.Count == 0) return 0;

            float progress = Mathf.Clamp01((float)wavesCleared / Waves.Count);
            return Mathf.FloorToInt(ClearGold * DefeatRewardRatio * progress);
        }
    }

    /// <summary>스테이지 번호별 수치 공식. 순수 함수라서 표로 뽑아 확인하기 쉽다.</summary>
    public static class StageScaling
    {
        /// <summary>복리 성장 배율: (1 + rate)^(stage - 1). 1스테이지는 항상 1배.</summary>
        public static float Growth(float ratePerStage, int stage)
            => Mathf.Pow(1f + ratePerStage, Mathf.Max(0, stage - 1));

        /// <summary>마릿수: 기본 + ⌊스테이지당 증가량 × (stage - 1)⌋</summary>
        public static int Count(int baseCount, float extraPerStage, int stage)
            => Mathf.Max(0, baseCount + Mathf.FloorToInt(extraPerStage * Mathf.Max(0, stage - 1)));
    }
}
