using Bingo.App;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class SafeAreaTests
    {
        [Test]
        public void NoInsets_IsTheFullScreen()
        {
            var r = SafeAreaMath.Normalize(new Rect(0, 0, 1080, 1920), 1080, 1920);
            Assert.AreEqual(new Rect(0, 0, 1, 1), r);
        }

        [Test]
        public void NotchAndHomeIndicator_ShrinkTheTopAndBottom()
        {
            // 1170x2532 phone: 141px top inset (notch), 102px bottom inset (home indicator).
            var r = SafeAreaMath.Normalize(new Rect(0, 102, 1170, 2289), 1170, 2532);
            Assert.AreEqual(0f, r.xMin, 1e-4f);
            Assert.AreEqual(102f / 2532f, r.yMin, 1e-4f);
            Assert.AreEqual(1f, r.width, 1e-4f);
            Assert.AreEqual(2289f / 2532f, r.height, 1e-4f);
        }

        [Test]
        public void LandscapeCutouts_InsetTheSides()
        {
            var r = SafeAreaMath.Normalize(new Rect(132, 0, 2268, 1080), 2532, 1170);
            Assert.AreEqual(132f / 2532f, r.xMin, 1e-4f);
            Assert.Less(r.width, 1f);
        }

        [Test]
        public void ZeroSizedScreen_FallsBackToFullRect() =>
            Assert.AreEqual(new Rect(0, 0, 1, 1), SafeAreaMath.Normalize(new Rect(0, 0, 0, 0), 0, 0));

        [Test]
        public void RoomyScreen_IsNotScaledUp() =>
            Assert.AreEqual(1f, SafeAreaMath.FitScale(2000, 4000, 1080, 1930));

        [Test]
        public void NarrowScreen_ScalesByWidth() =>
            Assert.AreEqual(900f / 1080f, SafeAreaMath.FitScale(900, 2400, 1080, 1930), 1e-4f);

        [Test]
        public void ShortScreen_ScalesByHeight() =>
            Assert.AreEqual(1500f / 1930f, SafeAreaMath.FitScale(1200, 1500, 1080, 1930), 1e-4f);

        [Test]
        public void DegenerateInput_DoesNotThrowOrReturnZero() =>
            Assert.Greater(SafeAreaMath.FitScale(0, 0, 1080, 1930), 0f);
    }
}
