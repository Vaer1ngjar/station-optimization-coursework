using MyTestDip.Player;
using NUnit.Framework;

namespace MyTestDip.Tests.EditMode.Level
{
    public class KeyRingTests
    {
        [Test]
        public void NewRing_HasNoKeys()
        {
            var ring = new KeyRing();
            Assert.IsFalse(ring.Has("S1_KeyCard"));
            Assert.AreEqual(0, ring.Count);
        }

        [Test]
        public void AddedKey_IsFound()
        {
            var ring = new KeyRing();
            Assert.IsTrue(ring.Add("S1_KeyCard"));
            Assert.IsTrue(ring.Has("S1_KeyCard"));
        }

        [Test]
        public void SameKeyTwice_CountedOnce()
        {
            var ring = new KeyRing();
            ring.Add("S1_KeyCard");
            Assert.IsFalse(ring.Add("S1_KeyCard"));
            Assert.AreEqual(1, ring.Count);
        }

        [Test]
        public void OtherKey_IsNotFound()
        {
            var ring = new KeyRing();
            ring.Add("S1_KeyCard");
            Assert.IsFalse(ring.Has("S2_KeyCard"));
        }

        [Test]
        public void EmptyId_IsIgnored()
        {
            var ring = new KeyRing();
            Assert.IsFalse(ring.Add(""));
            Assert.IsFalse(ring.Add(null));
            Assert.IsFalse(ring.Has(null));
        }
    }
}
