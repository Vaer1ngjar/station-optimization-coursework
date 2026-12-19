#if UNITY_EDITOR
using System.Collections;
using MyTestDip.AI.Behaviors;
using MyTestDip.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyTestDip.Tests.PlayMode.Behaviors
{
    public class GuardCaptureTests
    {
        private GuardAgent guard;
        private Vector3 guardStart;
        private CharacterController player;
        private GameObject barrier;
        private int contacts;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            const string scene = "Assets/_Project/Scenes/Sandbox/GuardSandbox.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
            guard = GameObject.Find("Guard").GetComponent<GuardAgent>();
            var navigation = guard.GetComponent<NavMeshAgent>();
            navigation.isStopped = true;
            // Погоня задаёт новый путь. Для проверки границ контакта фиксируем тело в мире.
            navigation.updatePosition = false;
            navigation.updateRotation = false;
            guard.transform.rotation = Quaternion.identity;
            guardStart = guard.transform.position;

            player = GameObject.Find("Player").GetComponent<CharacterController>();
            player.GetComponent<PlayerMovement>().enabled = false;
            player.GetComponent<PlayerCrouch>().enabled = false;
            contacts = 0;
            GuardAgent.CaptureContact += OnContact;
        }

        [TearDown]
        public void TearDown()
        {
            GuardAgent.CaptureContact -= OnContact;
            if (barrier != null)
                Object.Destroy(barrier);
        }

        private void OnContact(GuardAgent sender)
        {
            Assert.AreSame(guard, sender);
            contacts++;
        }

        private void PlacePlayer(float distance)
        {
            player.enabled = false;
            player.transform.position = guardStart + Vector3.forward * distance;
            player.enabled = true;
            Physics.SyncTransforms();
        }

        private BoxCollider PlaceBarrier(int layer)
        {
            barrier = new GameObject("Преграда");
            SceneManager.MoveGameObjectToScene(barrier, guard.gameObject.scene);
            barrier.layer = layer;
            barrier.transform.position = guardStart + Vector3.forward * 0.6f + Vector3.up;
            var collider = barrier.AddComponent<BoxCollider>();
            collider.size = new Vector3(2f, 3f, 0.1f);
            Physics.SyncTransforms();
            return collider;
        }

        private void AssertPlacement(float distance)
        {
            Assert.That(Vector3.Distance(guard.transform.position, guardStart), Is.LessThan(0.001f),
                "Охранник сместился во время проверки контакта.");
            Assert.That(Vector3.Distance(guard.transform.position, player.transform.position),
                Is.EqualTo(distance).Within(0.001f), "Изменилась дистанция до игрока.");
        }

        [UnityTest]
        public IEnumerator CaptureRequiresChase_AndFiresOnceUntilPlayerLeavesReach()
        {
            PlacePlayer(1.5f);
            Assert.IsFalse(guard.CanCapture());
            yield return new WaitForSeconds(1.5f);
            AssertPlacement(1.5f);
            Assert.IsTrue(guard.IsChasing);
            Assert.IsTrue(guard.CanCapture());
            Assert.AreEqual(1, contacts);

            PlacePlayer(1.51f);
            Assert.IsFalse(guard.CanCapture());
            yield return new WaitForSeconds(0.2f);
            AssertPlacement(1.51f);
            Assert.IsTrue(guard.IsChasing);
            Assert.AreEqual(1, contacts);

            player.height = 1f;
            player.center = Vector3.up * 0.5f;
            PlacePlayer(1.25f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(guard.CanCapture());
            Assert.AreEqual(2, contacts);
        }

        [UnityTest]
        public IEnumerator GlassAllowsChase_ButOnlyATriggerAllowsContact()
        {
            var glass = PlaceBarrier(2);
            PlacePlayer(1.25f);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(guard.IsChasing);
            Assert.IsFalse(guard.CanCapture());
            Assert.AreEqual(0, contacts);

            glass.isTrigger = true;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(guard.CanCapture());
            Assert.AreEqual(1, contacts);
        }

        [UnityTest]
        public IEnumerator LowBoxBlocksCaptureWhilePlayerIsVisible_UntilBoxIsRemoved()
        {
            var box = PlaceBarrier(0);
            box.size = new Vector3(1f, 0.35f, 0.2f);
            box.transform.position = guardStart + Vector3.forward * 0.6f + Vector3.up * (box.size.y * 0.5f);
            PlacePlayer(1.25f);

            yield return new WaitForSeconds(1.5f);
            AssertPlacement(1.25f);
            Assert.IsTrue(guard.IsChasing);
            Assert.IsFalse(guard.CanCapture());
            Assert.AreEqual(0, contacts);

            box.enabled = false;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(guard.CanCapture());
            Assert.AreEqual(1, contacts);
        }

        [UnityTest]
        public IEnumerator WallBlocksCloseContact_EvenBeforeNextSightSample()
        {
            PlacePlayer(2f);
            yield return new WaitForSeconds(1.5f);
            AssertPlacement(2f);
            Assert.IsTrue(guard.IsChasing);
            Assert.AreEqual(0, contacts, "До появления стены игрок был вне досягаемости.");
            PlaceBarrier(0);
            PlacePlayer(1.25f);
            Assert.IsTrue(guard.IsChasing);
            Assert.IsFalse(guard.CanCapture());
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(guard.IsChasing);
            Assert.AreEqual(0, contacts);
        }
    }
}
#endif
