using SquadLegends.Services;

namespace SquadLegends.Meta
{
    /// <summary>
    /// 결과 화면의 "광고 보고 보상 N배" 제안 하나. 한 결과에 대해 보상은 **한 번만** 준다:
    /// 광고를 보는 중에 버튼을 또 누르거나, 결과 콜백이 두 번 와도 중복 지급되지 않는다.
    /// 화면·SDK와 무관한 규칙이라 단위 테스트로 검증한다.
    /// </summary>
    public sealed class AdRewardOffer
    {
        public AdRewardOffer(int baseGold, int multiplier)
        {
            BaseGold = baseGold < 0 ? 0 : baseGold;
            Multiplier = multiplier < 1 ? 1 : multiplier;
        }

        public int BaseGold { get; }
        public int Multiplier { get; }
        public bool InProgress { get; private set; }
        public bool IsClaimed { get; private set; }

        /// <summary>광고를 보면 추가로 받는 골드 (2배면 기본 보상만큼 더).</summary>
        public int BonusGold => BaseGold * (Multiplier - 1);

        /// <summary>제안할 가치가 있는가 (보상이 없거나 이미 받았으면 버튼을 숨긴다).</summary>
        public bool IsAvailable => BonusGold > 0 && !IsClaimed;

        /// <summary>광고 시작. 이미 보는 중이거나 받았으면 false.</summary>
        public bool TryBegin()
        {
            if (!IsAvailable || InProgress) return false;
            InProgress = true;
            return true;
        }

        /// <summary>광고가 끝났을 때. 지급할 추가 골드를 돌려준다 (끝까지 본 첫 결과만 0보다 크다).</summary>
        public int Complete(AdResult result)
        {
            if (!InProgress) return 0;

            InProgress = false;
            if (result != AdResult.Rewarded) return 0;

            IsClaimed = true;
            return BonusGold;
        }
    }
}
