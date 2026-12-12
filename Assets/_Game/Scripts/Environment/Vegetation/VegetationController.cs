using System;
using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.Environment.Decorations;
using HillRacing.Environment.Parallax;
using UnityEngine;

namespace HillRacing.Environment.Vegetation
{
    /// <summary>
    /// Manages pooled cartoon trees and bushes positioned on their own decorative hill parallax layer
    /// (independent of physical terrain height) and drives lightweight shared wind sway in a single loop.
    /// </summary>
    public sealed class VegetationController : MonoBehaviour
    {
        private struct VegetationSlot
        {
            public SpriteRenderer Renderer;
            public float Phase;
            public float SwayScale;
        }

        [SerializeField] private ParallaxLayer parallaxLayer;
        [SerializeField] private Transform vegetationParent;
        [SerializeField] private EnvironmentObjectPool objectPool;

        private readonly Dictionary<int, VegetationSlot> activeSlots = new Dictionary<int, VegetationSlot>(32);
        private readonly List<int> recycleScratch = new List<int>(16);

        private EnvironmentConfig config;
        private float swayClock;
        private bool isInitialized;

        public int ActiveVegetationCount => activeSlots.Count;
        public ParallaxLayer Layer => parallaxLayer;

        public void ConfigureForTests(ParallaxLayer layer, Transform container, EnvironmentObjectPool pool)
        {
            parallaxLayer = layer;
            vegetationParent = container;
            objectPool = pool;
        }

        public void Initialize(EnvironmentConfig environmentConfig, Vector2 initialCameraPos, float orthographicSize, float aspectRatio)
        {
            config = environmentConfig;
            if (config == null)
            {
                return;
            }

            if (parallaxLayer == null)
            {
                parallaxLayer = GetComponent<ParallaxLayer>();
                if (parallaxLayer == null)
                {
                    parallaxLayer = gameObject.AddComponent<ParallaxLayer>();
                }
            }

            if (vegetationParent == null)
            {
                vegetationParent = transform;
            }

            if (objectPool == null)
            {
                objectPool = GetComponent<EnvironmentObjectPool>();
                if (objectPool == null)
                {
                    objectPool = gameObject.AddComponent<EnvironmentObjectPool>();
                }
            }

            objectPool.Configure(vegetationParent, 96);
            parallaxLayer.Configure(
                config.VegetationHorizontalParallax,
                config.VegetationVerticalParallax,
                config.VegetationBaseY,
                config.VegetationDepthZ);

            ClearAll();
            swayClock = 0f;
            isInitialized = true;
            UpdateVegetation(initialCameraPos, orthographicSize, aspectRatio, 0f, isReset: true);
        }

        public void UpdateVegetation(Vector2 cameraWorldPos, float orthographicSize, float aspectRatio, float deltaTime, bool isReset)
        {
            if (!isInitialized || config == null || parallaxLayer == null)
            {
                return;
            }

            if (isReset)
            {
                swayClock = 0f;
                parallaxLayer.ResetReference(cameraWorldPos);
            }
            else
            {
                swayClock += Mathf.Max(0f, deltaTime);
                parallaxLayer.ApplyCameraPosition(cameraWorldPos);
            }

            float spacing = Mathf.Max(2f, config.VegetationSpacing);
            float halfWidth = Mathf.Max(6f, orthographicSize * Mathf.Max(1f, aspectRatio));
            float margin = spacing * 2.5f;

            ParallaxLayer.ComputeRequiredTileRange(
                cameraWorldPos.x,
                parallaxLayer.transform.position.x,
                spacing,
                halfWidth,
                margin,
                out int minSlot,
                out int maxSlot);

            // Recycle off-screen slots
            recycleScratch.Clear();
            foreach (int slotIndex in activeSlots.Keys)
            {
                if (slotIndex < minSlot || slotIndex > maxSlot)
                {
                    recycleScratch.Add(slotIndex);
                }
            }

            for (int i = 0; i < recycleScratch.Count; i++)
            {
                int slotIndex = recycleScratch[i];
                VegetationSlot slot = activeSlots[slotIndex];
                activeSlots.Remove(slotIndex);
                objectPool?.Release(slot.Renderer);
            }

            // Spawn missing deterministic vegetation slots
            for (int idx = minSlot; idx <= maxSlot; idx++)
            {
                if (activeSlots.ContainsKey(idx))
                {
                    continue;
                }

                // Natural countryside gaps (~30% open meadow slots)
                double presenceRoll = DeterministicHash01(idx, config.EnvironmentSeed, 11);
                if (presenceRoll < 0.30)
                {
                    continue;
                }

                SpriteRenderer sr = AcquireConfiguredSlot(idx, spacing, out float phase, out float swayScale);
                if (sr != null)
                {
                    activeSlots[idx] = new VegetationSlot
                    {
                        Renderer = sr,
                        Phase = phase,
                        SwayScale = swayScale
                    };
                }
            }

            // Lightweight shared breeze sway across all active background vegetation (zero per-object Update)
            float swayAmp = config.VegetationSwayAmplitudeDegrees;
            if (swayAmp > 0.01f && activeSlots.Count > 0)
            {
                float omega = config.VegetationSwaySpeed;
                foreach (VegetationSlot slot in activeSlots.Values)
                {
                    if (slot.Renderer == null)
                    {
                        continue;
                    }

                    float angle = Mathf.Sin((swayClock * omega) + slot.Phase) * swayAmp * slot.SwayScale;
                    slot.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }

        public void ClearAll()
        {
            foreach (VegetationSlot slot in activeSlots.Values)
            {
                objectPool?.Release(slot.Renderer);
            }

            activeSlots.Clear();
        }

        private SpriteRenderer AcquireConfiguredSlot(int slotIndex, float spacing, out float phase, out float swayScale)
        {
            bool isBush = DeterministicHash01(slotIndex, config.EnvironmentSeed, 23) < 0.42;
            Sprite[] sourcePool = isBush ? config.BackgroundBushSprites : config.BackgroundTreeSprites;
            if (sourcePool == null || sourcePool.Length == 0)
            {
                sourcePool = isBush ? config.BackgroundTreeSprites : config.BackgroundBushSprites;
            }

            Sprite chosen = null;
            if (sourcePool != null && sourcePool.Length > 0)
            {
                int spriteIdx = (int)(DeterministicHash01(slotIndex, config.EnvironmentSeed, 37) * sourcePool.Length) % sourcePool.Length;
                chosen = sourcePool[spriteIdx];
            }

            SpriteRenderer sr = objectPool.Acquire(isBush ? "BgBush" : "BgTree", vegetationParent);
            sr.sprite = chosen;
            sr.sortingLayerName = string.IsNullOrEmpty(config.VegetationSortingLayerName) ? "Environment" : config.VegetationSortingLayerName;
            sr.sortingOrder = isBush ? 5 : 1;
            sr.color = new Color(0.92f, 0.93f, 0.95f, 0.96f);

            float jitterX = ((float)DeterministicHash01(slotIndex, config.EnvironmentSeed, 47) - 0.5f) * (spacing * 0.55f);
            float localX = (slotIndex * spacing) + jitterX;
            // Subtle rolling baseline kept comfortably tucked behind the foreground hills & terrain grass line.
            float decorativeHillY = (Mathf.Sin(localX * 0.14f) * 0.45f) + (Mathf.Cos(localX * 0.06f) * 0.28f);

            float scaleT = (float)DeterministicHash01(slotIndex, config.EnvironmentSeed, 59);
            float scale = isBush
                ? Mathf.Lerp(config.BushMinScale, config.BushMaxScale, scaleT)
                : Mathf.Lerp(config.TreeMinScale, config.TreeMaxScale, scaleT);

            bool flipX = DeterministicHash01(slotIndex, config.EnvironmentSeed, 71) > 0.5;
            sr.flipX = flipX;
            sr.transform.localPosition = new Vector3(localX, decorativeHillY, 0f);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.transform.localRotation = Quaternion.identity;

            phase = (float)(DeterministicHash01(slotIndex, config.EnvironmentSeed, 83) * Math.PI * 2.0);
            bool isRigid = TerrainDecorationSpawner.IsRigidDecoration(chosen);
            swayScale = isRigid ? 0f : (isBush ? 0.55f : 1.0f);
            return sr;
        }

        public static double DeterministicHash01(int index, int seed, int channel)
        {
            unchecked
            {
                ulong x = (ulong)(long)index;
                x ^= ((ulong)(uint)seed) * 0x9E3779B97F4A7C15UL;
                x ^= ((ulong)(uint)channel) * 0xBF58476D1CE4E5B9UL;
                x += 0x9E3779B97F4A7C15UL;
                x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                x ^= x >> 31;
                return (x >> 11) * (1.0 / 9007199254740992.0);
            }
        }
    }
}
