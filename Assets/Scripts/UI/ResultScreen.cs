using System;
using System.Collections;
using SquadLegends.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>결과: 승패, 진행 정보, 보상 골드 카운트업, 다음·재도전·로비.</summary>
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
        [Tooltip("6단계에서 보상형 광고(보상 2배)를 붙일 자리")]
        [SerializeField] private Button adButton;
        [SerializeField] private Color winColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color loseColor = new Color(0.75f, 0.75f, 0.8f);
        [SerializeField, Min(0.1f)] private float countUpDuration = 1f;

        private Action onNext;
        private Action onRetry;
        private Action onLobby;

        private void Awake()
        {
            nextButton.onClick.AddListener(() => onNext?.Invoke());
            retryButton.onClick.AddListener(() => onRetry?.Invoke());
            lobbyButton.onClick.AddListener(() => onLobby?.Invoke());
        }

        public void Show(in StageResult result, EquipmentTable equipment, bool hasNextStage, Action next, Action retry, Action lobby)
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

            titleText.text = result.Cleared ? "승리!" : "패배";
            titleText.color = result.Cleared ? winColor : loseColor;
            detailText.text = $"스테이지 {result.StageNumber} · 웨이브 {result.WavesCleared}/{result.WaveCount} · {result.Duration:0.0}초";
            recordText.text = result.IsNewRecord ? "최고 기록 갱신!" : "";
            nextButton.gameObject.SetActive(result.Cleared && hasNextStage);
            adButton.interactable = false;

            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(CountUp(result.Gold));
        }

        public void Hide()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        /// <summary>보상 숫자를 0에서 올라가게 보여준다 (빨리 올라가다 끝에서 느려지는 곡선).</summary>
        private IEnumerator CountUp(int gold)
        {
            float elapsed = 0f;
            while (elapsed < countUpDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / countUpDuration);
                float eased = 1f - (1f - t) * (1f - t);
                goldText.text = $"+{Mathf.RoundToInt(gold * eased):N0} 골드";
                yield return null;
            }
            goldText.text = $"+{gold:N0} 골드";
        }
    }
}
