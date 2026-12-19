using UnityEngine;

namespace MyTestDip.Level
{
    // Мигающая лампа «как будто перегорает»: почти всё время горит ровно,
    // но время от времени выдаёт серию коротких вспышек-провалов.
    // Вешается на объект с Light. На ИИ не влияет — зоны тени задаются отдельно (ShadowZone).
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        [Tooltip("Пауза ровного света между сериями, с (случайно в этих пределах).")]
        [SerializeField] private Vector2 calmTime = new Vector2(2f, 6f);
        [Tooltip("Сколько провалов в одной серии.")]
        [SerializeField] private Vector2Int blinksPerBurst = new Vector2Int(2, 6);
        [Tooltip("Длительность одного провала или вспышки, с.")]
        [SerializeField] private Vector2 blinkTime = new Vector2(0.03f, 0.12f);
        [Tooltip("Насколько гаснет при провале: 0 — полностью, 1 — не гаснет.")]
        [Range(0f, 1f)] [SerializeField] private float dimLevel = 0.05f;

        private Light lamp;
        private float baseIntensity;
        private float timer;
        private int blinksLeft;
        private bool dimmed;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            baseIntensity = lamp.intensity;
            timer = Random.Range(calmTime.x, calmTime.y);
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;

            if (blinksLeft == 0 && !dimmed)
            {
                // Начинаем новую серию.
                blinksLeft = Random.Range(blinksPerBurst.x, blinksPerBurst.y + 1);
            }

            if (dimmed)
            {
                // Вернуть свет.
                dimmed = false;
                lamp.intensity = baseIntensity;
                timer = blinksLeft > 0 ? Random.Range(blinkTime.x, blinkTime.y) : Random.Range(calmTime.x, calmTime.y);
            }
            else
            {
                // Провал.
                dimmed = true;
                blinksLeft--;
                lamp.intensity = baseIntensity * dimLevel;
                timer = Random.Range(blinkTime.x, blinkTime.y);
            }
        }
    }
}
