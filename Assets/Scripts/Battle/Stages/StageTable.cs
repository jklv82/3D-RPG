using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquadLegends.Battle.Stages
{
    /// <summary>
    /// 스테이지 표. 스테이지마다 에셋을 만들지 않고, 웨이브 구성 틀 + 번호별 수치 공식으로 1~N 스테이지를 만든다.
    /// 스테이지 = 일반 웨이브(보통 3개) + 보스 웨이브.
    /// </summary>
    [CreateAssetMenu(menuName = "Battle/Stage Table", fileName = "StageTable")]
    public sealed class StageTable : ScriptableObject
    {
        [Serializable]
        public sealed class WaveEntry
        {
            public UnitData monster;
            [Min(0)] public int baseCount = 2;
            [Tooltip("스테이지가 1 오를 때마다 늘어나는 마릿수 (소수는 누적 후 내림)")]
            [Min(0f)] public float extraPerStage = 0.25f;
        }

        [Serializable]
        public sealed class WaveTemplate
        {
            public WaveEntry[] entries = Array.Empty<WaveEntry>();
        }

        [SerializeField, Min(1)] private int stageCount = 20;
        [SerializeField] private WaveTemplate[] waves = Array.Empty<WaveTemplate>();
        [SerializeField] private UnitData boss;

        [Header("스테이지당 성장률 (0.1 = 10%, 복리)")]
        [SerializeField, Min(0f)] private float monsterHpGrowth = 0.12f;
        [SerializeField, Min(0f)] private float monsterAttackGrowth = 0.08f;
        [SerializeField, Min(0f)] private float bossHpGrowth = 0.12f;
        [SerializeField, Min(0f)] private float bossAttackGrowth = 0.08f;

        [Header("보상")]
        [SerializeField, Min(0)] private int baseClearGold = 100;
        [SerializeField, Min(0f)] private float clearGoldGrowth = 0.15f;
        [SerializeField, Range(0f, 1f)] private float defeatRewardRatio = 0.25f;

        public int StageCount => stageCount;

        /// <param name="stageNumber">1부터. 범위를 벗어나면 1~StageCount로 맞춘다.</param>
        public StageDefinition Build(int stageNumber)
        {
            int stage = Mathf.Clamp(stageNumber, 1, stageCount);
            float monsterHp = StageScaling.Growth(monsterHpGrowth, stage);
            float monsterAttack = StageScaling.Growth(monsterAttackGrowth, stage);

            var result = new List<WaveDefinition>(waves.Length + 1);
            for (int w = 0; w < waves.Length; w++)
            {
                var spawns = new List<SpawnSpec>();
                WaveEntry[] entries = waves[w].entries;
                for (int e = 0; e < entries.Length; e++)
                {
                    WaveEntry entry = entries[e];
                    if (entry.monster == null) continue;

                    int count = StageScaling.Count(entry.baseCount, entry.extraPerStage, stage);
                    SpawnSpec spec = entry.monster.ToSpawnSpec(monsterHp, monsterAttack);
                    for (int i = 0; i < count; i++) spawns.Add(spec);
                }
                result.Add(new WaveDefinition(spawns));
            }

            if (boss != null)
            {
                SpawnSpec bossSpec = boss.ToSpawnSpec(
                    StageScaling.Growth(bossHpGrowth, stage), StageScaling.Growth(bossAttackGrowth, stage));
                result.Add(new WaveDefinition(new[] { bossSpec }, isBossWave: true));
            }

            int gold = Mathf.RoundToInt(baseClearGold * StageScaling.Growth(clearGoldGrowth, stage));
            return new StageDefinition(stage, result, gold, defeatRewardRatio);
        }

        /// <summary>테스트·초기 데이터 생성기용.</summary>
        internal static StageTable Create(WaveTemplate[] waves, UnitData boss, int stageCount = 20,
            float monsterHpGrowth = 0.12f, float monsterAttackGrowth = 0.08f,
            float bossHpGrowth = 0.12f, float bossAttackGrowth = 0.08f,
            int baseClearGold = 100, float clearGoldGrowth = 0.15f, float defeatRewardRatio = 0.25f)
        {
            var table = CreateInstance<StageTable>();
            table.waves = waves;
            table.boss = boss;
            table.stageCount = stageCount;
            table.monsterHpGrowth = monsterHpGrowth;
            table.monsterAttackGrowth = monsterAttackGrowth;
            table.bossHpGrowth = bossHpGrowth;
            table.bossAttackGrowth = bossAttackGrowth;
            table.baseClearGold = baseClearGold;
            table.clearGoldGrowth = clearGoldGrowth;
            table.defeatRewardRatio = defeatRewardRatio;
            return table;
        }
    }
}
