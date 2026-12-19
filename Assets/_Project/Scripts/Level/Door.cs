using System.Collections.Generic;
using MyTestDip.Player;
using UnityEngine;
using UnityEngine.AI;

namespace MyTestDip.Level
{
    // Раздвижная дверь. Сама открывается, когда в зоне рядом стоит игрок или охранник.
    // Дверь «по карте» открывается игроку, только если у него в PlayerInventory есть нужная карта.
    // Зона — BoxCollider-триггер на этом объекте; створка — отдельный объект со своим коллайдером:
    // пока она закрыта, сквозь неё нельзя пройти и охрана сквозь неё не видит.
    [RequireComponent(typeof(BoxCollider))]
    public class Door : MonoBehaviour
    {
        [Header("Створка")]
        [SerializeField] private Transform leaf;
        // Куда отъезжает створка при открытии (в локальных координатах двери), м.
        [SerializeField] private Vector3 openOffset = new Vector3(2.3f, 0f, 0f);
        [SerializeField] private float speed = 4f;

        [Header("Замок")]
        [SerializeField] private bool requiresKey;
        [SerializeField] private string keyId = "S1_KeyCard";
        [Tooltip("Открывается ли дверь охраннику. Выключено у шлюза хранилища: охрана туда не заходит.")]
        [SerializeField] private bool openForGuards = true;
        [Tooltip("Что написать игроку, если дверь заперта.")]
        [SerializeField] private string lockedMessage = "Дверь заперта: нужна ключ-карта";

        [Header("Индикатор над дверью")]
        [SerializeField] private Renderer indicator;
        [SerializeField] private Color openColor = new Color(0.2f, 1f, 0.4f);
        [SerializeField] private Color closedColor = new Color(1f, 0.7f, 0.1f);
        [SerializeField] private Color lockedColor = new Color(1f, 0.1f, 0.05f);

        // Кто сейчас в зоне двери.
        private readonly List<PlayerInventory> players = new List<PlayerInventory>();
        private readonly List<NavMeshAgent> guards = new List<NavMeshAgent>();

        private Rigidbody body;
        private Vector3 closedPosition;
        private BoxCollider leafBox;
        private bool wasLocked;
        private MaterialPropertyBlock block;

        public bool IsOpen { get; private set; }
        public bool RequiresKey => requiresKey;

        internal void RestoreLock(bool needsKey) => requiresKey = needsKey;

        // Проверяем проём в закрытом положении, даже если игрок уже отодвинул створку.
        public bool BlocksGuardPassage(Vector3 start, Vector3 end)
        {
            if (openForGuards) return false;
            if (leafBox == null) return true;
            Vector3 closedWorld = leaf.parent == null ? closedPosition : leaf.parent.TransformPoint(closedPosition);
            Vector3 offset = leaf.position - closedWorld;
            Vector3 a = leaf.InverseTransformPoint(start + offset);
            Vector3 b = leaf.InverseTransformPoint(end + offset);
            Bounds bounds = new Bounds(leafBox.center, leafBox.size);
            if (bounds.Contains(a) || bounds.Contains(b)) return true;
            Vector3 delta = b - a;
            return bounds.IntersectRay(new Ray(a, delta), out float distance) && distance <= delta.magnitude;
        }

        // Отпереть дверь навсегда: дальше она открывается сама, как обычная (так панель шлюза открывает шлюз).
        public void Unlock()
        {
            requiresKey = false;
        }

        private void Awake()
        {
            closedPosition = leaf.localPosition;
            leafBox = leaf.GetComponent<BoxCollider>();
            GetComponent<BoxCollider>().isTrigger = true;
            block = new MaterialPropertyBlock();

            // Триггер срабатывает, только если у одной из сторон есть Rigidbody.
            // У охранника его нет (он ходит по NavMesh), поэтому кинематическое тело ставим на дверь.
            body = GetComponent<Rigidbody>();
            if (body == null) body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        // Списки пересобираются каждый шаг физики: в начале шага очищаем, OnTriggerStay заполняет заново.
        // Так дверь не «залипнет» открытой, если чей-то коллайдер выключили внутри зоны
        // (Unity в этом случае не вызывает OnTriggerExit).
        private void FixedUpdate()
        {
            players.Clear();
            guards.Clear();
            // Уснувшее тело перестаёт получать OnTriggerStay — будим его каждый шаг.
            body.WakeUp();
        }

        private void OnTriggerStay(Collider other)
        {
            var player = other.GetComponentInParent<PlayerInventory>();
            if (player != null && player.isActiveAndEnabled && !players.Contains(player)) players.Add(player);

            var guard = other.GetComponentInParent<NavMeshAgent>();
            if (guard != null && guard.isActiveAndEnabled && !guards.Contains(guard)) guards.Add(guard);
        }

        private void Update()
        {
            bool playerNear = players.Count > 0;
            bool playerHasKey = false;
            foreach (var p in players) if (p.HasKey(keyId)) playerHasKey = true;
            bool guardNear = openForGuards && guards.Count > 0;

            IsOpen = DoorLogic.ShouldOpen(requiresKey, playerNear, playerHasKey, guardNear);
            bool locked = DoorLogic.ShowLocked(requiresKey, playerNear, playerHasKey);
            if (locked && !wasLocked)
            {
                // Заглушка звука: позже здесь будет короткий сигнал «доступ запрещён».
                LevelMessages.Show(lockedMessage);
            }
            wasLocked = locked;

            Vector3 target = IsOpen ? closedPosition + openOffset : closedPosition;
            leaf.localPosition = Vector3.MoveTowards(leaf.localPosition, target, speed * Time.deltaTime);

            UpdateIndicator(locked);
        }

        private void UpdateIndicator(bool locked)
        {
            if (indicator == null) return;
            Color color = IsOpen ? openColor : (locked || requiresKey ? lockedColor : closedColor);
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * 2f);
            indicator.SetPropertyBlock(block);
        }
    }
}
