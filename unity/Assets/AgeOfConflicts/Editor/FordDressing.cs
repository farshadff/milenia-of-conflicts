using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace AgeOfConflicts
{
    internal static class FordDressing
    {
        internal static Collider[] Build(Transform parent, Material water)
        {
            var group = new GameObject("River_Ford_Scenery").transform;
            group.SetParent(parent, false);
            var obstacles = new List<Collider>();
            var contacts = new FordWaterContacts();
            BuildWall(group, obstacles);
            BuildTrees(group, obstacles);
            BuildStoneBeds(group, contacts);
            BuildScanBoulders(group, obstacles, contacts);
            BuildScrub(group);
            water.SetTexture("_ContactFoam", contacts.Save());
            return obstacles.ToArray();
        }

        private static void BuildWall(Transform parent, List<Collider> obstacles)
        {
            GameObject wall = Instance("FordWall", "Far_Bank_Sandstone_Wall", parent, -3.65f, 11.15f, -28f, 0.86f);
            wall.transform.localScale = new Vector3(0.86f, 0.71f, 0.86f);
            Material masonry = FordArtAssets.Wall();
            foreach (MeshRenderer renderer in wall.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = masonry;
            var collider = wall.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.90f, 0f);
            collider.size = new Vector3(7.35f, 1.8f, 1.12f);
            obstacles.Add(collider);
            wall.isStatic = true;
        }

        private static void BuildTrees(Transform parent, List<Collider> obstacles)
        {
            var placements = new[]
            {
                (-5.41f, -13.32f, 24f, 1.36f),
                (-9.12f, 7.24f, 162f, 0.81f),
                (11.85f, 9.40f, -72f, 1.08f),
                (0.10f, 17.5f, 101f, 0.77f),
                (26f, -18f, 39f, 1.07f),
                (-22f, -16.8f, 153f, 0.90f),
                (-23.8f, 14.4f, -120f, 1.08f),
                (23f, 18.3f, 46f, 0.92f),
            };
            Material bark = FordArtAssets.Bark();
            Material leaves = FordArtAssets.Foliage(true);
            for (int index = 0; index < placements.Length; index++)
            {
                var (x, z, yaw, size) = placements[index];
                GameObject tree = Instance("FordOlive", "Olive_" + (index + 1), parent, x, z, yaw, size);
                MeshRenderer barkRenderer = null;
                MeshRenderer leavesRenderer = null;
                MeshRenderer distantLeaves = null;
                foreach (MeshRenderer renderer in tree.GetComponentsInChildren<MeshRenderer>())
                {
                    if (renderer.name.EndsWith("LeavesLOD1", StringComparison.Ordinal)) distantLeaves = renderer;
                    else if (renderer.name.EndsWith("Leaves", StringComparison.Ordinal)) leavesRenderer = renderer;
                    else barkRenderer = renderer;
                    renderer.sharedMaterial = renderer == barkRenderer ? bark : leaves;
                }
                if (barkRenderer != null && leavesRenderer != null && distantLeaves != null)
                {
                    var lod = tree.AddComponent<LODGroup>();
                    lod.SetLODs(new[]
                    {
                        new LOD(0.18f, new Renderer[] { barkRenderer, leavesRenderer }),
                        new LOD(0.025f, new Renderer[] { barkRenderer, distantLeaves })
                    });
                    lod.RecalculateBounds();
                }
                var trunk = tree.AddComponent<CapsuleCollider>();
                trunk.center = new Vector3(0.04f, 0.8f, 0f);
                trunk.radius = 0.48f;
                trunk.height = 1.8f;
                obstacles.Add(trunk);
            }
        }

        private static GameObject Instance(string modelName, string name, Transform parent, float x, float z, float yaw, float size)
        {
            GameObject model = FordArtAssets.Model(modelName);
            GameObject instance = PrefabUtility.InstantiatePrefab(model, SceneManager.GetActiveScene()) as GameObject;
            if (instance == null) throw new InvalidOperationException("Could not instantiate " + modelName);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(new Vector3(x, FordLandscape.Height(x, z), z), Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale = Vector3.one * size;
            return instance;
        }

        private static void BuildStoneBeds(Transform parent, FordWaterContacts contacts)
        {
            GameObject rockModel = FordArtAssets.Model("FordRocks");
            MeshFilter[] variants = rockModel.GetComponentsInChildren<MeshFilter>();
            if (variants.Length < 4) throw new InvalidOperationException("The river stone kit requires four source meshes.");

            var random = new Random(54816);
            var dry = new List<CombineInstance>(330);
            var wet = new List<CombineInstance>(560);
            float[] clusters = { -35f, -24f, -17.5f, -13f, -9.2f, -5.7f, 6.4f, 8.65f, 12.3f, 15.6f, 19.4f, 26.5f, 34f };
            for (int bank = -1; bank <= 1; bank += 2)
            {
                foreach (float anchor in clusters)
                {
                    float x = anchor + Range(random, -0.77f, 0.77f);
                    float offset = Range(random, 6.9f, 8.98f);
                    int count = random.Next(3, 7);
                    for (int index = 0; index < count; index++)
                    {
                        float bankX = x + (index == 0 ? 0 : Range(random, -2.25f, 2.25f));
                        if (Mathf.Abs(bankX) < 4.3f) continue;
                        float z = RiverBattlefield.CenterlineOffsetAt(bankX) + bank * (offset + Range(random, -0.83f, 0.84f));
                        float size = index == 0 ? Range(random, 0.88f, 1.31f) : Range(random, 0.29f, 0.89f);
                        if (bank > 0 && bankX > 3.9f && bankX < 8.15f) size *= 0.43f;
                        Mesh source = variants[random.Next(variants.Length)].sharedMesh;
                        if (Mathf.Abs(bankX) < 22f && index == 0) size *= 0.66f;
                        AddStone(bankX, z, size, source, dry, wet, random, contacts: contacts);
                    }
                }
            }

            Mesh pebble = Pebble();
            for (int index = 0; index < 2350; index++)
            {
                float x = Range(random, -27f, 30f);
                float cross = Range(random, -15f, 15f);
                if (index < 1080)
                {
                    cross = Range(random, -8.8f, 8.8f);
                    x = Range(random, -3.55f, 2.35f) + cross * 0.055f;
                }
                float z = RiverBattlefield.CenterlineOffsetAt(x) + cross;
                bool fordCobble = index < 1080 && Mathf.Abs(cross) < 7.4f;
                float size = fordCobble ? Range(random, 0.05f, 0.22f) : Range(random, 0.035f, 0.20f);
                AddStone(x, z, size, pebble, dry, wet, random, fordCobble ? 1.60f : 1f);
            }

            AddRenderer(parent, Combine("MVP_River_Stones", dry), FordArtAssets.Stone(false), "Dry_Sandstone_Clusters");
            AddRenderer(parent, Combine("Ford_Wet_Stones", wet), FordArtAssets.Stone(true), "Waterline_Rocks_and_Gravel");
            UnityEngine.Object.DestroyImmediate(pebble);
        }

        private static void AddStone(float x, float z, float size, Mesh mesh, List<CombineInstance> dry,
            List<CombineInstance> wet, Random random, float heightScale = 1f, FordWaterContacts contacts = null)
        {
            float ground = FordLandscape.Height(x, z);
            var position = new Vector3(x, ground - size * 0.12f, z);
            var rotation = Quaternion.Euler(Range(random, -10f, 10f), Range(random, 0, 360f), Range(random, -9f, 9f));
            var scale = new Vector3(size, size * Range(random, 0.56f, 0.87f) * heightScale, size * Range(random, 0.69f, 1.19f));
            var list = ground < FordLandscape.WaterElevation + size * 0.14f ? wet : dry;
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) });
            if (size >= 0.40f) contacts?.Add(mesh.bounds, position, rotation, scale);
        }

        private static void BuildScanBoulders(Transform parent, List<Collider> obstacles, FordWaterContacts contacts)
        {
            GameObject model = FordArtAssets.Model("FordScanBoulders");
            var catalog = new Dictionary<string, Mesh>(StringComparer.Ordinal);
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
                catalog.Add(filter.name, filter.sharedMesh);

            var positions = new[]
            {
                (3, -18.3f, -3.50f, 1.12f, -28f, 1.78f),
                (5, -16.3f, -3.44f, 1.48f, 71f, 1.74f),
                (3, -15.1f, -4.55f, 0.83f, 35f, 1.72f),
                (3, -13.1f, -7.40f, 0.86f, 20f, 0.83f),
                (5, -10.3f, -8.13f, 1.08f, 86f, 0.84f),
                (3, -7.10f, -8.03f, 1.22f, -56f, 0.88f),
                (5, -5.69f, -8.64f, 0.83f, 28f, 0.88f),
                (5, 6.05f, -8.42f, 0.90f, -28f, 0.80f),
                (3, 10.12f, -9.93f, 0.98f, -75f, 0.93f),
                (5, 12.04f, -11.60f, 1.61f, 63f, 0.89f),
                (3, 13.42f, -11.92f, 1.17f, -48f, 0.80f),
                (3, 14.76f, -10.73f, 1.28f, 82f, 0.82f),
                (5, 16.35f, -11.38f, 1.45f, 31f, 0.94f),
                (3, -13.5f, 5.85f, 1.26f, 70f, 1.05f),
                (5, -11.5f, 5.83f, 1.02f, -21f, 1.12f),
                (3, -8.64f, 5.92f, 1.34f, 37f, 0.99f),
                (5, -6.78f, 6.18f, 1.01f, -79f, 0.96f),
                (3, -4.58f, 6.49f, 0.83f, 54f, 0.85f),
                (5, 8.76f, 6.36f, 1.24f, -41f, 0.91f),
                (3, 10.41f, 6.57f, 1.56f, 24f, 0.94f),
                (5, 11.07f, 7.79f, 1.15f, 76f, 0.90f),
                (3, 13.42f, 6.93f, 1.44f, -27f, 0.89f),
                (5, 15.36f, 6.51f, 0.92f, 42f, 1.21f),
                (3, 16.04f, 7.33f, 1.47f, 19f, 0.95f),
                (5, 18.40f, 7.10f, 1.26f, -11f, 0.86f),
                (5, 20.52f, 6.68f, 1.21f, 79f, 1.10f)
            };

            foreach (int variant in new[] { 3, 5 })
            {
                string source = "namaqualand_boulder_0" + variant;
                if (!catalog.TryGetValue(source, out Mesh mesh) || mesh.bounds.size.y < 0.2f)
                    throw new InvalidOperationException("The shoreline scan is missing or invalid: " + source);
                var dry = new List<CombineInstance>();
                var wet = new List<CombineInstance>();
                foreach (var (shape, x, z, size, yaw, height) in positions)
                {
                    if (shape != variant) continue;
                    float ground = FordLandscape.Height(x, z);
                    var position = new Vector3(x, ground - size * 0.095f, z);
                    var rotation = Quaternion.Euler(Mathf.Sin(x * 2.7f) * 11.6f, yaw, Mathf.Cos(z * 1.9f) * 13f);
                    var scale = new Vector3(size, size * height, size);
                    bool inWater = ground < FordLandscape.WaterElevation + 0.13f;
                    var target = inWater ? wet : dry;
                    target.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) });
                    contacts.Add(mesh.bounds, position, rotation, scale);

                    if (ground < FordLandscape.WaterElevation - 0.40f) continue;
                    var root = new GameObject("Boulder_Footprint");
                    root.transform.SetParent(parent, false);
                    root.transform.position = position + Vector3.up * (0.32f * size);
                    var obstacle = root.AddComponent<SphereCollider>();
                    obstacle.radius = size * 0.47f;
                    obstacles.Add(obstacle);
                    root.isStatic = true;
                }
                if (dry.Count > 0)
                    AddRenderer(parent, Combine("Ford_Rock_Scan_0" + variant + "_Dry", dry), FordArtAssets.ScanStone(source, false),
                        "Sandstone_Scan_0" + variant + "_Dry");
                if (wet.Count > 0)
                    AddRenderer(parent, Combine("Ford_Rock_Scan_0" + variant + "_Wet", wet), FordArtAssets.ScanStone(source, true),
                        "Sandstone_Scan_0" + variant + "_Wet");
            }
        }

        private static Mesh Pebble()
        {
            var points = new Vector3[16];
            var uv = new Vector2[16];
            var colors = new Color[16];
            var indices = new List<int>(72);
            for (int level = 0; level < 2; level++)
            {
                for (int side = 0; side < 8; side++)
                {
                    float angle = side * Mathf.PI * 0.25f;
                    float radius = (level == 0 ? 0.98f : 0.62f) * (0.87f + 0.13f * Mathf.Sin(side * 2.1f + level));
                    int index = level * 8 + side;
                    points[index] = new Vector3(Mathf.Cos(angle) * radius, level == 0 ? -0.15f : 0.27f, Mathf.Sin(angle) * radius);
                    uv[index] = new Vector2(points[index].x + 0.5f, points[index].z + 0.5f);
                    colors[index] = Color.Lerp(new Color(0.66f, 0.62f, 0.52f), new Color(0.95f, 0.84f, 0.73f), level);
                }
            }
            for (int side = 0; side < 8; side++)
            {
                int next = (side + 1) % 8;
                indices.AddRange(new[] { side, side + 8, next, next, side + 8, next + 8 });
            }
            for (int side = 9; side < 15; side++) indices.AddRange(new[] { 8, side + 1, side });
            var mesh = new Mesh { vertices = points, uv = uv, colors = colors, triangles = indices.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static Mesh Combine(string name, List<CombineInstance> parts)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            return FordArtAssets.SaveMesh(mesh);
        }

        private static void BuildScrub(Transform parent)
        {
            var random = new Random(1341);
            var mesh = new ScrubMesh();
            for (int patch = 0; patch < 1770; patch++)
            {
                float x = Range(random, -32f, 34f);
                float cross = Range(random, 8.1f, 24.5f) * (patch % 2 == 0 ? 1f : -1f);
                float z = RiverBattlefield.CenterlineOffsetAt(x) + cross;
                if (FordLandscape.TrackDistance(x, z) < 1.65f ||
                    Mathf.PerlinNoise(x * 0.37f + 14f, z * 0.38f + 29f) < 0.35f) continue;

                bool flowers = random.NextDouble() > 0.74;
                int count = flowers ? random.Next(14, 28) : random.Next(9, 20);
                for (int stem = 0; stem < count; stem++)
                {
                    float dx = x + Range(random, -0.52f, 0.52f);
                    float dz = z + Range(random, -0.47f, 0.47f);
                    var root = new Vector3(dx, FordLandscape.Height(dx, dz) - 0.02f, dz);
                    mesh.AddStem(root, flowers, random);
                }
            }
            var brushClusters = new[]
            {
                (-5.2f, -10.7f, 0.93f, true), (-2.6f, -12.15f, 0.96f, true), (-0.9f, -16.8f, 1.14f, false),
                (3.9f, -20.85f, 1.34f, true), (6.0f, -19.84f, 1.26f, true), (7.4f, -11.45f, 1.20f, false),
                (8.9f, -10.66f, 0.98f, true), (11.02f, -10.70f, 1.38f, true), (12.4f, -9.8f, 0.96f, false),
                (-9.4f, 10.8f, 1.0f, true), (-7.0f, 8.71f, 0.94f, true), (-5.41f, 10.2f, 0.95f, false),
                (-2.72f, 9.2f, 0.92f, true), (0.2f, 15.65f, 1.20f, false), (2.55f, 13.33f, 1.24f, true),
                (5.9f, 11.1f, 0.96f, false), (7.9f, 11.6f, 1.29f, true), (9.2f, 10.4f, 0.99f, true),
                (-13.3f, 6.8f, 0.83f, false), (-10.8f, -10.9f, 1.30f, true)
            };
            foreach (var (x, z, spread, flowers) in brushClusters)
            {
                for (int plant = 0; plant < 17; plant++)
                {
                    float dx = x + Range(random, -spread, spread);
                    float dz = z + Range(random, -spread * 0.65f, spread * 0.65f);
                    float height = FordLandscape.Height(dx, dz);
                    if (height < FordLandscape.WaterElevation + 0.045f) continue;
                    mesh.AddBrush(new Vector3(dx, height, dz), flowers, random);
                }
            }
            AddRenderer(parent, FordArtAssets.SaveMesh(mesh.Create()), FordArtAssets.Foliage(false), "Dry_Grass_and_Yellow_Wildflowers");
        }

        private static void AddRenderer(Transform parent, Mesh mesh, Material material, string name)
        {
            var instance = new GameObject(name);
            instance.transform.SetParent(parent, false);
            instance.AddComponent<MeshFilter>().sharedMesh = mesh;
            instance.AddComponent<MeshRenderer>().sharedMaterial = material;
            instance.isStatic = true;
        }

        private static float Range(Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        private sealed class ScrubMesh
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();
            private readonly Color dry = FordArtAssets.Hex("8D792F").linear;
            private readonly Color green = FordArtAssets.Hex("626A32").linear;
            private readonly Color yellow = FordArtAssets.Hex("E8AB2C").linear;

            internal void AddBrush(Vector3 root, bool flowering, Random random)
            {
                float height = Range(random, 0.19f, 0.41f);
                int shoots = random.Next(5, 10);
                for (int i = 0; i < shoots; i++)
                {
                    float yaw = Range(random, 0, Mathf.PI * 2f);
                    var outward = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw));
                    var across = new Vector3(-outward.z, 0, outward.x);
                    Vector3 tip = root + outward * (height * Range(random, 0.45f, 1.2f))
                        + Vector3.up * (height * Range(random, 0.73f, 1.12f));
                    for (int leaf = 0; leaf < 5; leaf++)
                    {
                        Vector3 stem = Vector3.Lerp(root, tip, 0.32f + leaf * 0.145f);
                        float sign = leaf % 2 == 0 ? -1 : 1;
                        Vector3 end = stem + (outward * 0.46f + across * sign * 0.72f + Vector3.up * 0.62f)
                            * (height * Range(random, 0.18f, 0.38f));
                        Color tint = Color.Lerp(green, dry, Range(random, 0, 0.80f)) * Range(random, 0.78f, 1.36f);
                        Leaf(stem, end, across * (height * 0.071f), tint);
                    }
                    if (flowering && random.NextDouble() > 0.19)
                        Flower(tip, Range(random, 0.023f, 0.052f), yaw, random);
                }
            }

            private void Leaf(Vector3 stem, Vector3 end, Vector3 across, Color color)
            {
                Vector3 middle = Vector3.Lerp(stem, end, 0.55f);
                int i = vertices.Count;
                Add(stem, color * 0.43f, 0.5f);
                Add(middle - across, color, 0.75f);
                Add(end, color * 1.07f, 1f);
                Add(middle + across, color * 0.76f, 0.75f);
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            internal void AddStem(Vector3 root, bool flowers, Random random)
            {
                float angle = Range(random, 0, Mathf.PI * 2);
                float length = Range(random, 0.11f, flowers ? 0.41f : 0.34f);
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var right = new Vector3(-direction.z, 0f, direction.x) * Range(random, 0.016f, 0.047f);
                Vector3 tip = root + direction * length * Range(random, 0.45f, 1.0f) + Vector3.up * length;
                Vector3 middle = Vector3.Lerp(root, tip, 0.48f) + Vector3.up * 0.05f;
                Color color = Color.Lerp(green, dry, Range(random, 0.07f, 0.96f)) * 1.13f;
                int start = vertices.Count;
                Add(root - right * 0.65f, color * 0.40f, 0);
                Add(root + right * 0.65f, color * 0.40f, 0);
                Add(middle - right, color * 0.86f, 0.5f);
                Add(middle + right, color * 0.86f, 0.5f);
                Add(tip, color * 1.10f, 1.0f);
                triangles.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3, start + 2, start + 4, start + 3 });
                if (!flowers || length < 0.19f) return;
                Flower(tip + Vector3.up * 0.020f, Range(random, 0.025f, 0.061f), angle, random);
            }

            private void Flower(Vector3 disk, float radius, float angle, Random random)
            {
                int start = vertices.Count;
                Add(disk, yellow * 0.62f, 1.0f);
                for (int petal = 0; petal < 6; petal++)
                {
                    float yaw = petal * Mathf.PI / 3f + angle;
                    var offset = new Vector3(Mathf.Cos(yaw), 0.25f * Mathf.Sin(yaw), Mathf.Sin(yaw));
                    Add(disk + offset * (radius * Range(random, 0.73f, 1.17f)), yellow * Range(random, 0.78f, 1.11f), 1.0f);
                    triangles.AddRange(new[] { start, start + 1 + (petal + 1) % 6, start + 1 + petal });
                }
            }

            private void Add(Vector3 position, Color color, float tip)
            {
                vertices.Add(position);
                colors.Add(color);
                uv.Add(new Vector2(0.5f, tip));
            }

            internal Mesh Create()
            {
                var mesh = new Mesh { name = "Ford_Bank_Scrub", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
