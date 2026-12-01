using UnityEngine;
using UnityEngine.Rendering;

namespace AgeOfConflicts
{
    internal static class FordLandscape
    {
        internal const float WaterElevation = -0.15f;
        internal const float WaterHalfWidth = 8f;
        private const int PlayableCells = 128;
        private const int OuterCells = 26;
        private const int TerrainCells = PlayableCells + OuterCells * 2;
        private const float PlayableHalfExtent = 32f;
        private const float VisualHalfExtent = 98f;

        internal static Mesh TerrainMesh()
        {
            return BuildGrid("MVP_Riverbed_Terrain", TerrainCells, TerrainCells, false);
        }

        internal static Mesh WaterMesh()
        {
            return BuildGrid("MVP_River_Water_Surface", TerrainCells, 48, true);
        }

        private static Mesh BuildGrid(string name, int columns, int rows, bool water)
        {
            int stride = columns + 1;
            var vertices = new Vector3[stride * (rows + 1)];
            var colors = new Color32[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[columns * rows * 6];

            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= columns; column++)
                {
                    int index = row * stride + column;
                    float x = AxisPosition(column);
                    float center = RiverBattlefield.CenterlineOffsetAt(x);
                    const float waterOverflow = 0.7f;
                    float z = water ? center + Mathf.Lerp(-WaterHalfWidth - waterOverflow, WaterHalfWidth + waterOverflow, row / (float)rows)
                        : AxisPosition(row);
                    float height = Height(x, z);
                    vertices[index] = new Vector3(x, water ? WaterElevation : height, z);
                    uv[index] = new Vector2(x, z);
                    colors[index] = water
                        ? new Color(Mathf.Clamp01((WaterElevation - height) / 1.5f), 1f, 1f, 1f)
                        : SurfaceMask(x, z, height);

                    if (row == rows || column == columns) continue;
                    int triangle = (row * columns + column) * 6;
                    triangles[triangle] = index;
                    triangles[triangle + 1] = index + stride;
                    triangles[triangle + 2] = index + 1;
                    triangles[triangle + 3] = index + 1;
                    triangles[triangle + 4] = index + stride;
                    triangles[triangle + 5] = index + stride + 1;
                }
            }

            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            if (!water) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float AxisPosition(int index)
        {
            if (index < OuterCells)
                return Mathf.Lerp(-VisualHalfExtent, -PlayableHalfExtent, index / (float)OuterCells);
            if (index > OuterCells + PlayableCells)
                return Mathf.Lerp(PlayableHalfExtent, VisualHalfExtent, (index - OuterCells - PlayableCells) / (float)OuterCells);
            return -PlayableHalfExtent + (index - OuterCells) * 0.5f;
        }

        internal static float TrackDistance(float x, float z)
        {
            float center = -0.63f + Mathf.Sin(z * 0.24f) * 0.55f;
            if (z < 0f) center += Mathf.Pow(Mathf.Max(0f, -z - 5.8f), 1.57f) * 0.106f;
            else center += Mathf.Max(0f, z - 5f) * 0.48f;
            return Mathf.Abs(x - center);
        }

        internal static float ShoreDistance(float x, float z)
        {
            return Mathf.Abs(z - RiverBattlefield.CenterlineOffsetAt(x));
        }

        internal static float Height(float x, float z)
        {
            float distance = ShoreDistance(x, z);
            float roughBank = (Mathf.PerlinNoise(x * 0.23f + 27f, z * 0.23f + 44f) - 0.5f) * 1.30f;
            float bankDist = distance + roughBank * Smooth(3.1f, 6.0f, Mathf.Abs(x));
            if (z > RiverBattlefield.CenterlineOffsetAt(x))
            {
                float promontory = Smooth(4.5f, 10.1f, x) * (1f - Smooth(20f, 29f, x));
                float ridge = 1.30f + 0.74f * Mathf.PerlinNoise(x * 0.47f + 28.1f, z * 0.39f + 11.1f);
                bankDist += promontory * Smooth(2.7f, 5.7f, distance) * ridge;
            }
            float height;
            if (bankDist >= 8f)
            {
                float hill = 0.18f + (Mathf.PerlinNoise(x * 0.19f + 81f, z * 0.19f + 55f) - 0.47f) * 0.66f;
                float track = Smooth(1.05f, 3.6f, TrackDistance(x, z));
                height = Smooth(8f, 10.4f, bankDist) * (hill * (0.33f + track * 0.67f)
                    + Smooth(12f, 25f, bankDist) * Mathf.PerlinNoise(x * 0.054f + 46f, z * 0.059f) * 0.68f);
            }
            else if (bankDist >= 7.25f) height = Mathf.Lerp(0f, -0.2f, (8f - bankDist) / 0.75f);
            else if (bankDist >= 6.25f) height = Mathf.Lerp(-0.2f, -0.72f, 7.25f - bankDist);
            else if (bankDist >= 5.2f) height = Mathf.Lerp(-0.72f, -1.1f, (6.25f - bankDist) / 1.05f);
            else if (bankDist >= 4f) height = Mathf.Lerp(-1.1f, -1.5f, (5.2f - bankDist) / 1.2f);
            else height = Mathf.Lerp(-1.65f, -1.5f, bankDist / 4f);

            float bedNoise = Mathf.PerlinNoise(x * 0.65f + 22f, z * 0.47f + 16f);
            float bedShape = Mathf.PerlinNoise(x * 0.24f + 63f, z * 0.34f + 31f);
            float fordCenter = -0.69f + z * 0.052f + Mathf.Sin(z * 0.29f) * 0.52f;
            float fordEdge = Mathf.Abs(x - fordCenter) + (bedNoise - 0.5f) * 0.91f + (bedShape - 0.5f) * 1.31f;
            float visibleShelf = 1f - Smooth(1.32f, x < fordCenter ? 7.65f : 6.15f, fordEdge);
            float walkableShelf = 1f - Smooth(1.09f, 2.00f, Mathf.Abs(x));

            float upstreamBar = 1f - Smooth(2.5f, 7.65f, Mathf.Abs(x + 19.7f));
            upstreamBar *= 1f - Smooth(0.52f, 3.75f, Mathf.Abs(z + 1.0f + Mathf.Sin(x * 0.58f) * 0.59f));
            float southBar = 1f - Smooth(1.7f, 5.02f, Mathf.Abs(x + 7.4f));
            southBar *= 1f - Smooth(0.33f, 2.64f, Mathf.Abs(z + 5.07f + Mathf.Sin(x * 0.67f) * 0.63f));
            float drownedGravel = Mathf.Max(upstreamBar, southBar);
            height = Mathf.Max(height, Mathf.Lerp(-1.64f, WaterElevation - 0.53f - bedShape * 0.17f, drownedGravel));

            float grain = Mathf.PerlinNoise(x * 0.90f + 13f, z * 0.84f + 41f) - 0.5f;
            height += grain * 0.095f;
            float visibleBed = Mathf.Lerp(height, Mathf.Max(height, WaterElevation - 0.31f + grain * 0.16f), visibleShelf);
            return Mathf.Lerp(visibleBed, Mathf.Max(visibleBed, WaterElevation - 0.30f), walkableShelf);
        }

        private static Color SurfaceMask(float x, float z, float height)
        {
            float dist = ShoreDistance(x, z);
            float noise = Mathf.PerlinNoise(x * 0.82f + 18.6f, z * 0.76f + 7.1f);
            float road = 1f - Smooth(0.80f, 2.85f, TrackDistance(x, z) + (noise - 0.5f) * 1.24f);
            float gravel = 1f - Smooth(7.0f, 9.6f, dist + (noise - 0.5f) * 1.2f);
            float damp = 1f - Smooth(WaterElevation + 0.09f, WaterElevation + 0.25f, height + (noise - 0.5f) * 0.04f);
            return new Color(gravel, road, VegetationCover(x, z), damp);
        }

        internal static float VegetationCover(float x, float z)
        {
            float bed = Smooth(7.45f, 9.35f, ShoreDistance(x, z));
            float path = Smooth(1.09f, 2.62f, TrackDistance(x, z));
            float patch = Mathf.PerlinNoise(x * 0.26f + 17f, z * 0.29f + 39f);
            float edge = Mathf.PerlinNoise(x * 0.59f + 18.6f, z * 0.65f + 7.1f);
            return bed * path * Smooth(0.25f, 0.68f, patch + (edge - 0.5f) * 0.39f);
        }

        private static float Smooth(float low, float high, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(low, high, value));
        }
    }
}
