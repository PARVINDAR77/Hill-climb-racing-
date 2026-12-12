using System.Collections.Generic;
using HillRacing.Core;
using UnityEngine;

namespace HillRacing.Effects
{
    public enum PooledEffectType
    {
        TireDust = 0,
        ExhaustSmoke = 1,
        CoinSparkle = 2,
        FuelGlow = 3,
        CrashBurst = 4
    }

    /// <summary>
    /// Lightweight zero-GC pooled 2D sprite particle burst system for mobile performance.
    /// Avoids instantiating/destroying GameObjects or heavy transparent particle overdraw.
    /// </summary>
    public sealed class ParticlePool : MonoBehaviour
    {
        private struct ActiveParticle
        {
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
            public float StartScale;
            public float EndScale;
            public float SpinSpeed;
            public Color BaseColor;
        }

        [Header("Particle Sprites")]
        [SerializeField] private Sprite dustSprite;
        [SerializeField] private Sprite exhaustSprite;
        [SerializeField] private Sprite coinSparkleSprite;
        [SerializeField] private Sprite fuelGlowSprite;
        [SerializeField] private Sprite crashBurstSprite;

        [Header("Pool Budget")]
        [SerializeField] [Range(16, 160)] private int maxPoolSize = 72;
        [SerializeField] private string sortingLayerName = "Effects";
        [SerializeField] private int sortingOrder = 5;

        private readonly Stack<SpriteRenderer> inactive = new Stack<SpriteRenderer>(64);
        private readonly List<ActiveParticle> active = new List<ActiveParticle>(64);

        public int ActiveParticleCount => active.Count;
        public int PooledParticleCount => inactive.Count;

        public void ConfigureSprites(Sprite dust, Sprite exhaust, Sprite coin, Sprite fuel, Sprite crash)
        {
            dustSprite = dust;
            exhaustSprite = exhaust;
            coinSparkleSprite = coin;
            fuelGlowSprite = fuel;
            crashBurstSprite = crash;
        }

        public void Prewarm(int count)
        {
            int target = Mathf.Clamp(count, 0, maxPoolSize);
            while (inactive.Count + active.Count < target)
            {
                inactive.Push(CreateRenderer());
            }
        }

        public void EmitBurst(
            PooledEffectType type,
            Vector3 worldPos,
            int baseCount,
            Color tint,
            Vector2 baseVelocity,
            float spreadSpeed = 1.8f,
            float lifetime = 0.45f,
            float startScale = 0.25f,
            float endScale = 0.65f)
        {
            float densityScale = AppServices.Quality != null
                ? AppServices.Quality.CurrentPreset.particleDensityScale
                : 1f;
            int count = Mathf.Clamp(Mathf.RoundToInt(baseCount * densityScale), 1, 14);
            Sprite sprite = ResolveSprite(type);
            if (sprite == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                if (active.Count >= maxPoolSize)
                {
                    break;
                }

                SpriteRenderer sr = AcquireRenderer();
                sr.sprite = sprite;
                sr.color = tint;
                sr.transform.position = new Vector3(worldPos.x, worldPos.y, -0.05f);
                sr.transform.localScale = Vector3.one * startScale;
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                sr.gameObject.SetActive(true);

                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(0.25f, 1.0f) * spreadSpeed;
                Vector2 vel = baseVelocity + new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd);

                active.Add(new ActiveParticle
                {
                    Renderer = sr,
                    Velocity = vel,
                    Age = 0f,
                    Lifetime = Mathf.Max(0.08f, lifetime * UnityEngine.Random.Range(0.75f, 1.25f)),
                    StartScale = startScale,
                    EndScale = endScale,
                    SpinSpeed = UnityEngine.Random.Range(-140f, 140f),
                    BaseColor = tint
                });
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < active.Count; i++)
            {
                ReleaseRenderer(active[i].Renderer);
            }

            active.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || active.Count == 0)
            {
                return;
            }

            for (int i = active.Count - 1; i >= 0; i--)
            {
                ActiveParticle p = active[i];
                p.Age += dt;
                if (p.Age >= p.Lifetime || p.Renderer == null)
                {
                    ReleaseRenderer(p.Renderer);
                    active.RemoveAt(i);
                    continue;
                }

                float t = Mathf.Clamp01(p.Age / p.Lifetime);
                Transform tr = p.Renderer.transform;
                tr.position += new Vector3(p.Velocity.x * dt, p.Velocity.y * dt, 0f);
                p.Velocity *= Mathf.Max(0f, 1f - (2.4f * dt));
                tr.localScale = Vector3.one * Mathf.Lerp(p.StartScale, p.EndScale, t);
                tr.Rotate(0f, 0f, p.SpinSpeed * dt);

                Color c = p.BaseColor;
                c.a = p.BaseColor.a * (1f - t);
                p.Renderer.color = c;

                active[i] = p;
            }
        }

        private Sprite ResolveSprite(PooledEffectType type)
        {
            return type switch
            {
                PooledEffectType.TireDust => dustSprite,
                PooledEffectType.ExhaustSmoke => exhaustSprite ?? dustSprite,
                PooledEffectType.CoinSparkle => coinSparkleSprite ?? dustSprite,
                PooledEffectType.FuelGlow => fuelGlowSprite ?? coinSparkleSprite ?? dustSprite,
                PooledEffectType.CrashBurst => crashBurstSprite ?? dustSprite,
                _ => dustSprite
            };
        }

        private SpriteRenderer AcquireRenderer()
        {
            while (inactive.Count > 0)
            {
                SpriteRenderer sr = inactive.Pop();
                if (sr != null)
                {
                    return sr;
                }
            }

            return CreateRenderer();
        }

        private SpriteRenderer CreateRenderer()
        {
            GameObject go = new GameObject("PooledParticle");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private void ReleaseRenderer(SpriteRenderer sr)
        {
            if (sr == null)
            {
                return;
            }

            sr.gameObject.SetActive(false);
            if (inactive.Count < maxPoolSize)
            {
                inactive.Push(sr);
            }
            else
            {
                Destroy(sr.gameObject);
            }
        }
    }
}
