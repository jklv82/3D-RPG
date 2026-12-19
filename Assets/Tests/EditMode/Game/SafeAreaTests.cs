using NUnit.Framework;
using SquadLegends.UI;
using UnityEngine;

namespace SquadLegends.Tests
{
    public sealed class SafeAreaTests
    {
        [TestCase(1080f, 2520f)] // 길쭉한 폰
        [TestCase(1536f, 2048f)] // 세로로 든 태블릿
        public void 세로_화면은_그대로_쓴다(float width, float height)
        {
            var area = new Rect(0f, 40f, width, height);
            Assert.AreEqual(area, SafeArea.ContentArea(area));
        }

        [TestCase(1920f, 1080f)]
        [TestCase(1920f, 1200f)]
        [TestCase(3440f, 1440f)]
        public void 가로_화면은_가운데_9대16_칸을_쓴다(float width, float height)
        {
            Rect content = SafeArea.ContentArea(new Rect(0f, 0f, width, height));

            Assert.AreEqual(height, content.height, 0.01f);
            Assert.AreEqual(height * 9f / 16f, content.width, 0.01f);
            Assert.AreEqual(width * 0.5f, content.center.x, 0.01f);
        }
    }
}