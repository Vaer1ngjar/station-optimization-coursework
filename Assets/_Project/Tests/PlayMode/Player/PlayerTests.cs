// Тесты запускаются только в редакторе: сцену и настройки грузим через редакторские API.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MyTestDip.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
// В UnityEditor тоже есть класс PlayerSettings — явно говорим, что нужен наш.
using PlayerSettings = MyTestDip.Player.PlayerSettings;

namespace MyTestDip.Tests.PlayMode.Player
{
    // Тесты игрока в настоящей сцене-песочнице.
    // InputTestFixture подменяет реальные устройства виртуальными: тест сам «нажимает» клавиши и двигает мышь.
    public class PlayerTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandbox/PlayerSandbox.unity";
        private const string SettingsPath = "Assets/_Project/ScriptableObjects/PlayerSettings.asset";

        private Keyboard keyboard;
        private Mouse mouse;
        private PlayerSettings settings;
        private GameObject player;
        private PlayerMovement movement;
        private PlayerCrouch crouch;
        private CharacterController controller;
        private readonly List<(Vector3 point, float radius)> noises = new List<(Vector3, float)>();

        // Сначала InputTestFixture очищает систему ввода (base.Setup), потом добавляем виртуальные устройства.
        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        private void RecordNoise(Vector3 point, float radius)
        {
            noises.Add((point, radius));
        }

        public override void TearDown()
        {
            PlayerNoise.Heard -= RecordNoise;
            noises.Clear();
            base.TearDown();
        }

        // Вызывается в начале каждого теста: сцена грузится уже после того, как устройства созданы.
        private IEnumerator LoadScene(string scenePath = ScenePath)
        {
            settings = AssetDatabase.LoadAssetAtPath<PlayerSettings>(SettingsPath);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            player = GameObject.Find("Player");
            movement = player.GetComponent<PlayerMovement>();
            crouch = player.GetComponent<PlayerCrouch>();
            controller = player.GetComponent<CharacterController>();
        }

        [UnityTest]
        public IEnumerator W_MovesForwardAtWalkSpeed()
        {
            yield return LoadScene();

            float startZ = player.transform.position.z;

            Press(keyboard.wKey);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(settings.walkSpeed, movement.CurrentSpeed, 0.01f);
            Assert.Greater(player.transform.position.z, startZ + 1f);
            Assert.IsFalse(movement.IsSprinting);
        }

        [UnityTest]
        public IEnumerator ShiftAndW_Sprints()
        {
            yield return LoadScene();

            Press(keyboard.leftShiftKey);
            Press(keyboard.wKey);
            yield return new WaitForSeconds(0.3f);

            Assert.IsTrue(movement.IsSprinting);
            Assert.AreEqual(settings.sprintSpeed, movement.CurrentSpeed, 0.01f);
        }

        [UnityTest]
        public IEnumerator Sprint_ExhaustsAndRecoversWithoutRestartingWhileHeld()
        {
            yield return LoadScene();

            // Длинная дорожка для замера без столкновений со стенами песочницы.
            var track = GameObject.CreatePrimitive(PrimitiveType.Cube);
            track.transform.position = new Vector3(0f, 29.5f, 30f);
            track.transform.localScale = new Vector3(8f, 1f, 100f);
            Teleport(new Vector3(0f, 30.1f, 0f));
            yield return new WaitForSeconds(0.25f);
            Assert.That(movement.StaminaFraction, Is.EqualTo(1f));

            PlayerNoise.Heard += RecordNoise;
            Press(keyboard.leftShiftKey);
            Press(keyboard.wKey);
            yield return null;
            Assert.That(movement.IsSprinting, Is.True);
            Assert.That(movement.CurrentSpeed, Is.EqualTo(settings.sprintSpeed).Within(0.01f));

            float sprintStart = Time.time;
            while (movement.IsSprinting && Time.time - sprintStart < settings.sprintDuration + 1f)
                yield return null;

            float exhaustedAt = Time.time;
            float sprintTime = exhaustedAt - sprintStart;
            Assert.That(sprintTime, Is.EqualTo(settings.sprintDuration).Within(0.2f));
            Assert.That(movement.StaminaFraction, Is.Zero);
            Assert.That(movement.CurrentSpeed, Is.EqualTo(settings.walkSpeed).Within(0.01f));
            Assert.That(noises.Exists(noise => noise.radius == settings.sprintNoiseRadius), Is.True);
            noises.Clear();

            while (movement.StaminaFraction < 1f && Time.time - exhaustedAt < settings.staminaRecoveryDuration + 1f)
            {
                Assert.That(movement.IsSprinting, Is.False);
                yield return null;
            }

            float recoveryTime = Time.time - exhaustedAt;
            Assert.That(recoveryTime, Is.EqualTo(settings.staminaRecoveryDuration).Within(0.2f));
            Assert.That(movement.StaminaFraction, Is.EqualTo(1f));
            yield return null;
            Assert.That(movement.IsSprinting, Is.False);
            Assert.That(noises, Is.Not.Empty);
            Assert.That(noises.TrueForAll(noise => noise.radius == settings.walkNoiseRadius), Is.True);

            Release(keyboard.leftShiftKey);
            yield return null;
            Press(keyboard.leftShiftKey);
            yield return null;
            Assert.That(movement.IsSprinting, Is.True);
            Debug.Log($"Спринт {sprintTime:F3} с, восстановление {recoveryTime:F3} с, " +
                $"радиус слышимости после истощения {noises[0].radius:F1} м.");
        }

        [UnityTest]
        public IEnumerator NoInput_StandsStillOnFloor()
        {
            yield return LoadScene();

            Vector3 start = player.transform.position;
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(controller.isGrounded);
            Assert.AreEqual(start.x, player.transform.position.x, 0.01f);
            Assert.AreEqual(start.z, player.transform.position.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator Footsteps_UseGroundDistanceAndStaySilentAgainstWall()
        {
            yield return LoadScene();
            Vector3 start = player.transform.position;
            Vector3 forward = player.transform.forward;
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.rotation = player.transform.rotation;
            wall.transform.localScale = new Vector3(4f, 3f, 1f);
            wall.transform.position = start + Vector3.up + forward * (controller.radius + 0.6f);
            Physics.SyncTransforms();

            PlayerNoise.Heard += RecordNoise;
            Press(keyboard.wKey);
            yield return new WaitForSeconds(settings.footstepDistance * 2f / settings.walkSpeed);
            Assert.That(noises, Is.Empty);

            Object.Destroy(wall);
            yield return new WaitForSeconds(settings.footstepDistance * 2f / settings.walkSpeed);
            Assert.That(noises.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(noises[0].radius, Is.EqualTo(settings.walkNoiseRadius));
            float firstStep = Vector3.Dot(noises[0].point - start, forward);
            Assert.That(firstStep, Is.EqualTo(settings.footstepDistance).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator MouseX_TurnsBody()
        {
            yield return LoadScene();

            float startYaw = player.transform.eulerAngles.y;

            // 100 пикселей вправо * чувствительность 0.1 = поворот на 10 градусов.
            Set(mouse.delta, new Vector2(100f, 0f));
            yield return null;
            Set(mouse.delta, Vector2.zero);
            yield return null;

            float turned = Mathf.DeltaAngle(startYaw, player.transform.eulerAngles.y);
            Assert.AreEqual(100f * settings.mouseSensitivity, turned, 0.5f);
        }

        [UnityTest]
        public IEnumerator MouseY_PitchIsClamped()
        {
            yield return LoadScene();

            Transform cameraTransform = player.transform.Find("PlayerCamera");

            // Резко тянем мышь вниз — камера должна остановиться на ограничении, а не перевернуться.
            Set(mouse.delta, new Vector2(0f, -5000f));
            yield return null;
            Set(mouse.delta, Vector2.zero);
            yield return null;

            float pitch = Mathf.DeltaAngle(0f, cameraTransform.localEulerAngles.x);
            Assert.AreEqual(settings.maxLookAngle, pitch, 0.5f);
        }

        [UnityTest]
        public IEnumerator C_TogglesCrouch()
        {
            yield return LoadScene();

            PressAndRelease(keyboard.cKey);
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(crouch.IsCrouching);
            Assert.AreEqual(settings.crouchHeight, controller.height, 0.01f);

            PressAndRelease(keyboard.cKey);
            yield return new WaitForSeconds(0.5f);

            Assert.IsFalse(crouch.IsCrouching);
            Assert.AreEqual(settings.standHeight, controller.height, 0.01f);
        }

        [UnityTest]
        public IEnumerator Crouched_MovesAtCrouchSpeed()
        {
            yield return LoadScene();

            PressAndRelease(keyboard.cKey);
            Press(keyboard.leftShiftKey);
            Press(keyboard.wKey);
            yield return new WaitForSeconds(0.3f);

            // Бег в приседе не включается.
            Assert.IsFalse(movement.IsSprinting);
            Assert.AreEqual(settings.crouchSpeed, movement.CurrentSpeed, 0.01f);
        }

        [UnityTest]
        public IEnumerator UnderLowCeiling_CannotStandUp()
        {
            yield return LoadScene();

            PressAndRelease(keyboard.cKey);
            yield return new WaitForSeconds(0.5f);

            // Переносим присевшего игрока под низкий потолок прохода.
            Teleport(new Vector3(-9f, 0f, -3f));
            yield return null;

            PressAndRelease(keyboard.cKey);
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(crouch.IsCrouching);
            Assert.AreEqual(settings.crouchHeight, controller.height, 0.01f);
        }

        [UnityTest]
        public IEnumerator E_OnItem_StealsIt()
        {
            yield return LoadScene();

            StealableItem item = Object.FindAnyObjectByType<StealableItem>();
            bool stolen = false;
            item.Stolen += () => stolen = true;

            // Ставим игрока перед подставкой и опускаем взгляд на предмет.
            Teleport(new Vector3(0f, 0f, 8.5f));
            yield return null;
            yield return TiltCamera(PitchTo(item.transform.position));

            PressAndRelease(keyboard.eKey);
            yield return null;
            yield return null;

            Assert.IsTrue(stolen);
            Assert.IsFalse(item.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator E_FarFromItem_DoesNothing()
        {
            yield return LoadScene();

            StealableItem item = Object.FindAnyObjectByType<StealableItem>();

            PressAndRelease(keyboard.eKey);
            yield return null;
            yield return null;

            Assert.IsTrue(item.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator E_OnBottle_TakesItIntoHand()
        {
            yield return LoadScene();

            ThrowableItem bottle = GameObject.Find("Bottle_1").GetComponent<ThrowableItem>();
            yield return PickUp(bottle);
            yield return new WaitForSeconds(0.3f);

            PlayerHands hands = player.GetComponentInChildren<PlayerHands>();
            Animator animator = hands.GetComponent<Animator>();
            Assert.IsTrue(hands.HasItem);
            Assert.AreEqual("HandSlot", bottle.transform.parent.name);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Hold"));
        }

        [UnityTest]
        public IEnumerator WalkingWithBottle_BottleStaysInHand()
        {
            yield return LoadScene();

            ThrowableItem bottle = GameObject.Find("Bottle_1").GetComponent<ThrowableItem>();
            yield return PickUp(bottle);
            Vector3 startPosition = bottle.transform.position;

            Press(keyboard.wKey);
            yield return new WaitForSeconds(0.5f);
            Release(keyboard.wKey);
            yield return null;

            // Бутылка должна уйти вместе с игроком и остаться точно в точке хвата.
            Transform handSlot = bottle.transform.parent;
            Assert.AreEqual(0f, Vector3.Distance(bottle.transform.position, handSlot.position), 0.01f);
            Assert.Greater(Vector3.Distance(bottle.transform.position, startPosition), 1f);
        }

        [UnityTest]
        public IEnumerator LeftClick_ThrowsBottleAtAnimationMoment()
        {
            yield return LoadScene();

            ThrowableItem bottle = GameObject.Find("Bottle_1").GetComponent<ThrowableItem>();
            Vector3? impactPoint = null;
            bottle.Landed += point => impactPoint = point;
            PlayerNoise.Heard += RecordNoise;
            yield return PickUp(bottle);

            // Возвращаем взгляд на горизонт и бросаем.
            float pitch = Mathf.DeltaAngle(0f, player.transform.Find("PlayerCamera").localEulerAngles.x);
            yield return TiltCamera(-pitch);
            // Даём руке подняться в позу «держит предмет» (переход длится 0.15 с).
            yield return new WaitForSeconds(0.3f);
            PlayerHands hands = player.GetComponentInChildren<PlayerHands>();
            PressAndRelease(mouse.leftButton);
            yield return new WaitForSeconds(0.15f);

            // Идёт замах — бутылка ещё в руке.
            Assert.IsTrue(hands.HasItem);
            Assert.That(noises, Is.Empty);
            Assert.IsTrue(hands.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Throw"));

            yield return new WaitForSeconds(1.5f);

            Assert.IsFalse(hands.HasItem);
            Assert.IsNull(bottle.transform.parent);
            Assert.IsTrue(impactPoint.HasValue);
            Assert.That(noises.Count, Is.EqualTo(1));
            Assert.That(noises[0].point, Is.EqualTo(impactPoint.Value));
            Assert.That(noises[0].radius, Is.EqualTo(16f));
            float distance = Vector3.Distance(player.transform.position, bottle.transform.position);
            Assert.Greater(distance, 3f);
        }

        [UnityTest]
        public IEnumerator GlassCrunchReusesSourceWhenPreviousSoundEnds()
        {
            yield return LoadScene();
            var prefab = AssetDatabase.LoadAssetAtPath<BrokenGlass>("Assets/_Project/Prefabs/BrokenGlass.prefab");
            var glass = Object.Instantiate(prefab, new Vector3(0, 30, 50), Quaternion.identity);
            glass.SendMessage("Crunch", glass.transform.position);
            var first = glass.GetComponentInChildren<AudioSource>();
            Assert.IsNotNull(first);
            Assert.IsNotNull(first.clip);
            first.Stop();

            var nextStep = glass.transform.position + Vector3.right;
            glass.SendMessage("Crunch", nextStep);
            var sources = glass.GetComponentsInChildren<AudioSource>();
            Assert.AreEqual(1, sources.Length);
            Assert.AreSame(first, sources[0]);
            Assert.AreEqual(nextStep, sources[0].transform.position);
        }

        [UnityTest]
        public IEnumerator WallHitLaunchesBottlePartsAndOnlyMovingFeetOnSettledGlassCrunch()
        {
            yield return LoadScene();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0, 29.5f, 50);
            floor.transform.localScale = new Vector3(8, 1, 10);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0, 31.5f, 54);
            wall.transform.localScale = new Vector3(8, 3, 0.25f);
            var prefab = AssetDatabase.LoadAssetAtPath<ThrowableItem>("Assets/_Project/Prefabs/Bottle.prefab");
            var bottle = Object.Instantiate(prefab, new Vector3(0, 31.4f, 52), Quaternion.identity);
            Vector3 fracturePosition = default;
            Quaternion fractureRotation = Quaternion.identity;
            bool fragmentsLaunched = false;
            bottle.Landed += _ =>
            {
                var group = Object.FindAnyObjectByType<BrokenGlass>();
                fracturePosition = group.transform.position;
                fractureRotation = group.transform.rotation;
                foreach (var piece in group.GetComponentsInChildren<Rigidbody>())
                    fragmentsLaunched |= piece.linearVelocity.sqrMagnitude > 1f && piece.angularVelocity.sqrMagnitude > 1f;
            };
            PlayerNoise.Heard += RecordNoise;
            bottle.Throw(Vector3.forward * 10);
            var bottleBody = bottle.GetComponent<Rigidbody>();
            bottleBody.angularVelocity = Vector3.right * 5;
            yield return new WaitForSeconds(0.65f);

            Assert.IsFalse(bottle.gameObject.activeSelf);
            Assert.That(noises.Count, Is.EqualTo(1));
            Assert.That(noises[0].radius, Is.EqualTo(16f));
            Assert.That(noises[0].point.z, Is.EqualTo(wall.GetComponent<Collider>().bounds.min.z).Within(0.05f));
            Assert.Greater(noises[0].point.y, 30.5f);
            Assert.That(Vector3.Distance(noises[0].point, fracturePosition), Is.LessThan(0.31f));
            Assert.That(Quaternion.Angle(Quaternion.identity, fractureRotation), Is.GreaterThan(15f));
            Assert.IsTrue(fragmentsLaunched);
            var glass = Object.FindAnyObjectByType<BrokenGlass>();
            Assert.IsNotNull(glass);
            Assert.NotNull(glass.transform.Find("Neck"));
            Assert.NotNull(glass.transform.Find("Base"));
            var shards = glass.GetComponentsInChildren<GlassShard>();
            Assert.Greater(shards.Length, 8);
            yield return new WaitForSeconds(4f);
            foreach (GlassShard shard in shards)
            {
                Assert.IsTrue(shard.IsSettled, shard.name);
                Assert.That(shard.Shape.bounds.min.y, Is.EqualTo(30f).Within(0.04f));
                Assert.Less(shard.Shape.bounds.max.z, noises[0].point.z + 0.02f);
            }

            Vector3 center = glass.transform.Find("Base").GetComponent<Collider>().bounds.center;
            noises.Clear();
            Teleport(new Vector3(center.x - 0.16f, 30.08f, center.z));
            player.transform.rotation = Quaternion.identity;
            PressAndRelease(keyboard.cKey);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(crouch.IsCrouching);
            Assert.That(noises, Is.Empty);

            Press(keyboard.dKey);
            float until = Time.time + 1f;
            while (noises.Count == 0 && Time.time < until)
                yield return null;
            Release(keyboard.dKey);
            Assert.That(noises.Count, Is.EqualTo(1));
            Assert.That(noises[0].radius, Is.EqualTo(12f));
            bool hitRealShard = false;
            foreach (GlassShard shard in shards)
                hitRealShard |= shard.Shape.Raycast(new Ray(noises[0].point + Vector3.up * 0.1f, Vector3.down), out _, 0.24f);
            Assert.IsTrue(hitRealShard);
            yield return new WaitForSeconds(0.35f);
            Assert.That(noises.Count, Is.EqualTo(1), "Стояние на стекле не шумит.");
        }

        [UnityTest]
        public IEnumerator StationGlove_ClosesOnPickupAndRelaxesAfterThrow()
        {
            yield return LoadScene("Assets/_Project/Scenes/Levels/Sector1_Main.unity");

            var hands = player.GetComponentInChildren<PlayerHands>();
            var rightHand = hands.transform.Find("ArmRight/CoverallArm").GetComponent<MeshFilter>();
            Mesh relaxed = rightHand.sharedMesh;
            Assert.Greater(relaxed.vertexCount, 1000);
            Material gloves = rightHand.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.IsNotNull(gloves.GetTexture("_BaseMap"));
            Assert.IsNotNull(gloves.GetTexture("_BumpMap"));
            Assert.IsNotNull(gloves.GetTexture("_MetallicGlossMap"));
            var bottle = GameObject.Find("Bottle_1").GetComponent<ThrowableItem>();
            Vector3 position = bottle.ItemCollider.bounds.center;
            Teleport(new Vector3(position.x, 0.06f, position.z - 1f));
            yield return new WaitForSeconds(0.1f);
            yield return TiltCamera(PitchTo(bottle.ItemCollider.bounds.center));
            PressAndRelease(keyboard.eKey);
            yield return null;
            yield return null;
            Assert.AreSame(bottle, hands.HeldItem);
            Assert.AreNotSame(relaxed, rightHand.sharedMesh);

            float pitch = Mathf.DeltaAngle(0f, player.transform.Find("PlayerCamera").localEulerAngles.x);
            yield return TiltCamera(-pitch);
            yield return new WaitForSeconds(0.3f);
            PlayerNoise.Heard += RecordNoise;
            PressAndRelease(mouse.leftButton);
            yield return new WaitForSeconds(1.8f);
            Assert.IsFalse(hands.HasItem);
            Assert.IsNull(bottle.transform.parent);
            Assert.AreSame(relaxed, rightHand.sharedMesh);
            Assert.IsFalse(bottle.gameObject.activeSelf);
            Assert.IsNotNull(Object.FindAnyObjectByType<BrokenGlass>());
            Assert.That(noises.Count, Is.EqualTo(1));
            Assert.That(noises[0].radius, Is.EqualTo(16f));
        }

        [UnityTest]
        public IEnumerator LeftClick_WithEmptyHands_DoesNothing()
        {
            yield return LoadScene();

            PlayerHands hands = player.GetComponentInChildren<PlayerHands>();
            PressAndRelease(mouse.leftButton);
            yield return new WaitForSeconds(0.2f);

            Assert.IsFalse(hands.HasItem);
            Assert.IsTrue(hands.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Idle"));
        }

        // Подойти к бутылке на полу, посмотреть на неё и нажать E.
        private IEnumerator PickUp(ThrowableItem item)
        {
            Vector3 itemPosition = item.transform.position;
            Teleport(new Vector3(itemPosition.x, 0f, itemPosition.z - 1f));
            // Ждём, пока капсула «сядет» на пол: от высоты камеры зависит угол наклона на бутылку.
            yield return new WaitForSeconds(0.1f);
            yield return TiltCamera(PitchTo(itemPosition));
            PressAndRelease(keyboard.eKey);
            yield return null;
            yield return null;
        }

        // На сколько градусов опустить камеру, чтобы смотреть на точку прямо перед игроком.
        private float PitchTo(Vector3 target)
        {
            Transform cameraTransform = player.transform.Find("PlayerCamera");
            Vector3 toTarget = target - cameraTransform.position;
            return Mathf.Atan2(-toTarget.y, toTarget.z) * Mathf.Rad2Deg;
        }

        // Наклонить камеру движением мыши: плюс — вниз, минус — вверх.
        private IEnumerator TiltCamera(float degreesDown)
        {
            Set(mouse.delta, new Vector2(0f, -degreesDown / settings.mouseSensitivity));
            yield return null;
            Set(mouse.delta, Vector2.zero);
            yield return null;
        }

        // CharacterController не даёт просто поменять позицию — на время переноса его выключаем.
        private void Teleport(Vector3 position)
        {
            controller.enabled = false;
            player.transform.SetPositionAndRotation(position, Quaternion.identity);
            controller.enabled = true;
        }
    }
}
#endif
