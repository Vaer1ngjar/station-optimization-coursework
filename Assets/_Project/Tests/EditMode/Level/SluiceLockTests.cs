using MyTestDip.Level;
using NUnit.Framework;

namespace MyTestDip.Tests.EditMode.Level
{
    public class SluiceLockTests
    {
        [Test]
        public void Card_OpensPanel_EvenWithPower()
        {
            Assert.IsTrue(SluiceLock.CanUsePanel(true, true, false));
        }

        [Test]
        public void NoCard_PowerOn_Locked()
        {
            Assert.IsFalse(SluiceLock.CanUsePanel(false, true, true));
        }

        [Test]
        public void NoPower_WithHandle_Opens()
        {
            Assert.IsTrue(SluiceLock.CanUsePanel(false, false, true));
        }

        [Test]
        public void NoPower_WithoutHandle_Locked()
        {
            Assert.IsFalse(SluiceLock.CanUsePanel(false, false, false));
        }

        [Test]
        public void WhyLocked_TellsWhatIsMissing()
        {
            Assert.IsNull(SluiceLock.WhyLocked(true, true, false));
            StringAssert.Contains("предохранитель", SluiceLock.WhyLocked(false, true, false));
            StringAssert.Contains("рукоятк", SluiceLock.WhyLocked(false, false, false));
        }
    }
}
