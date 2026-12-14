using System.Collections.Generic;
using NUnit.Framework;
using SquadLegends.Battle.Stages;
using SquadLegends.Battle.Targeting;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    public class StageTests
    {
        // ───────── 수치 공식 ─────────

        [Test]
        public void Growth_IsCompound_AndOneAtFirstStage()
        {
            Assert.AreEqual(1f, StageScaling.Growth(0.1f, 1), 0.0001f);
            Assert.AreEqual(1.21f, StageScaling.Growth(0.1f, 3), 0.0001f);
        }

        [Test]
        public void Count_AccumulatesFractionalIncreases()
        {
            Assert.AreEqual(2, StageScaling.Count(2, 0.25f, 1));
            Assert.AreEqual(2, StageScaling.Count(2, 0.25f, 4), "0.75마리 증가는 아직 내림");
            Assert.AreEqual(3, StageScaling.Count(2, 0.25f, 5));
        }

        [Test]
        public void StageTable_Build_AppliesFormulaAndPutsBossLast()
        {
            UnitData grunt = UnitData.Create("Grunt", MakeStats(maxHp: 100f, attack: 10f), FormationRow.Front, TargetRule.Nearest);
            UnitData golem = UnitData.Create("Golem", MakeStats(maxHp: 1000f, attack: 50f), FormationRow.Front, TargetRule.Nearest);
            var waves = new[]
            {
                new StageTable.WaveTemplate { entries = new[] { new StageTable.WaveEntry { monster = grunt, baseCount = 2, extraPerStage = 0.5f } } },
                new StageTable.WaveTemplate { entries = new[] { new StageTable.WaveEntry { monster = grunt, baseCount = 3, extraPerStage = 0f } } }
            };
            StageTable table = StageTable.Create(waves, golem, stageCount: 10,
                monsterHpGrowth: 0.1f, monsterAttackGrowth: 0f, bossHpGrowth: 0.2f, baseClearGold: 100, clearGoldGrowth: 0f);

            StageDefinition stage3 = table.Build(3);

            Assert.AreEqual(3, stage3.Waves.Count, "일반 웨이브 2개 + 보스");
            Assert.AreEqual(3, stage3.Waves[0].Spawns.Count, "2 + ⌊0.5 × 2⌋");
            Assert.AreEqual(121f, stage3.Waves[0].Spawns[0].Stats.MaxHp, 0.01f);
            Assert.AreEqual(10f, stage3.Waves[0].Spawns[0].Stats.Attack, 0.01f);
            Assert.IsTrue(stage3.Waves[2].IsBossWave);
            Assert.AreEqual(1440f, stage3.Waves[2].Spawns[0].Stats.MaxHp, 0.01f);
            Assert.AreEqual(100, stage3.ClearGold);

            Assert.AreEqual(10, table.Build(99).StageNumber, "범위 밖 번호는 마지막 스테이지로");
        }

        [Test]
        public void RewardGold_FullOnClear_PartialOnDefeat()
        {
            var stage = new StageDefinition(1, new[] { Wave(1), Wave(1), Wave(1), Wave(1) }, clearGold: 200, defeatRewardRatio: 0.5f);

            Assert.AreEqual(200, stage.RewardGold(true, 4));
            Assert.AreEqual(50, stage.RewardGold(false, 2), "200 × 0.5 × 2/4");
            Assert.AreEqual(0, stage.RewardGold(false, 0));
        }

        // ───────── 웨이브 진행 ─────────

        private static readonly SpawnSpec StrongHero =
            new SpawnSpec("Hero", MakeStats(maxHp: 1000f, attack: 1000f, attackRange: 30f, moveSpeed: 0f));

        private static WaveDefinition Wave(int count, float hp = 10f, float attack = 0f, bool boss = false, float moveSpeed = 0f)
        {
            var spawns = new List<SpawnSpec>();
            for (int i = 0; i < count; i++)
            {
                spawns.Add(new SpawnSpec("Monster", MakeStats(maxHp: hp, attack: attack, moveSpeed: moveSpeed)));
            }
            return new WaveDefinition(spawns, boss);
        }

        private static void Run(StageBattle stage, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++) stage.Tick(Step);
        }

        [Test]
        public void ClearedWave_StartsNextWaveAfterBreak()
        {
            var definition = new StageDefinition(1, new[] { Wave(2), Wave(3) }, 100);
            var stage = new StageBattle(definition, new[] { StrongHero }, waveBreakDuration: 1f);
            var started = new List<int>();
            stage.WaveStarted += started.Add;

            stage.Start();
            Assert.AreEqual(0, stage.WaveIndex);
            Assert.AreEqual(2, stage.Battle.CountAlive(Team.Monster));

            // 영웅은 1초마다 한 마리씩 처치: 0.3초, 1.3초
            Run(stage, 1.5f);
            Assert.AreEqual(1, stage.WavesCleared);
            Assert.IsTrue(stage.IsInWaveBreak);
            Assert.IsFalse(stage.IsFinished, "웨이브 사이에는 전투가 끝나지 않는다");

            Run(stage, 1.0f);
            Assert.AreEqual(1, stage.WaveIndex);
            CollectionAssert.AreEqual(new[] { 0, 1 }, started);
        }

        [Test]
        public void ClearingLastWave_WinsStage()
        {
            var definition = new StageDefinition(1, new[] { Wave(1), Wave(1, boss: true) }, 100);
            var stage = new StageBattle(definition, new[] { StrongHero }, waveBreakDuration: 0.5f);
            stage.Start();

            Run(stage, 5f);

            Assert.IsTrue(stage.IsCleared);
            Assert.AreEqual(2, stage.WavesCleared);
            Assert.AreEqual(100, stage.RewardGold());
        }

        [Test]
        public void HeroesCarryHpAcrossWaves()
        {
            var tank = new SpawnSpec("Tank", MakeStats(maxHp: 1000f, attack: 5f, attackRange: 30f, moveSpeed: 0f));
            var definition = new StageDefinition(1, new[] { Wave(1, hp: 20f, attack: 0f), Wave(1, hp: 1000f, attack: 0f) }, 100);
            var stage = new StageBattle(definition, new[] { tank }, waveBreakDuration: 0.5f);
            stage.Start();
            BattleUnit hero = stage.Heroes[0];
            BattleUnit firstMonster = stage.Battle.Units[1];
            ((IBattleContext)stage.Battle).DealDamage(firstMonster, hero, 300f, null);

            Run(stage, 6f);

            Assert.AreEqual(1, stage.WaveIndex);
            Assert.AreSame(hero, stage.Heroes[0]);
            Assert.AreEqual(700f, hero.Hp, 0.001f, "다음 웨이브에서도 체력이 회복되지 않는다");
        }

        [Test]
        public void PartyWipe_LosesStage_WithPartialReward()
        {
            var weak = new SpawnSpec("Weak", MakeStats(maxHp: 10f, attack: 1000f, attackRange: 30f, moveSpeed: 0f));
            var definition = new StageDefinition(1, new[] { Wave(1), Wave(1, hp: 100000f, attack: 50f, moveSpeed: 5f), Wave(1) }, 300, 0.5f);
            var stage = new StageBattle(definition, new[] { weak }, waveBreakDuration: 0.5f);
            stage.Start();

            Run(stage, 10f);

            Assert.IsTrue(stage.IsFinished);
            Assert.IsFalse(stage.IsCleared);
            Assert.AreEqual(1, stage.WavesCleared);
            Assert.AreEqual(50, stage.RewardGold(), "300 × 0.5 × 1/3");
        }

        [Test]
        public void Heroes_AreArrangedByRow()
        {
            var front = new SpawnSpec("Front", MakeStats(moveSpeed: 0f), new UnitLoadout(FormationRow.Front));
            var back = new SpawnSpec("Back", MakeStats(moveSpeed: 0f), new UnitLoadout(FormationRow.Back));
            var stage = new StageBattle(new StageDefinition(1, new[] { Wave(1) }, 0), new[] { back, front });
            stage.Start();

            Assert.Greater(stage.Heroes[1].Position.z, stage.Heroes[0].Position.z, "앞줄이 적에 더 가깝다");
        }
    }
}
