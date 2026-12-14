using System;
using SquadLegends.Battle;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>편성: 영웅 카드를 눌러 파티에 넣고 빼며, 넣은 영웅은 앞줄·뒷줄을 바꿀 수 있다.</summary>
    public sealed class FormationScreen : MonoBehaviour
    {
        [SerializeField] private Text titleText;
        [SerializeField] private HeroCard[] cards = Array.Empty<HeroCard>();
        [SerializeField] private Text powerText;
        [SerializeField] private Text hintText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button backButton;

        private Formation formation;
        private HeroGrowth growth;
        private Action onStart;
        private Action onBack;

        private void Awake()
        {
            startButton.onClick.AddListener(() => onStart?.Invoke());
            backButton.onClick.AddListener(() => onBack?.Invoke());
        }

        public void Show(GameConfig config, HeroGrowth heroGrowth, Formation target, int stageNumber, Action start, Action back)
        {
            formation = target;
            growth = heroGrowth;
            onStart = start;
            onBack = back;
            titleText.text = $"편성 · 스테이지 {stageNumber}";

            UnitData[] roster = config.HeroRoster;
            for (int i = 0; i < cards.Length; i++)
            {
                bool used = i < roster.Length && roster[i] != null;
                cards[i].gameObject.SetActive(used);
                if (!used) continue;

                UnitData hero = roster[i];
                cards[i].Bind(hero, growth.LevelOf(hero), growth.StatsOf(hero),
                    () => { formation.Toggle(hero); Refresh(); },
                    () => { formation.ToggleRow(hero); Refresh(); });
            }

            Refresh();
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        private void Refresh()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                UnitData hero = cards[i].Hero;
                if (hero == null || !cards[i].gameObject.activeSelf) continue;

                cards[i].Refresh(formation.Contains(hero), formation.RowOf(hero), formation.IndexOf(hero));
            }

            powerText.text = $"전투력 {formation.TotalPower(growth.StatsOf):N0}";
            hintText.text = formation.IsFull
                ? "앞줄은 적과 먼저 부딪히고, 뒷줄은 뒤에서 공격합니다"
                : $"영웅을 {formation.MaxSize}명 골라 주세요 ({formation.Count}/{formation.MaxSize})";
            startButton.interactable = formation.IsFull;
        }
    }
}
