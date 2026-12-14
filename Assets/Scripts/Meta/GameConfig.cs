using System;
using SquadLegends.Battle;
using SquadLegends.Battle.Stages;
using UnityEngine;

namespace SquadLegends.Meta
{
    /// <summary>게임 전체 설정: 영웅 목록, 스테이지 표, 파티 규칙, 진행 속도.</summary>
    [CreateAssetMenu(menuName = "Squad Legends/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private UnitData[] heroRoster = Array.Empty<UnitData>();
        [SerializeField] private StageTable stageTable;
        [SerializeField, Min(1)] private int partySize = 3;

        [Header("전투 진행")]
        [Tooltip("웨이브를 깬 뒤 다음 웨이브까지 쉬는 시간 (초)")]
        [SerializeField, Min(0f)] private float waveBreakDuration = 1.5f;
        [Tooltip("배속 버튼이 순서대로 돌아가는 값")]
        [SerializeField] private float[] battleSpeeds = { 1f, 2f };
        [Tooltip("전투가 끝난 뒤 결과 화면까지 기다리는 시간 (마지막 일격을 보여주기 위해)")]
        [SerializeField, Min(0f)] private float resultDelay = 1.5f;

        [Header("성장")]
        [SerializeField] private HeroLevelRules levelRules = new HeroLevelRules();
        [SerializeField] private EquipmentTable equipmentTable;
        [SerializeField] private IdleRewardRules idleReward = new IdleRewardRules();

        public HeroLevelRules LevelRules => levelRules;
        public EquipmentTable EquipmentTable => equipmentTable;
        public IdleRewardRules IdleReward => idleReward;

        public UnitData[] HeroRoster => heroRoster;
        public StageTable StageTable => stageTable;
        public int PartySize => partySize;
        public float WaveBreakDuration => waveBreakDuration;
        public float[] BattleSpeeds => battleSpeeds;
        public float ResultDelay => resultDelay;

        public UnitData FindHero(string heroId)
        {
            for (int i = 0; i < heroRoster.Length; i++)
            {
                if (heroRoster[i] != null && heroRoster[i].Id == heroId) return heroRoster[i];
            }
            return null;
        }

        /// <summary>테스트·시뮬레이터용.</summary>
        internal static GameConfig Create(UnitData[] heroes, StageTable stageTable, EquipmentTable equipmentTable,
            HeroLevelRules levelRules = null, IdleRewardRules idleReward = null, int partySize = 3)
        {
            var config = CreateInstance<GameConfig>();
            config.heroRoster = heroes;
            config.stageTable = stageTable;
            config.equipmentTable = equipmentTable;
            config.levelRules = levelRules ?? new HeroLevelRules();
            config.idleReward = idleReward ?? new IdleRewardRules();
            config.partySize = partySize;
            return config;
        }
    }
}
