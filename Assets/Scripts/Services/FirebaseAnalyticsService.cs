#if SL_FIREBASE
using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

namespace SquadLegends.Services
{
    /// <summary>
    /// Firebase Analytics. Firebase Analytics 패키지(com.google.firebase.analytics)가 설치되면 SL_FIREBASE가 정의돼 컴파일된다.
    /// 초기화(의존성 확인)는 비동기라, 끝나기 전에 들어온 이벤트는 모아 뒀다가 준비되면 보낸다 (첫 stage_start를 잃지 않게).
    /// 개발 빌드에서는 같은 이벤트를 콘솔에도 남긴다.
    /// </summary>
    public sealed class FirebaseAnalyticsService : IAnalyticsService
    {
        private const int MaxPending = 100;

        private readonly Queue<KeyValuePair<string, Parameter[]>> pending = new Queue<KeyValuePair<string, Parameter[]>>();
        private readonly IAnalyticsService debugLog;
        private bool ready;
        private bool unavailable;

        public FirebaseAnalyticsService()
        {
            debugLog = Debug.isDebugBuild ? new DebugAnalyticsService() : null;

            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.Result != DependencyStatus.Available)
                {
                    unavailable = true;
                    pending.Clear();
                    Debug.LogWarning($"[Analytics] Firebase를 쓸 수 없음: {task.Result}");
                    return;
                }

                ready = true;
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                while (pending.Count > 0)
                {
                    KeyValuePair<string, Parameter[]> queued = pending.Dequeue();
                    FirebaseAnalytics.LogEvent(queued.Key, queued.Value);
                }
            });
        }

        public void LogEvent(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            debugLog?.LogEvent(eventName, parameters);
            if (unavailable) return;

            Parameter[] converted = Convert(parameters);
            if (ready)
            {
                FirebaseAnalytics.LogEvent(eventName, converted);
            }
            else if (pending.Count < MaxPending)
            {
                pending.Enqueue(new KeyValuePair<string, Parameter[]>(eventName, converted));
            }
        }

        /// <summary>Firebase 파라미터는 정수(long)·실수(double)·문자열만 받는다. bool은 0/1로 보낸다.</summary>
        private static Parameter[] Convert(IReadOnlyDictionary<string, object> parameters)
        {
            if (parameters == null || parameters.Count == 0) return System.Array.Empty<Parameter>();

            var result = new Parameter[parameters.Count];
            int index = 0;
            foreach (KeyValuePair<string, object> pair in parameters)
            {
                result[index++] = pair.Value switch
                {
                    int value => new Parameter(pair.Key, value),
                    long value => new Parameter(pair.Key, value),
                    bool value => new Parameter(pair.Key, value ? 1L : 0L),
                    float value => new Parameter(pair.Key, value),
                    double value => new Parameter(pair.Key, value),
                    _ => new Parameter(pair.Key, pair.Value?.ToString() ?? "")
                };
            }
            return result;
        }
    }
}
#endif
