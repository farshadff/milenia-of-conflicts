using UnityEngine;

namespace AgeOfConflicts
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class DesertRtsCamera : MonoBehaviour
    {
        private static readonly int CloseupDetailId = Shader.PropertyToID("_FordCloseupDetail");

        public float panSpeed = 24f;
        public float edgePanPixels = 18f;
        public float zoomSpeed = 5f;
        public float minZoom = 18f;
        public float maxZoom = 43f;
        public float mapLimit = 45f;
        public float minimumOpeningWidth;
        [Min(0f)] public float detailStartZoom = 6.2f;
        [Min(0f)] public float detailFullZoom = 4.3f;

        private Camera targetCamera;
        private Vector3 groundFocusOffset;
        private float lastDetailBlend = -1f;

        private void Awake()
        {
            targetCamera = GetComponent<Camera>();
            Vector3 forward = transform.forward;
            if (forward.y < -0.001f)
                groundFocusOffset = Vector3.ProjectOnPlane(forward * (-transform.position.y / forward.y), Vector3.up);
            if (minimumOpeningWidth > 0f)
                targetCamera.orthographicSize = Mathf.Clamp(
                    Mathf.Max(targetCamera.orthographicSize, minimumOpeningWidth / (2f * targetCamera.aspect)), minZoom, maxZoom);
            UpdateCloseupDetail();
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(CloseupDetailId, 0f);
            lastDetailBlend = -1f;
        }

        private void Update()
        {
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

            Vector3 cursor = Input.mousePosition;
            if (cursor.x >= 0f && cursor.y >= 0f && cursor.x < Screen.width && cursor.y < Screen.height)
            {
                if (cursor.x <= edgePanPixels) input.x -= 1f;
                else if (cursor.x >= Screen.width - edgePanPixels) input.x += 1f;
                if (cursor.y <= edgePanPixels) input.y -= 1f;
                else if (cursor.y >= Screen.height - edgePanPixels) input.y += 1f;
            }

            if (input.sqrMagnitude > 1f) input.Normalize();
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            float scale = panSpeed * Mathf.Max(0.75f, targetCamera.orthographicSize / 32f) * Time.deltaTime;
            Vector3 movement = (right * input.x + forward * input.y) * scale;
            Vector3 focus = transform.position + movement + groundFocusOffset;
            focus.x = Mathf.Clamp(focus.x, -mapLimit, mapLimit);
            focus.z = Mathf.Clamp(focus.z, -mapLimit, mapLimit);
            transform.position = focus - groundFocusOffset;

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
                targetCamera.orthographicSize = Mathf.Clamp(targetCamera.orthographicSize - scroll * zoomSpeed, minZoom, maxZoom);

            UpdateCloseupDetail();
        }

        private void UpdateCloseupDetail()
        {
            float zoomRange = Mathf.Abs(detailStartZoom - detailFullZoom);
            float blend = zoomRange > 0.001f
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(detailStartZoom, detailFullZoom, targetCamera.orthographicSize))
                : targetCamera.orthographicSize <= detailFullZoom ? 1f : 0f;

            if (Mathf.Abs(blend - lastDetailBlend) < 0.005f) return;
            Shader.SetGlobalFloat(CloseupDetailId, blend);
            lastDetailBlend = blend;
        }
    }
}
