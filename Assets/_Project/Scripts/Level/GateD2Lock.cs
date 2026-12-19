namespace MyTestDip.Level
{
    // Правила шлюза Д2 из docs/LEVEL.md (раздел 5):
    // «Карты»  — красная карта К2 открывает панель «код»;
    // «Взлом» — рубильник АВАР включён, затем терминал РАЗБЛ. Д2 (нужна синяя карта К1) разблокирует панель.
    // Чистый класс без MonoBehaviour — его проверяют тесты EditMode.
    public static class GateD2Lock
    {
        // Подсказка, почему терминал не срабатывает. null — терминал можно использовать.
        public static string TerminalWhyLocked(bool emergencyOn, bool hasBlueCard)
        {
            if (!emergencyOn) return "Терминал обесточен: включи рубильник АВАР в генераторной";
            if (!hasBlueCard) return "Терминал требует синюю карту К1 (кабинет врача)";
            return null;
        }

        public static bool CanUsePanel(bool hasRedCard, bool terminalUnlocked)
        {
            return hasRedCard || terminalUnlocked;
        }

        public static string PanelWhyLocked(bool hasRedCard, bool terminalUnlocked)
        {
            if (CanUsePanel(hasRedCard, terminalUnlocked)) return null;
            return "Панель шлюза заблокирована: нужна красная карта К2 или разблокировка с терминала в серверной";
        }
    }
}
