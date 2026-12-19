using System.Collections.Generic;
using SquadLegends.Battle;
using SquadLegends.Battle.Stages;
using SquadLegends.Meta;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 화면 없이 전투를 돌리는 밸런스 계산. 게임과 같은 전투 코어·같은 수치 계산(<see cref="HeroStatCalculator"/>)을 쓴다.
    /// 1) 승률표: 고정한 파티(레벨·장비)로 스테이지마다 N판 → 승률·평균 시간
    /// 2) 진행 시뮬: "평범한 플레이어"가 1스테이지부터 깨고, 지면 골드로 성장한 뒤 다시 도전 → 스테이지별 도전 횟수·누적 시간
    /// 난이도 곡선은 2)의 도전 횟수가 고르게(대부분 1~3회) 나오게 맞춘다.
    /// </summary>
    public static class BalanceSimulator
    {
        public const float TickSeconds = 0.1f;
        public const float MaxBattleSeconds = 300f;

        /// <summary>전투 1판 사이의 비전투 시간 가정 (편성·결과 화면, 성장 화면)</summary>
        public const float MenuSecondsPerBattle = 15f;

        public struct StageResultRow
        {
            public int Stage;
            public int Runs;
            public int Wins;
            public float AverageSeconds;
            public float AverageWavesCleared;
            public int ClearGold;

            public float WinRate => Runs == 0 ? 0f : (float)Wins / Runs;
        }

        public struct BattleOutcome
        {
            public bool Cleared;
            public float Seconds;
            public int WavesCleared;
            public int Gold;
        }

        public static BattleOutcome RunBattle(StageDefinition stage, IReadOnlyList<SpawnSpec> party, int seed, bool autoUltimate,
            float waveBreak)
        {
            var battle = new StageBattle(stage, party, seed, waveBreak);
            battle.Start();
            for (int i = 0; i < battle.Heroes.Count; i++) battle.Heroes[i].AutoUltimate = autoUltimate;

            int maxTicks = (int)(MaxBattleSeconds / TickSeconds);
            for (int t = 0; t < maxTicks && !battle.IsFinished; t++) battle.Tick(TickSeconds);

            // 시간 안에 끝나지 않으면 패배로 본다 (영웅이 이길 수 없는 교착)
            bool cleared = battle.IsFinished && battle.IsCleared;
            return new BattleOutcome
            {
                Cleared = cleared,
                Seconds = battle.ElapsedTime,
                WavesCleared = battle.WavesCleared,
                Gold = battle.IsFinished ? battle.RewardGold() : 0
            };
        }

        public static StageResultRow RunStage(GameConfig config, IReadOnlyList<SpawnSpec> party, int stageNumber, int runs,
            bool autoUltimate, int seedBase = 0)
        {
            StageDefinition stage = config.StageTable.Build(stageNumber);
            var row = new StageResultRow { Stage = stageNumber, Runs = runs, ClearGold = stage.ClearGold };
            float seconds = 0f;
            float waves = 0f;

            for (int run = 0; run < runs; run++)
            {
                BattleOutcome outcome = RunBattle(stage, party, seedBase + run, autoUltimate, config.WaveBreakDuration);
                if (outcome.Cleared) row.Wins++;
                seconds += outcome.Seconds;
                waves += outcome.WavesCleared;
            }

            row.AverageSeconds = runs == 0 ? 0f : seconds / runs;
            row.AverageWavesCleared = runs == 0 ? 0f : waves / runs;
            return row;
        }

        /// <summary>모든 영웅이 같은 레벨·같은 장비를 낀 파티 (승률표용 가정).</summary>
        public static List<SpawnSpec> UniformParty(GameConfig config, IReadOnlyList<UnitData> heroes, int level,
            EquipmentGrade? grade, int enhance, int itemLevel)
        {
            var equipped = new List<EquipmentItem>(2);
            if (grade.HasValue)
            {
                equipped.Add(new EquipmentItem(1, EquipmentSlot.Weapon, grade.Value, itemLevel, default, enhance));
                equipped.Add(new EquipmentItem(2, EquipmentSlot.Armor, grade.Value, itemLevel, default, enhance));
            }

            var party = new List<SpawnSpec>(heroes.Count);
            for (int i = 0; i < heroes.Count; i++)
            {
                UnitStats stats = HeroStatCalculator.Compute(heroes[i], level, config.LevelRules, config.EquipmentTable, equipped);
                party.Add(heroes[i].ToSpawnSpec(stats, heroes[i].PreferredRow));
            }
            return party;
        }

        // ───────────────────────── 진행 시뮬레이션 ─────────────────────────

        public struct ProgressionRow
        {
            public int Stage;
            public int Attempts;

            /// <summary>보스 웨이브에서 진 횟수 (나머지 패배는 일반 웨이브)</summary>
            public int BossLosses;
            public float AverageLevelAtClear;
            public int AverageEnhanceAtClear;
            public float CumulativeMinutes;
            public int GoldEarned;
            public bool Stuck;
        }

        /// <summary>
        /// 평범한 플레이어 가정:
        /// - 항상 다음 스테이지에 도전하고, 지면 성장한 뒤 같은 스테이지를 다시 한다.
        /// - 판이 끝날 때마다 골드를 전부 쓴다: 파티에서 가장 약한 쪽(레벨 낮은 영웅 / 강화 낮은 장비) 중 싼 것부터.
        /// - 장비가 나오면 주 능력치가 더 높을 때만 바꿔 낀다.
        /// </summary>
        public static List<ProgressionRow> RunProgression(GameConfig config, IReadOnlyList<UnitData> party, int seed,
            bool autoUltimate, int lastStage, int maxAttemptsPerStage = 30)
        {
            var progress = new PlayerProgress();
            var growth = new HeroGrowth(config, progress);
            var formation = new Formation(party.Count);
            for (int i = 0; i < party.Count; i++) formation.Toggle(party[i]);

            var random = new System.Random(seed);
            var rows = new List<ProgressionRow>(lastStage);
            float seconds = 0f;
            int battleSeed = seed * 10007;

            for (int stageNumber = 1; stageNumber <= lastStage; stageNumber++)
            {
                StageDefinition stage = config.StageTable.Build(stageNumber);
                var row = new ProgressionRow { Stage = stageNumber };

                bool cleared = false;
                while (!cleared && row.Attempts < maxAttemptsPerStage)
                {
                    row.Attempts++;
                    BattleOutcome outcome = RunBattle(stage, formation.ToSpawnSpecs(growth.StatsOf), battleSeed++, autoUltimate,
                        config.WaveBreakDuration);
                    seconds += outcome.Seconds + MenuSecondsPerBattle;
                    progress.AddGold(outcome.Gold);
                    row.GoldEarned += outcome.Gold;
                    cleared = outcome.Cleared;
                    if (!cleared && outcome.WavesCleared == stage.Waves.Count - 1) row.BossLosses++;

                    if (cleared)
                    {
                        progress.RecordClear(stageNumber);
                        EquipmentItem drop = growth.RollDrop(stageNumber, random);
                        if (drop != null) EquipToWeakest(growth, party, drop);
                    }

                    SpendAllGold(growth, party);
                }

                row.Stuck = !cleared;
                row.CumulativeMinutes = seconds / 60f;
                row.AverageLevelAtClear = AverageLevel(growth, party);
                row.AverageEnhanceAtClear = AverageEnhance(growth, party);
                rows.Add(row);
                if (!cleared) break;
            }

            return rows;
        }

        private static void EquipToWeakest(HeroGrowth growth, IReadOnlyList<UnitData> party, EquipmentItem item)
        {
            UnitData target = null;
            float weakest = float.MaxValue;
            for (int i = 0; i < party.Count; i++)
            {
                EquipmentItem current = growth.EquippedItem(party[i], item.Slot);
                float value = current == null ? 0f : growth.Equipment.MainValue(current);
                if (value < weakest)
                {
                    weakest = value;
                    target = party[i];
                }
            }

            if (target != null) growth.EquipIfBetter(target, item);
        }

        private static void SpendAllGold(HeroGrowth growth, IReadOnlyList<UnitData> party)
        {
            while (true)
            {
                UnitData lowestHero = null;
                for (int i = 0; i < party.Count; i++)
                {
                    if (growth.LevelUpCost(party[i]) < 0) continue;
                    if (lowestHero == null || growth.LevelOf(party[i]) < growth.LevelOf(lowestHero)) lowestHero = party[i];
                }

                EquipmentItem lowestItem = null;
                for (int i = 0; i < party.Count; i++)
                {
                    for (int s = 0; s < 2; s++)
                    {
                        EquipmentItem item = growth.EquippedItem(party[i], (EquipmentSlot)s);
                        if (item == null || growth.EnhanceCost(item) < 0) continue;
                        if (lowestItem == null || growth.EnhanceCost(item) < growth.EnhanceCost(lowestItem)) lowestItem = item;
                    }
                }

                int levelCost = lowestHero != null ? growth.LevelUpCost(lowestHero) : int.MaxValue;
                int enhanceCost = lowestItem != null ? growth.EnhanceCost(lowestItem) : int.MaxValue;

                bool spent = levelCost <= enhanceCost
                    ? lowestHero != null && growth.TryLevelUp(lowestHero)
                    : growth.TryEnhance(lowestItem);
                if (!spent) return;
            }
        }

        private static float AverageLevel(HeroGrowth growth, IReadOnlyList<UnitData> party)
        {
            float total = 0f;
            for (int i = 0; i < party.Count; i++) total += growth.LevelOf(party[i]);
            return total / party.Count;
        }

        private static int AverageEnhance(HeroGrowth growth, IReadOnlyList<UnitData> party)
        {
            int total = 0;
            int count = 0;
            for (int i = 0; i < party.Count; i++)
            {
                for (int s = 0; s < 2; s++)
                {
                    EquipmentItem item = growth.EquippedItem(party[i], (EquipmentSlot)s);
                    if (item == null) continue;
                    total += item.Enhance;
                    count++;
                }
            }
            return count == 0 ? 0 : total / count;
        }
    }
}
