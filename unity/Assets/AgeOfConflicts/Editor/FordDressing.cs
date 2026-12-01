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
            BuildStoneBeds(group, obstacles, contacts);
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
                (-5.41f, -13.32f, 24f, 1.39f, true),
                (-9.12f, 7.24f, 162f, 0.81f, false),
                (11.85f, 9.40f, -72f, 1.14f, true),
                (0.10f, 17.5f, 101f, 0.77f, false),
                (26f, -18f, 39f, 1.07f, false),
                (-22f, -16.8f, 153f, 0.90f, true),
                (-23.8f, 14.4f, -120f, 1.08f, false),
                (23f, 18.3f, 46f, 0.92f, true),
            };
            Material bark = FordArtAssets.Bark();
            Material leaves = FordArtAssets.Foliage(true);
            for (int index = 0; index < placements.Length; index++)
            {
                var (x, z, yaw, size, veteran) = placements[index];
                GameObject tree = Instance(veteran ? "FordOlive" : "FordOliveWild", "Olive_" + (index + 1), parent, x, z, yaw, size);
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
                        new LOD(0.20f, new Renderer[] { barkRenderer, leavesRenderer }),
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

        private static void BuildStoneBeds(Transform parent, List<Collider> obstacles, FordWaterContacts contacts)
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

            var outcrops = new[]
            {
                (-22.24f, -2.13f, 1.57f, 1, 0.64f), (-21.03f, -2.52f, 1.10f, 3, 0.48f),
                (-20.77f, -0.37f, 0.91f, 0, 0.26f), (-19.48f, -1.60f, 0.54f, 2, 0.20f),
                (-18.64f, -0.58f, 1.29f, 0, 0.62f), (-17.28f, -0.01f, 0.52f, 1, 0.15f),
                (-16.45f, -0.76f, 0.84f, 3, 0.39f),
                (-9.88f, -4.64f, 0.70f, 3, 0.19f), (-8.20f, -4.73f, 0.65f, 2, 0.21f),
                (-7.29f, -5.61f, 0.83f, 0, 0.43f), (-6.14f, -5.80f, 0.49f, 1, 0.25f),
                (-4.61f, -5.54f, 0.81f, 3, 0.46f),
                (4.72f, -7.46f, 0.72f, 0, 0.32f), (6.32f, -6.94f, 0.95f, 3, 0.51f),
                (7.94f, -7.09f, 0.49f, 2, 0.23f), (11.98f, -4.82f, 0.60f, 3, 0.16f),
                (7.38f, 4.93f, 0.80f, 0, 0.34f), (9.74f, 4.21f, 0.92f, 3, 0.54f),
                (12.68f, 4.91f, 0.65f, 1, 0.22f), (15.36f, 4.51f, 1.03f, 3, 0.48f),
                (17.08f, 4.40f, 0.81f, 0, 0.32f), (19.16f, 4.43f, 1.23f, 3, 0.53f),
            };
            foreach (var (x, z, size, shape, exposed) in outcrops)
            {
                Mesh rock = variants[shape].sharedMesh;
                float above = FordLandscape.WaterElevation + exposed;
                float ground = FordLandscape.Height(x, z);
                float bottom = Mathf.Min(ground - 0.06f, FordLandscape.WaterElevation - 0.22f);
                var scale = new Vector3(size, (above - bottom) / rock.bounds.size.y, size * Range(random, 0.72f, 1.03f));
                var rotation = Quaternion.Euler(0, Range(random, 0f, 360f), 0);
                var position = new Vector3(x, bottom - rock.bounds.min.y * scale.y, z);
                wet.Add(new CombineInstance { mesh = rock, transform = Matrix4x4.TRS(position, rotation, scale) });
                contacts.Add(rock.bounds, position, rotation, scale);
                if (ground >= FordLandscape.WaterElevation - 0.40f)
                    AddBoulderFootprint(parent, obstacles, new Vector3(x, above - exposed * 0.30f, z), size * 0.63f);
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
            for (int cluster = 0; cluster < 165; cluster++)
            {
                float x = Range(random, -12.5f, 17.8f);
                float bank = cluster % 2 == 0 ? 1f : -1f;
                float z = RiverBattlefield.CenterlineOffsetAt(x) + bank * Range(random, 5.4f, 16.9f);
                if (Mathf.Abs(x) < 3.9f && Mathf.Abs(z) < 7.6f) continue;
                int count = random.Next(3, 9);
                for (int stone = 0; stone < count; stone++)
                {
                    float px = x + Range(random, -0.73f, 0.73f);
                    float pz = z + Range(random, -0.56f, 0.56f);
                    float size = Range(random, 0.046f, stone == 0 ? 0.24f : 0.139f);
                    AddStone(px, pz, size, pebble, dry, wet, random, 1.31f);
                }
            }

            var shoalRandom = new Random(9631);
            for (int cluster = 0; cluster < 96; cluster++)
            {
                float across = Range(shoalRandom, -7.3f, 7.3f);
                float side = cluster % 3 == 0 ? 1f : -1f;
                float x = side * Range(shoalRandom, 2.8f, side < 0 ? 7.8f : 5.8f) + across * 0.08f;
                float z = RiverBattlefield.CenterlineOffsetAt(x) + across;
                int stones = shoalRandom.Next(3, 8);
                for (int index = 0; index < stones; index++)
                {
                    float px = x + Range(shoalRandom, -0.65f, 0.87f);
                    float pz = z + Range(shoalRandom, -0.56f, 0.56f);
                    float depth = FordLandscape.WaterElevation - FordLandscape.Height(px, pz);
                    if (depth < 0.35f || depth > 1.16f) continue;
                    float size = Range(shoalRandom, 0.067f, index == 0 ? 0.265f : 0.172f);
                    AddStone(px, pz, size, pebble, dry, wet, shoalRandom, 1.55f);
                }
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
                    AddBoulderFootprint(parent, obstacles, position + Vector3.up * (0.32f * size), size * 0.47f);
                }
                if (dry.Count > 0)
                    AddRenderer(parent, Combine("Ford_Rock_Scan_0" + variant + "_Dry", dry), FordArtAssets.ScanStone(source, false),
                        "Sandstone_Scan_0" + variant + "_Dry");
                if (wet.Count > 0)
                    AddRenderer(parent, Combine("Ford_Rock_Scan_0" + variant + "_Wet", wet), FordArtAssets.ScanStone(source, true),
                        "Sandstone_Scan_0" + variant + "_Wet");
            }
        }

        private static void AddBoulderFootprint(Transform parent, List<Collider> obstacles, Vector3 position, float radius)
        {
            var root = new GameObject("Boulder_Footprint");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            var obstacle = root.AddComponent<SphereCollider>();
            obstacle.radius = radius;
            obstacles.Add(obstacle);
            root.isStatic = true;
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
            const int bands = 8;
            var random = new Random(1341);
            var bankMeshes = new ScrubMesh[2, bands];
            for (int attempt = 0; attempt < 2960; attempt++)
            {
                float x = Range(random, -36f, 36f);
                float cross = Mathf.Lerp(8.35f, 27.1f, Mathf.Pow((float)random.NextDouble(), 1.34f))
                    * (attempt % 2 == 0 ? 1f : -1f);
                float z = RiverBattlefield.CenterlineOffsetAt(x) + cross;
                float cover = FordLandscape.VegetationCover(x, z);
                if (cover < 0.12f || random.NextDouble() > Mathf.Lerp(0.12f, 0.95f, cover)) continue;

                int bank = cross < 0f ? 0 : 1;
                int band = Mathf.Clamp(Mathf.FloorToInt((x + 36f) / 9f), 0, bands - 1);
                ScrubMesh patch = bankMeshes[bank, band] ??= new ScrubMesh();
                float size = Range(random, 0.72f, 1.24f);
                int count = random.Next(2, 5);
                for (int tuft = 0; tuft < count; tuft++)
                {
                    float dx = x + Range(random, -0.51f, 0.51f);
                    float dz = z + Range(random, -0.41f, 0.41f);
                    float height = FordLandscape.Height(dx, dz);
                    if (height <= FordLandscape.WaterElevation + 0.061f) continue;
                    var root = new Vector3(dx, height - 0.012f, dz);
                    patch.AddTuft(root, size, cover, random);
                    if (cover > 0.38f && random.NextDouble() < 0.11f)
                        patch.AddWildflowers(root, size, random);
                }
            }

            var brushClusters = new[]
            {
                (-6.45f, -11.9f, 1.15f, true), (-5.2f, -10.7f, 0.93f, true), (-2.6f, -12.15f, 0.96f, true),
                (-0.9f, -16.8f, 1.14f, true), (2.53f, -12.7f, 1.22f, true), (4.37f, -9.60f, 1.04f, true),
                (3.9f, -20.85f, 1.34f, true), (6.0f, -19.84f, 1.26f, true), (7.4f, -11.45f, 1.20f, false),
                (8.9f, -10.66f, 0.98f, true), (11.02f, -10.70f, 1.38f, true), (12.4f, -9.8f, 0.96f, false),
                (-9.4f, 10.8f, 1.0f, true), (-7.0f, 8.71f, 0.94f, true), (-5.41f, 10.2f, 0.95f, false),
                (-2.72f, 9.2f, 0.92f, true), (-2.21f, 7.6f, 1.05f, true), (0.2f, 15.65f, 1.20f, false),
                (2.55f, 13.33f, 1.24f, true), (3.43f, 7.92f, 1.18f, true),
                (5.9f, 11.1f, 0.96f, false), (7.9f, 11.6f, 1.29f, true), (9.2f, 10.4f, 0.99f, true),
                (-13.3f, 6.8f, 0.83f, false), (-10.8f, -10.9f, 1.30f, true)
            };
            foreach (var (x, z, spread, flowers) in brushClusters)
            {
                for (int plant = 0; plant < 24; plant++)
                {
                    float dx = x + Range(random, -spread, spread);
                    float dz = z + Range(random, -spread * 0.72f, spread * 0.72f);
                    float height = FordLandscape.Height(dx, dz);
                    if (height < FordLandscape.WaterElevation + 0.062f || FordLandscape.TrackDistance(dx, dz) < 1.32f) continue;
                    int bank = dz < RiverBattlefield.CenterlineOffsetAt(dx) ? 0 : 1;
                    int band = Mathf.Clamp(Mathf.FloorToInt((dx + 36f) / 9f), 0, bands - 1);
                    var patch = bankMeshes[bank, band] ??= new ScrubMesh();
                    var root = new Vector3(dx, height, dz);
                    patch.AddBrush(root, flowers, random);
                    if (flowers && random.NextDouble() < 0.48f) patch.AddWildflowers(root, 1f, random);
                }
            }
            Material material = FordArtAssets.Foliage(false);
            for (int bank = 0; bank < bankMeshes.GetLength(0); bank++)
            for (int band = 0; band < bands; band++)
            {
                if (bankMeshes[bank, band] == null) continue;
                string section = (bank == 0 ? "South_" : "North_") + (band + 1).ToString("00");
                string assetName = bank == 0 && band == 3 ? "Ford_Bank_Scrub" : "Ford_Bank_Scrub_" + section;
                Mesh patch = FordArtAssets.SaveMesh(bankMeshes[bank, band].Create(assetName));
                MeshRenderer renderer = AddRenderer(parent, patch, material, "Bank_Scrub_" + section);
                if (band < 2 || band > 5) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static MeshRenderer AddRenderer(Transform parent, Mesh mesh, Material material, string name)
        {
            var instance = new GameObject(name);
            instance.transform.SetParent(parent, false);
            instance.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = instance.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            instance.isStatic = true;
            return renderer;
        }

        private static float Range(Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        private sealed class ScrubMesh
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();
            private readonly Color dry = FordArtAssets.Hex("B7A168").linear;
            private readonly Color green = FordArtAssets.Hex("696F39").linear;
            private readonly Color yellow = FordArtAssets.Hex("EDBA4A").linear;
            private readonly Color ochre = FordArtAssets.Hex("A67029").linear;
            private readonly Color butter = FordArtAssets.Hex("DDC494").linear;

            internal void AddTuft(Vector3 root, float size, float cover, Random random)
            {
                float height = Range(random, 0.11f, 0.25f) * size;
                float yaw = Range(random, 0f, Mathf.PI * 2f);
                int blades = random.Next(5, 10);
                for (int i = 0; i < blades; i++)
                {
                    float angle = yaw + i * 2.39996f + Range(random, -0.28f, 0.28f);
                    var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var across = new Vector3(-outward.z, 0f, outward.x);
                    float length = height * Range(random, 0.62f, 1.29f);
                    float lean = length * Range(random, 0.55f, 1.95f);
                    Vector3 foot = root + outward * Range(random, 0.011f, 0.044f);
                    Vector3 arc = foot + outward * (lean * 0.41f) + Vector3.up * length * 0.65f;
                    Vector3 tip = foot + outward * lean + Vector3.up * length * Range(random, 0.66f, 1.07f);
                    Color tint = Color.Lerp(dry, green, Range(random, 0.05f, 0.67f) * (0.53f + cover * 0.68f));
                    Blade(foot, arc, tip, across * Range(random, 0.011f, 0.028f) * size, tint);
                }
            }

            internal void AddWildflowers(Vector3 root, float size, Random random)
            {
                int heads = random.Next(2, 5);
                Color petal = random.NextDouble() < 0.13f ? butter : yellow;
                for (int i = 0; i < heads; i++)
                {
                    float angle = Range(random, 0f, Mathf.PI * 2f);
                    var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var across = new Vector3(-outward.z, 0f, outward.x);
                    Vector3 tip = root + (outward * Range(random, 0.06f, 0.16f) + Vector3.up * Range(random, 0.15f, 0.29f)) * size;
                    Vector3 bend = Vector3.Lerp(root, tip, 0.48f) + Vector3.up * 0.014f;
                    Blade(root, bend, tip, across * 0.0065f, green);
                    Leaf(bend, bend + (outward + across * 0.46f + Vector3.up * 0.49f) * (0.072f * size),
                        across * 0.012f, green);
                    Flower(tip, Range(random, 0.022f, 0.048f) * size, angle, petal, random);
                }
            }

            internal void AddBrush(Vector3 root, bool flowering, Random random)
            {
                float height = Range(random, 0.17f, 0.36f);
                int shoots = random.Next(5, 8);
                for (int i = 0; i < shoots; i++)
                {
                    float yaw = Range(random, 0, Mathf.PI * 2f);
                    var outward = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw));
                    var across = new Vector3(-outward.z, 0, outward.x);
                    Vector3 tip = root + outward * (height * Range(random, 0.45f, 1.2f))
                        + Vector3.up * (height * Range(random, 0.73f, 1.12f));
                    Blade(root, Vector3.Lerp(root, tip, 0.54f), tip, across * 0.006f, green);
                    for (int leaf = 0; leaf < 4; leaf++)
                    {
                        Vector3 stem = Vector3.Lerp(root, tip, 0.32f + leaf * 0.145f);
                        float sign = leaf % 2 == 0 ? -1 : 1;
                        Vector3 end = stem + (outward * 0.63f + across * sign * 0.80f + Vector3.up * 0.46f)
                            * (height * Range(random, 0.18f, 0.38f));
                        Color tint = Color.Lerp(green, dry, Range(random, 0, 0.80f)) * Range(random, 0.78f, 1.36f);
                        Leaf(stem, end, across * (height * 0.071f), tint);
                    }
                    if (flowering && random.NextDouble() > 0.39)
                        Flower(tip, Range(random, 0.021f, 0.044f), yaw, yellow, random);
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
                Triangle(i, i + 1, i + 2);
                Triangle(i, i + 2, i + 3);
            }

            private void Blade(Vector3 root, Vector3 arc, Vector3 tip, Vector3 across, Color color)
            {
                int start = vertices.Count;
                Add(root - across * 0.64f, color * 0.43f, 0f);
                Add(root + across * 0.64f, color * 0.43f, 0f);
                Add(arc - across, color * 0.83f, 0.60f);
                Add(arc + across, color * 0.94f, 0.60f);
                Add(tip, Color.Lerp(color, dry, 0.38f) * 1.14f, 1f);
                Triangle(start, start + 2, start + 1);
                Triangle(start + 1, start + 2, start + 3);
                Triangle(start + 2, start + 4, start + 3);
            }

            private void Flower(Vector3 disk, float radius, float angle, Color color, Random random)
            {
                int center = vertices.Count;
                Add(disk, ochre, 1.0f);
                for (int petal = 0; petal < 5; petal++)
                {
                    float yaw = petal * Mathf.PI * 0.4f + angle;
                    var outward = new Vector3(Mathf.Cos(yaw), Range(random, -0.23f, 0.40f), Mathf.Sin(yaw));
                    var across = new Vector3(-outward.z, 0f, outward.x) * (radius * 0.33f);
                    Vector3 edge = disk + outward * (radius * Range(random, 0.72f, 1.17f));
                    int start = vertices.Count;
                    Add(edge - across, color * 0.92f, 1f);
                    Add(edge + across, color * 1.13f, 1f);
                    Triangle(center, start + 1, start);
                }
            }

            private void Triangle(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }

            private void Add(Vector3 position, Color color, float tip)
            {
                vertices.Add(position);
                colors.Add(color);
                uv.Add(new Vector2(0.5f, tip));
            }

            internal Mesh Create(string name)
            {
                var mesh = new Mesh { name = name };
                if (vertices.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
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
