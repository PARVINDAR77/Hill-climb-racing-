using System.Collections.Generic;
using HillRacing.Core;
using UnityEngine;

namespace HillRacing.Terrain.Streaming
{
    /// <summary>
    /// Object pool for reusable TerrainChunk instances.
    /// Enforces unique ownership, prewarms configurable chunk counts, expands safely if
    /// temporary bursts require continuity, and trims excess inactive instances beyond maxPooledChunks.
    /// </summary>
    public sealed class TerrainChunkPool : MonoBehaviour
    {
        [SerializeField] private TerrainChunk chunkPrefab;
        [SerializeField] private Transform activeChunksParent;
        [SerializeField] private Transform inactiveChunksParent;

        private readonly Stack<TerrainChunk> inactivePool = new Stack<TerrainChunk>(16);
        private readonly HashSet<TerrainChunk> inactiveSet = new HashSet<TerrainChunk>();
        private readonly HashSet<TerrainChunk> activeSet = new HashSet<TerrainChunk>();

        private int maxRetainedPoolSize = 16;
        private int totalCreatedCount;

        public int ActiveCount => activeSet.Count;
        public int InactiveCount => inactivePool.Count;
        public int TotalCreatedCount => totalCreatedCount;
        public int MaxRetainedPoolSize => maxRetainedPoolSize;

        public void Configure(
            TerrainChunk prefab,
            Transform activeParent,
            Transform inactiveParent,
            int maxPoolSize)
        {
            chunkPrefab = prefab;
            activeChunksParent = activeParent;
            inactiveChunksParent = inactiveParent;
            maxRetainedPoolSize = Mathf.Max(4, maxPoolSize);
        }

        public void Prewarm(int count, int maxPoolSize)
        {
            maxRetainedPoolSize = Mathf.Max(count, Mathf.Max(4, maxPoolSize));
            EnsureParents();

            if (chunkPrefab == null)
            {
                GameLogger.Error("TerrainChunkPool cannot prewarm because chunkPrefab is not assigned.");
                return;
            }

            int needed = count - (activeSet.Count + inactivePool.Count);
            for (int i = 0; i < needed; i++)
            {
                TerrainChunk chunk = CreateNewChunkInstance();
                if (chunk == null)
                {
                    break;
                }

                chunk.ResetForPool();
                chunk.transform.SetParent(inactiveChunksParent, false);
                inactivePool.Push(chunk);
                inactiveSet.Add(chunk);
            }
        }

        public TerrainChunk Acquire()
        {
            EnsureParents();

            TerrainChunk chunk = null;
            while (inactivePool.Count > 0 && chunk == null)
            {
                TerrainChunk candidate = inactivePool.Pop();
                inactiveSet.Remove(candidate);
                if (candidate != null)
                {
                    chunk = candidate;
                }
            }

            if (chunk == null)
            {
                // Never sacrifice terrain continuity if a burst exceeds prewarmed capacity.
                chunk = CreateNewChunkInstance();
                if (chunk == null)
                {
                    return null;
                }
            }

            activeSet.Add(chunk);
            chunk.transform.SetParent(activeChunksParent, false);
            return chunk;
        }

        public void Release(TerrainChunk chunk)
        {
            if (chunk == null)
            {
                return;
            }

            // Prevent duplicate release into pool.
            if (inactiveSet.Contains(chunk))
            {
                return;
            }

            activeSet.Remove(chunk);
            chunk.ResetForPool();

            if (inactivePool.Count >= maxRetainedPoolSize)
            {
                DestroyChunkSafe(chunk);
                return;
            }

            EnsureParents();
            chunk.transform.SetParent(inactiveChunksParent, false);
            inactivePool.Push(chunk);
            inactiveSet.Add(chunk);
        }

        public void ClearAllPooledAndActive()
        {
            foreach (TerrainChunk chunk in activeSet)
            {
                DestroyChunkSafe(chunk);
            }

            activeSet.Clear();

            while (inactivePool.Count > 0)
            {
                TerrainChunk chunk = inactivePool.Pop();
                DestroyChunkSafe(chunk);
            }

            inactiveSet.Clear();
        }

        private TerrainChunk CreateNewChunkInstance()
        {
            if (chunkPrefab == null)
            {
                GameLogger.Error("TerrainChunkPool cannot instantiate chunk because chunkPrefab is null.");
                return null;
            }

            TerrainChunk instance = Instantiate(chunkPrefab, inactiveChunksParent);
            instance.ResetForPool();
            totalCreatedCount++;
            return instance;
        }

        private void EnsureParents()
        {
            if (activeChunksParent == null)
            {
                GameObject activeObj = new GameObject("ActiveChunks");
                activeObj.transform.SetParent(transform, false);
                activeChunksParent = activeObj.transform;
            }

            if (inactiveChunksParent == null)
            {
                GameObject inactiveObj = new GameObject("InactiveChunks");
                inactiveObj.transform.SetParent(transform, false);
                inactiveChunksParent = inactiveObj.transform;
            }
        }

        private static void DestroyChunkSafe(TerrainChunk chunk)
        {
            if (chunk == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(chunk.gameObject);
            }
            else
            {
                DestroyImmediate(chunk.gameObject);
            }
        }
    }
}
