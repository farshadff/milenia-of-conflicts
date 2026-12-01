using UnityEngine;

namespace AgeOfConflicts
{
    [DisallowMultipleComponent]
    public sealed class CharacterWorkshopIdle : MonoBehaviour
    {
        [Min(0.5f)] public float period = 5.8f;
        [Min(0f)] public float bobHeight = 0.025f;
        [Min(0f)] public float yawAmount = 0.6f;
        public float phase;

        private Vector3 startPosition;
        private Quaternion startRotation;
        private FordSoldierMotion motion;

        private void Start()
        {
            startPosition = transform.localPosition;
            startRotation = transform.localRotation;
            motion = GetComponent<FordSoldierMotion>();
        }

        private void Update()
        {
            float cycle = Time.time * (2f * Mathf.PI / Mathf.Max(0.5f, period)) + phase;
            if (motion != null && motion.IsReady)
            {
                motion.Advance(0f, 0f, cycle / (2f * Mathf.PI), 0f, Time.deltaTime, null);
                return;
            }
            float lift = 0.5f + 0.5f * Mathf.Sin(cycle);
            transform.localPosition = startPosition + Vector3.up * (bobHeight * lift);
            transform.localRotation = startRotation * Quaternion.Euler(0f, Mathf.Sin(cycle * 0.5f) * yawAmount, 0f);
        }
    }
}
