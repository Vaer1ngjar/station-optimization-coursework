// Тесты запускаются только в редакторе: сцену грузим через редакторский API.
#if UNITY_EDITOR
using System.Collections;
using MyTestDip.AI.Behaviors;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyTestDip.Tests.PlayMode.Behaviors
{
    // Охранник в настоящей сцене GuardSandbox: патрулирует, при виде игрока гонится, потом возвращается к патрулю.
    public class GuardTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandbox/GuardSandbox.unity";

        private GameObject guard;
        private GuardAgent guardAgent;
        private GameObject player;

        private IEnumerator LoadScene()
        {
            Application.runInBackground = true; // иначе неактивное окно редактора замораживает игру
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            guard = GameObject.Find("Guard");
            guardAgent = guard.GetComponent<GuardAgent>();
            player = GameObject.Find("Player");
        }

        private void PlacePlayer(Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false; // CharacterController иначе перебивает телепорт
            player.transform.position = position;
            controller.enabled = true;
        }

        [UnityTest]
        public IEnumerator PatrolReversesOnNavMesh_ThenWalksBack()
        {
            yield return LoadScene();
            guard.SetActive(false);
            Vector3 origin = guard.transform.position;
            Assert.IsTrue(NavMesh.SamplePosition(origin, out NavMeshHit start, 1f, NavMesh.AllAreas));
            Assert.IsTrue(NavMesh.SamplePosition(origin + Vector3.right * 4f, out NavMeshHit end, 1f, NavMesh.AllAreas));
            Assert.IsFalse(NavMesh.Raycast(start.position, end.position, out _, NavMesh.AllAreas));

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Guard.prefab");
            var soldier = Object.Instantiate(prefab, start.position, Quaternion.LookRotation(Vector3.right));
            var first = new GameObject("Обратная точка").transform;
            first.position = start.position;
            var second = new GameObject("Дальний конец").transform;
            second.position = end.position;
            var serializedGuard = new SerializedObject(soldier.GetComponent<GuardAgent>());
            var patrolPoints = serializedGuard.FindProperty("patrolPoints");
            patrolPoints.arraySize = 2;
            patrolPoints.GetArrayElementAtIndex(0).objectReferenceValue = second;
            patrolPoints.GetArrayElementAtIndex(1).objectReferenceValue = first;
            serializedGuard.ApplyModifiedPropertiesWithoutUndo();

            var navigation = soldier.GetComponent<NavMeshAgent>();
            var animator = soldier.GetComponentInChildren<Animator>();
            float timeout = Time.time + 7f;
            while (!navigation.isStopped && Time.time < timeout)
                yield return null;
            Assert.IsTrue(navigation.isStopped, "Охранник должен запустить разворот в конце маршрута.");
            Assert.IsFalse(navigation.updateRotation);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("ReverseTurn"));
            Assert.IsFalse(animator.applyRootMotion);
            Assert.Less(Vector3.Distance(soldier.transform.position, navigation.nextPosition), 0.03f);

            timeout = Time.time + 2f;
            while (navigation.isStopped && Time.time < timeout)
                yield return null;
            Assert.IsFalse(navigation.isStopped);
            Assert.IsTrue(navigation.updateRotation);
            Assert.Less(Vector3.Angle(soldier.transform.forward, Vector3.left), 10f);
            float positionAtExit = soldier.transform.position.x;
            yield return new WaitForSeconds(0.45f);
            Assert.Less(soldier.transform.position.x, positionAtExit - 0.15f);
        }

        [UnityTest]
        public IEnumerator PlayerFarAway_GuardPatrolsAndMoves()
        {
            yield return LoadScene();
            PlacePlayer(new Vector3(0, 1.1f, -10)); // далеко и за разделителем
            Vector3 start = guard.transform.position;

            yield return new WaitForSeconds(3f);

            Assert.IsFalse(guardAgent.IsChasing);
            Assert.Greater(Vector3.Distance(start, guard.transform.position), 1f);
        }

        [UnityTest]
        public IEnumerator PlayerInFrontOfGuard_GuardChases()
        {
            yield return LoadScene();
            yield return new WaitForSeconds(0.5f);
            PlacePlayer(guard.transform.position + guard.transform.forward * 6f + Vector3.up * 0.2f);

            yield return new WaitForSeconds(0.3f);

            Assert.Greater(guardAgent.Suspicion, 0f);
            Assert.IsFalse(guardAgent.IsChasing);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(guardAgent.IsChasing);
        }

        [UnityTest]
        public IEnumerator PlayerStandsStillInFront_GuardKeepsChasingUntilNextToHim()
        {
            // Найденный штабом баг: охранник догонял игрока, вплотную терял его из конуса и уходил в патруль.
            yield return LoadScene();
            yield return new WaitForSeconds(0.5f);
            PlacePlayer(guard.transform.position + guard.transform.forward * 4.5f + Vector3.up * 0.2f);

            yield return new WaitForSeconds(6f);

            Vector3 offset = player.transform.position - guard.transform.position;
            offset.y = 0f;
            Assert.IsTrue(guardAgent.IsChasing);
            Assert.Less(offset.magnitude, 1.5f);
        }

        [UnityTest]
        public IEnumerator PlayerHiddenBehindWall_GuardDoesNotChase()
        {
            yield return LoadScene();
            // Охранник стартует в (-8, 8) лицом на +Z. Игрока ставим прямо по взгляду, но за северной стеной:
            // дальность 9 м (в пределах зрения), угол нулевой, значит скрывает его только стена.
            PlacePlayer(new Vector3(-8, 1.1f, 17f));

            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(0f, guardAgent.Suspicion);
            Assert.IsFalse(guardAgent.IsChasing);
        }

        [UnityTest]
        public IEnumerator BottleBehindGuard_InvestigatesSoundWhilePlayerStaysHidden()
        {
            yield return LoadScene();
            PlacePlayer(new Vector3(0, 1.1f, -10));
            var bottle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bottle.transform.localScale = Vector3.one * 0.2f;
            bottle.transform.position = guard.transform.position - guard.transform.forward * 2f + Vector3.up;
            var throwable = bottle.AddComponent<MyTestDip.Player.ThrowableItem>();
            throwable.Throw(Vector3.down);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(guardAgent.IsSearching);
            Assert.AreEqual(0f, guardAgent.Suspicion);
            Assert.IsFalse(guardAgent.IsChasing);
        }

        [UnityTest]
        public IEnumerator PlayerDisappears_GuardReturnsToPatrol()
        {
            yield return LoadScene();
            yield return new WaitForSeconds(0.5f);
            PlacePlayer(guard.transform.position + guard.transform.forward * 6f + Vector3.up * 0.2f);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(guardAgent.IsChasing);
            Vector3 seen = guardAgent.LastSeen;

            PlacePlayer(new Vector3(0, 1.1f, -10));
            yield return new WaitForSeconds(0.3f);

            Assert.IsFalse(guardAgent.IsChasing);
            Assert.IsTrue(guardAgent.IsSearching);
            Assert.Less(Vector3.Distance(seen, guardAgent.LastSeen), 0.25f);
            Assert.Greater(Vector3.Distance(player.transform.position, guardAgent.LastSeen), 3f);
            float timeout = Time.time + 35f;
            while (guardAgent.IsSearching && Time.time < timeout)
                yield return null;
            Assert.IsFalse(guardAgent.IsSearching, "После осмотра охранник должен вернуться в патруль.");
            Assert.GreaterOrEqual(guardAgent.SearchPointsVisited, 2, "Охранник должен посетить разные точки поиска.");
        }

        [UnityTest]
        public IEnumerator ReappearsDuringSearch_ChaseResumes()
        {
            yield return LoadScene();
            PlacePlayer(guard.transform.position + guard.transform.forward * 3f);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(guardAgent.IsChasing);
            PlacePlayer(new Vector3(0, 1.1f, -10));
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(guardAgent.IsSearching);
            PlacePlayer(guard.transform.position + guard.transform.forward * 1.5f);
            yield return new WaitForSeconds(0.25f);
            Assert.IsTrue(guardAgent.IsChasing);
            Assert.IsFalse(guardAgent.IsSearching);
        }
    }
}
#endif
