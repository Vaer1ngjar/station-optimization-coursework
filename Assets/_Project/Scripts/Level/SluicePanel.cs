using System;
using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Панель шлюза. Работает по правилу SluiceLock: ключ-карта ИЛИ обесточенный контур + рукоятка.
    // Потом игрок решает головоломку «провода» — пока это заглушка: постоять у панели puzzleTime секунд.
    // Отошёл дальше cancelDistance — головоломка сбрасывается. Решил — шлюз отпирается.
    public class SluicePanel : MonoBehaviour, IInteractable
    {
        [SerializeField] private Door sluiceDoor;
        [SerializeField] private PowerGroup circuit;
        [SerializeField] private string cardId = "S1_KeyCard";
        [SerializeField] private string handleId = "S1_Handle";
        [SerializeField] private float puzzleTime = 3f;
        [SerializeField] private float cancelDistance = 2.5f;

        private Transform solver;
        private float timeLeft;

        public bool IsSolved { get; private set; }
        public bool IsSolving => solver != null;

        // Шлюз открыт: сектор пройден. Подпишутся правила уровня и сбор метрик.
        public event Action Solved;

        public void Interact(PlayerInteractor interactor)
        {
            if (IsSolved || IsSolving) return;

            var inventory = interactor.GetComponent<PlayerInventory>();
            bool hasCard = inventory != null && inventory.HasKey(cardId);
            bool hasHandle = inventory != null && inventory.HasKey(handleId);
            bool powered = circuit == null || circuit.Powered;

            string why = SluiceLock.WhyLocked(hasCard, powered, hasHandle);
            if (why != null)
            {
                LevelMessages.Show(why);
                return;
            }

            solver = interactor.transform;
            timeLeft = puzzleTime;
            LevelMessages.Show("Панель шлюза открыта: «провода» (заглушка — постой у панели " + puzzleTime + " с)");
        }

        private void Update()
        {
            if (solver == null) return;

            if (Vector3.Distance(solver.position, transform.position) > cancelDistance)
            {
                solver = null;
                LevelMessages.Show("Головоломка прервана — начни заново");
                return;
            }

            timeLeft -= Time.deltaTime;
            if (timeLeft > 0f) return;

            solver = null;
            IsSolved = true;
            if (sluiceDoor != null) sluiceDoor.Unlock();
            LevelMessages.Show("Шлюз открыт");
            Solved?.Invoke();
        }
    }
}
