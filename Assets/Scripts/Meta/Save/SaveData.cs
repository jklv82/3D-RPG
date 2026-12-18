using System;
using System.Collections.Generic;
using SquadLegends.Battle;

namespace SquadLegends.Meta
{
    /// <summary>
    /// 저장 파일 형식 (JsonUtility). 게임 코드는 이 클래스를 직접 만지지 않고 <see cref="PlayerProgress"/>를 거친다.
    /// 필드를 바꾸면 <see cref="SaveSystem.CurrentVersion"/>을 올리고 <see cref="SaveSystem"/>에 이전 처리를 넣는다.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version;

        public int gold;
        public int highestClearedStage;
        public int currentStage = 1;
        public bool autoUltimate;
        public int battleSpeedIndex;
        public bool muted;

        public List<HeroSaveData> heroes = new List<HeroSaveData>();
        public List<EquipmentItem> items = new List<EquipmentItem>();
        public int nextItemId = 1;
        public List<FormationSaveData> formation = new List<FormationSaveData>();

        /// <summary>DateTime.UtcNow.Ticks. 방치 보상 계산용</summary>
        public long lastSeenUtcTicks;
        /// <summary>처음 실행한 시각. "첫 레벨업까지 걸린 시간" 지표용</summary>
        public long firstPlayUtcTicks;
        public bool firstLevelUpLogged;
        /// <summary>계산했지만 아직 받지 않은 방치 보상 (받기 전에 앱이 꺼져도 잃지 않게 저장)</summary>
        public int pendingIdleGold;
        public float pendingIdleMinutes;
    }

    [Serializable]
    public sealed class HeroSaveData
    {
        public string heroId;
        public int level = 1;
        /// <summary>장착한 장비 id (0 = 없음)</summary>
        public int weaponItemId;
        public int armorItemId;
    }

    [Serializable]
    public sealed class FormationSaveData
    {
        public string heroId;
        public FormationRow row;
    }
}
