using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AgeOfConflicts
{
    internal static class FordArtAssets
    {
        internal const string EnvironmentFolder = "Assets/AgeOfConflicts/Environment";
        private const string MaterialFolder = "Assets/AgeOfConflicts/Materials";
        private const string ArtFolder = "Assets/AgeOfConflicts/Art";

        internal static Material Ground()
        {
            Material ground = Material("Riverbed_Terrain", "AgeOfConflicts/BattlefieldTerrain");
            SetLayer(ground, "Dry", "sandy_gravel_02");
            SetLayer(ground, "Gravel", "floor_pebbles_01");
            SetLayer(ground, "Scrub", "dry_ground_rocks");
            ground.SetTexture("_LitterColor", Texture("withered_grass", "Color"));
            ground.SetTexture("_LitterNormal", Texture("withered_grass", "Normal"));
            ground.SetFloat("_DryScale", 0.46f);
            ground.SetFloat("_GravelScale", 0.25f);
            return ground;
        }

        internal static Material Water()
        {
            Material water = Material("River_Water", "AgeOfConflicts/RiverWater");
            water.SetColor("_ShallowColor", Hex("329683"));
            water.SetColor("_DeepColor", Hex("0F4B4D"));
            water.SetColor("_FoamColor", Hex("E5EBDD"));
            water.SetFloat("_FlowSpeed", 0.60f);
            water.SetFloat("_FoamDepth", 0.38f);
            water.SetFloat("_DepthBlend", 1.5f);
            water.SetFloat("_Smoothness", 0.71f);
            water.SetFloat("_Refraction", 0.018f);
            water.SetTexture("_CausticPattern", FordWaterContacts.CausticPattern());
            return water;
        }

        internal static Material Stone(bool wet)
        {
            Material stone = Surface(wet ? "Ford_Wet_Stone" : "Ford_Sandstone", "rock_boulder_cracked",
                wet ? Hex("E1CFAB") : Hex("FFF7E6"), wet ? 0.44f : 0.04f, 1.29f,
                wet ? new Vector2(1.12f, 0.94f) : new Vector2(1.25f, 1.05f));
            stone.SetFloat("_Bleach", wet ? 0.67f : 0.84f);
            return stone;
        }

        internal static Material Wall()
        {
            Material wall = Surface("Ford_Wall_Masonry", "sandstone_cracks", Hex("FFF0D7"), 0f, 1.41f, Vector2.one);
            wall.SetFloat("_Bleach", 0.51f);
            wall.SetFloat("_AlbedoBoost", 1.22f);
            return wall;
        }

        internal static Material ScanStone(string source, bool wet)
        {
            Material material = Surface("Ford_" + source + (wet ? "_Wet" : "_Dry"), source,
                wet ? Hex("FBE4BD") : Hex("FFF6E0"), wet ? 0.16f : 0f, 1.10f, Vector2.one);
            material.SetFloat("_Bleach", wet ? 0.31f : 0.45f);
            material.SetFloat("_AlbedoBoost", wet ? 1.66f : 1.86f);
            return material;
        }

        internal static Material Bark()
        {
            return Surface("Ford_Olive_Bark", "bark_willow_02", Hex("FFF2D6"), 0f, 1.34f, new Vector2(1f, 1.21f));
        }

        internal static Material Foliage(bool tree)
        {
            Material foliage = Material(tree ? "Ford_Olive_Leaves" : "Ford_Scrub", "AgeOfConflicts/FordFoliage");
            foliage.SetColor("_Color", tree ? Hex("F7EDC4") : Color.white);
            foliage.SetFloat("_Wind", tree ? 0.045f : 0.034f);
            foliage.SetFloat("_Translucency", tree ? 0.045f : 0.07f);
            foliage.SetFloat("_CanopyDetail", tree ? 1f : 0f);
            return foliage;
        }

        internal static Material Ring()
        {
            Material ring = Material("Selection_Ring", "Sprites/Default");
            ring.SetColor("_Color", Hex("FFD15C"));
            ring.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 60;
            return ring;
        }

        internal static Material Footsteps()
        {
            return Material("Ford_Footstep_Effects", "AgeOfConflicts/FordFootsteps");
        }

        internal static void PrepareUniform(GameObject unit)
        {
            foreach (SkinnedMeshRenderer surface in unit.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Material[] materials = surface.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    Material imported = materials[index];
                    if (imported == null) continue;
                    (string color, float metal, float polish, float weave) = imported.name switch
                    {
                        "Ford Teal Cloth" => ("286B64", 0f, 0.19f, 0.92f),
                        "Ford Dark Teal" => ("234747", 0f, 0.23f, 0.62f),
                        "Ford Roman Red" => ("A03729", 0f, 0.18f, 0.88f),
                        "Ford Roman Shield Red" => ("8E281C", 0f, 0.34f, 0.17f),
                        "Ford Worn Iron" => ("727879", 0.52f, 0.42f, 0f),
                        "Ford Polished Iron" => ("A9B3BC", 0.62f, 0.58f, 0f),
                        "Ford Weathered Bronze" => ("B37C3C", 0.52f, 0.43f, 0f),
                        "Ford Gold Trim" => ("E6AD43", 0.46f, 0.53f, 0f),
                        "Ford Lamellar Brass" => ("987447", 0.46f, 0.40f, 0f),
                        "Ford Brocade" => ("DFAE53", 0.08f, 0.22f, 0.73f),
                        "Ford Brown Leather" => ("644327", 0f, 0.24f, 0.26f),
                        "Ford Leather and Ash" => ("8C623A", 0f, 0.26f, 0.14f),
                        "Ford Dark Hide" => ("4E3B2E", 0f, 0.29f, 0.16f),
                        "Ford Linen" => ("BAA887", 0f, 0.16f, 0.65f),
                        "Ford Warm Skin" => ("B7784F", 0f, 0.31f, 0f),
                        "Ford Fitted Face" => ("C18C67", 0f, 0.31f, 0f),
                        "Ford Eye Ivory" => ("D8CBB7", 0f, 0.53f, 0f),
                        "Ford Brown Iris" => ("4B3224", 0f, 0.48f, 0f),
                        "Ford Dark Hair" => ("3B2C25", 0f, 0.20f, 0.46f),
                        _ => (null, 0f, 0f, 0f)
                    };
                    if (color == null) continue;
                    Material applied = Material(imported.name.Replace(' ', '_'), "AgeOfConflicts/FordUniform");
                    applied.SetColor("_Color", Hex(color));
                    applied.SetFloat("_Metallic", metal);
                    applied.SetFloat("_Smoothness", polish);
                    applied.SetFloat("_Weave", weave);
                    applied.SetFloat("_VertexTint", imported.name == "Ford Fitted Face" ? 1f : 0f);
                    materials[index] = applied;
                }
                surface.sharedMaterials = materials;
            }
        }

        internal static void PrepareSoldierMotion(GameObject unit)
        {
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(unit);
            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            AnimationClip FindClip(string name) => clips.FirstOrDefault(clip =>
                clip.name == name || clip.name.EndsWith("|" + name, StringComparison.Ordinal)
                || clip.name.EndsWith(" " + name, StringComparison.Ordinal));

            AnimationClip ready = FindClip("Ready");
            if (ready == null) return;
            AnimationClip walk = FindClip("Walk");
            AnimationClip wade = FindClip("Wade");
            AnimationClip left = FindClip("TurnLeft");
            AnimationClip right = FindClip("TurnRight");
            AnimationClip stop = FindClip("Stop");
            if (walk == null || wade == null || left == null || right == null || stop == null)
                throw new InvalidOperationException("The Blender motion export is incomplete: " + path);

            if (!unit.TryGetComponent(out Animator animator))
            {
                animator = unit.AddComponent<Animator>();
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            }
            animator.applyRootMotion = false;
            bool carriesSpear = Path.GetFileNameWithoutExtension(path)
                .IndexOf("Sasanian", StringComparison.OrdinalIgnoreCase) >= 0;
            unit.AddComponent<FordSoldierMotion>().Configure(ready, walk, wade, left, right, stop, carriesSpear);
        }

        internal static GameObject Model(string name)
        {
            string path = ArtFolder + "/Models/" + name + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new FileNotFoundException("Export the Blender prop before building the battlefield.", path);
            bool readable = name == "FordRocks" || name == "FordScanBoulders";
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None ||
                importer.importTangents != ModelImporterTangents.CalculateMikk || importer.isReadable != readable)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                importer.isReadable = readable;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        internal static Mesh SaveMesh(Mesh mesh)
        {
            string path = EnvironmentFolder + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }

        internal static Color Hex(string value)
        {
            if (!ColorUtility.TryParseHtmlString("#" + value, out Color color))
                throw new ArgumentException("Invalid art color " + value);
            return color;
        }

        private static Material Material(string name, string shaderName)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Missing shader " + shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader) material.shader = shader;
            material.enableInstancing = shaderName != "Sprites/Default";
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Surface(string name, string source, Color tint, float wetness, float normal, Vector2 scale)
        {
            Material material = Material(name, "AgeOfConflicts/FordProp");
            material.SetTexture("_MainTex", Texture(source, "Color"));
            material.SetTexture("_BumpMap", Texture(source, "Normal"));
            material.SetTexture("_ArmMap", Texture(source, "Mask"));
            material.SetTextureScale("_MainTex", scale);
            material.SetColor("_Color", tint);
            material.SetFloat("_Wetness", wetness);
            material.SetFloat("_BumpScale", normal);
            material.SetFloat("_Bleach", 0f);
            material.SetFloat("_AlbedoBoost", 1f);
            return material;
        }

        private static void SetLayer(Material material, string prefix, string asset)
        {
            material.SetTexture("_" + prefix + "Color", Texture(asset, "Color"));
            material.SetTexture("_" + prefix + "Normal", Texture(asset, "Normal"));
            material.SetTexture("_" + prefix + "Mask", Texture(asset, "Mask"));
        }

        private static Texture2D Texture(string asset, string map)
        {
            bool normal = map == "Normal";
            string path = ArtFolder + "/Textures/" + asset + "_" + map + (normal ? ".png" : ".jpg");
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (normal && importer == null)
            {
                path = Path.ChangeExtension(path, ".jpg");
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null) throw new FileNotFoundException("Missing terrain source texture.", path);
            bool srgb = map == "Color";
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type || importer.sRGBTexture != srgb || importer.anisoLevel != 6
                || importer.filterMode != FilterMode.Trilinear)
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.anisoLevel = 6;
                importer.filterMode = FilterMode.Trilinear;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
