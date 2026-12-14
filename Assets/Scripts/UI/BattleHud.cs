using System;
using SquadLegends.Battle;
using SquadLegends.Battle.Stages;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>
    /// 전투 HUD: 웨이브 진행, 웨이브·보스 등장 배너, 보스 체력, 영웅 초상화(궁극기 탭), 배속, 자동 궁극기.
    /// 값은 매 프레임 전투에서 읽기만 하고, 버튼 입력은 콜백으로 GameFlow에 넘긴다 (HUD는 전투를 직접 조작하지 않는다).
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        [SerializeField] private Text waveText;
        [SerializeField] private Text bannerText;
        [SerializeField] private Button speedButton;
        [SerializeField] private Text speedText;
        [SerializeField] private Button autoButton;
        [SerializeField] private Text autoText;
        [SerializeField] private HeroPortrait[] portraits = Array.Empty<HeroPortrait>();

        [Header("보스")]
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private Text bossNameText;
        [SerializeField] private UIBar bossHpBar;

        [Header("연출")]
        [SerializeField, Min(0.1f)] private float bannerDuration = 1.6f;

        private StageBattle stage;
        private Action<int> onUltimate;
        private Action onSpeed;
        private Action onAuto;
        private float bannerTimer;

        private void Awake()
        {
            speedButton.onClick.AddListener(() => onSpeed?.Invoke());
            autoButton.onClick.AddListener(() => onAuto?.Invoke());
        }

        /// <summary>전투 시작 전에 부른다 (첫 웨이브 배너를 받기 위해).</summary>
        public void Bind(StageBattle target, Action<int> ultimate, Action speed, Action auto)
        {
            Unbind();

            stage = target;
            onUltimate = ultimate;
            onSpeed = speed;
            onAuto = auto;
            stage.WaveStarted += HandleWaveStarted;

            bossPanel.SetActive(false);
            bannerText.text = "";
            for (int i = 0; i < portraits.Length; i++) portraits[i].Unbind();
            gameObject.SetActive(true);
        }

        /// <summary>전투가 시작되어 영웅이 생긴 뒤에 부른다.</summary>
        public void BindHeroes()
        {
            for (int i = 0; i < portraits.Length; i++)
            {
                if (i >= stage.Heroes.Count) continue;

                int index = i;
                portraits[i].Bind(stage.Heroes[i], () => onUltimate?.Invoke(index));
            }
        }

        public void SetSpeed(float speed) => speedText.text = $"{speed:0.#}×";

        public void SetAuto(bool auto) => autoText.text = auto ? "자동 궁극기 ON" : "자동 궁극기 OFF";

        public void Hide()
        {
            Unbind();
            gameObject.SetActive(false);
        }

        private void Unbind()
        {
            if (stage != null) stage.WaveStarted -= HandleWaveStarted;
            stage = null;
        }

        private void HandleWaveStarted(int index)
        {
            bannerText.text = stage.IsBossWave ? "보스 등장!" : $"웨이브 {index + 1}";
            bannerTimer = bannerDuration;
        }

        private void LateUpdate()
        {
            if (stage == null) return;

            waveText.text = stage.IsBossWave
                ? $"보스 웨이브 · 스테이지 {stage.Stage.StageNumber}"
                : $"웨이브 {Mathf.Max(1, stage.WaveIndex + 1)} / {stage.WaveCount} · 스테이지 {stage.Stage.StageNumber}";

            for (int i = 0; i < portraits.Length; i++) portraits[i].Refresh();

            RefreshBoss();
            RefreshBanner();
        }

        private void RefreshBoss()
        {
            BattleUnit boss = stage.Boss;
            bool show = boss != null && boss.IsAlive;
            if (bossPanel.activeSelf != show) bossPanel.SetActive(show);
            if (!show) return;

            bossHpBar.SetRatio(boss.HpRatio);
            bossNameText.text = boss.IsEnraged ? $"{boss.Name} (분노!)" : boss.Name;
        }

        private void RefreshBanner()
        {
            if (bannerTimer <= 0f) return;

            bannerTimer -= Time.unscaledDeltaTime;
            Color color = bannerText.color;
            color.a = Mathf.Clamp01(bannerTimer / (bannerDuration * 0.4f));
            bannerText.color = color;
            if (bannerTimer <= 0f) bannerText.text = "";
        }
    }
}
