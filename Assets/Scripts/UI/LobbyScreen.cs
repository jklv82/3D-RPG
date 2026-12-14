using System;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>로비: 도전할 스테이지 고르기, 골드·최고 기록 확인, 편성으로 이동.</summary>
    public sealed class LobbyScreen : MonoBehaviour
    {
        [SerializeField] private Text stageText;
        [SerializeField] private Text goldText;
        [SerializeField] private Text progressText;
        [SerializeField] private Button previousStageButton;
        [SerializeField] private Button nextStageButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button growthButton;
        [SerializeField] private IdleRewardPopup idleRewardPopup;

        private Action onStart;
        private Action onGrowth;
        private Action<int> onChangeStage;

        public IdleRewardPopup IdleRewardPopup => idleRewardPopup;

        private void Awake()
        {
            startButton.onClick.AddListener(() => onStart?.Invoke());
            growthButton.onClick.AddListener(() => onGrowth?.Invoke());
            previousStageButton.onClick.AddListener(() => onChangeStage?.Invoke(-1));
            nextStageButton.onClick.AddListener(() => onChangeStage?.Invoke(1));
        }

        /// <param name="changeStage">스테이지 증감(-1/+1) 요청</param>
        public void Show(PlayerProgress progress, int stageCount, Action start, Action growth, Action<int> changeStage)
        {
            onStart = start;
            onGrowth = growth;
            idleRewardPopup.Hide();
            onChangeStage = changeStage;
            Refresh(progress, stageCount);
            gameObject.SetActive(true);
        }

        public void Refresh(PlayerProgress progress, int stageCount)
        {
            stageText.text = $"스테이지 {progress.CurrentStage}";
            goldText.text = $"골드 {progress.Gold:N0}";
            progressText.text = $"최고 기록 {progress.HighestClearedStage} / {stageCount}";
            previousStageButton.interactable = progress.CanSelect(progress.CurrentStage - 1, stageCount);
            nextStageButton.interactable = progress.CanSelect(progress.CurrentStage + 1, stageCount);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
