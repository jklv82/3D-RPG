using System;
using SquadLegends.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>
    /// 전투 HUD 하단의 영웅 초상화. 체력·궁극기 게이지를 보여주고, 게이지가 차면 테두리가 빛나며 탭으로 궁극기를 쓴다.
    /// 이 탭이 플레이어의 유일한 실시간 조작이므로, "지금 누를 수 있다"가 한눈에 보여야 한다.
    /// </summary>
    public sealed class HeroPortrait : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image readyGlow;
        [SerializeField] private Text nameText;
        [SerializeField] private Text stateText;
        [SerializeField] private UIBar hpBar;
        [SerializeField] private UIBar gaugeBar;
        [SerializeField] private Color aliveColor = new Color(0.15f, 0.17f, 0.22f, 0.9f);
        [SerializeField] private Color deadColor = new Color(0.08f, 0.08f, 0.08f, 0.9f);
        [SerializeField, Min(0f)] private float glowPulseSpeed = 6f;

        private BattleUnit unit;
        private Action onTap;

        private void Awake()
        {
            button.onClick.AddListener(() => onTap?.Invoke());
        }

        public void Bind(BattleUnit hero, Action tap)
        {
            unit = hero;
            onTap = tap;
            nameText.text = hero.Name;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Unbind()
        {
            unit = null;
            onTap = null;
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (unit == null) return;

            hpBar.SetRatio(unit.HpRatio);
            gaugeBar.SetRatio(unit.UltimateGaugeRatio);

            bool ready = unit.IsAlive && unit.IsUltimateReady && !unit.IsStunned;
            button.interactable = ready;
            background.color = unit.IsAlive ? aliveColor : deadColor;

            readyGlow.enabled = ready;
            if (ready)
            {
                Color glow = readyGlow.color;
                glow.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * glowPulseSpeed);
                readyGlow.color = glow;
            }

            if (!unit.IsAlive) stateText.text = "전투 불능";
            else if (unit.IsStunned) stateText.text = "기절";
            else if (ready) stateText.text = unit.AutoUltimate ? "궁극기 자동" : $"탭! {unit.Ultimate.DisplayName}";
            else stateText.text = "";
        }
    }
}
