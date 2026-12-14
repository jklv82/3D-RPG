#if SL_ADMOB
using System;
using GoogleMobileAds.Api;
using UnityEngine;

namespace SquadLegends.Services
{
    /// <summary>
    /// AdMob 보상형 광고. Google Mobile Ads 패키지(com.google.ads.mobile)가 설치되면 SL_ADMOB이 정의돼 컴파일된다.
    /// 포트폴리오이므로 **Google 공식 테스트 광고 단위만** 쓴다 (실제 수익화 없음).
    /// 광고는 미리 하나 불러 두고, 보여준 뒤 바로 다음 것을 불러온다.
    /// </summary>
    public sealed class AdMobAdService : IAdService
    {
        // https://developers.google.com/admob/unity/test-ads 의 보상형 테스트 광고 단위
        private const string AndroidRewardedTestUnit = "ca-app-pub-3940256099942544/5224354917";
        private const string IosRewardedTestUnit = "ca-app-pub-3940256099942544/1712485313";

        private RewardedAd loaded;
        private bool loading;
        private bool initialized;

        public AdMobAdService()
        {
            // SDK 콜백을 Unity 메인 스레드에서 받는다 (UI·저장을 바로 만질 수 있게)
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ =>
            {
                initialized = true;
                Load();
            });
        }

        private static string UnitId =>
            Application.platform == RuntimePlatform.IPhonePlayer ? IosRewardedTestUnit : AndroidRewardedTestUnit;

        public bool IsRewardedReady
        {
            get
            {
                if (loaded != null && loaded.CanShowAd()) return true;
                Load(); // 실패했거나 비어 있으면 다시 시도 (중복 요청은 loading으로 막음)
                return false;
            }
        }

        public void ShowRewarded(string placement, Action<AdResult> onFinished)
        {
            if (loaded == null || !loaded.CanShowAd())
            {
                onFinished?.Invoke(AdResult.NotReady);
                Load();
                return;
            }

            RewardedAd ad = loaded;
            loaded = null;
            bool earned = false;
            bool finished = false;

            void Finish(AdResult result)
            {
                if (finished) return; // 콜백이 여러 번 와도 결과는 한 번만
                finished = true;
                ad.Destroy();
                onFinished?.Invoke(result);
                Load();
            }

            ad.OnAdFullScreenContentClosed += () => Finish(earned ? AdResult.Rewarded : AdResult.Skipped);
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.LogWarning($"[Ads] 광고 표시 실패: {error.GetMessage()}");
                Finish(AdResult.Failed);
            };
            ad.Show(_ => earned = true);
        }

        private void Load()
        {
            if (!initialized || loading || loaded != null) return;

            loading = true;
            RewardedAd.Load(UnitId, new AdRequest(), (ad, error) =>
            {
                loading = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[Ads] 광고 불러오기 실패: {error?.GetMessage()}");
                    return;
                }
                loaded = ad;
            });
        }
    }
}
#endif
