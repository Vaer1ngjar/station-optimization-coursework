namespace MyTestDip.Level
{
    // Правила двери без Unity: открывать ли её сейчас и показывать ли «заперто».
    // Отдельно от компонента Door, чтобы проверять тестами.
    public static class DoorLogic
    {
        // playerNear — игрок в зоне двери; playerHasKey — у него нужная карта;
        // guardNear — рядом охранник (у охраны свои карты, ей открывается любая дверь).
        public static bool ShouldOpen(bool requiresKey, bool playerNear, bool playerHasKey, bool guardNear)
        {
            if (guardNear)
            {
                return true;
            }

            if (!playerNear)
            {
                return false;
            }

            return !requiresKey || playerHasKey;
        }

        // Показать игроку, что дверь заперта: он рядом, а карты нет.
        public static bool ShowLocked(bool requiresKey, bool playerNear, bool playerHasKey)
        {
            return requiresKey && playerNear && !playerHasKey;
        }
    }
}
