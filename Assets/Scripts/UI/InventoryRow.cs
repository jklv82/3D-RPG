using System;
using SquadLegends.Battle;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    public sealed class InventoryRow : MonoBehaviour
    {
        [SerializeField] private Text nameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text ownerText;
        [SerializeField] private Button equipButton;
        [SerializeField] private Text equipText;

        private Action onEquip;

        private void Awake()
        {
            equipButton.onClick.AddListener(() => onEquip?.Invoke());
        }

        public void Show(EquipmentTable table, EquipmentItem item, UnitData owner, bool equippedByThisHero, Action equip)
        {
            onEquip = equip;
            nameText.text = $"[{table.Grade(item.Grade).label}] {table.NameOf(item)}";
            nameText.color = table.Grade(item.Grade).color;
            descriptionText.text = $"{table.Describe(item)} · {item.ItemLevel}스테이지";
            ownerText.text = owner != null ? $"{owner.DisplayName} 착용 중" : "";
            equipButton.interactable = !equippedByThisHero;
            equipText.text = equippedByThisHero ? "착용 중" : "장착";
            gameObject.SetActive(true);
        }
    }
}
