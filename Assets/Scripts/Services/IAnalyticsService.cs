using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SquadLegends.Services
{
    /// <summary>
    /// 분석 이벤트 기록. 게임 코드는 이 인터페이스만 알고, 실제 SDK(Firebase)는 6단계에서 구현체로 붙인다.
    /// 그 전까지는 <see cref="DebugAnalyticsService"/>가 콘솔에 남겨서 이벤트 설계를 미리 검증한다.
    /// </summary>
    public interface IAnalyticsService
    {
        void LogEvent(string eventName, IReadOnlyDictionary<string, object> parameters = null);
    }

    /// <summary>이벤트 이름과 파라미터 키. Firebase 규칙(소문자·밑줄, 40자 이내)에 맞춘다.</summary>
    public static class AnalyticsEvents
    {
        public const string StageStart = "stage_start";
        public const string StageEnd = "stage_end";
        public const string StageRetry = "stage_retry";
        public const string UltimateUsed = "ultimate_used";
        public const string HeroLevelUp = "hero_level_up";
        public const string FirstLevelUp = "first_level_up";
        public const string EquipmentDrop = "equipment_drop";
        public const string EquipmentEnhance = "equipment_enhance";
        public const string IdleRewardClaim = "idle_reward_claim";
        public const string AdRewardStart = "ad_reward_start";
        public const string AdRewardEnd = "ad_reward_end";

        public const string ParamPlacement = "placement";

        public const string ParamLevel = "level";
        public const string ParamGold = "gold";
        public const string ParamGrade = "grade";
        public const string ParamSlot = "slot";
        public const string ParamEnhance = "enhance";
        public const string ParamMinutes = "minutes";
        public const string ParamSecondsSinceFirstPlay = "sec_since_first_play";

        public const string ParamStage = "stage";
        public const string ParamParty = "party";
        public const string ParamResult = "result";
        public const string ParamDuration = "duration_sec";
        public const string ParamWavesCleared = "waves_cleared";
        public const string ParamHero = "hero";
        public const string ParamManual = "manual";
        public const string ParamManualUltimates = "ultimates_manual";
        public const string ParamAutoUltimates = "ultimates_auto";
    }

    public sealed class DebugAnalyticsService : IAnalyticsService
    {
        private readonly StringBuilder builder = new StringBuilder(128);

        public void LogEvent(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            builder.Clear();
            builder.Append("[Analytics] ").Append(eventName);

            if (parameters != null)
            {
                foreach (KeyValuePair<string, object> pair in parameters)
                {
                    builder.Append(' ').Append(pair.Key).Append('=').Append(pair.Value);
                }
            }

            Debug.Log(builder.ToString());
        }
    }
}
