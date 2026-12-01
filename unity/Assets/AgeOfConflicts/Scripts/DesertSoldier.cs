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
        public float moveSpeed = 1.45f;
        public float idlePeriod = 5.8f;
        public float idlePhase;
        public float modelForwardOffset = 180f;
        public float fordLane;

        private LineRenderer selectionRing;
        private Vector2 selectionRingCenter;
        private readonly List<Vector3> moveWaypoints = new List<Vector3>();
        private readonly List<Vector3> requestedWaypoints = new List<Vector3>();
        private int waypointIndex;
        private float currentSpeed;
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

        // Apply the final foot pose after any Animator on the imported model has evaluated.
        private void LateUpdate()
        {
            Vector3 groundPosition = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 beforeMove = groundPosition;
            Quaternion beforeTurn = movementRotation;
            RiverBattlefield river = RiverBattlefield.Active;

            if (isMoving) groundPosition = AdvanceMovement(groundPosition, river, Time.deltaTime);

            float cycle = Time.time * (Mathf.PI * 2f / Mathf.Max(0.5f, idlePeriod)) + idlePhase;
            float groundHeight = river == null ? 0f : river.GroundHeight(groundPosition);
            float waterDepth = river == null ? 0f : river.WaterDepthAt(groundPosition);
            Vector3 travel = groundPosition - beforeMove;
            float distance = travel.magnitude;
            float yawDelta = Vector3.SignedAngle(beforeTurn * Vector3.forward,
                movementRotation * Vector3.forward, Vector3.up);
            if (motion != null && motion.IsReady)
            {
                transform.SetPositionAndRotation(new Vector3(groundPosition.x, groundHeight, groundPosition.z), movementRotation);
                motion.Advance(distance, waterDepth, cycle / (Mathf.PI * 2f), yawDelta, Time.deltaTime, river);
            }
            else
            {
                ApplyLegacyPose(groundPosition, groundHeight, waterDepth, travel, cycle, yawDelta, river);
            }
            if (isSelected && selectionRing != null) PlaceSelectionRing(river, false);
        }

        private Vector3 AdvanceMovement(Vector3 position, RiverBattlefield river, float dt)
        {
            const float braking = 5.5f;
            while (waypointIndex < moveWaypoints.Count)
            {
                Vector3 next = moveWaypoints[waypointIndex];
                next.y = 0f;
                Vector3 offset = next - position;
                float remaining = offset.magnitude;
                if (remaining <= 0.001f)
                {
                    waypointIndex++;
                    continue;
                }

                Vector3 direction = offset / remaining;
                Quaternion facing = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, modelForwardOffset, 0f);
                movementRotation = Quaternion.RotateTowards(movementRotation, facing, 500f * dt);
                float alignment = HeadingPace(Quaternion.Angle(movementRotation, facing));
                float pace = river == null ? moveSpeed : river.MovementSpeedAt(moveSpeed, position);

                // Brake into the destination or a bend while allowing a straight path to keep its pace.
                float exitSpeed = 0f;
                if (waypointIndex + 1 < moveWaypoints.Count)
                {
                    Vector3 outgoing = moveWaypoints[waypointIndex + 1] - next;
                    outgoing.y = 0f;
                    exitSpeed = pace * HeadingPace(Vector3.Angle(direction, outgoing));
                }

                float arrivalLimit = Mathf.Sqrt(exitSpeed * exitSpeed + 2f * braking * remaining);
                float targetSpeed = Mathf.Min(pace, arrivalLimit) * alignment;
                float rate = targetSpeed < currentSpeed ? braking : 6.5f;
                currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * dt);
                // A new order can reverse the unit before its previous speed has reached zero.
                return Vector3.MoveTowards(position, next, Mathf.Min(currentSpeed, pace * alignment) * dt);
            }

            isMoving = false;
            currentSpeed = 0f;
            return position;
        }

        private static float HeadingPace(float angle)
            => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 65f, angle));

        private void ApplyLegacyPose(Vector3 position, float groundHeight, float waterDepth, Vector3 travel,
            float cycle, float yawDelta, RiverBattlefield river)
        {
            float bob = isMoving
                ? 0.035f + Mathf.Sin(cycle * 2.6f) * 0.032f
                : 0.018f + Mathf.Sin(cycle) * 0.014f;
            float sway = Mathf.Sin(cycle * 0.72f) * (isMoving ? 1.2f : 0.55f);
            float lean = Mathf.Sin(cycle * (isMoving ? 2.6f : 0.5f)) * (isMoving ? 1.5f : 0.35f);
            transform.rotation = pose == null
                ? movementRotation * Quaternion.Euler(lean, sway, 0f)
                : movementRotation;

            if (pose != null) bob = pose.BodyBob(travel.magnitude, cycle, Time.deltaTime);
            transform.position = new Vector3(position.x, groundHeight + bob, position.z);
            Vector3 facing = movementRotation * (Quaternion.Euler(0f, -modelForwardOffset, 0f) * Vector3.forward);
            Vector3 strideForward = travel.sqrMagnitude > 0.00000001f ? travel.normalized : facing;
            Vector3? planted = pose?.Update(travel.magnitude, strideForward, waterDepth, cycle, Time.deltaTime, river, yawDelta);
            if (planted != null && river != null && river.footsteps != null)
                river.footsteps.Emit(planted.Value, river);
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
