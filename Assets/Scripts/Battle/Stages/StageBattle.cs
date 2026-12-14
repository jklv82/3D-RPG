using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquadLegends.Battle.Stages
{
    /// <summary>
    /// 스테이지 하나(웨이브 여러 개 + 보스)를 진행한다. <see cref="BattleManager"/>를 감싸서
    /// 웨이브 클리어 → 짧은 휴식 → 다음 웨이브 생성을 반복하고, 마지막 웨이브를 깨면 승리로 끝낸다.
    /// 영웅은 웨이브 사이에 체력·게이지·버프를 그대로 들고 간다.
    /// MonoBehaviour가 아니라서 화면 없이 테스트·시뮬레이션할 수 있다.
    /// </summary>
    public sealed class StageBattle
    {
        private readonly StageDefinition stage;
        private readonly IReadOnlyList<SpawnSpec> party;
        private readonly float waveBreakDuration;
        private readonly List<BattleUnit> heroes = new List<BattleUnit>(3);
        private float breakTimer;

        public BattleManager Battle { get; }
        public StageDefinition Stage => stage;
        public IReadOnlyList<BattleUnit> Heroes => heroes;

        /// <summary>진행 중인 웨이브 (0부터). 시작 전이면 -1.</summary>
        public int WaveIndex { get; private set; } = -1;
        public int WaveCount => stage.Waves.Count;
        public int WavesCleared { get; private set; }
        public bool IsBossWave => WaveIndex >= 0 && stage.Waves[WaveIndex].IsBossWave;
        public bool IsInWaveBreak => breakTimer > 0f;
        public BattleUnit Boss { get; private set; }

        public bool IsStarted => WaveIndex >= 0;
        public bool IsFinished => Battle.IsFinished;
        public bool IsCleared => Battle.IsFinished && Battle.Winner == Team.Hero;
        public float ElapsedTime => Battle.ElapsedTime;

        public event Action<int> WaveStarted;
        public event Action<int> WaveCleared;

        /// <param name="party">영웅들. 앞줄·뒷줄은 각 <see cref="SpawnSpec.Loadout"/>의 Row를 따른다.</param>
        public StageBattle(StageDefinition stage, IReadOnlyList<SpawnSpec> party, int randomSeed = 0, float waveBreakDuration = 1.5f)
        {
            this.stage = stage;
            this.party = party;
            this.waveBreakDuration = waveBreakDuration;
            Battle = new BattleManager(randomSeed) { EndWhenMonstersDefeated = false };
        }

        /// <summary>
        /// 영웅을 배치하고 첫 웨이브를 연다. 생성자와 분리해 두어서,
        /// 화면 쪽이 <see cref="Battle"/>의 이벤트를 먼저 구독한 뒤 영웅 생성 이벤트를 받을 수 있다.
        /// </summary>
        public void Start()
        {
            if (IsStarted) return;

            SpawnParty();
            StartWave(0);
        }

        public void Tick(float deltaTime)
        {
            if (!IsStarted || IsFinished) return;

            Battle.Tick(deltaTime);
            if (IsFinished) return;

            if (breakTimer > 0f)
            {
                breakTimer -= deltaTime;
                if (breakTimer <= BattleRules.TimeEpsilon)
                {
                    breakTimer = 0f;
                    StartWave(WaveIndex + 1);
                }
                return;
            }

            if (Battle.CountAlive(Team.Monster) > 0) return;

            WavesCleared++;
            WaveCleared?.Invoke(WaveIndex);

            if (WaveIndex >= WaveCount - 1) Battle.Finish(Team.Hero);
            else breakTimer = Mathf.Max(BattleRules.TimeEpsilon * 2f, waveBreakDuration);
        }

        public int RewardGold() => stage.RewardGold(IsCleared, WavesCleared);

        private void SpawnParty()
        {
            int frontCount = 0;
            int backCount = 0;
            for (int i = 0; i < party.Count; i++)
            {
                if (party[i].Loadout.Row == FormationRow.Front) frontCount++;
                else backCount++;
            }

            int frontIndex = 0;
            int backIndex = 0;
            for (int i = 0; i < party.Count; i++)
            {
                SpawnSpec spec = party[i];
                bool front = spec.Loadout.Row == FormationRow.Front;
                Vector3 position = front
                    ? FormationLayout.HeroPosition(FormationRow.Front, frontIndex++, frontCount)
                    : FormationLayout.HeroPosition(FormationRow.Back, backIndex++, backCount);

                heroes.Add(Battle.Spawn(spec, Team.Hero, position));
            }
        }

        private void StartWave(int index)
        {
            WaveIndex = index;
            WaveDefinition wave = stage.Waves[index];
            GetPartyFront(out float frontZ, out float centerX);

            for (int i = 0; i < wave.Spawns.Count; i++)
            {
                Vector3 position = wave.IsBossWave
                    ? FormationLayout.BossPosition(frontZ, centerX)
                    : FormationLayout.MonsterPosition(i, wave.Spawns.Count, frontZ, centerX);

                BattleUnit monster = Battle.Spawn(wave.Spawns[i], Team.Monster, position);
                if (monster.IsBoss) Boss = monster;
            }

            WaveStarted?.Invoke(index);
        }

        /// <summary>살아 있는 영웅 중 가장 앞선 Z와 평균 X. 웨이브는 이 기준으로 나타난다.</summary>
        private void GetPartyFront(out float frontZ, out float centerX)
        {
            frontZ = FormationLayout.HeroFrontZ;
            centerX = 0f;
            int alive = 0;
            float maxZ = float.MinValue;

            for (int i = 0; i < heroes.Count; i++)
            {
                if (!heroes[i].IsAlive) continue;

                alive++;
                centerX += heroes[i].Position.x;
                maxZ = Mathf.Max(maxZ, heroes[i].Position.z);
            }

            if (alive == 0) return;

            frontZ = maxZ;
            centerX /= alive;
        }
    }
}
