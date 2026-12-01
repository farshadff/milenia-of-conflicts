using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AgeOfConflicts
{
    public static class DesertBattlefieldBuilder
    {
        internal const string ScenePath = "Assets/AgeOfConflicts/Scenes/DesertBattlefield.unity";
        private const string SoldierExports = "Assets/AgeOfConflicts/Characters/Exports/";
        private const string WorkshopPath = "Assets/AgeOfConflicts/Scenes/CharacterWorkshop.unity";

        [MenuItem("Age of Conflicts/Build Desert Battlefield")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before rebuilding DesertBattlefield.");

            Directory.CreateDirectory(FordArtAssets.EnvironmentFolder);
            AssetDatabase.Refresh();
            GameObject sasanian = SoldierModel("FordSasanian", "SasanianSpearman");
            GameObject roman = SoldierModel("FordRoman", "RomanHeavySwordsman");
            Material ground = FordArtAssets.Ground();
            Material water = FordArtAssets.Water();
            Material ring = FordArtAssets.Ring();

            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                PlayerSettings.colorSpace = ColorSpace.Linear;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "DesertBattlefield";
            Transform environment = new GameObject("River_Environment").transform;

            GameObject terrain = AddSurface(environment, "Carved_Riverbed", FordArtAssets.SaveMesh(FordLandscape.TerrainMesh()), ground);
            MeshCollider terrainCollider = terrain.AddComponent<MeshCollider>();
            terrainCollider.sharedMesh = terrain.GetComponent<MeshFilter>().sharedMesh;

            GameObject surface = AddSurface(environment, "River_Water_Surface", FordArtAssets.SaveMesh(FordLandscape.WaterMesh()), water);
            MeshRenderer waterRenderer = surface.GetComponent<MeshRenderer>();
            waterRenderer.shadowCastingMode = ShadowCastingMode.Off;
            waterRenderer.receiveShadows = false;

            var river = environment.gameObject.AddComponent<RiverBattlefield>();
            river.terrainCollider = terrainCollider;
            river.waterSurfaceElevation = FordLandscape.WaterElevation;
            river.sceneryObstacles = FordDressing.Build(environment, water);
            var footstepRoot = new GameObject("Footsteps");
            footstepRoot.transform.SetParent(environment, false);
            river.footsteps = footstepRoot.AddComponent<FordStepEffects>();
            footstepRoot.GetComponent<MeshRenderer>().sharedMaterial = FordArtAssets.Footsteps();
            BuildFordFootprint(environment);

            BuildLighting();
            Camera camera = BuildCamera();
            var controls = new GameObject("RTS_Controls").AddComponent<DesertRtsInput>();
            controls.sceneCamera = camera;

            Transform near = new GameObject("Sasanian_Force").transform;
            Transform far = new GameObject("Roman_Force").transform;
            Color teal = new Color(0.10f, 0.85f, 0.72f);
            Color red = new Color(1f, 0.48f, 0.28f);
            AddSoldier(sasanian, near, "Ardashir", 1.15f, -14.06f, 41f, 1.14f, ring, teal, 0.2f, 5.4f, -1.02f);
            AddSoldier(sasanian, near, "Mihrak", 4.41f, -14.05f, 43f, 1.14f, ring, teal, 2.4f, 6.3f, -0.34f);
            AddSoldier(roman, far, "Marcellus", 1.61f, 8.82f, 149f, 1.08f, ring, red, 1.2f, 5.9f, 0.34f);
            AddSoldier(roman, far, "Cassian", 3.59f, 9.70f, 156f, 1.08f, ring, red, 3.7f, 6.8f, 1.02f);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save " + ScenePath);
            if (EditorBuildSettings.scenes.Length == 0)
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(ScenePath, true),
                    new EditorBuildSettingsScene(WorkshopPath, true)
                };
            AssetDatabase.SaveAssets();
            Debug.Log("Built the River Ford art scene at " + ScenePath);
        }

        private static GameObject AddSurface(Transform parent, string name, Mesh mesh, Material material)
        {
            var surface = new GameObject(name);
            surface.transform.SetParent(parent, false);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = material;
            surface.isStatic = true;
            return surface;
        }

        private static void BuildFordFootprint(Transform parent)
        {
            var ford = new GameObject("Ford_Footprint_4.8m");
            ford.transform.SetParent(parent, false);
            ford.transform.position = new Vector3(0f, FordLandscape.WaterElevation, 0f);
            BoxCollider trigger = ford.AddComponent<BoxCollider>();
            trigger.size = new Vector3(4.8f, 2f, 16f);
            trigger.isTrigger = true;
        }

        private static void BuildLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = FordArtAssets.Hex("9EAEBF");
            RenderSettings.ambientEquatorColor = FordArtAssets.Hex("86795D");
            RenderSettings.ambientGroundColor = FordArtAssets.Hex("514334");
            RenderSettings.ambientIntensity = 0.87f;
            RenderSettings.reflectionIntensity = 0.86f;

            Light sun = new GameObject("Late_Afternoon_Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.32f;
            sun.color = FordArtAssets.Hex("FFE1BB");
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.95f;
            sun.shadowBias = 0.036f;
            sun.shadowNormalBias = 0.21f;
            sun.shadowResolution = LightShadowResolution.VeryHigh;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(-0.35f, -0.48f, -0.80f), Vector3.up);
            RenderSettings.sun = sun;

            Light fill = new GameObject("Sky_Fill_on_Shaded_Faces").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = FordArtAssets.Hex("E9F1FD");
            fill.intensity = 0.31f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.LookRotation(new Vector3(-0.64f, -0.22f, 0.59f), Vector3.up);
        }

        private static Camera BuildCamera()
        {
            var cameraObject = new GameObject("Strategy_Camera");
            cameraObject.tag = "MainCamera";
            Vector3 openingFocus = new Vector3(0f, 0.04f, 0f);
            Vector3 openingDirection = new Vector3(26f, 12.9f, -20f) - openingFocus;
            // Orthographic framing stays fixed as the camera moves back from the near edge of the map.
            cameraObject.transform.position = openingFocus + openingDirection * 1.49f;
            cameraObject.transform.LookAt(openingFocus);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.25f;
            camera.nearClipPlane = 0.12f;
            camera.farClipPlane = 145f;
            camera.depthTextureMode = DepthTextureMode.Depth;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FordArtAssets.Hex("867453");
            camera.allowHDR = false;
            camera.allowMSAA = true;
            cameraObject.AddComponent<FordWaterColor>();

            DesertRtsCamera controls = cameraObject.AddComponent<DesertRtsCamera>();
            controls.mapLimit = 25f;
            controls.minZoom = 4.3f;
            controls.maxZoom = 16f;
            controls.zoomSpeed = 1.1f;
            controls.panSpeed = 16f;
            controls.minimumOpeningWidth = 29.8f;
            return camera;
        }

        private static GameObject SoldierModel(string model, string fallback)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SoldierExports + model + ".fbx")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>(SoldierExports + fallback + ".fbx");
            if (prefab == null) throw new FileNotFoundException("Missing Blender soldier model " + model);
            return prefab;
        }

        private static void AddSoldier(GameObject model, Transform force, string name, float x, float z,
            float yaw, float scale, Material ring, Color factionColor, float phase, float period, float fordLane)
        {
            GameObject unit = PrefabUtility.InstantiatePrefab(model, SceneManager.GetActiveScene()) as GameObject;
            if (unit == null) throw new InvalidOperationException("Could not instantiate " + model.name);
            unit.name = name;
            unit.transform.SetParent(force, false);
            unit.transform.SetPositionAndRotation(new Vector3(x, FordLandscape.Height(x, z), z), Quaternion.Euler(0f, yaw, 0f));
            unit.transform.localScale = Vector3.one * scale;
            FordArtAssets.PrepareUniform(unit);
            FordArtAssets.PrepareSoldierMotion(unit);
            DesertSoldier soldier = unit.AddComponent<DesertSoldier>();
            soldier.fordLane = fordLane;
            if (unit.GetComponentInChildren<SkinnedMeshRenderer>() != null) soldier.modelForwardOffset = 0f;
            soldier.Configure(name, ring, factionColor, phase, period);
        }
    }
}
