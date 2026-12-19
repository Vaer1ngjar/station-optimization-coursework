using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MyTestDip.UI
{
    internal sealed class CaptureAudio : MonoBehaviour
    {
        private const int PoolCapacity = 2;
        private static CaptureAudio instance;

        private readonly Sound crack = new Sound("CaptureAudio/Crack", 0.28f);
        private readonly Sound impact = new Sound("CaptureAudio/Impact", 0.45f);
        private readonly List<AudioSource> sources = new List<AudioSource>(PoolCapacity);

        private sealed class Sound
        {
            public readonly string Path;
            public readonly float Volume;
            public AudioClip Clip;
            public ResourceRequest Request;

            public Sound(string path, float volume)
            {
                Path = path;
                Volume = volume;
            }
        }

        public static CaptureAudio GetOrCreate()
        {
            if (instance == null)
            {
                var root = new GameObject("Звук поимки");
                instance = root.AddComponent<CaptureAudio>();
                // Продолжение с контрольной точки загружает сцену заново.
                DontDestroyOnLoad(root);
            }

            return instance;
        }

        public void PlayCrack(Vector3 position, CaughtOverlay overlay) => Play(crack, position, overlay);

        public void PlayImpact(Vector3 position, CaughtOverlay overlay) => Play(impact, position, overlay);

        private void Play(Sound sound, Vector3 position, CaughtOverlay overlay)
        {
            if (sound.Clip != null)
            {
                PlayFromPool(sound, position);
                return;
            }

            StartCoroutine(LoadAndPlay(sound, position, overlay));
        }

        private IEnumerator LoadAndPlay(Sound sound, Vector3 position, CaughtOverlay overlay)
        {
            // Повторный запрос ждёт уже начатую загрузку этого клипа.
            sound.Request ??= Resources.LoadAsync<AudioClip>(sound.Path);
            ResourceRequest request = sound.Request;
            yield return request;

            sound.Clip = request.asset as AudioClip;
            if (sound.Request == request)
            {
                sound.Request = null;
                if (sound.Clip == null)
                    Debug.LogWarning($"Не удалось загрузить звук поимки {sound.Path}.");
            }

            if (sound.Clip != null && overlay != null && overlay.isActiveAndEnabled)
                PlayFromPool(sound, position);
        }

        private void PlayFromPool(Sound sound, Vector3 position)
        {
            AudioSource source = GetFreeSource();
            if (source == null)
                return;

            source.transform.position = position;
            source.clip = sound.Clip;
            source.volume = sound.Volume;
            source.Play();
        }

        private AudioSource GetFreeSource()
        {
            foreach (AudioSource source in sources)
            {
                if (!source.isPlaying)
                    return source;
            }

            // Два источника позволяют разряду и удару звучать одновременно.
            if (sources.Count >= PoolCapacity)
                return null;

            var point = new GameObject("Источник звука поимки");
            point.transform.SetParent(transform, false);
            var newSource = point.AddComponent<AudioSource>();
            newSource.playOnAwake = false;
            newSource.spatialBlend = 1f;
            newSource.minDistance = 1f;
            newSource.maxDistance = 12f;
            newSource.dopplerLevel = 0f;
            sources.Add(newSource);
            return newSource;
        }

        public void StopPlayback()
        {
            foreach (AudioSource source in sources)
                source.Stop();
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }
    }
}
