using System;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>로비의 방치 보상 팝업: "자리를 비운 동안 N골드" + 받기.</summary>
    public sealed class IdleRewardPopup : MonoBehaviour
    {
        [SerializeField] private Text messageText;
        [SerializeField] private Button claimButton;

        private Action onClaim;

        private void Awake()
        {
            claimButton.onClick.AddListener(() => onClaim?.Invoke());
        }

        public void Show(int gold, float minutes, bool capped, Action claim)
        {
            onClaim = claim;
            int hours = Mathf.FloorToInt(minutes / 60f);
            int restMinutes = Mathf.FloorToInt(minutes % 60f);
            string duration = hours > 0 ? $"{hours}시간 {restMinutes}분" : $"{restMinutes}분";
            string cap = capped ? "\n(최대 8시간까지 쌓입니다)" : "";
            messageText.text = $"자리를 비운 {duration} 동안\n영웅들이 <color=#FFD84D>{gold:N0} 골드</color>를 모았습니다{cap}";
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
