using System;
using UnityEngine;

namespace SquadLegends.Meta
{
    [Serializable]
    public sealed class IdleRewardRules
    {
        [Tooltip("이 시간 넘게 꺼 두어도 더 쌓이지 않는다")]
        [SerializeField, Min(0f)] private float maxHours = 8f;
        [Tooltip("1분마다 최고 클리어 스테이지 보상 골드의 몇 배를 주는지 (0.02 = 2%)")]
        [SerializeField, Min(0f)] private float goldPerMinuteRatio = 0.02f;
        [Tooltip("이보다 짧게 비웠으면 보상 팝업을 띄우지 않는다 (분)")]
        [SerializeField, Min(0f)] private float minMinutes = 1f;

        public float MaxMinutes => maxHours * 60f;
        public float GoldPerMinuteRatio => goldPerMinuteRatio;
        public float MinMinutes => minMinutes;

        public IdleRewardRules() { }

        public IdleRewardRules(float maxHours, float goldPerMinuteRatio, float minMinutes)
        {
            this.maxHours = maxHours;
            this.goldPerMinuteRatio = goldPerMinuteRatio;
            this.minMinutes = minMinutes;
        }
    }

    public readonly struct IdleRewardResult
    {
        public readonly int Gold;
        /// <summary>보상에 계산된 시간 (최대치로 잘린 뒤)</summary>
        public readonly float Minutes;
        public readonly bool IsCapped;

        public IdleRewardResult(int gold, float minutes, bool isCapped)
        {
            Gold = gold;
            Minutes = minutes;
            IsCapped = isCapped;
        }

        public static IdleRewardResult None => new IdleRewardResult(0, 0f, false);
    }

    /// <summary>
    /// 방치 보상: 마지막 접속 이후 지난 시간 × 최고 클리어 스테이지 기준 분당 골드 (최대 8시간).
    /// 시각은 인자로 받는다 (테스트에서 시간을 조작하기 위해, 그리고 실제 시각을 한 곳에서만 읽기 위해).
    /// </summary>
    public static class IdleReward
    {
        /// <param name="highestStageClearGold">최고 클리어 스테이지의 클리어 골드. 깬 스테이지가 없으면 0</param>
        public static IdleRewardResult Calculate(IdleRewardRules rules, int highestStageClearGold, DateTime lastSeenUtc, DateTime nowUtc)
        {
            if (highestStageClearGold <= 0) return IdleRewardResult.None;

            // 기기 시계를 과거로 돌렸으면 보상 없음 (음수 시간)
            double minutes = (nowUtc - lastSeenUtc).TotalMinutes;
            if (minutes < rules.MinMinutes) return IdleRewardResult.None;

            bool capped = minutes > rules.MaxMinutes;
            float counted = (float)Math.Min(minutes, rules.MaxMinutes);
            int gold = Mathf.FloorToInt(highestStageClearGold * rules.GoldPerMinuteRatio * counted);
            return new IdleRewardResult(gold, counted, capped);
        }
    }
}
