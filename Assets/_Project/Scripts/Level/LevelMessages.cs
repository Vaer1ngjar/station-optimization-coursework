using System;
using UnityEngine;

namespace MyTestDip.Level
{
    // Одно место, через которое уровень пишет игроку («Дверь заперта», «Взята карта»).
    // Пока текст уходит в консоль; интерфейс (сессия UI) подпишется на Shown и покажет его на экране.
    public static class LevelMessages
    {
        public static event Action<string> Shown;

        public static void Show(string text)
        {
            Debug.Log(text);
            Shown?.Invoke(text);
        }
    }
}
