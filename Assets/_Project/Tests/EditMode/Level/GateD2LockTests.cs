using MyTestDip.Level;
using NUnit.Framework;

namespace MyTestDip.Tests.EditMode.Level
{
    public class GateD2LockTests
    {
        [Test]
        public void Terminal_NeedsEmergencyPowerFirst()
        {
            StringAssert.Contains("АВАР", GateD2Lock.TerminalWhyLocked(false, true));
        }

        [Test]
        public void Terminal_NeedsBlueCard()
        {
            StringAssert.Contains("К1", GateD2Lock.TerminalWhyLocked(true, false));
        }

        [Test]
        public void Terminal_WorksWithPowerAndBlueCard()
        {
            Assert.IsNull(GateD2Lock.TerminalWhyLocked(true, true));
        }

        [Test]
        public void Panel_OpensWithRedCard()
        {
            Assert.IsTrue(GateD2Lock.CanUsePanel(true, false));
        }

        [Test]
        public void Panel_OpensAfterTerminal()
        {
            Assert.IsTrue(GateD2Lock.CanUsePanel(false, true));
        }

        [Test]
        public void Panel_LockedWithoutBoth()
        {
            Assert.IsFalse(GateD2Lock.CanUsePanel(false, false));
            Assert.IsNotNull(GateD2Lock.PanelWhyLocked(false, false));
        }
    }
}
