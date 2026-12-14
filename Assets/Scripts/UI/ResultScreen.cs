using System;
using System.Collections;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>보상형 광고 버튼의 모습.</summary>
    public enum AdButtonState { Hidden, Ready, Loading, Watching, Claimed }

    /// <summary>결과: 승패, 진행 정보, 보상 골드 카운트업, 광고 보상 2배, 다음·재도전·로비.</summary>
    public sealed class ResultScreen : MonoBehaviour
    {
        [SerializeField] private Text titleText;
        [SerializeField] private Text detailText;
        [SerializeField] private Text recordText;
        [SerializeField] private Text goldText;
        [SerializeField] private Text dropText;
        [SerializeField] private Text hintText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Button adButton;
        [SerializeField] private Text adText;
        [SerializeField] private Color adReadyColor = new Color(0.95f, 0.65f, 0.15f);
        [SerializeField] private Color adDisabledColor = new Color(0.3f, 0.3f, 0.3f);
        [SerializeField] private Color winColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color loseColor = new Color(0.75f, 0.75f, 0.8f);
        [SerializeField, Min(0.1f)] private float countUpDuration = 1f;

        private Action onNext;
        private Action onRetry;
        private Action onLobby;
        private Action onWatchAd;
        private int bonusPreview;

        private void Awake()
        {
            nextButton.onClick.AddListener(() => onNext?.Invoke());
            retryButton.onClick.AddListener(() => onRetry?.Invoke());
            lobbyButton.onClick.AddListener(() => onLobby?.Invoke());
            adButton.onClick.AddListener(() => onWatchAd?.Invoke());
        }

        public void Show(in StageResult result, EquipmentTable equipment, bool hasNextStage, Action next, Action retry, Action lobby,
            Action watchAd, int adBonusGold)
        {
            if (result.Drop != null)
            {
                EquipmentTable.GradeRule grade = equipment.Grade(result.Drop.Grade);
                dropText.text = $"획득: [{grade.label}] {equipment.NameOf(result.Drop)}";
                dropText.color = grade.color;
            }
            else
            {
                dropText.text = "";
            }

            // 졌을 때 다음 행동을 알려준다: 같은 편성으로 반복하기보다 성장하고 오도록
            hintText.text = result.Cleared ? "" : "로비의 '영웅 성장'에서 레벨을 올리거나 장비를 강화해 보세요";

            onNext = next;
            onRetry = retry;
            onLobby = lobby;
            onWatchAd = watchAd;
            bonusPreview = adBonusGold;

            titleText.text = result.Cleared ? "승리!" : "패배";
            titleText.color = result.Cleared ? winColor : loseColor;
            detailText.text = $"스테이지 {result.StageNumber} · 웨이브 {result.WavesCleared}/{result.WaveCount} · {result.Duration:0.0}초";
            recordText.text = result.IsNewRecord ? "최고 기록 갱신!" : "";
            nextButton.gameObject.SetActive(result.Cleared && hasNextStage);
            SetAdButton(AdButtonState.Hidden);

            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(CountUp(0, result.Gold));
        }

        public void Hide()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        /// <summary>광고 버튼 표시. 상태는 ResultState가 정하고 화면은 그리기만 한다.</summary>
        public void SetAdButton(AdButtonState state)
        {
            adButton.gameObject.SetActive(state != AdButtonState.Hidden);
            adButton.interactable = state == AdButtonState.Ready;
            adButton.targetGraphic.color = state == AdButtonState.Ready ? adReadyColor : adDisabledColor;
            adText.text = state switch
            {
                AdButtonState.Ready => $"광고 보고 +{bonusPreview:N0} 골드 (보상 2배)",
                AdButtonState.Loading => "광고 불러오는 중...",
                AdButtonState.Watching => "광고 시청 중...",
                AdButtonState.Claimed => "보상 2배 받음!",
                _ => ""
            };
        }

        /// <summary>광고 보상을 받았을 때: 골드 숫자가 2배까지 다시 올라가며 튄다.</summary>
        public void PlayBonusGold(int from, int to)
        {
            StopAllCoroutines();
            StartCoroutine(CountUp(from, to));
            UIPunch.Punch(goldText, 0.3f);
        }

        /// <summary>보상 숫자를 from에서 to까지 올라가게 보여준다 (빨리 올라가다 끝에서 느려지는 곡선).</summary>
        private IEnumerator CountUp(int from, int to)
        {
            float elapsed = 0f;
            while (elapsed < countUpDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / countUpDuration);
                float eased = 1f - (1f - t) * (1f - t);
                goldText.text = $"+{Mathf.RoundToInt(Mathf.Lerp(from, to, eased)):N0} 골드";
                yield return null;
            }
            goldText.text = $"+{to:N0} 골드";
        }
    }
}
