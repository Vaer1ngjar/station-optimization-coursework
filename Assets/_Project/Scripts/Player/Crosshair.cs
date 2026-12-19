using UnityEngine;

namespace MyTestDip.Player
{
    // Временный прицел-точка по центру экрана. Заменится нормальным UI на этапе интерфейса.
    public class Crosshair : MonoBehaviour
    {
        [SerializeField] private float size = 4f;

        private void OnGUI()
        {
            float x = Screen.width / 2f - size / 2f;
            float y = Screen.height / 2f - size / 2f;
            GUI.DrawTexture(new Rect(x, y, size, size), Texture2D.whiteTexture);
        }
    }
}
