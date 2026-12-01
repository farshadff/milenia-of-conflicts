using System;
using UnityEngine;

namespace AgeOfConflicts
{
    public sealed class DesertRtsInput : MonoBehaviour
    {
        public Camera sceneCamera;
        private DesertSoldier selectedSoldier;

        private void Awake()
        {
            if (sceneCamera == null) sceneCamera = Camera.main;
        }

        private void Update()
        {
            if (sceneCamera == null) return;

            if (Input.GetMouseButtonDown(0)) SelectUnderPointer();
            if (Input.GetMouseButtonDown(1) && selectedSoldier != null) IssueMoveOrder();
        }

        private void SelectUnderPointer()
        {
            Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 1000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            DesertSoldier found = null;
            foreach (RaycastHit hit in hits)
            {
                found = hit.collider.GetComponentInParent<DesertSoldier>();
                if (found != null) break;
            }

            if (selectedSoldier != null) selectedSoldier.SetSelected(false);
            selectedSoldier = found;
            if (selectedSoldier != null) selectedSoldier.SetSelected(true);
        }

        private void IssueMoveOrder()
        {
            Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
            RiverBattlefield river = RiverBattlefield.Active;
            if (river != null && river.TryHitGround(ray, out RaycastHit groundHit))
            {
                selectedSoldier.MoveTo(groundHit.point);
                return;
            }

            var desertPlane = new Plane(Vector3.up, Vector3.zero);
            if (desertPlane.Raycast(ray, out float distance))
                selectedSoldier.MoveTo(ray.GetPoint(distance));
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(16f, 16f, 424f, 94f), GUIContent.none);
            string selected = selectedSoldier == null ? "Selected: none" : "Selected: " + selectedSoldier.unitName;
            GUI.Label(new Rect(30f, 24f, 400f, 78f),
                "RIVER FORD  |  SASANIAN vs ROMAN\n" + selected +
                "\nLeft click: select   Right click: move   WASD / arrows: pan   Wheel: zoom");
        }
    }
}
