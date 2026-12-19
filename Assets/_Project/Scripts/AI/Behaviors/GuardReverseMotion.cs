using UnityEngine;

namespace MyTestDip.AI.Behaviors
{
    // Кривые корня, снятые с клипа разворота на модели охранника.
    public class GuardReverseMotion : ScriptableObject
    {
        public AnimationClip clip;
        [Min(0.1f)] public float duration = 1f;
        public AnimationCurve sideways;
        public AnimationCurve forward;
        public AnimationCurve yaw;

        public Vector3 PositionAt(float phase)
        {
            return new Vector3(sideways.Evaluate(phase), 0f, forward.Evaluate(phase));
        }
    }
}
