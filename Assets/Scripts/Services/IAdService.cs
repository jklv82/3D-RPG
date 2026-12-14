using System;
using System.Collections;
using UnityEngine;

namespace SquadLegends.Services
{
    /// <summary>보상형 광고를 본 결과.</summary>
    public enum AdResult
    {
        /// <summary>끝까지 봐서 보상을 받을 자격이 생겼다</summary>
        Rewarded,
        /// <summary>중간에 닫았다 (보상 없음)</summary>
        Skipped,
        /// <summary>표시에 실패했다 (네트워크 등)</summary>
        Failed,
        /// <summary>아직 불러오지 못했다</summary>
        NotReady
    }

    /// <summary>
    /// 보상형 광고. 게임 코드는 이 인터페이스만 알고, 실제 SDK(AdMob)는 패키지가 설치되면 붙는 구현체가 맡는다.
    /// 결과 콜백은 메인 스레드에서 정확히 한 번 온다 (구현체가 보장).
    /// </summary>
    public interface IAdService
    {
        bool IsRewardedReady { get; }
        void ShowRewarded(string placement, Action<AdResult> onFinished);
    }

    /// <summary>
    /// SDK 없이 흐름을 확인하는 가짜 광고: 1초 "시청" 후 정해 둔 결과를 돌려준다.
    /// 결과를 Skipped·Failed로 바꿔 실패 경로도 에디터에서 확인할 수 있다.
    /// </summary>
    public sealed class FakeAdService : IAdService
    {
        private readonly MonoBehaviour host;
        private readonly float watchSeconds;
        private bool showing;

        public FakeAdService(MonoBehaviour coroutineHost, float watchSeconds = 1f)
        {
            host = coroutineHost;
            this.watchSeconds = watchSeconds;
        }

        public AdResult SimulatedResult { get; set; } = AdResult.Rewarded;

        public bool IsRewardedReady => !showing && SimulatedResult != AdResult.NotReady;

        public void ShowRewarded(string placement, Action<AdResult> onFinished)
        {
            if (!IsRewardedReady)
            {
                onFinished?.Invoke(AdResult.NotReady);
                return;
            }

            Debug.Log($"[Ads] (가짜) 보상형 광고 표시: {placement}");
            host.StartCoroutine(Watch(onFinished));
        }

        private IEnumerator Watch(Action<AdResult> onFinished)
        {
            showing = true;
            yield return new WaitForSecondsRealtime(watchSeconds);
            showing = false;
            Debug.Log($"[Ads] (가짜) 광고 결과: {SimulatedResult}");
            onFinished?.Invoke(SimulatedResult);
        }
    }
}
