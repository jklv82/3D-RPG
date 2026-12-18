using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquadLegends.Meta
{
    /// <summary>
    /// 플레이어 진행 상태 (골드, 스테이지 기록, 영웅 레벨, 가진 장비, 설정).
    /// 저장 형식(<see cref="SaveData"/>)을 감싸서, 값을 바꾸는 규칙(골드는 음수가 될 수 없다 등)을 한 곳에 모은다.
    /// </summary>
    public sealed class PlayerProgress
    {
        private readonly SaveData data;

        public PlayerProgress() : this(new SaveData()) { }

        public PlayerProgress(SaveData data)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            if (this.data.heroes == null) this.data.heroes = new List<HeroSaveData>();
            if (this.data.items == null) this.data.items = new List<EquipmentItem>();
            if (this.data.formation == null) this.data.formation = new List<FormationSaveData>();
            if (this.data.currentStage < 1) this.data.currentStage = 1;
            if (this.data.nextItemId < 1) this.data.nextItemId = 1;
        }

        /// <summary>저장할 원본. <see cref="SaveSystem"/>만 쓴다.</summary>
        internal SaveData Data => data;

        public int Gold => data.gold;
        public int HighestClearedStage => data.highestClearedStage;

        /// <summary>다음에 도전할 스테이지. 깬 스테이지 + 1까지만 고를 수 있다.</summary>
        public int CurrentStage => data.currentStage;

        public bool AutoUltimate
        {
            get => data.autoUltimate;
            set => data.autoUltimate = value;
        }

        public int BattleSpeedIndex
        {
            get => data.battleSpeedIndex;
            set => data.battleSpeedIndex = value;
        }

        public bool Muted
        {
            get => data.muted;
            set => data.muted = value;
        }

        public IReadOnlyList<EquipmentItem> Items => data.items;
        public IReadOnlyList<FormationSaveData> SavedFormation => data.formation;

        // ───── 골드 ─────

        public void AddGold(int amount)
        {
            if (amount > 0) data.gold += amount;
        }

        /// <returns>골드가 충분해서 썼으면 true</returns>
        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || data.gold < amount) return false;

            data.gold -= amount;
            return true;
        }

        // ───── 스테이지 ─────

        /// <returns>최고 기록을 갱신했으면 true</returns>
        public bool RecordClear(int stage)
        {
            if (stage <= data.highestClearedStage) return false;

            data.highestClearedStage = stage;
            return true;
        }

        public bool CanSelect(int stage, int stageCount) => stage >= 1 && stage <= MaxSelectable(stageCount);

        public void SelectStage(int stage, int stageCount)
        {
            data.currentStage = Mathf.Clamp(stage, 1, MaxSelectable(stageCount));
        }

        private int MaxSelectable(int stageCount) => Mathf.Max(1, Mathf.Min(stageCount, data.highestClearedStage + 1));

        // ───── 영웅 ─────

        /// <summary>영웅 기록. 처음 묻는 영웅이면 1레벨로 만든다.</summary>
        internal HeroSaveData Hero(string heroId)
        {
            for (int i = 0; i < data.heroes.Count; i++)
            {
                if (data.heroes[i].heroId == heroId) return data.heroes[i];
            }

            var hero = new HeroSaveData { heroId = heroId };
            data.heroes.Add(hero);
            return hero;
        }

        public int LevelOf(string heroId) => Mathf.Max(1, Hero(heroId).level);

        internal void SetLevel(string heroId, int level) => Hero(heroId).level = Mathf.Max(1, level);

        // ───── 장비 ─────

        public EquipmentItem FindItem(int itemId)
        {
            if (itemId <= 0) return null;

            for (int i = 0; i < data.items.Count; i++)
            {
                if (data.items[i].Id == itemId) return data.items[i];
            }
            return null;
        }

        /// <summary>새 장비에 붙일 id. 한 번 쓴 id는 다시 쓰지 않는다.</summary>
        internal int TakeNextItemId() => data.nextItemId++;

        internal void AddItem(EquipmentItem item) => data.items.Add(item);

        public int EquippedItemId(string heroId, EquipmentSlot slot)
        {
            HeroSaveData hero = Hero(heroId);
            return slot == EquipmentSlot.Weapon ? hero.weaponItemId : hero.armorItemId;
        }

        internal void SetEquipped(string heroId, EquipmentSlot slot, int itemId)
        {
            HeroSaveData hero = Hero(heroId);
            if (slot == EquipmentSlot.Weapon) hero.weaponItemId = itemId;
            else hero.armorItemId = itemId;
        }

        /// <summary>이 장비를 낀 영웅 id (아무도 안 꼈으면 null).</summary>
        public string OwnerOf(int itemId)
        {
            for (int i = 0; i < data.heroes.Count; i++)
            {
                HeroSaveData hero = data.heroes[i];
                if (hero.weaponItemId == itemId || hero.armorItemId == itemId) return hero.heroId;
            }
            return null;
        }

        // ───── 편성·시각 ─────

        public void SaveFormation(List<FormationSaveData> entries) => data.formation = entries ?? new List<FormationSaveData>();

        public DateTime LastSeenUtc => new DateTime(data.lastSeenUtcTicks, DateTimeKind.Utc);
        public bool HasLastSeen => data.lastSeenUtcTicks > 0;

        public void MarkSeen(DateTime nowUtc)
        {
            data.lastSeenUtcTicks = nowUtc.Ticks;
            if (data.firstPlayUtcTicks <= 0) data.firstPlayUtcTicks = nowUtc.Ticks;
        }

        public DateTime FirstPlayUtc => new DateTime(data.firstPlayUtcTicks, DateTimeKind.Utc);

        /// <returns>처음 레벨업이면 true (분석 이벤트를 한 번만 남기기 위해)</returns>
        internal bool MarkFirstLevelUp()
        {
            if (data.firstLevelUpLogged) return false;

            data.firstLevelUpLogged = true;
            return true;
        }

        // ───── 방치 보상 ─────

        public int PendingIdleGold => data.pendingIdleGold;
        public float PendingIdleMinutes => data.pendingIdleMinutes;

        /// <summary>계산한 방치 보상을 받을 대기열에 더한다 (여러 번 껐다 켜도 합쳐진다).</summary>
        public void AddPendingIdleReward(in IdleRewardResult reward)
        {
            if (reward.Gold <= 0) return;

            data.pendingIdleGold += reward.Gold;
            data.pendingIdleMinutes += reward.Minutes;
        }

        /// <returns>받은 골드</returns>
        public int ClaimIdleReward()
        {
            int gold = data.pendingIdleGold;
            AddGold(gold);
            data.pendingIdleGold = 0;
            data.pendingIdleMinutes = 0f;
            return gold;
        }
    }
}
