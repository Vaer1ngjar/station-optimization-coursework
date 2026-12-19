using UnityEngine;

namespace MyTestDip.UI
{
    internal sealed class CaptureAudio : MonoBehaviour
    {
        private AudioClip crack;
        private AudioClip impact;

        public void PlayCrack(Vector3 position)
        {
            crack = MakeSound("Короткий разряд", 0.18f, true);
            Play(crack, position, 0.28f);
        }

        public void PlayImpact(Vector3 position)
        {
            impact = MakeSound("Падение", 0.24f, false);
            Play(impact, position, 0.45f);
        }

        private void Play(AudioClip clip, Vector3 position, float volume)
        {
            var point = new GameObject(clip.name);
            point.transform.SetParent(transform);
            point.transform.position = position;
            var source = point.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.minDistance = 1f;
            source.maxDistance = 12f;
            source.dopplerLevel = 0f;
            source.PlayOneShot(clip, volume);
        }

        // Разряд — короткий шум с треском. Удар — низкий тон с быстрым затуханием.
        private static AudioClip MakeSound(string caption, float duration, bool electric)
        {
            const int sampleRate = 24000;
            var samples = new float[Mathf.RoundToInt(duration * sampleRate)];
            var random = new System.Random(electric ? 8 : 13);
            float lowNoise = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                lowNoise = Mathf.Lerp(lowNoise, noise, 0.12f);
                float attack = Mathf.Clamp01(t / 0.004f);
                if (electric)
                {
                    float burst = Mathf.Sin(2f * Mathf.PI * 94f * t) > 0f ? 1f : 0.35f;
                    samples[i] = attack * Mathf.Exp(-17f * t) * burst * (noise * 0.67f + lowNoise * 0.3f);
                }
                else
                {
                    float thump = Mathf.Sin(2f * Mathf.PI * (67f * t - 65f * t * t));
                    samples[i] = attack * Mathf.Exp(-20f * t) * (thump * 0.72f + lowNoise * 0.34f);
                }
            }

            var clip = AudioClip.Create(caption, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (crack != null) Destroy(crack);
            if (impact != null) Destroy(impact);
        }
    }
}
