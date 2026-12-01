using UnityEngine;
using UnityEngine.Rendering;

namespace AgeOfConflicts
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class FordWaterColor : MonoBehaviour
    {
        private static readonly int ColorTarget = Shader.PropertyToID("_FordOpaqueColor");
        private static readonly int ColorAvailable = Shader.PropertyToID("_FordOpaqueColorAvailable");

        private Camera targetCamera;
        private CommandBuffer copyOpaque;
        private CommandBuffer releaseOpaque;

        private void OnEnable()
        {
            if (GraphicsSettings.currentRenderPipeline != null) return;

            targetCamera = GetComponent<Camera>();
            copyOpaque = new CommandBuffer { name = "River refraction background" };
            copyOpaque.GetTemporaryRT(ColorTarget, -1, -1, 0, FilterMode.Bilinear, RenderTextureFormat.Default);
            copyOpaque.Blit(BuiltinRenderTextureType.CameraTarget, ColorTarget);
            copyOpaque.SetGlobalFloat(ColorAvailable, 1f);
            targetCamera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, copyOpaque);

            releaseOpaque = new CommandBuffer { name = "Release river background" };
            releaseOpaque.SetGlobalFloat(ColorAvailable, 0f);
            releaseOpaque.ReleaseTemporaryRT(ColorTarget);
            targetCamera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, releaseOpaque);
        }

        private void OnDisable()
        {
            if (targetCamera != null)
            {
                if (copyOpaque != null) targetCamera.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha, copyOpaque);
                if (releaseOpaque != null) targetCamera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, releaseOpaque);
            }
            copyOpaque?.Release();
            releaseOpaque?.Release();
            copyOpaque = null;
            releaseOpaque = null;
            targetCamera = null;
        }
    }
}
