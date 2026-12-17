using System;
using SquadLegends.Battle;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>성장 화면이 GameFlow에 요청하는 동작. 골드 차감·저장·분석 이벤트는 요청을 받은 쪽이 한다.</summary>
    public interface IGrowthCommands
    {
        bool LevelUp(UnitData hero);
        bool Enhance(EquipmentItem item);
        void Equip(UnitData hero, EquipmentItem item);
    }

    /// <summary>
    /// 영웅 성장: 영웅 탭 → 레벨업(능력치 변화 미리보기), 무기·방어구 장착·강화.
    /// 표시는 매번 <see cref="HeroGrowth"/>에서 다시 읽는다 (화면이 수치를 따로 들고 있지 않는다).
    /// </summary>
    public sealed class GrowthScreen : MonoBehaviour
    {
        [SerializeField] private Text goldText;
        [SerializeField] private Button[] heroTabs = Array.Empty<Button>();
        [SerializeField] private Text[] heroTabLabels = Array.Empty<Text>();
        [SerializeField] private Text heroNameText;
        [SerializeField] private Text statText;
        [SerializeField] private Button levelUpButton;
        [SerializeField] private Text levelUpText;
        [SerializeField] private EquipmentSlotView weaponSlot;
        [SerializeField] private EquipmentSlotView armorSlot;
        [SerializeField] private InventoryPanel inventory;
        [SerializeField] private Button backButton;
        [SerializeField] private Color tabNormal = new Color(0.25f, 0.27f, 0.33f);
        [SerializeField] private Color tabSelected = new Color(0.22f, 0.45f, 0.85f);

        private GameConfig config;
        private HeroGrowth growth;
        private PlayerProgress progress;
        private IGrowthCommands commands;
        private Action onBack;
        private int selected;

        private UnitData SelectedHero => config.HeroRoster[selected];

        private void Awake()
        {
            for (int i = 0; i < heroTabs.Length; i++)
            {
                int index = i;
                heroTabs[i].onClick.AddListener(() => Select(index));
            }

            levelUpButton.onClick.AddListener(() =>
            {
                long goldBefore = progress.Gold;
                if (!commands.LevelUp(SelectedHero)) return;

                Refresh();
                PlayGain(goldBefore, heroNameText, 0.35f);
                UIPunch.Punch(statText, 0.08f);
                UIPunch.Punch(levelUpButton, 0.12f);
            });
            backButton.onClick.AddListener(() => onBack?.Invoke());
        }

        public void Show(GameConfig gameConfig, HeroGrowth heroGrowth, PlayerProgress playerProgress, IGrowthCommands growthCommands,
            Action back)
        {
            config = gameConfig;
            growth = heroGrowth;
            progress = playerProgress;
            commands = growthCommands;
            onBack = back;

            for (int i = 0; i < heroTabs.Length; i++)
            {
                bool used = i < config.HeroRoster.Length && config.HeroRoster[i] != null;
                heroTabs[i].gameObject.SetActive(used);
                if (used) heroTabLabels[i].text = config.HeroRoster[i].DisplayName;
            }

            selected = Mathf.Clamp(selected, 0, config.HeroRoster.Length - 1);
            inventory.Hide();
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            inventory.Hide();
            gameObject.SetActive(false);
        }

        private void Select(int index)
        {
            selected = index;
            inventory.Hide();
            Refresh();
        }

        private void Refresh()
        {
            UnitData hero = SelectedHero;
            int level = growth.LevelOf(hero);
            int cost = growth.LevelUpCost(hero);

            goldText.text = $"골드 {progress.Gold:N0}";
            for (int i = 0; i < heroTabs.Length; i++)
            {
                heroTabs[i].targetGraphic.color = i == selected ? tabSelected : tabNormal;
            }

            heroNameText.text = $"{hero.DisplayName}  Lv.{level}";
            statText.text = DescribeStats(hero, level, cost >= 0);

            levelUpButton.interactable = growth.CanLevelUp(hero);
            levelUpText.text = cost < 0 ? "최대 레벨" : $"레벨업  {cost:N0} 골드";

            weaponSlot.Show(growth, growth.EquippedItem(hero, EquipmentSlot.Weapon), EmptyHint(EquipmentSlot.Weapon), progress.Gold,
                () => Enhance(hero, EquipmentSlot.Weapon, weaponSlot),
                () => OpenInventory(EquipmentSlot.Weapon));
            armorSlot.Show(growth, growth.EquippedItem(hero, EquipmentSlot.Armor), EmptyHint(EquipmentSlot.Armor), progress.Gold,
                () => Enhance(hero, EquipmentSlot.Armor, armorSlot),
                () => OpenInventory(EquipmentSlot.Armor));
        }

        /// <summary>빈 장비 칸의 안내: 남는 장비가 있으면 장착, 다른 영웅이 다 끼고 있으면 옮기기, 하나도 없으면 얻는 법.</summary>
        private string EmptyHint(EquipmentSlot slot)
        {
            bool owned = false;
            for (int i = 0; i < progress.Items.Count; i++)
            {
                EquipmentItem item = progress.Items[i];
                if (item.Slot != slot) continue;

                if (string.IsNullOrEmpty(progress.OwnerOf(item.Id))) return "교체를 눌러 장비를 장착하세요";
                owned = true;
            }
            return owned ? "교체를 눌러 다른 영웅의 장비를 옮길 수 있어요" : "스테이지를 깨면 장비를 얻을 수 있어요";
        }

        private void Enhance(UnitData hero, EquipmentSlot slot, EquipmentSlotView view)
        {
            long goldBefore = progress.Gold;
            if (!commands.Enhance(growth.EquippedItem(hero, slot))) return;

            Refresh();
            PlayGain(goldBefore, view, 0.18f);
            UIPunch.Punch(statText, 0.08f);
        }

        /// <summary>성장 성공 손맛: 바뀐 곳이 튀고, 골드는 줄어드는 숫자로 굴러간다.</summary>
        private void PlayGain(long goldBefore, Component changed, float strength)
        {
            UIPunch.Punch(changed, strength);
            UIPunch.CountTo(goldText, goldBefore, progress.Gold, "골드 {0:N0}");
        }

        /// <summary>현재 수치와, 다음 레벨이 있으면 "→ 다음" 미리보기.</summary>
        private string DescribeStats(UnitData hero, int level, bool hasNext)
        {
            UnitStats now = growth.StatsAt(hero, level);
            if (!hasNext)
            {
                return $"체력 {now.MaxHp:N0}\n공격력 {now.Attack:N0}\n방어력 {now.Defense:N0}\n" +
                       $"공격 간격 {now.AttackInterval:0.00}초 · 치명타 {now.CritChance * 100f:0}%\n전투력 {CombatPower.Of(now):N0}";
            }

            UnitStats next = growth.StatsAt(hero, level + 1);
            return $"체력 {now.MaxHp:N0} → <color=#7CFC7C>{next.MaxHp:N0}</color>\n" +
                   $"공격력 {now.Attack:N0} → <color=#7CFC7C>{next.Attack:N0}</color>\n" +
                   $"방어력 {now.Defense:N0} → <color=#7CFC7C>{next.Defense:N0}</color>\n" +
                   $"공격 간격 {now.AttackInterval:0.00}초 · 치명타 {now.CritChance * 100f:0}%\n" +
                   $"전투력 {CombatPower.Of(now):N0} → <color=#7CFC7C>{CombatPower.Of(next):N0}</color>";
        }

        private void OpenInventory(EquipmentSlot slot)
        {
            UnitData hero = SelectedHero;
            inventory.Show(growth, progress, config, hero, slot, item =>
            {
                commands.Equip(hero, item);
                inventory.Hide();
                Refresh();
            });
        }
    }
}
