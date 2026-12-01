using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AgeOfConflicts
{
    public static class RiverPreviewCapture
    {
        private const int Width = 1961;
        private const int Height = 802;

        public static void BuildAndCapture()
        {
            DesertBattlefieldBuilder.Build();
            Capture();
            CharacterWorkshopBuilder.Build();
            Render(Camera.main, "river-ford-workshop.jpg", 1400, 900);
        }

        [MenuItem("Age of Conflicts/Capture River Ford Comparison")]
        public static void Capture()
        {
            if (Application.isBatchMode)
                EditorSceneManager.OpenScene(DesertBattlefieldBuilder.ScenePath, OpenSceneMode.Single);
            if (SceneManager.GetActiveScene().path != DesertBattlefieldBuilder.ScenePath)
                throw new InvalidOperationException("Open DesertBattlefield before capturing a comparison.");

            Camera camera = Camera.main;
            if (camera == null) throw new InvalidOperationException("DesertBattlefield does not have a main camera.");
            string output = Render(camera, "river-ford-unity.jpg", Width, Height);

            foreach (DesertSoldier unit in Object.FindObjectsByType<DesertSoldier>(FindObjectsSortMode.None))
            {
                var meshBounds = new Bounds(unit.transform.position, Vector3.zero);
                foreach (Renderer renderer in unit.GetComponentsInChildren<Renderer>())
                    meshBounds.Encapsulate(renderer.bounds);
                Debug.Log(unit.name + " visual height: " + meshBounds.size.y.ToString("0.00") + " m");
            }
            Debug.Log("Captured River Ford comparison at " + output);
        }

        private static string Render(Camera camera, string fileName, int width, int height)
        {
            if (camera == null) throw new InvalidOperationException("A capture requires a camera tagged MainCamera.");
            string workspace = Directory.GetParent(Application.dataPath).Parent.FullName;
            string output = Path.Combine(workspace, "docs", "art-review", fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            var target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var supersampled = new RenderTexture(width * 2, height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { filterMode = FilterMode.Bilinear };
            var image = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            RenderTexture oldActive = RenderTexture.active;
            RenderTexture oldTarget = camera.targetTexture;
            float oldAspect = camera.aspect;
            try
            {
                camera.targetTexture = supersampled;
                camera.aspect = width / (float)height;
                camera.Render();
                Graphics.Blit(supersampled, target);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(output, image.EncodeToJPG(95));
            }
            finally
            {
                camera.targetTexture = oldTarget;
                camera.aspect = oldAspect;
                RenderTexture.active = oldActive;
                Object.DestroyImmediate(image);
                supersampled.Release();
                Object.DestroyImmediate(supersampled);
                target.Release();
                Object.DestroyImmediate(target);
            }

            return output;
        }
    }
}
