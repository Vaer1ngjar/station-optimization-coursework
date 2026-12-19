using MyTestDip.AI.Perception;
using NUnit.Framework;
using UnityEngine;

namespace MyTestDip.Tests.EditMode.Behaviors
{
    public class GuardSightTests
    {
        private GameObject root;
        private Transform guard;
        private CharacterController target;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("GuardSightTests");
            root.transform.position = new Vector3(300f, 100f, 300f);
            guard = CreateChild("Guard", Vector3.zero);
            target = CreateChild("Target", Vector3.forward * 4f).gameObject.AddComponent<CharacterController>();
            target.radius = 0.25f;
            SetHeight(1.8f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
        }

        [TestCase(1.8f)]
        [TestCase(1f)]
        public void CloseOnSameFloor_StandingAndCrouchedAreVisible(float height)
        {
            SetHeight(height);
            target.transform.localPosition = Vector3.forward * 0.35f;
            Assert.AreEqual(1f, Visibility());
        }

        [TestCase(0f, 3f, 0.35f)]
        [TestCase(0f, -3f, 0.35f)]
        [TestCase(0f, 0f, -0.35f)]
        [TestCase(4f, 0f, 1f)]
        [TestCase(0f, 0f, 13f)]
        public void OutsideFieldOfView_IsHidden(float x, float y, float z)
        {
            target.transform.localPosition = new Vector3(x, y, z);
            Assert.AreEqual(0f, Visibility());
        }

        [Test]
        public void LowCover_HidesTwoPointsStandingAndAllPointsCrouched()
        {
            // Укрытие возле игрока высотой 1,25 м: над ним видна только голова стоящего.
            AddWall(3.5f, 1.25f);
            Assert.AreEqual(1f / 3f, Visibility());
            SetHeight(1f);
            Assert.AreEqual(0f, Visibility());
        }

        [Test]
        public void GlassAndTrigger_AreTransparentButWallBehindThemBlocksSight()
        {
            AddWall(1f, 3f).gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            AddWall(2f, 3f).isTrigger = true;
            Assert.AreEqual(1f, Visibility());
            AddWall(3f, 3f);
            Assert.AreEqual(0f, Visibility());
        }

        private float Visibility()
        {
            Physics.SyncTransforms();
            return GuardSight.VisibleFraction(guard, target, 1.6f, 12f, 100f, 60f, ~0, 0f);
        }

        private Transform CreateChild(string name, Vector3 localPosition)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(root.transform, false);
            child.localPosition = localPosition;
            return child;
        }

        private BoxCollider AddWall(float z, float height)
        {
            Transform wall = CreateChild("Obstacle", new Vector3(0f, height * 0.5f, z));
            BoxCollider box = wall.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(2f, height, 0.1f);
            return box;
        }

        private void SetHeight(float height)
        {
            target.height = height;
            target.center = Vector3.up * (height * 0.5f);
        }
    }
}
