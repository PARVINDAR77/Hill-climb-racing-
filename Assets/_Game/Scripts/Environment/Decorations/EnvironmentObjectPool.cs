using System.Collections.Generic;
using UnityEngine;

namespace HillRacing.Environment.Decorations
{
    /// <summary>
    /// Reusable SpriteRenderer pool for background vegetation and world-space terrain decorations.
    /// Avoids repeated GameObject instantiation/destruction during scrolling and caps retained pool size.
    /// </summary>
    public sealed class EnvironmentObjectPool : MonoBehaviour
    {
        [SerializeField] private Transform poolParent;
        [SerializeField] private int maxRetainedCount = 128;

        private readonly Stack<SpriteRenderer> inactive = new Stack<SpriteRenderer>(64);
        private readonly HashSet<SpriteRenderer> active = new HashSet<SpriteRenderer>();

        public int ActiveCount => active.Count;
        public int InactiveCount => inactive.Count;
        public int MaxRetainedCount => maxRetainedCount;

        public void Configure(Transform parent, int maxRetained)
        {
            poolParent = parent != null ? parent : transform;
            maxRetainedCount = Mathf.Max(8, maxRetained);
        }

        public SpriteRenderer Acquire(string defaultName, Transform activeParent)
        {
            SpriteRenderer sr = null;
            while (inactive.Count > 0 && sr == null)
            {
                sr = inactive.Pop();
            }

            if (sr == null)
            {
                GameObject obj = new GameObject(defaultName);
                obj.transform.SetParent(activeParent != null ? activeParent : transform, false);
                sr = obj.AddComponent<SpriteRenderer>();
            }
            else if (activeParent != null && sr.transform.parent != activeParent)
            {
                sr.transform.SetParent(activeParent, false);
            }

            sr.gameObject.SetActive(true);
            active.Add(sr);
            return sr;
        }

        public void Release(SpriteRenderer sr)
        {
            if (sr == null || !active.Remove(sr))
            {
                return;
            }

            sr.gameObject.SetActive(false);
            sr.transform.localRotation = Quaternion.identity;

            if (inactive.Count >= maxRetainedCount)
            {
                if (Application.isPlaying)
                {
                    Destroy(sr.gameObject);
                }
                else
                {
                    DestroyImmediate(sr.gameObject);
                }

                return;
            }

            if (poolParent != null)
            {
                sr.transform.SetParent(poolParent, false);
            }

            inactive.Push(sr);
        }

        public void ReleaseAllActive()
        {
            if (active.Count == 0)
            {
                return;
            }

            List<SpriteRenderer> temp = new List<SpriteRenderer>(active);
            for (int i = 0; i < temp.Count; i++)
            {
                Release(temp[i]);
            }
        }
    }
}
