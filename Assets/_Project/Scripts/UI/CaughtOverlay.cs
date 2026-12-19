using System;
using MyTestDip.AI.Behaviors;
using MyTestDip.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MyTestDip.UI
{
    public sealed class CaughtOverlay : MonoBehaviour
    {
        private const float SparkDuration = 0.17f;
        private const float FallAt = 0.20f;
        private const float ImpactAt = 0.99f;
        private const float LidsStart = 0.87f;
        private const float LidsEnd = 1.54f;
        private const float RevealAt = 1.68f;

        private static readonly Color32 SelectedColor = new Color32(52, 104, 120, 255);
        private static readonly Color32 ButtonColor = new Color32(28, 52, 66, 255);
        private static CaughtOverlay current;
        private Action onContinue;
        private Action onRestart;
        private Transform cameraView;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private Vector3 floorPosition;
        private Transform hands;
        private Vector3 handsPosition;
        private Quaternion handsRotation;
        private float elapsed;
        private GuardStunner sparkingStunner;
        private CaptureAudio sound;
        private bool impactPlayed;

        private Image background;
        private RectTransform upperLid;
        private RectTransform lowerLid;
        private Texture2D lidTexture;
        private GameObject panel;
        private Text title;
        private Text secondLabel;
        private Image continueButton;
        private Image menuButton;
        private int selected;
        private int pressed = -1;
        private bool menuOpen;

        public static void Show(GuardAgent guard, Transform cameraView, Action onContinue, Action onRestart)
        {
            if (current != null)
                return;

            var root = new GameObject("Экран поимки", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler));
            current = root.AddComponent<CaughtOverlay>();
            current.onContinue = onContinue;
            current.onRestart = onRestart;
            current.cameraView = cameraView;
            current.BuildScreen();

            if (cameraView == null)
            {
                current.Reveal();
                return;
            }

            current.startPosition = cameraView.localPosition;
            current.startRotation = cameraView.localRotation;
            current.floorPosition = FindFloorView(cameraView);
            PlayerHands playerHands = cameraView.GetComponentInChildren<PlayerHands>();
            if (playerHands != null)
            {
                current.hands = playerHands.transform;
                current.handsPosition = current.hands.localPosition;
                current.handsRotation = current.hands.localRotation;
            }
            current.sound = CaptureAudio.GetOrCreate();
            current.Fire(guard);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Fire(GuardAgent guard)
        {
            Vector3 emitter = guard != null ? guard.transform.position + Vector3.up * 1.35f : cameraView.position;
            GuardStunner stunner = guard != null ? guard.GetComponent<GuardStunner>() : null;
            if (stunner != null && stunner.InHand)
            {
                emitter = stunner.DischargePosition;
                stunner.PresentSpark(true);
                sparkingStunner = stunner;
            }
            sound.PlayCrack(emitter, this);
        }

        private void StopSpark()
        {
            if (sparkingStunner != null)
                sparkingStunner.PresentSpark(false);
            sparkingStunner = null;
        }

        private void BuildScreen()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            background = gameObject.AddComponent<Image>();
            background.color = Color.clear;
            lidTexture = CreateLidTexture();
            upperLid = CreateLid("Верхнее веко", false);
            lowerLid = CreateLid("Нижнее веко", true);
            CloseLids(0f);
            panel = CreateRect("Действия", transform, new Vector2(660, 300), 0).gameObject;
            Font font = Resources.Load<Font>("StationMap/IBMPlexMono-Regular");
            var titleRect = CreateRect("Заголовок", panel.transform, new Vector2(660, 80), 105);
            title = AddText(titleRect, "Вас поймали", font, 48);

            continueButton = CreateButton("Продолжить", "Продолжить с контрольной точки", font, 0);
            menuButton = CreateButton("Меню", "Меню", font, -82);
            secondLabel = menuButton.GetComponentInChildren<Text>();
            panel.SetActive(false);
        }

        private Image CreateButton(string name, string caption, Font font, float y)
        {
            var rect = CreateRect(name, panel.transform, new Vector2(550, 68), y);
            var image = rect.gameObject.AddComponent<Image>();
            var label = CreateRect("Подпись", rect, rect.sizeDelta, 0);
            AddText(label, caption, font, 23);
            return image;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 size, float y)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(0, y);
            return rect;
        }

        private static Text AddText(RectTransform rect, string value, Font font, int size)
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        private void Update()
        {
            if (panel.activeSelf)
                ReadButtons();
        }

        private void LateUpdate()
        {
            if (!panel.activeSelf)
                UpdateFall();
        }

        private void UpdateFall()
        {
            // Мировая физика стоит на паузе, поэтому эффект идёт по времени интерфейса.
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.08f);
            if (sparkingStunner != null && elapsed >= SparkDuration)
                StopSpark();

            if (cameraView != null)
                MoveCamera();

            if (!impactPlayed && elapsed >= ImpactAt && cameraView != null)
            {
                impactPlayed = true;
                sound.PlayImpact(cameraView.position - Vector3.up * 0.17f, this);
            }

            float closing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LidsStart, LidsEnd, elapsed));
            CloseLids(closing);
            background.color = new Color(0f, 0f, 0f, Mathf.Lerp(0f, 1f, closing * closing));
            if (elapsed >= RevealAt)
                Reveal();
        }

        private void MoveCamera()
        {
            float t = Mathf.InverseLerp(FallAt, ImpactAt, elapsed);
            float drop = t * t;
            float rebound = Bump(elapsed - ImpactAt, 0.23f);
            cameraView.localPosition = Vector3.Lerp(startPosition, floorPosition, drop) + Vector3.up * (0.055f * rebound);
            // Сохраняем направление игрока. При падении камера лишь опускается и накреняется.
            Quaternion fallen = startRotation * Quaternion.Euler(20f, 0f, -72f);
            cameraView.localRotation = Quaternion.Slerp(startRotation, fallen, drop);

            float shock = Bump(elapsed - 0.035f, 0.09f) - 0.46f * Bump(elapsed - 0.14f, 0.12f);
            cameraView.localPosition += Vector3.up * (shock * 0.055f);
            cameraView.localRotation *= Quaternion.Euler(5.5f * shock, 0f, 6f * shock + 2.5f * rebound);

            if (hands != null)
            {
                float flinch = Bump(elapsed, 0.12f) - 0.4f * Bump(elapsed - 0.13f, 0.14f);
                hands.localPosition = handsPosition + new Vector3(0.035f, 0.065f, -0.07f) * flinch;
                hands.localRotation = handsRotation * Quaternion.Euler(-15f * flinch, 0f, -7f * flinch);
            }
        }

        private static float Bump(float time, float duration)
        {
            if (time <= 0f || time >= duration)
                return 0f;
            return Mathf.Sin(Mathf.PI * time / duration);
        }

        private static Vector3 FindFloorView(Transform view)
        {
            Transform body = view.parent;
            Vector3 local = view.localPosition;
            float floorHeight = 0f;
            PhysicsScene scene = body.gameObject.scene.GetPhysicsScene();
            Vector3 start = body.TransformPoint(local.x, 0.18f, local.z);
            if (scene.Raycast(start, Vector3.down, out RaycastHit hit, 2f,
                    Physics.AllLayers, QueryTriggerInteraction.Ignore))
                floorHeight = body.InverseTransformPoint(hit.point).y;
            local.y = Mathf.Min(local.y, floorHeight + 0.28f);
            return local;
        }

        private RectTransform CreateLid(string name, bool mirror)
        {
            var lid = CreateRect(name, transform, Vector2.zero, 0f);
            var graphic = lid.gameObject.AddComponent<RawImage>();
            graphic.texture = lidTexture;
            graphic.raycastTarget = false;
            if (mirror)
                graphic.uvRect = new Rect(0f, 1f, 1f, -1f);
            return lid;
        }

        private static Texture2D CreateLidTexture()
        {
            const int width = 64;
            const int height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float side = Mathf.Abs(2f * x / (width - 1) - 1f);
                float edge = 0.15f * (1f - side * side);
                for (int y = 0; y < height; y++)
                {
                    float alpha = Mathf.InverseLerp(edge, edge + 0.055f, (float)y / (height - 1));
                    pixels[y * width + x] = new Color32(0, 0, 0, (byte)(255f * alpha));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void CloseLids(float progress)
        {
            float size = progress * 0.56f;
            upperLid.anchorMin = new Vector2(0f, 1f - size);
            upperLid.anchorMax = Vector2.one;
            lowerLid.anchorMin = Vector2.zero;
            lowerLid.anchorMax = new Vector2(1f, size);
            upperLid.offsetMin = upperLid.offsetMax = Vector2.zero;
            lowerLid.offsetMin = lowerLid.offsetMax = Vector2.zero;
        }

        private void Reveal()
        {
            background.color = Color.black;
            upperLid.gameObject.SetActive(false);
            lowerLid.gameObject.SetActive(false);
            panel.SetActive(true);
            Highlight();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ReadButtons()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 point = mouse.position.ReadValue();
                int hovered = HitButton(point);
                if (hovered >= 0 && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.wasPressedThisFrame))
                    selected = hovered;
                if (mouse.leftButton.wasPressedThisFrame)
                    pressed = hovered;
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    bool clicked = pressed >= 0 && pressed == hovered;
                    pressed = -1;
                    if (clicked)
                    {
                        Activate(hovered);
                        return;
                    }
                }
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                    keyboard.tabKey.wasPressedThisFrame)
                    selected = 1 - selected;
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                    keyboard.spaceKey.wasPressedThisFrame)
                {
                    Activate(selected);
                    return;
                }
            }
            Highlight();
        }

        private int HitButton(Vector2 point)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(continueButton.rectTransform, point))
                return 0;
            if (RectTransformUtility.RectangleContainsScreenPoint(menuButton.rectTransform, point))
                return 1;
            return -1;
        }

        private void Highlight()
        {
            continueButton.color = selected == 0 ? SelectedColor : ButtonColor;
            menuButton.color = selected == 1 ? SelectedColor : ButtonColor;
        }

        private void Activate(int button)
        {
            if (button == 1 && !menuOpen)
            {
                menuOpen = true;
                selected = 0;
                title.text = "Космическая станция";
                secondLabel.text = "Новая игра";
                Highlight();
                return;
            }

            gameObject.SetActive(false);
            Destroy(gameObject);
            if (button == 0)
                onContinue.Invoke();
            else
                onRestart.Invoke();
        }

        private void OnDisable()
        {
            StopSpark();
            if (sound != null)
                sound.StopPlayback();
            if (current == this)
                current = null;
        }

        private void OnDestroy()
        {
            if (lidTexture != null)
                Destroy(lidTexture);
        }
    }
}
