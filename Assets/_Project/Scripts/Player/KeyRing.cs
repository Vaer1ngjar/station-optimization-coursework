using System.Collections.Generic;

namespace MyTestDip.Player
{
    // Связка ключ-карт игрока. Чистый класс без Unity — его легко проверить тестами.
    public class KeyRing
    {
        private readonly HashSet<string> keys = new HashSet<string>();

        public int Count => keys.Count;

        public string[] CopyKeys()
        {
            var copy = new string[keys.Count];
            keys.CopyTo(copy);
            return copy;
        }

        public void ReplaceKeys(string[] savedKeys)
        {
            keys.Clear();
            keys.UnionWith(savedKeys);
        }

        // Возвращает true, если карты с таким ID ещё не было.
        public bool Add(string keyId)
        {
            if (string.IsNullOrEmpty(keyId))
            {
                return false;
            }

            return keys.Add(keyId);
        }

        public bool Has(string keyId)
        {
            return !string.IsNullOrEmpty(keyId) && keys.Contains(keyId);
        }
    }
}
