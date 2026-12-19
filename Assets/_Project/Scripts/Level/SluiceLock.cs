namespace MyTestDip.Level
{
    // Правило замка шлюза из docs/LEVEL.md (сектор 1): панель шлюза можно открыть
    // по ключ-карте (вариант «Верх») или в аварийном режиме — контур обесточен
    // и у игрока есть аварийная рукоятка (вариант «Низ»).
    // Чистый класс без MonoBehaviour — его проверяют тесты EditMode.
    public static class SluiceLock
    {
        public static bool CanUsePanel(bool hasCard, bool circuitPowered, bool hasHandle)
        {
            if (hasCard) return true;
            return !circuitPowered && hasHandle;
        }

        // Подсказка игроку, чего не хватает. null — если панель уже можно открыть.
        public static string WhyLocked(bool hasCard, bool circuitPowered, bool hasHandle)
        {
            if (CanUsePanel(hasCard, circuitPowered, hasHandle)) return null;
            if (circuitPowered) return "Панель шлюза под током: нужна ключ-карта или обесточить контур (предохранитель в энергоузле)";
            return "Контур обесточен: панель открывается аварийной рукояткой (склад)";
        }
    }
}
