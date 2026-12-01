using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AgeOfConflicts
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FordStepEffects : MonoBehaviour
    {
        private const int Capacity = 48;
        private readonly Step[] steps = new Step[Capacity];
        private readonly List<Vector3> vertices = new List<Vector3>(Capacity * 4);
        private readonly List<Vector2> uv = new List<Vector2>(Capacity * 4);
        private readonly List<Vector2> state = new List<Vector2>(Capacity * 4);
        private readonly List<Color> colors = new List<Color>(Capacity * 4);
        private readonly List<int> indices = new List<int>(Capacity * 6);
        private static readonly Color Spray = new Color(0.65f, 0.79f, 0.77f).linear;
        private static readonly Color Dust = new Color(0.77f, 0.57f, 0.34f).linear;

        private struct Step
        {
            public Vector3 origin;
            public float start, duration, seed;
            public bool wet;
        }

        private Mesh mesh;
        private Camera view;
        private int next;
        private bool hasVisibleSteps;

        private void Awake()
        {
            mesh = new Mesh { name = "Ford footstep effects" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Emit(Vector3 foot, RiverBattlefield river)
        {
            bool wet = river.WaterDepthAt(foot) > 0.035f;
            foot.y = wet ? river.waterSurfaceElevation + 0.006f : river.GroundHeight(foot) + 0.05f;
            float now = Time.time;
            int count = wet ? 1 : 3;
            for (int i = 0; i < count; i++)
            {
                steps[next] = new Step
                {
                    origin = foot,
                    start = now,
                    duration = wet ? 1.06f : 0.47f + i * 0.058f,
                    seed = next * 0.69f,
                    wet = wet
                };
                next = (next + 1) % steps.Length;
            }
        }

        private void LateUpdate()
        {
            if (view == null) view = Camera.main;
            if (view == null) return;
            vertices.Clear();
            uv.Clear();
            state.Clear();
            colors.Clear();
            indices.Clear();
            float now = Time.time;
            for (int i = 0; i < steps.Length; i++)
            {
                Step step = steps[i];
                float age = now - step.start;
                if (age >= step.duration) continue;
                float progress = age / step.duration;
                float radius;
                Vector3 center, right, up;
                Color tint;
                if (step.wet)
                {
                    radius = Mathf.Lerp(0.085f, 0.62f, progress);
                    center = step.origin + Vector3.right * (age * 0.32f);
                    right = Vector3.right * radius;
                    up = Vector3.forward * (radius * 0.88f);
                    tint = Spray;
                    tint.a = (1f - progress) * 0.58f;
                }
                else
                {
                    radius = Mathf.Lerp(0.072f, 0.24f, progress);
                    center = step.origin + new Vector3(Mathf.Cos(step.seed) * age * 0.47f,
                        age * 0.30f, Mathf.Sin(step.seed) * age * 0.47f);
                    right = view.transform.right * radius;
                    up = view.transform.up * (radius * 0.77f);
                    tint = Dust;
                    tint.a = Mathf.Sin(progress * Mathf.PI) * (1f - progress) * 0.27f;
                }
                AddQuad(center, right, up, tint, step.wet, step.seed);
            }
            if (vertices.Count == 0)
            {
                if (hasVisibleSteps) mesh.Clear(false);
                hasVisibleSteps = false;
                return;
            }
            hasVisibleSteps = true;
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, state);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        private void AddQuad(Vector3 center, Vector3 right, Vector3 up, Color color, bool wet, float seed)
        {
            int start = vertices.Count;
            vertices.Add(transform.InverseTransformPoint(center - right - up));
            vertices.Add(transform.InverseTransformPoint(center + right - up));
            vertices.Add(transform.InverseTransformPoint(center + right + up));
            vertices.Add(transform.InverseTransformPoint(center - right + up));
            uv.Add(Vector2.zero);
            uv.Add(Vector2.right);
            uv.Add(Vector2.one);
            uv.Add(Vector2.up);
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                state.Add(new Vector2(wet ? 1f : 0f, seed));
            }
            indices.Add(start);
            indices.Add(start + 1);
            indices.Add(start + 2);
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 3);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
