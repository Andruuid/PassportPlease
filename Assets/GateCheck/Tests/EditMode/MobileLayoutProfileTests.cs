using GateCheck.UI;
using NUnit.Framework;

namespace GateCheck.Tests
{
    public sealed class MobileLayoutProfileTests
    {
        [TestCase(390, 844, 0, 0)]
        [TestCase(360, 640, 24, 24)]
        public void PortraitProfilesKeepCriticalControlsTouchFriendly(int width, int height, int safeTop, int safeBottom)
        {
            MobileLayoutMetrics metrics = MobileLayoutProfile.Calculate(width, height, safeTop, safeBottom);

            Assert.That(metrics.FitsCriticalControls, Is.True);
            Assert.That(metrics.TopBarHeight, Is.GreaterThanOrEqualTo(MobileLayoutProfile.RequiredTouchHeight));
            Assert.That(metrics.DockHeight, Is.GreaterThanOrEqualTo(MobileLayoutProfile.RequiredTouchHeight * 3));
            Assert.That(metrics.ContentHeight, Is.GreaterThanOrEqualTo(220));
            Assert.That(metrics.DocumentMinWidth, Is.GreaterThanOrEqualTo(296));
        }

        [Test]
        public void ScreenPixelProfilesConvertToCanvasReferenceUnits()
        {
            MobileLayoutMetrics metrics = MobileLayoutProfile.CalculateForScreenPixels(1080, 2400, 136, 0);

            Assert.That(metrics.Height, Is.LessThan(900));
            Assert.That(metrics.DockHeight, Is.GreaterThanOrEqualTo(MobileLayoutProfile.RequiredTouchHeight * 3));
            Assert.That(metrics.FitsCriticalControls, Is.True);
        }
    }
}
