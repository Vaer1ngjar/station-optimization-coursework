using System.Collections.Generic;
using MyTestDip.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyTestDip.Level
{
    // В снимке только данные квеста. Объекты после загрузки находим заново, включая отключённые.
    public sealed class StationProgress
    {
        private readonly Dictionary<string, string[]> inventories = new();
        private readonly Dictionary<string, bool> power = new();
        private readonly Dictionary<string, bool> doorLocks = new();
        private readonly Dictionary<string, bool> unlockedTerminals = new();
        private readonly Dictionary<string, bool> solvedPanels = new();
        private readonly Dictionary<string, (bool unlocked, bool open, bool contentActive)> safes = new();
        private readonly Dictionary<string, bool> activeCards = new();
        private readonly Dictionary<string, bool> activeTaskItems = new();
        private readonly Dictionary<string, (bool stolen, bool active)> targets = new();
        private readonly Dictionary<string, bool> reachedExits = new();

        private StationProgress() { }

        public static StationProgress Capture(Scene scene)
        {
            var snapshot = new StationProgress();
            var roots = scene.GetRootGameObjects();

            foreach (var (path, inventory) in Index<PlayerInventory>(roots))
                snapshot.inventories.Add(path, inventory.CaptureKeys());
            foreach (var (path, group) in Index<PowerGroup>(roots))
                snapshot.power.Add(path, group.Powered);
            foreach (var (path, door) in Index<Door>(roots))
                snapshot.doorLocks.Add(path, door.RequiresKey);
            foreach (var (path, terminal) in Index<UnlockTerminal>(roots))
                snapshot.unlockedTerminals.Add(path, terminal.IsUnlocked);
            foreach (var (path, panel) in Index<CodePanel>(roots))
                snapshot.solvedPanels.Add(path, panel.IsSolved);
            foreach (var (path, safe) in Index<Safe>(roots))
                snapshot.safes.Add(path, (safe.IsUnlocked, safe.IsOpen, safe.ContentActive));
            foreach (var (path, card) in Index<KeyCardItem>(roots))
                snapshot.activeCards.Add(path, card.gameObject.activeSelf);
            foreach (var (path, item) in Index<TaskPickup>(roots))
                snapshot.activeTaskItems.Add(path, item.gameObject.activeSelf);
            foreach (var (path, target) in Index<StealableItem>(roots))
                snapshot.targets.Add(path, (target.IsStolen, target.gameObject.activeSelf));
            foreach (var (path, exit) in Index<ExitZone>(roots))
                snapshot.reachedExits.Add(path, exit.IsReached);

            return snapshot;
        }

        public void Restore(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            foreach (var (inventory, keys) in Match(Index<PlayerInventory>(roots), inventories))
                inventory.RestoreKeys(keys);
            foreach (var (group, powered) in Match(Index<PowerGroup>(roots), power))
                group.RestorePower(powered);
            foreach (var (door, requiresKey) in Match(Index<Door>(roots), doorLocks))
                door.RestoreLock(requiresKey);
            foreach (var (terminal, unlocked) in Match(Index<UnlockTerminal>(roots), unlockedTerminals))
                terminal.IsUnlocked = unlocked;
            foreach (var (panel, solved) in Match(Index<CodePanel>(roots), solvedPanels))
                panel.RestoreSolved(solved);

            // Открытый сейф мог быть уже пустым. Предметы восстанавливаем после сейфа.
            foreach (var (safe, state) in Match(Index<Safe>(roots), safes))
                safe.RestoreState(state.unlocked, state.open, state.contentActive);
            foreach (var (card, active) in Match(Index<KeyCardItem>(roots), activeCards))
                card.gameObject.SetActive(active);
            foreach (var (item, active) in Match(Index<TaskPickup>(roots), activeTaskItems))
                item.gameObject.SetActive(active);
            foreach (var (target, state) in Match(Index<StealableItem>(roots), targets))
                target.RestoreState(state.stolen, state.active);
            foreach (var (exit, reached) in Match(Index<ExitZone>(roots), reachedExits))
                exit.IsReached = reached;

            foreach (var root in roots)
                foreach (var lightSwitch in root.GetComponentsInChildren<LightSwitch>(true))
                    lightSwitch.UpdateIndicator();
        }

        private static IEnumerable<(T component, TValue value)> Match<T, TValue>(
            Dictionary<string, T> loaded, Dictionary<string, TValue> saved) where T : Component
        {
            foreach (var (path, value) in saved)
            {
                if (loaded.TryGetValue(path, out var component))
                    yield return (component, value);
                else
                    Debug.LogWarning($"Контрольная точка: в сцене отсутствует {typeof(T).Name} ({path}).");
            }
        }

        private static Dictionary<string, T> Index<T>(GameObject[] roots) where T : Component
        {
            var components = new Dictionary<string, T>();
            foreach (var root in roots)
            {
                foreach (var component in root.GetComponentsInChildren<T>(true))
                {
                    string path = component.name;
                    for (var parent = component.transform.parent; parent != null; parent = parent.parent)
                        path = parent.name + "/" + path;

                    // Одноимённые копии префаба в одной ветке различаем по порядку обхода.
                    string key = path;
                    int copy = 1;
                    while (components.ContainsKey(key))
                        key = path + " #" + ++copy;
                    components.Add(key, component);
                }
            }
            return components;
        }
    }
}
