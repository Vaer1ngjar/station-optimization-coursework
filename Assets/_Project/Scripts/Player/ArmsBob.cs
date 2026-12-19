using UnityEngine;

namespace MyTestDip.Player
{
    // Покачивание рук при ходьбе: смещаем весь объект Arms по «восьмёрке».
    // Анимации двигают сами руки внутри Arms, поэтому с покачиванием они не мешают друг другу.
    public class ArmsBob : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private PlayerMovement movement;

        private Vector3 startPosition;
        private float timer;

        private void Awake()
        {
            startPosition = transform.localPosition;
        }

        private void Update()
        {
            // Чем быстрее идём, тем чаще и сильнее качаются руки. Стоим — руки плавно возвращаются на место.
            float speedFactor = movement.CurrentSpeed / settings.walkSpeed;
            timer += Time.deltaTime * settings.bobFrequency * Mathf.PI * 2f * speedFactor;

            Vector3 offset = new Vector3(Mathf.Cos(timer), Mathf.Sin(timer * 2f) * 0.5f, 0f) * settings.bobAmplitude * speedFactor;
            transform.localPosition = Vector3.Lerp(transform.localPosition, startPosition + offset, 10f * Time.deltaTime);
        }
    }
}
