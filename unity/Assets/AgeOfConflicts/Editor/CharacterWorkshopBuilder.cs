using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AgeOfConflicts
{
    public static class CharacterWorkshopBuilder
    {
        private const string ScenePath = "Assets/AgeOfConflicts/Scenes/CharacterWorkshop.unity";
        private const string MaterialFolder = "Assets/AgeOfConflicts/Materials";
        private const string SasanianFbxPath = "Assets/AgeOfConflicts/Characters/Exports/FordSasanian.fbx";
        private const string RomanFbxPath = "Assets/AgeOfConflicts/Characters/Exports/FordRoman.fbx";

        [MenuItem("Age of Conflicts/Build Character Workshop")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();

            var teal = MaterialAsset("Sasanian_Teal", new Color(0.035f, 0.28f, 0.25f));
            var tealDark = MaterialAsset("Sasanian_Cloak", new Color(0.025f, 0.15f, 0.15f));
            var red = MaterialAsset("Roman_Oxblood", new Color(0.34f, 0.055f, 0.045f));
            var redDark = MaterialAsset("Roman_Cloak", new Color(0.19f, 0.035f, 0.033f));
            var steel = MaterialAsset("Dark_Steel", new Color(0.20f, 0.24f, 0.26f), 0.55f);
            var bronze = MaterialAsset("Aged_Bronze", new Color(0.63f, 0.36f, 0.11f), 0.62f);
            var gold = MaterialAsset("Trim_Brass", new Color(0.86f, 0.62f, 0.24f), 0.72f);
            var leather = MaterialAsset("Leather", new Color(0.22f, 0.13f, 0.085f));
            var linen = MaterialAsset("Linen", new Color(0.67f, 0.59f, 0.43f));
            var skin = MaterialAsset("Warm_Skin", new Color(0.55f, 0.34f, 0.23f));
            var sand = MaterialAsset("Sandstone", new Color(0.48f, 0.34f, 0.20f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Character Workshop";

            BuildEnvironment(sand);
            if (!AddImportedCharacter(SasanianFbxPath, "Ardashir_From_Blender", -1.45f, 0f, 5.8f))
                BuildSasanian("Ardashir_Blockout", -1.45f, teal, tealDark, steel, bronze, gold, leather, linen, skin, 0f, 5.8f);
            if (!AddImportedCharacter(RomanFbxPath, "Marcellus_From_Blender", 1.45f, 2.1f, 6.2f))
                BuildRoman("Marcellus_Blockout", 1.45f, red, redDark, steel, bronze, gold, leather, linen, skin, 2.1f, 6.2f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Character workshop scene created at " + ScenePath);
        }

        private static bool AddImportedCharacter(string assetPath, string instanceName, float x, float phase, float period)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (model == null) return false;

            var instance = PrefabUtility.InstantiatePrefab(model, SceneManager.GetActiveScene()) as GameObject;
            if (instance == null) return false;
            instance.name = instanceName;
            instance.transform.position = new Vector3(x, 0f, 0f);
            instance.transform.rotation = Quaternion.Euler(0f, x < 0f ? 167f : 189f, 0f);
            instance.transform.localScale = Vector3.one;
            FordArtAssets.PrepareUniform(instance);
            FordArtAssets.PrepareSoldierMotion(instance);
            var idle = instance.AddComponent<CharacterWorkshopIdle>();
            idle.phase = phase;
            idle.period = period;
            return true;
        }

        private static Material MaterialAsset(string name, Color color, float metallic = 0f)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.name = name;
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", metallic > 0f ? 0.52f : 0.28f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildEnvironment(Material groundMaterial)
        {
            var ground = Part(PrimitiveType.Cube, "Sandstone_Display_Plinth", null, new Vector3(0f, -0.12f, 0f), new Vector3(8.5f, 0.2f, 3f), groundMaterial);
            ground.isStatic = true;

            var lightObject = new GameObject("Warm_Key_Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.83f, 0.63f);
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.LookRotation(new Vector3(0.55f, -0.85f, 0.50f), Vector3.up);
            RenderSettings.ambientLight = FordArtAssets.Hex("8B9AAD");

            var cameraObject = new GameObject("Workshop_Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.55f;
            camera.backgroundColor = new Color(0.10f, 0.12f, 0.10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 2.45f, -8.4f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.15f, 0f));

            AddLabel("SASANIAN · ARDASHIR", new Vector3(-1.45f, 2.55f, -0.15f), cameraObject.transform.rotation);
            AddLabel("ROMAN · MARCELLUS", new Vector3(1.45f, 2.55f, -0.15f), cameraObject.transform.rotation);
        }

        private static void BuildSasanian(string name, float x, Material cloth, Material cloak, Material armor, Material shield, Material brass, Material leather, Material linen, Material skin, float phase, float period)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, 0f, 0f);
            var idle = root.AddComponent<CharacterWorkshopIdle>();
            idle.phase = phase;
            idle.period = period;

            Part(PrimitiveType.Capsule, "Left_Leg", root.transform, new Vector3(-0.17f, 0.40f, 0f), new Vector3(0.17f, 0.40f, 0.17f), linen);
            Part(PrimitiveType.Capsule, "Right_Leg", root.transform, new Vector3(0.17f, 0.40f, 0f), new Vector3(0.17f, 0.40f, 0.17f), linen);
            Part(PrimitiveType.Cube, "Rear_Mantle", root.transform, new Vector3(0f, 1.06f, 0.12f), new Vector3(0.72f, 1.02f, 0.14f), cloak);
            Part(PrimitiveType.Cube, "Teal_Tunic", root.transform, new Vector3(0f, 0.91f, 0.01f), new Vector3(0.59f, 0.66f, 0.31f), cloth);
            Part(PrimitiveType.Cube, "Lamellar_Cuirass", root.transform, new Vector3(0f, 1.30f, -0.17f), new Vector3(0.59f, 0.67f, 0.20f), armor);
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 5; col++)
                Part(PrimitiveType.Cube, "Lamella_" + row + "_" + col, root.transform,
                    new Vector3(-0.22f + col * 0.11f, 1.08f + row * 0.12f, -0.285f),
                    new Vector3(0.095f, 0.078f, 0.026f), row % 2 == 0 ? shield : armor);

            Part(PrimitiveType.Cube, "Gold_Waist_Band", root.transform, new Vector3(0f, 0.95f, -0.19f), new Vector3(0.59f, 0.055f, 0.04f), brass);
            Part(PrimitiveType.Capsule, "Left_Arm", root.transform, new Vector3(-0.39f, 1.18f, -0.03f), new Vector3(0.12f, 0.34f, 0.12f), cloth);
            Part(PrimitiveType.Capsule, "Right_Arm", root.transform, new Vector3(0.39f, 1.18f, -0.03f), new Vector3(0.12f, 0.34f, 0.12f), cloth);
            Part(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.77f, 0f), new Vector3(0.24f, 0.29f, 0.23f), skin);
            Part(PrimitiveType.Sphere, "Bronze_Helmet", root.transform, new Vector3(0f, 1.96f, 0f), new Vector3(0.27f, 0.20f, 0.25f), brass);
            Part(PrimitiveType.Cube, "Helmet_Brow", root.transform, new Vector3(0f, 1.83f, -0.22f), new Vector3(0.46f, 0.055f, 0.04f), shield);
            Part(PrimitiveType.Sphere, "Teal_Crest", root.transform, new Vector3(0f, 2.18f, 0.035f), new Vector3(0.14f, 0.30f, 0.12f), cloth);

            Part(PrimitiveType.Cylinder, "Shield_Bronze_Rim", root.transform, new Vector3(-0.52f, 0.97f, -0.24f), new Vector3(0.39f, 0.075f, 0.50f), brass, new Vector3(90f, 0f, 0f));
            Part(PrimitiveType.Cylinder, "Round_Teal_Shield", root.transform, new Vector3(-0.52f, 0.97f, -0.285f), new Vector3(0.34f, 0.06f, 0.45f), cloth, new Vector3(90f, 0f, 0f));
            Part(PrimitiveType.Sphere, "Shield_Boss", root.transform, new Vector3(-0.52f, 0.97f, -0.345f), new Vector3(0.12f, 0.12f, 0.045f), brass);
            Part(PrimitiveType.Cylinder, "Spear_Shaft", root.transform, new Vector3(0.54f, 1.08f, -0.25f), new Vector3(0.035f, 1.08f, 0.035f), leather);
            Part(PrimitiveType.Sphere, "Spear_Point", root.transform, new Vector3(0.54f, 2.18f, -0.25f), new Vector3(0.065f, 0.13f, 0.05f), shield);
        }

        private static void BuildRoman(string name, float x, Material cloth, Material cloak, Material armor, Material leatherShield, Material brass, Material leather, Material linen, Material skin, float phase, float period)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, 0f, 0f);
            var idle = root.AddComponent<CharacterWorkshopIdle>();
            idle.phase = phase;
            idle.period = period;

            Part(PrimitiveType.Capsule, "Left_Leg", root.transform, new Vector3(-0.17f, 0.40f, 0f), new Vector3(0.17f, 0.40f, 0.17f), leather);
            Part(PrimitiveType.Capsule, "Right_Leg", root.transform, new Vector3(0.17f, 0.40f, 0f), new Vector3(0.17f, 0.40f, 0.17f), leather);
            Part(PrimitiveType.Cube, "Oxblood_Cloak", root.transform, new Vector3(0f, 1.02f, 0.12f), new Vector3(0.75f, 1.00f, 0.14f), cloak);
            Part(PrimitiveType.Cube, "Red_Tunic", root.transform, new Vector3(0f, 0.92f, 0.01f), new Vector3(0.61f, 0.67f, 0.31f), cloth);
            Part(PrimitiveType.Cube, "Steel_Cuirass", root.transform, new Vector3(0f, 1.30f, -0.17f), new Vector3(0.62f, 0.69f, 0.20f), armor);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
                Part(PrimitiveType.Cube, "Armor_Plate_" + row + "_" + col, root.transform,
                    new Vector3(-0.19f + col * 0.125f, 1.14f + row * 0.13f, -0.285f),
                    new Vector3(0.11f, 0.105f, 0.025f), row == 1 ? brass : armor);

            Part(PrimitiveType.Capsule, "Left_Arm", root.transform, new Vector3(-0.40f, 1.17f, -0.02f), new Vector3(0.13f, 0.35f, 0.13f), armor);
            Part(PrimitiveType.Capsule, "Right_Arm", root.transform, new Vector3(0.40f, 1.17f, -0.02f), new Vector3(0.13f, 0.35f, 0.13f), armor);
            Part(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.77f, 0f), new Vector3(0.24f, 0.29f, 0.23f), skin);
            Part(PrimitiveType.Sphere, "Steel_Helmet", root.transform, new Vector3(0f, 1.97f, 0f), new Vector3(0.27f, 0.21f, 0.25f), armor);
            Part(PrimitiveType.Cube, "Brass_Helmet_Band", root.transform, new Vector3(0f, 1.86f, -0.22f), new Vector3(0.46f, 0.055f, 0.04f), brass);
            Part(PrimitiveType.Cube, "Leather_Belt", root.transform, new Vector3(0f, 0.96f, -0.20f), new Vector3(0.62f, 0.065f, 0.035f), leather);

            Part(PrimitiveType.Cylinder, "Oval_Shield_Brass_Rim", root.transform, new Vector3(0.53f, 1.00f, -0.24f), new Vector3(0.34f, 0.075f, 0.55f), brass, new Vector3(90f, 0f, 0f));
            Part(PrimitiveType.Cylinder, "Oxblood_Oval_Shield", root.transform, new Vector3(0.53f, 1.00f, -0.285f), new Vector3(0.29f, 0.06f, 0.50f), cloth, new Vector3(90f, 0f, 0f));
            Part(PrimitiveType.Sphere, "Shield_Boss", root.transform, new Vector3(0.53f, 1.00f, -0.345f), new Vector3(0.13f, 0.13f, 0.05f), brass);
            Part(PrimitiveType.Cube, "Spatha_Blade", root.transform, new Vector3(-0.40f, 0.70f, -0.27f), new Vector3(0.065f, 0.70f, 0.035f), armor, new Vector3(0f, 0f, -4f));
            Part(PrimitiveType.Cube, "Spatha_Grip", root.transform, new Vector3(-0.35f, 0.36f, -0.27f), new Vector3(0.11f, 0.12f, 0.07f), leather);
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 rotation = default)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            var collider = part.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            if (parent != null) part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localEulerAngles = rotation;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return part;
        }

        private static void AddLabel(string label, Vector3 position, Quaternion cameraRotation)
        {
            var labelObject = new GameObject(label.Replace(' ', '_'));
            labelObject.transform.position = position;
            labelObject.transform.rotation = cameraRotation;
            var text = labelObject.AddComponent<TextMesh>();
            text.text = label;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = 0.022f;
            text.fontSize = 64;
            text.color = new Color(0.95f, 0.83f, 0.61f);
        }
    }
}
