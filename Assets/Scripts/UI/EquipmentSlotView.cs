using System;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>성장 화면의 장비 칸 하나 (무기 또는 방어구): 이름·수치, 강화, 교체.</summary>
    public sealed class EquipmentSlotView : MonoBehaviour
    {
        [SerializeField] private string emptyLabel = "무기 없음";
        [SerializeField] private Text nameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Button enhanceButton;
        [SerializeField] private Text enhanceText;
        [SerializeField] private Button changeButton;

        private Action onEnhance;
        private Action onChange;

        private void Awake()
        {
            enhanceButton.onClick.AddListener(() => onEnhance?.Invoke());
            changeButton.onClick.AddListener(() => onChange?.Invoke());
        }

        /// <param name="emptyHint">빈 칸일 때 보여줄 안내 (무엇을 하면 되는지)</param>
        public void Show(HeroGrowth growth, EquipmentItem item, string emptyHint, int gold, Action enhance, Action change)
        {
            onEnhance = enhance;
            onChange = change;

            if (item == null)
            {
                nameText.text = emptyLabel;
                nameText.color = Color.gray;
                descriptionText.text = emptyHint;
                enhanceButton.gameObject.SetActive(false);
                return;
            }

            EquipmentTable table = growth.Equipment;
            nameText.text = $"[{table.Grade(item.Grade).label}] {table.NameOf(item)}";
            nameText.color = table.Grade(item.Grade).color;
            descriptionText.text = table.Describe(item);

            int cost = growth.EnhanceCost(item);
            enhanceButton.gameObject.SetActive(true);
            enhanceButton.interactable = cost >= 0 && gold >= cost;
            enhanceText.text = cost < 0 ? "최대 강화" : $"강화  {cost:N0}";
        }
    }
}
