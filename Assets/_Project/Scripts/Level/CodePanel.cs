using System;
using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Панель «код» у шлюза Д2. Работает по правилу GateD2Lock: красная карта К2 ИЛИ разблокировка с терминала.
    // Головоломка «код» — пока заглушка: постоять у панели puzzleTime секунд (игра не на паузе).
    // Отошёл дальше cancelDistance — начать заново. Решил — шлюз отпирается.
    public class CodePanel : MonoBehaviour, IInteractable
    {
        [SerializeField] private Door gate;
        [SerializeField] private UnlockTerminal terminal;
        [SerializeField] private string redCardId = "S1_KeyCard_Red";
        [SerializeField] private float puzzleTime = 3f;
        [SerializeField] private float cancelDistance = 2.5f;

        private Transform solver;
        private float timeLeft;

        public bool IsSolved { get; private set; }
        public bool IsSolving => solver != null;

        internal void RestoreSolved(bool solved)
        {
            solver = null;
            timeLeft = 0f;
            IsSolved = solved;
        }

        // Шлюз Д2 открыт: здесь показывается сводка (сессия UI) и срабатывает точка адаптации.
        public event Action Solved;

        public void Interact(PlayerInteractor interactor)
        {
            if (IsSolved || IsSolving) return;

            var inventory = interactor.GetComponent<PlayerInventory>();
            bool hasRed = inventory != null && inventory.HasKey(redCardId);
            bool unlocked = terminal != null && terminal.IsUnlocked;

            string why = GateD2Lock.PanelWhyLocked(hasRed, unlocked);
            if (why != null)
            {
                LevelMessages.Show(why);
                return;
            }

            solver = interactor.transform;
            timeLeft = puzzleTime;
            LevelMessages.Show("Панель «код»: подбор кода… (заглушка — постой у панели " + puzzleTime + " с)");
        }

        private void Update()
        {
            if (solver == null) return;

            if (Vector3.Distance(solver.position, transform.position) > cancelDistance)
            {
                solver = null;
                LevelMessages.Show("Код сброшен — ты отошёл от панели");
                return;
            }

            timeLeft -= Time.deltaTime;
            if (timeLeft > 0f) return;

            solver = null;
            IsSolved = true;
            if (gate != null) gate.Unlock();
            LevelMessages.Show("Шлюз Д2 открыт");
            Solved?.Invoke();
        }
    }
}
