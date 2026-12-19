using System.Collections.Generic;
using MyTestDip.Level;
using UnityEngine;
using UnityEngine.UI;

namespace MyTestDip.UI
{
    internal sealed class StationMapView
    {
        internal static readonly Vector2 DiagramSize = new Vector2(1056f, 768f);

        private static readonly Color32 PanelColor = new Color32(8, 22, 30, 249);
        private static readonly Color32 PlotColor = new Color32(6, 15, 23, 255);
        private static readonly Color32 FrameColor = new Color32(47, 89, 98, 255);
        private static readonly Color32 Accent = new Color32(108, 219, 205, 255);
        private static readonly Color32 LabelColor = new Color32(223, 245, 241, 255);
        private static readonly Color32 RoomColor = new Color32(13, 47, 56, 207);
        private static readonly Color32 CorridorColor = new Color32(13, 34, 45, 188);
        private static readonly Color32 ZoneBorder = new Color32(70, 154, 158, 235);
        private static readonly Color32 FreePassage = new Color32(109, 253, 163, 255);
        private static readonly Color32 RestrictedPassage = new Color32(255, 108, 112, 255);
        private static readonly Color32 PlayerColor = new Color32(255, 205, 96, 255);

        private readonly RectTransform overlay;
        private readonly RectTransform tablet;
        private readonly RectTransform zones;
        private readonly RectTransform itemMarkers;
        private readonly RectTransform marker;
        private readonly Font font;
        private readonly List<StationMapPassage> passages;

        public bool IsOpen
        {
            get => overlay.gameObject.activeSelf;
            set
            {
                if (value)
                    tablet.anchoredPosition = new Vector2(0f, -360f);
                overlay.gameObject.SetActive(value);
            }
        }

        public StationMapView(GameObject canvasObject, float pixelsPerMeter, List<StationMapPassage> passages)
        {
            this.passages = passages;
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 1000f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            font = Resources.Load<Font>("StationMap/IBMPlexMono-Regular");
            overlay = CreateImage(canvas.transform, "Затемнение", new Color32(1, 8, 14, 122));
            Stretch(overlay);
            tablet = CreateTablet(overlay);
            RectTransform panel = Block(tablet, "Панель", PanelColor, 0f, 0f, 1152f, 908f);
            CreateHeader(panel);

            RectTransform plot = Block(panel, "Карта станции", PlotColor, 0f, -23f, 1100f, 808f);
            CreateGrid(plot, pixelsPerMeter * 4f);
            zones = CreateRect(plot, "Зоны");
            DrawPassages(CreateRect(plot, "Проёмы"));
            itemMarkers = CreateRect(plot, "Предметы");

            marker = Block(plot, "Игрок", new Color32(255, 205, 96, 70), 0f, 0f, 26f, 26f);
            marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
            RectTransform rim = Block(marker, "Обводка", PlayerColor, 0f, 0f, 17f, 17f);
            Block(rim, "Обводка внутри", PlotColor, 0f, 0f, 14f, 14f);
            Block(marker, "Метка", PlayerColor, 0f, 0f, 9f, 9f);
            IsOpen = false;
        }

        public void MoveMarker(Vector2 position)
        {
            marker.anchoredPosition = position;
            float step = 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime);
            tablet.anchoredPosition = Vector2.Lerp(tablet.anchoredPosition, Vector2.zero, step);
        }

        public void AddZone(RoomId room, Vector2 min, Vector2 max)
        {
            string label = ZoneLabel(room);
            bool corridor = room == RoomId.Med_LowerCorridor || room == RoomId.Med_CentralCorridor
                || room == RoomId.Med_WestCorridor || room == RoomId.Med_UpperCorridor
                || room == RoomId.Med_EastCorridor;
            Vector2 center = (min + max) * 0.5f;
            Vector2 size = max - min;
            RectTransform zone = Block(zones, label.Replace('\n', ' '), corridor ? CorridorColor : RoomColor,
                center.x, center.y, size.x, size.y);

            DrawWall(zone, center, min.x, max.x, min.y, true);
            DrawWall(zone, center, min.x, max.x, max.y, true);
            DrawWall(zone, center, min.y, max.y, min.x, false);
            DrawWall(zone, center, min.y, max.y, max.x, false);

            RectTransform caption = CreateText(zone, label, corridor ? 19 : 21, LabelColor);
            Stretch(caption);
            float captionOffset = corridor ? 0f : 21f;
            caption.offsetMin = new Vector2(4f, 2f - captionOffset);
            caption.offsetMax = new Vector2(-4f, -2f - captionOffset);
        }

        private void DrawWall(RectTransform room, Vector2 center, float start, float end, float fixedAxis, bool alongX)
        {
            float drawnTo = start;
            foreach (StationMapPassage passage in passages)
            {
                float crossAxis = alongX ? passage.Center.y : passage.Center.x;
                if (passage.AlongX != alongX || Mathf.Abs(crossAxis - fixedAxis) > 0.1f)
                    continue;

                float alongAxis = alongX ? passage.Center.x : passage.Center.y;
                float from = Mathf.Max(start, alongAxis - passage.Width * 0.5f);
                float to = Mathf.Min(end, alongAxis + passage.Width * 0.5f);
                if (to <= from)
                    continue;

                DrawWallSegment(room, center, drawnTo, from, fixedAxis, alongX);
                drawnTo = Mathf.Max(drawnTo, to);
            }

            DrawWallSegment(room, center, drawnTo, end, fixedAxis, alongX);
        }

        private static void DrawWallSegment(RectTransform room, Vector2 center, float start, float end,
            float fixedAxis, bool alongX)
        {
            if (end <= start)
                return;

            const float thickness = 1.2f;
            float middle = (start + end) * 0.5f;
            Vector2 position = alongX ? new Vector2(middle, fixedAxis) : new Vector2(fixedAxis, middle);
            position -= center;
            Block(room, "Стена", ZoneBorder, position.x, position.y,
                alongX ? end - start : thickness, alongX ? thickness : end - start);
        }

        private void DrawPassages(RectTransform layer)
        {
            foreach (StationMapPassage passage in passages)
            {
                if (passage.IsJunction)
                    continue;

                Color color = passage.RequiresAccess ? RestrictedPassage : FreePassage;
                string name = passage.RequiresAccess ? "Проём с доступом" : "Свободный проём";
                RectTransform opening = CreateRect(layer, name);
                opening.anchoredPosition = passage.Center;
                if (!passage.AlongX)
                    opening.localRotation = Quaternion.Euler(0f, 0f, 90f);

                float end = passage.Width * 0.5f;
                Block(opening, "Косяк", color, -end, 0f, 3f, 11f);
                Block(opening, "Косяк", color, end, 0f, 3f, 11f);
                if (passage.RequiresAccess)
                    Block(opening, "Ограниченный доступ", color, 0f, 0f, passage.Width - 8f, 2f);
            }
        }

        private RectTransform CreateTablet(Transform parent)
        {
            RectTransform caseRoot = CreateRect(parent, "Планшет");
            Round(caseRoot, "Тень корпуса", new Color32(0, 0, 0, 145), 0f, -10f, 1260f, 967f, 43f);
            Round(caseRoot, "Внешняя кромка", new Color32(77, 91, 96, 255), 0f, 0f, 1248f, 962f, 40f);
            Round(caseRoot, "Корпус", new Color32(32, 41, 47, 255), 0f, 0f, 1242f, 957f, 37f);
            Round(caseRoot, "Рамка стекла", new Color32(9, 14, 19, 255), 0f, 0f, 1174f, 926f, 24f);

            Round(caseRoot, "Накладка слева", new Color32(17, 25, 31, 255), -603f, 0f, 31f, 760f, 13f);
            Round(caseRoot, "Накладка справа", new Color32(17, 25, 31, 255), 603f, 0f, 31f, 760f, 13f);
            Round(caseRoot, "Индикатор питания", Accent, 603f, 340f, 8f, 16f, 4f);
            Round(caseRoot, "Кнопка корпуса", new Color32(79, 92, 98, 255), 603f, 0f, 11f, 44f, 5f);

            for (int i = 0; i < 4; i++)
                Round(caseRoot, "Решётка динамика", new Color32(70, 84, 89, 255), -603f,
                    -22f + i * 14f, 13f, 4f, 2f);

            return caseRoot;
        }

        private static void Round(Transform parent, string name, Color color,
            float x, float y, float width, float height, float radius)
        {
            RectTransform rect = CreateRect(parent, name);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            TabletSurface surface = rect.gameObject.AddComponent<TabletSurface>();
            surface.Radius = radius;
            surface.color = color;
            surface.raycastTarget = false;
        }

        public RectTransform CreateItemMarker(string label)
        {
            RectTransform pin = Block(itemMarkers, label, Accent, 0f, 0f, 11f, 11f);
            Block(pin, "Середина", PlotColor, 0f, 0f, 7f, 7f);
            RectTransform caption = Block(pin, "Подпись", PlotColor, 0f, 20f, 0f, 22f);
            RectTransform text = CreateText(caption, label, 16, Accent);
            caption.sizeDelta = new Vector2(text.GetComponent<Text>().preferredWidth + 12f, 22f);
            Stretch(text);
            return pin;
        }

        public void MoveItemMarker(RectTransform pin, Vector2 position)
        {
            pin.anchoredPosition = position;
            RectTransform caption = (RectTransform)pin.Find("Подпись");
            float limit = DiagramSize.x * 0.5f - caption.sizeDelta.x * 0.5f;
            float offset = Mathf.Clamp(position.x, -limit, limit) - position.x;
            caption.anchoredPosition = new Vector2(offset, position.y > DiagramSize.y * 0.5f - 30f ? -20f : 20f);
        }

        private void CreateHeader(RectTransform panel)
        {
            Block(panel, "Верхняя рамка", FrameColor, 0f, 453f, 1152f, 2f);
            Block(panel, "Нижняя рамка", FrameColor, 0f, -453f, 1152f, 2f);
            Block(panel, "Левый край", FrameColor, -575f, 0f, 2f, 908f);
            Block(panel, "Правый край", FrameColor, 575f, 0f, 2f, 908f);
            Block(panel, "Верхний акцент", Accent, -512f, 452f, 128f, 3f);
            Block(panel, "Нижний акцент", Accent, 512f, -452f, 128f, 3f);
            Block(panel, "Акцент заголовка", Accent, -548f, 413f, 4f, 27f);
            Block(panel, "Разделитель", FrameColor, 0f, 382f, 1100f, 1f);

            RectTransform title = CreateText(panel, "КАРТА СТАНЦИИ", 29, LabelColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.anchoredPosition = new Vector2(-292f, 413f);
            title.sizeDelta = new Vector2(480f, 38f);

            DrawLegend(panel, "Открыто", FreePassage, 28f);
            DrawLegend(panel, "Нужен доступ", RestrictedPassage, 195f);

            RectTransform key = Block(panel, "Клавиша", RoomColor, 435f, 413f, 36f, 32f);
            RectTransform keyText = CreateText(key, "M", 20, Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(keyText);
            RectTransform close = CreateText(panel, "Закрыть", 18, LabelColor, TextAnchor.MiddleLeft);
            close.anchoredPosition = new Vector2(507f, 413f);
            close.sizeDelta = new Vector2(86f, 32f);
        }

        private void DrawLegend(RectTransform panel, string text, Color color, float x)
        {
            Block(panel, "Цвет проёма", color, x, 413f, 10f, 10f);
            RectTransform label = CreateText(panel, text, 16, LabelColor, TextAnchor.MiddleLeft);
            label.anchoredPosition = new Vector2(x + 88f, 413f);
            label.sizeDelta = new Vector2(150f, 28f);
        }

        private static void CreateGrid(RectTransform plot, float spacing)
        {
            RectTransform grid = CreateRect(plot, "Сетка");
            Color32 color = new Color32(64, 136, 149, 62);
            float halfWidth = plot.sizeDelta.x * 0.5f;
            float halfHeight = plot.sizeDelta.y * 0.5f;

            for (float x = -DiagramSize.x * 0.5f; x < halfWidth; x += spacing)
                Block(grid, "Линия X", color, x, 0f, 1f, plot.sizeDelta.y);
            for (float y = -DiagramSize.y * 0.5f; y < halfHeight; y += spacing)
                Block(grid, "Линия Z", color, 0f, y, plot.sizeDelta.x, 1f);
        }

        private RectTransform CreateText(Transform parent, string content, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            RectTransform rect = CreateRect(parent, content.Replace('\n', ' '));
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.text = content;
            return rect;
        }

        private static RectTransform Block(Transform parent, string name, Color color,
            float x, float y, float width, float height)
        {
            RectTransform rect = CreateImage(parent, name, color);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static RectTransform CreateImage(Transform parent, string name, Color color)
        {
            RectTransform rect = CreateRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)item.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static string ZoneLabel(RoomId room)
        {
            return room switch
            {
                RoomId.Med_Sluice => "Шлюз",
                RoomId.Med_Pocket => "Карман",
                RoomId.Med_Reception => "Приёмная",
                RoomId.Med_Wards => "Палаты",
                RoomId.Med_Doctor => "Кабинет врача",
                RoomId.Med_LowerCorridor => "Нижний\nкоридор",
                RoomId.Med_Storage => "Склад",
                RoomId.Med_CentralCorridor => "Центральный коридор",
                RoomId.Med_Generator => "Генераторная",
                RoomId.Med_WestCorridor => "Зап.\nкоридор",
                RoomId.Med_Server => "Серверная",
                RoomId.Med_UpperCorridor => "Верхний коридор",
                RoomId.Med_EastCorridor => "Вост.\nкоридор",
                RoomId.Med_BioLab => "Биолаборатория",
                RoomId.Med_Transit => "Транзит",
                RoomId.Med_Vault => "Хранилище",
                _ => room.ToString()
            };
        }
    }
}
