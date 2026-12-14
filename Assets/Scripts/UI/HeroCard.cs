using System;
using SquadLegends.Battle;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>편성 화면의 영웅 카드 하나.</summary>
    public sealed class HeroCard : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Button selectButton;
        [SerializeField] private Text orderText;
        [SerializeField] private Text nameText;
        [SerializeField] private Text roleText;
        [SerializeField] private Text statText;
        [SerializeField] private Button rowButton;
        [SerializeField] private Text rowText;
        [SerializeField] private Color normalColor = new Color(0.18f, 0.2f, 0.26f, 0.95f);
        [SerializeField] private Color selectedColor = new Color(0.2f, 0.42f, 0.7f, 0.95f);

        private Action onSelect;
        private Action onToggleRow;

        public UnitData Hero { get; private set; }

        private void Awake()
        {
            selectButton.onClick.AddListener(() => onSelect?.Invoke());
            rowButton.onClick.AddListener(() => onToggleRow?.Invoke());
        }

        /// <param name="stats">성장(레벨·장비)을 반영한 수치</param>
        public void Bind(UnitData hero, int level, in UnitStats stats, Action select, Action toggleRow)
        {
            Hero = hero;
            onSelect = select;
            onToggleRow = toggleRow;

            nameText.text = $"{hero.DisplayName}  <size=34>Lv.{level}</size>";
            roleText.text = hero.Role;
            statText.text = $"체력 {stats.MaxHp:0}  공격 {stats.Attack:0}  사거리 {stats.AttackRange:0.#}  전투력 {CombatPower.Of(stats):N0}";
        }

        /// <param name="order">편성 순서 (빠져 있으면 -1)</param>
        public void Refresh(bool selected, FormationRow row, int order)
        {
            background.color = selected ? selectedColor : normalColor;
            orderText.text = selected ? (order + 1).ToString() : "";
            rowButton.gameObject.SetActive(selected);
            rowText.text = row == FormationRow.Front ? "앞줄" : "뒷줄";
        }
    }
}
