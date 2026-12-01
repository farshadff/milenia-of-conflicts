using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AgeOfConflicts
{
    [DisallowMultipleComponent]
    public sealed class DesertSoldier : MonoBehaviour
    {
        public string unitName;
        public float moveSpeed = 1.6f;
        public float idlePeriod = 5.8f;
        public float idlePhase;
        public float modelForwardOffset = 180f;
        public float fordLane;

        private LineRenderer selectionRing;
        private Vector2 selectionRingCenter;
        private readonly List<Vector3> moveWaypoints = new List<Vector3>();
        private readonly List<Vector3> requestedWaypoints = new List<Vector3>();
        private int waypointIndex;
        private bool isMoving;
        private bool isSelected;
        private Quaternion movementRotation;
        private FordSoldierPose pose;
        private FordSoldierMotion motion;

        private void Awake()
        {
            movementRotation = transform.rotation;
            selectionRing = GetComponentInChildren<LineRenderer>();
            if (selectionRing != null) selectionRing.useWorldSpace = true;
            pose = FordSoldierPose.From(transform);
            motion = GetComponent<FordSoldierMotion>();
        }

        public void Configure(string label, Material ringMaterial, Color factionColor, float phase, float period)
        {
            unitName = label;
            idlePhase = phase;
            idlePeriod = period;

            var capsule = GetComponent<CapsuleCollider>();
            if (capsule == null) capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.center = new Vector3(0f, 0.95f, 0f);
            capsule.height = 2.1f;
            capsule.radius = 0.42f;

            var ringObject = new GameObject("Selection_Ring");
            ringObject.transform.SetParent(transform, false);
            ringObject.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            selectionRing = ringObject.AddComponent<LineRenderer>();
            selectionRing.useWorldSpace = false;
            selectionRing.loop = true;
            selectionRing.positionCount = 64;
            selectionRing.widthMultiplier = 0.043f;
            selectionRing.numCapVertices = 2;
            selectionRing.numCornerVertices = 2;
            selectionRing.sharedMaterial = ringMaterial;
            selectionRing.startColor = factionColor;
            selectionRing.endColor = factionColor;
            selectionRing.shadowCastingMode = ShadowCastingMode.Off;
            selectionRing.receiveShadows = false;
            selectionRing.enabled = false;

            for (int i = 0; i < selectionRing.positionCount; i++)
            {
                float angle = (Mathf.PI * 2f * i) / selectionRing.positionCount;
                selectionRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * 0.78f, 0f, Mathf.Sin(angle) * 0.78f));
            }
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            if (selectionRing == null) return;
            selectionRing.enabled = selected;
            if (selected) PlaceSelectionRing(RiverBattlefield.Active, true);
        }

        public void MoveTo(Vector3 worldPoint)
        {
            Vector3 start = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 target = new Vector3(worldPoint.x, 0f, worldPoint.z);
            RiverBattlefield river = RiverBattlefield.Active;

            if (river != null)
            {
                if (!river.TryBuildPath(start, target, requestedWaypoints, fordLane)) return;
                moveWaypoints.Clear();
                moveWaypoints.AddRange(requestedWaypoints);
            }
            else
            {
                moveWaypoints.Clear();
                moveWaypoints.Add(target);
            }

            waypointIndex = 0;
            isMoving = moveWaypoints.Count > 0;
        }

        private void Update()
        {
            Vector3 groundPosition = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 beforeMove = groundPosition;
            Quaternion beforeTurn = movementRotation;
            RiverBattlefield river = RiverBattlefield.Active;

            if (isMoving)
            {
                while (waypointIndex < moveWaypoints.Count)
                {
                    Vector3 next = moveWaypoints[waypointIndex];
                    Vector3 toWaypoint = new Vector3(next.x - groundPosition.x, 0f, next.z - groundPosition.z);
                    if (toWaypoint.sqrMagnitude > 0.12f * 0.12f) break;
                    groundPosition = new Vector3(next.x, 0f, next.z);
                    waypointIndex++;
                }

                if (waypointIndex >= moveWaypoints.Count)
                {
                    isMoving = false;
                }
                else
                {
                    Vector3 next = moveWaypoints[waypointIndex];
                    Vector3 offset = new Vector3(next.x - groundPosition.x, 0f, next.z - groundPosition.z);
                    Vector3 direction = offset.normalized;
                    float speed = river == null ? moveSpeed : river.MovementSpeedAt(moveSpeed, groundPosition);
                    groundPosition = Vector3.MoveTowards(groundPosition, next, speed * Time.deltaTime);
                    groundPosition.y = 0f;
                    Quaternion facing = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, modelForwardOffset, 0f);
                    movementRotation = Quaternion.RotateTowards(movementRotation, facing, 420f * Time.deltaTime);
                }
            }

            float cycle = Time.time * (Mathf.PI * 2f / Mathf.Max(0.5f, idlePeriod)) + idlePhase;
            float groundHeight = river == null ? 0f : river.GroundHeight(groundPosition);
            float waterDepth = river == null ? 0f : river.WaterDepthAt(groundPosition);
            float distance = Vector3.Distance(beforeMove, groundPosition);
            if (motion != null && motion.IsReady)
            {
                transform.SetPositionAndRotation(new Vector3(groundPosition.x, groundHeight, groundPosition.z), movementRotation);
                float yawDelta = Vector3.SignedAngle(beforeTurn * Vector3.forward, movementRotation * Vector3.forward, Vector3.up);
                motion.Advance(distance, waterDepth, cycle / (Mathf.PI * 2f), yawDelta, Time.deltaTime, river);
            }
            else
            {
                ApplyLegacyPose(groundPosition, groundHeight, waterDepth, distance, cycle, river);
            }
            if (isSelected && selectionRing != null) PlaceSelectionRing(river, false);
        }

        private void ApplyLegacyPose(Vector3 position, float groundHeight, float waterDepth, float distance, float cycle,
            RiverBattlefield river)
        {
            float bob = isMoving
                ? 0.035f + Mathf.Sin(cycle * 2.6f) * 0.032f
                : 0.018f + Mathf.Sin(cycle) * 0.014f;
            float sway = Mathf.Sin(cycle * 0.72f) * (isMoving ? 1.2f : 0.55f);
            float lean = Mathf.Sin(cycle * (isMoving ? 2.6f : 0.5f)) * (isMoving ? 1.5f : 0.35f);
            transform.rotation = movementRotation * Quaternion.Euler(lean, sway, 0f);

            if (pose != null) bob = 0.005f + Mathf.Sin(cycle) * 0.004f;
            transform.position = new Vector3(position.x, groundHeight + bob, position.z);
            Transform planted = pose?.Update(distance, waterDepth, cycle, Time.deltaTime);
            if (planted != null && river != null && river.footsteps != null)
                river.footsteps.Emit(planted.position, river);
        }

        private void PlaceSelectionRing(RiverBattlefield river, bool force)
        {
            Vector3 center = transform.position;
            var plane = new Vector2(center.x, center.z);
            if (!force && (selectionRingCenter - plane).sqrMagnitude < 0.035f * 0.035f) return;
            selectionRingCenter = plane;
            float radius = 0.78f * Mathf.Abs(transform.lossyScale.x);
            for (int i = 0; i < selectionRing.positionCount; i++)
            {
                float angle = Mathf.PI * 2f * i / selectionRing.positionCount;
                Vector3 edge = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                edge.y = (river == null ? center.y : river.SelectionSurfaceHeight(edge)) + 0.033f;
                selectionRing.SetPosition(i, edge);
            }
        }
    }
}
