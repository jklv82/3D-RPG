using System;
using System.Collections.Generic;
using SquadLegends.Battle;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>
    /// 장비 고르기 목록. 한 슬롯(무기/방어구)의 장비를 강한 순으로 보여주고, 누르면 장착한다.
    /// 행은 비활성 템플릿을 복제해 쓰고, 다시 열 때는 만든 행을 재사용한다.
    /// </summary>
    public sealed class InventoryPanel : MonoBehaviour
    {
        [SerializeField] private Text titleText;
        [SerializeField] private RectTransform content;
        [SerializeField] private InventoryRow rowTemplate;
        [SerializeField] private Text emptyText;
        [SerializeField] private Button closeButton;

        private readonly List<InventoryRow> rows = new List<InventoryRow>();
        private readonly List<EquipmentItem> sorted = new List<EquipmentItem>();

        private void Awake()
        {
            rowTemplate.gameObject.SetActive(false);
            closeButton.onClick.AddListener(Hide);
        }

        public void Show(HeroGrowth growth, PlayerProgress progress, GameConfig config, UnitData hero, EquipmentSlot slot,
            Action<EquipmentItem> equip)
        {
            EquipmentTable table = growth.Equipment;
            titleText.text = $"{hero.DisplayName}의 {table.Slot(slot).label} 고르기";

            sorted.Clear();
            for (int i = 0; i < progress.Items.Count; i++)
            {
                if (progress.Items[i].Slot == slot) sorted.Add(progress.Items[i]);
            }
            sorted.Sort((a, b) => table.MainValue(b).CompareTo(table.MainValue(a)));

            EquipmentItem current = growth.EquippedItem(hero, slot);
            for (int i = 0; i < sorted.Count; i++)
            {
                InventoryRow row = RowAt(i);
                EquipmentItem item = sorted[i];
                UnitData owner = config.FindHero(progress.OwnerOf(item.Id));
                row.Show(table, item, owner, item == current, () => equip(item));
            }
            for (int i = sorted.Count; i < rows.Count; i++) rows[i].gameObject.SetActive(false);

            emptyText.gameObject.SetActive(sorted.Count == 0);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        private InventoryRow RowAt(int index)
        {
            while (rows.Count <= index)
            {
                InventoryRow row = Instantiate(rowTemplate, content);
                row.name = $"Row{rows.Count}";
                rows.Add(row);
            }
            return rows[index];
        }
    }
}
