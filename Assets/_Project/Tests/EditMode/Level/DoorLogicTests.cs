using MyTestDip.Level;
using NUnit.Framework;

namespace MyTestDip.Tests.EditMode.Level
{
    public class DoorLogicTests
    {
        [Test]
        public void NobodyNear_StaysClosed()
        {
            Assert.IsFalse(DoorLogic.ShouldOpen(false, false, false, false));
            Assert.IsFalse(DoorLogic.ShouldOpen(true, false, false, false));
        }

        [Test]
        public void AutoDoor_OpensForPlayerWithoutKey()
        {
            Assert.IsTrue(DoorLogic.ShouldOpen(false, true, false, false));
        }

        [Test]
        public void KeyDoor_StaysClosedForPlayerWithoutKey()
        {
            Assert.IsFalse(DoorLogic.ShouldOpen(true, true, false, false));
        }

        [Test]
        public void KeyDoor_OpensForPlayerWithKey()
        {
            Assert.IsTrue(DoorLogic.ShouldOpen(true, true, true, false));
        }

        [Test]
        public void KeyDoor_OpensForGuard()
        {
            Assert.IsTrue(DoorLogic.ShouldOpen(true, false, false, true));
        }

        [Test]
        public void KeyDoor_GuardOpens_EvenIfPlayerWithoutKeyIsNear()
        {
            Assert.IsTrue(DoorLogic.ShouldOpen(true, true, false, true));
        }

        [Test]
        public void ShowLocked_OnlyForKeyDoorAndPlayerWithoutKey()
        {
            Assert.IsTrue(DoorLogic.ShowLocked(true, true, false));
            Assert.IsFalse(DoorLogic.ShowLocked(true, true, true));
            Assert.IsFalse(DoorLogic.ShowLocked(true, false, false));
            Assert.IsFalse(DoorLogic.ShowLocked(false, true, false));
        }
    }
}
