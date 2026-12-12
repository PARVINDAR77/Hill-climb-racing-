using System.Collections.Generic;
using UnityEngine;

namespace HillRacing.Vehicles
{
    /// <summary>
    /// Temporary Phase 3 development test track generator.
    /// Builds a single continuous gap-free EdgeCollider2D and simple visual dirt/grass meshes
    /// covering flat start, small bumps, 10/20/30-degree uphills, downhill, rolling hills,
    /// small jump ramp, landing zone, flat stop, and a 40-degree stress slope.
    /// Not part of production procedural terrain (Phase 4).
    /// </summary>
    [RequireComponent(typeof(EdgeCollider2D))]
    public sealed class DevelopmentTestTrack : MonoBehaviour
    {
        [Header("Track Components")]
        [SerializeField] private EdgeCollider2D trackCollider;
        [SerializeField] private PhysicsMaterial2D groundMaterial;
        [SerializeField] private MeshFilter dirtMeshFilter;
        [SerializeField] private MeshRenderer dirtMeshRenderer;
        [SerializeField] private MeshFilter grassMeshFilter;
        [SerializeField] private MeshRenderer grassMeshRenderer;

        [Header("Sampling & Visuals")]
        [SerializeField] [Range(0.25f, 1f)] private float pointSpacing = 0.5f;
        [SerializeField] [Min(2f)] private float fillDepth = 14f;
        [SerializeField] [Range(0.1f, 0.8f)] private float grassCapThickness = 0.38f;
        [SerializeField] private Color dirtColor = new Color(0.55f, 0.34f, 0.16f, 1f);
        [SerializeField] private Color grassColor = new Color(0.26f, 0.72f, 0.22f, 1f);

        private Vector2[] generatedPoints;

        public Vector2[] TrackPoints => generatedPoints;

        private void Awake()
        {
            BuildTrack();
        }

        [ContextMenu("Rebuild Test Track")]
        public void BuildTrack()
        {
            if (trackCollider == null)
            {
                trackCollider = GetComponent<EdgeCollider2D>();
            }

            generatedPoints = SampleTrackProfile(pointSpacing);

            if (trackCollider != null)
            {
                trackCollider.points = generatedPoints;
                if (groundMaterial != null)
                {
                    trackCollider.sharedMaterial = groundMaterial;
                }
            }

            BuildVisualMeshes(generatedPoints);
        }

        public static Vector2[] SampleTrackProfile(float step)
        {
            float dx = Mathf.Clamp(step, 0.25f, 2f);
            List<Vector2> pts = new List<Vector2>(600);

            float x = -14f;
            float y = 0f;
            const float endX = 285f;

            // Left safety backstop wall
            pts.Add(new Vector2(-14f, 8f));
            pts.Add(new Vector2(-14f, 0f));

            while (x <= endX)
            {
                pts.Add(new Vector2(x, y));
                float slope = EvaluateSlopeAt(x);
                y += slope * dx;
                x += dx;
            }

            // Right end safety backstop wall
            pts.Add(new Vector2(x, y));
            pts.Add(new Vector2(x, y + 10f));

            return pts.ToArray();
        }

        private static float EvaluateSlopeAt(float x)
        {
            // 1. Flat starting area (-14 .. 12)
            if (x < 12f)
            {
                return 0f;
            }

            // 2. Small bumps (12 .. 34) — smooth periodic undulations
            if (x < 34f)
            {
                float t = (x - 12f) / 22f;
                float envelope = Mathf.Sin(t * Mathf.PI);
                return Mathf.Cos((x - 12f) * 1.15f) * 0.22f * envelope;
            }

            // 3. Gentle uphill slope (~10 deg, tan(10)=0.176) (34 .. 54)
            if (x < 54f)
            {
                return SmoothSlopeTransition(x, 34f, 54f, 4f, Mathf.Tan(10f * Mathf.Deg2Rad));
            }

            // 4. Medium uphill slope (~20 deg, tan(20)=0.364) (54 .. 76)
            if (x < 76f)
            {
                return SmoothSlopeTransition(x, 54f, 76f, 4f, Mathf.Tan(20f * Mathf.Deg2Rad));
            }

            // 5. Steep uphill slope (~30 deg, tan(30)=0.577) (76 .. 96)
            if (x < 96f)
            {
                return SmoothSlopeTransition(x, 76f, 96f, 4f, Mathf.Tan(30f * Mathf.Deg2Rad));
            }

            // Crest & 6. Downhill section (~-18 deg) (96 .. 126)
            if (x < 126f)
            {
                return SmoothSlopeTransition(x, 96f, 126f, 5f, Mathf.Tan(-18f * Mathf.Deg2Rad));
            }

            // 7. Rolling hills (126 .. 176)
            if (x < 176f)
            {
                float t = (x - 126f) / 50f;
                float env = Mathf.Clamp01(Mathf.Min(t * 5f, (1f - t) * 5f));
                return Mathf.Sin((x - 126f) * 0.36f) * 0.42f * env;
            }

            // 8. Small jump ramp (176 .. 190) — smooth kick up to ~22 deg then drop-off lip
            if (x < 186f)
            {
                float t = (x - 176f) / 10f;
                return Mathf.SmoothStep(0f, Mathf.Tan(22f * Mathf.Deg2Rad), t);
            }

            if (x < 190f)
            {
                float t = (x - 186f) / 4f;
                return Mathf.Lerp(Mathf.Tan(22f * Mathf.Deg2Rad), -0.45f, t);
            }

            // 9. Smooth landing zone (190 .. 220)
            if (x < 220f)
            {
                float t = (x - 190f) / 30f;
                return Mathf.Lerp(-0.18f, 0f, Mathf.SmoothStep(0f, 1f, t));
            }

            // 10. Flat stopping area (220 .. 252)
            if (x < 252f)
            {
                return 0f;
            }

            // Optional stress-test slope (~40 deg, tan(40)=0.839) (252 .. 272) then flat summit
            if (x < 272f)
            {
                return SmoothSlopeTransition(x, 252f, 272f, 4f, Mathf.Tan(40f * Mathf.Deg2Rad));
            }

            return 0f;
        }

        private static float SmoothSlopeTransition(float x, float startX, float endX, float blendWidth, float targetSlope)
        {
            float inT = Mathf.Clamp01((x - startX) / blendWidth);
            float outT = Mathf.Clamp01((endX - x) / blendWidth);
            float env = Mathf.SmoothStep(0f, 1f, Mathf.Min(inT, outT));
            return targetSlope * env;
        }

        private void BuildVisualMeshes(Vector2[] pts)
        {
            if (pts == null || pts.Length < 4)
            {
                return;
            }

            // Skip vertical backstop endpoints when building ribbon strip (use indices 1 .. Length-2)
            int startIdx = 1;
            int count = pts.Length - 2;
            if (count < 2)
            {
                return;
            }

            EnsureMeshChildren();

            // Dirt fill mesh
            Vector3[] dirtVerts = new Vector3[count * 2];
            int[] dirtTris = new int[(count - 1) * 6];
            for (int i = 0; i < count; i++)
            {
                Vector2 p = pts[startIdx + i];
                dirtVerts[i * 2] = new Vector3(p.x, p.y, 0.1f);
                dirtVerts[i * 2 + 1] = new Vector3(p.x, p.y - fillDepth, 0.1f);
            }

            BuildStripTriangles(count, dirtTris);
            ApplyMesh(dirtMeshFilter, dirtMeshRenderer, "TestTrackDirtMesh", dirtVerts, dirtTris, dirtColor, "Terrain", 0);

            // Grass top cap mesh
            Vector3[] grassVerts = new Vector3[count * 2];
            int[] grassTris = new int[(count - 1) * 6];
            for (int i = 0; i < count; i++)
            {
                Vector2 p = pts[startIdx + i];
                grassVerts[i * 2] = new Vector3(p.x, p.y + 0.04f, 0.05f);
                grassVerts[i * 2 + 1] = new Vector3(p.x, p.y - grassCapThickness, 0.05f);
            }

            BuildStripTriangles(count, grassTris);
            ApplyMesh(grassMeshFilter, grassMeshRenderer, "TestTrackGrassMesh", grassVerts, grassTris, grassColor, "Terrain", 1);
        }

        private void EnsureMeshChildren()
        {
            if (dirtMeshFilter == null || dirtMeshRenderer == null)
            {
                GameObject dirtObj = new GameObject("TrackDirtVisual");
                dirtObj.transform.SetParent(transform, false);
                dirtMeshFilter = dirtObj.AddComponent<MeshFilter>();
                dirtMeshRenderer = dirtObj.AddComponent<MeshRenderer>();
            }

            if (grassMeshFilter == null || grassMeshRenderer == null)
            {
                GameObject grassObj = new GameObject("TrackGrassVisual");
                grassObj.transform.SetParent(transform, false);
                grassMeshFilter = grassObj.AddComponent<MeshFilter>();
                grassMeshRenderer = grassObj.AddComponent<MeshRenderer>();
            }
        }

        private static void BuildStripTriangles(int pointCount, int[] tris)
        {
            int t = 0;
            for (int i = 0; i < pointCount - 1; i++)
            {
                int topL = i * 2;
                int botL = topL + 1;
                int topR = topL + 2;
                int botR = topL + 3;

                tris[t++] = topL;
                tris[t++] = topR;
                tris[t++] = botL;

                tris[t++] = topR;
                tris[t++] = botR;
                tris[t++] = botL;
            }
        }

        private static void ApplyMesh(
            MeshFilter filter,
            MeshRenderer renderer,
            string meshName,
            Vector3[] verts,
            int[] tris,
            Color color,
            string sortingLayerName,
            int sortingOrder)
        {
            if (filter == null || renderer == null)
            {
                return;
            }

            Mesh mesh = new Mesh { name = meshName };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            if (shader != null)
            {
                Material mat = new Material(shader) { color = color };
                renderer.sharedMaterial = mat;
            }

            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;
        }
    }
}
