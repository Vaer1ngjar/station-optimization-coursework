using UnityEngine;

namespace MyTestDip.AI.Perception
{
    // РњРµРЅСЏРµС‚СЃСЏ С‚РѕР»СЊРєРѕ РїСЂРё РѕС‡РµСЂРµРґРЅРѕР№ РїСЂРѕРІРµСЂРєРµ Р·СЂРµРЅРёСЏ. РЎР»СѓС… РЅРµ СЂР°СЃРєСЂС‹РІР°РµС‚ РїРѕР·РёС†РёСЋ РёРіСЂРѕРєР°.
    public class GuardAwareness
    {
        public float Suspicion { get; private set; }
        public bool Alerted { get; private set; }
        public bool SeesPlayer { get; private set; }
        public Vector3 LastSeen { get; private set; }

        public Vector3 LastDirection { get; private set; }

        public void Observe(float visibility, Vector3 position, float detectionTime, float forgetTime, float elapsed)
        {
            if (visibility > 0f)
            {
                Vector3 step = position - LastSeen;
                step.y = 0f;
                if (!SeesPlayer)
                    LastDirection = Vector3.zero;
                else if (step.sqrMagnitude > 0.0001f)
                    LastDirection = step.normalized;
            }
            SeesPlayer = visibility > 0f;
            if (SeesPlayer)
            {
                LastSeen = position;
                Suspicion = Alerted ? 1f : Mathf.Clamp01(Suspicion + elapsed * visibility / Mathf.Max(0.01f, detectionTime));
                if (Suspicion >= 1f)
                    Alerted = true;
            }
            else
            {
                Suspicion = Mathf.MoveTowards(Suspicion, 0f, elapsed / Mathf.Max(0.01f, forgetTime));
            }
        }

        public void FinishSearch()
        {
            SeesPlayer = false;
            Alerted = false;
            Suspicion = 0f;
        }
    }
}
