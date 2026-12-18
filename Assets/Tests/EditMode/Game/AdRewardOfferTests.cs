using NUnit.Framework;
using SquadLegends.Battle;
using SquadLegends.Meta;
using SquadLegends.Services;

namespace SquadLegends.Tests
{
    public sealed class AdRewardOfferTests
    {
        [Test]
        public void Rewarded_GivesBonusOnce()
        {
            var offer = new AdRewardOffer(300, 2);

            Assert.IsTrue(offer.TryBegin());
            Assert.AreEqual(300, offer.Complete(AdResult.Rewarded), "2배 = 기본 보상만큼 추가");
            Assert.IsTrue(offer.IsClaimed);
            Assert.IsFalse(offer.IsAvailable);
            Assert.IsFalse(offer.TryBegin(), "받은 뒤에는 다시 볼 수 없다");
        }

        [Test]
        public void DuplicateCallback_DoesNotPayTwice()
        {
            var offer = new AdRewardOffer(300, 2);
            offer.TryBegin();

            Assert.AreEqual(300, offer.Complete(AdResult.Rewarded));
            Assert.AreEqual(0, offer.Complete(AdResult.Rewarded), "SDK 콜백이 두 번 와도 한 번만");
        }

        [Test]
        public void SecondTapWhileWatching_IsIgnored()
        {
            var offer = new AdRewardOffer(300, 2);

            Assert.IsTrue(offer.TryBegin());
            Assert.IsFalse(offer.TryBegin(), "광고를 보는 중에 버튼을 또 눌러도 광고가 두 번 뜨지 않는다");
        }

        [TestCase(AdResult.Skipped)]
        [TestCase(AdResult.Failed)]
        [TestCase(AdResult.NotReady)]
        public void NotRewarded_PaysNothing_AndCanRetry(AdResult result)
        {
            var offer = new AdRewardOffer(300, 2);
            offer.TryBegin();

            Assert.AreEqual(0, offer.Complete(result));
            Assert.IsFalse(offer.IsClaimed);
            Assert.IsTrue(offer.TryBegin(), "끝까지 보지 않았으면 다시 시도할 수 있다");
        }

        [Test]
        public void NoGold_NoOffer()
        {
            var offer = new AdRewardOffer(0, 2);

            Assert.IsFalse(offer.IsAvailable);
            Assert.IsFalse(offer.TryBegin());
        }

        [Test]
        public void CompleteWithoutBegin_PaysNothing()
        {
            var offer = new AdRewardOffer(300, 2);
            Assert.AreEqual(0, offer.Complete(AdResult.Rewarded));
        }
    }
}
