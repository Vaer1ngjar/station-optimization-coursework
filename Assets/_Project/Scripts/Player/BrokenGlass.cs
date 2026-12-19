using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyTestDip.Player
{
    public sealed class BrokenGlass : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float noiseRadius = 12f;
        [SerializeField] private AudioClip[] crunches = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] localCrunches = System.Array.Empty<AudioClip>();

        private static readonly List<BrokenGlass> Groups = new();
        private GlassShard[] shards;
        private AudioClip[] activeCrunches;
        private int lastCrunch = -1;
        private readonly List<AudioSource> crunchSources = new();

        private void Awake()
        {
            shards = GetComponentsInChildren<GlassShard>();
            activeCrunches = localCrunches.Length > 0 && System.Array.TrueForAll(localCrunches, clip => clip != null)
                ? localCrunches
                : crunches;
        }

        private void OnEnable() => Groups.Add(this);
        private void OnDisable() => Groups.Remove(this);

        internal static BrokenGlass Underfoot(Vector3 feet, Scene scene)
        {
            foreach (BrokenGlass group in Groups)
            {
                if (group.gameObject.scene != scene)
                    continue;

                foreach (GlassShard shard in group.shards)
                {
                    if (shard.IsUnderfoot(feet))
                        return group;
                }
            }
            return null;
        }

        internal void Crunch(Vector3 feet)
        {
            if (activeCrunches.Length > 0)
            {
                lastCrunch = lastCrunch < 0
                    ? Random.Range(0, activeCrunches.Length)
                    : (lastCrunch + Random.Range(1, activeCrunches.Length)) % activeCrunches.Length;
                AudioSource source = GetCrunchSource();
                source.transform.position = feet;
                source.clip = activeCrunches[lastCrunch];
                source.Play();
            }
            PlayerNoise.Emit(feet, noiseRadius);
        }

        private AudioSource GetCrunchSource()
        {
            foreach (AudioSource source in crunchSources)
            {
                if (!source.isPlaying)
                    return source;
            }

            // Одновременные шаги звучат независимо до конца клипа.
            var point = new GameObject("Хруст стекла");
            point.transform.SetParent(transform, false);
            var next = point.AddComponent<AudioSource>();
            next.playOnAwake = false;
            next.spatialBlend = 1f;
            next.volume = 0.8f;
            crunchSources.Add(next);
            return next;
        }

        internal void BreakAt(Rigidbody bottle, Vector3 scale, Vector3 incomingVelocity,
            ContactPoint impact, Collider thrower)
        {
            BrokenGlass fragments = Instantiate(this, bottle.position, bottle.rotation);
            SceneManager.MoveGameObjectToScene(fragments.gameObject, bottle.gameObject.scene);
            fragments.transform.localScale = scale;
            fragments.Launch(bottle.worldCenterOfMass, incomingVelocity, bottle.angularVelocity, impact, thrower);
        }

        private void Launch(Vector3 center, Vector3 velocity, Vector3 spin, ContactPoint impact, Collider thrower)
        {
            for (int i = 0; i < shards.Length; i++)
            {
                GlassShard shard = shards[i];
                for (int j = 0; j < i; j++)
                    Physics.IgnoreCollision(shard.Shape, shards[j].Shape);

                if (thrower != null)
                    Physics.IgnoreCollision(shard.Shape, thrower);

                Vector3 offset = shard.transform.position - center;
                Vector3 spread = (offset.normalized + Random.insideUnitSphere * 0.7f).normalized;
                float impactSpeed = Mathf.Clamp(Mathf.Abs(Vector3.Dot(velocity, impact.normal)), 2f, 14f);
                Vector3 motion = Vector3.Reflect(velocity, impact.normal) * 0.22f
                    + Vector3.Cross(spin, offset) + spread * (0.65f + impactSpeed * 0.11f)
                    + Vector3.up * 0.35f;
                // После удара осколок летит от поверхности, а не в стену или пол.
                float away = Vector3.Dot(motion, impact.normal);
                motion += impact.normal * Mathf.Max(0f, 0.28f - away);
                shard.Launch(motion, spin + Random.onUnitSphere * Random.Range(6f, 16f));
            }
            StartCoroutine(RestoreFragmentCollisions());
        }

        private IEnumerator RestoreFragmentCollisions()
        {
            // Срезы соприкасаются в исходной позе бутылки. Дадим им сначала разойтись.
            yield return new WaitForSeconds(0.10f);
            for (int i = 0; i < shards.Length; i++)
            {
                for (int j = 0; j < i; j++)
                    Physics.IgnoreCollision(shards[i].Shape, shards[j].Shape, false);
            }
        }
    }
}
