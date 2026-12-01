using System.Collections.Generic;
using UnityEngine;

namespace AgeOfConflicts
{
    [DisallowMultipleComponent]
    public sealed class RiverBattlefield : MonoBehaviour
    {
        public static RiverBattlefield Active { get; private set; }

        [Header("Authored river dimensions")]
        public MeshCollider terrainCollider;
        public float waterSurfaceElevation = -0.15f;
        public float channelWidth = 12f;
        public float waterStripWidth = 16f;
        public float deepestChannelDepth = 1.5f;
        public float fordDepth = 0.30f;
        public float wadingLimit = 0.38f;
        public float fordLength = 4.8f;
        public Collider[] sceneryObstacles = System.Array.Empty<Collider>();
        public FordStepEffects footsteps;

        private const float TerrainHalfExtent = 32f;
        private const float FordApproachZ = 7.2f;
        private const float SceneryClearance = 0.29f;

        public static float CenterlineOffsetAt(float x)
        {
            return 1.1f * Mathf.Sin(x * 0.075f) + 0.35f * Mathf.Sin(x * 0.28f);
        }

        private void Awake()
        {
            Active = this;
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        public bool TryHitGround(Ray ray, out RaycastHit hit)
        {
            if (terrainCollider != null && terrainCollider.Raycast(ray, out hit, 1000f)) return true;
            hit = default(RaycastHit);
            return false;
        }

        public float GroundHeight(Vector3 position)
        {
            if (terrainCollider == null) return 0f;

            Ray ray = new Ray(new Vector3(position.x, 16f, position.z), Vector3.down);
            if (terrainCollider.Raycast(ray, out RaycastHit hit, 40f)) return hit.point.y;
            return 0f;
        }

        public float WaterDepthAt(Vector3 position)
        {
            if (Mathf.Abs(position.z - CenterlineOffsetAt(position.x)) > waterStripWidth * 0.5f) return 0f;
            return Mathf.Max(0f, waterSurfaceElevation - GroundHeight(position));
        }

        internal float SelectionSurfaceHeight(Vector3 position)
        {
            float ground = GroundHeight(position);
            return Mathf.Abs(position.z - CenterlineOffsetAt(position.x)) > waterStripWidth * 0.5f
                ? ground : Mathf.Max(ground, waterSurfaceElevation);
        }

        public bool CanStandAt(Vector3 position)
        {
            if (Mathf.Abs(position.x) > TerrainHalfExtent || Mathf.Abs(position.z) > TerrainHalfExtent) return false;
            return WaterDepthAt(position) <= wadingLimit && IsClearOfScenery(position);
        }

        private bool IsClearOfScenery(Vector3 position)
        {
            foreach (Collider obstacle in sceneryObstacles)
            {
                if (obstacle == null || !obstacle.enabled) continue;
                Bounds bounds = obstacle.bounds;
                Vector3 planePoint = new Vector3(position.x, bounds.center.y, position.z);
                if (bounds.SqrDistance(planePoint) > SceneryClearance * SceneryClearance) continue;
                if ((obstacle.ClosestPoint(planePoint) - planePoint).sqrMagnitude < SceneryClearance * SceneryClearance)
                    return false;
            }
            return true;
        }

        public float MovementSpeedAt(float drySpeed, Vector3 position)
        {
            float depth = WaterDepthAt(position);
            if (depth <= 0f) return drySpeed;

            // The dry battlefield pace is 3.0 m/s; 72% of that is 2.16 m/s in 0.30 m of water.
            float depthFactor = Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(depth / fordDepth));
            return drySpeed * depthFactor;
        }

        public bool TryBuildPath(Vector3 start, Vector3 destination, List<Vector3> waypoints, float fordLane = 0f)
        {
            if (waypoints == null) return false;
            waypoints.Clear();
            start.y = 0f;
            destination.y = 0f;
            if (!CanStandAt(destination)) return false;

            float startCross = start.z - CenterlineOffsetAt(start.x);
            float destinationCross = destination.z - CenterlineOffsetAt(destination.x);
            int startSide = Mathf.Abs(startCross) < 0.05f ? 0 : (startCross < 0f ? -1 : 1);
            int destinationSide = Mathf.Abs(destinationCross) < 0.05f ? 0 : (destinationCross < 0f ? -1 : 1);
            bool destinationInFord = IsInsideFord(destination);
            bool needsCrossing = startSide != 0 && destinationSide != 0 && startSide != destinationSide;

            if (needsCrossing || (destinationInFord && startSide != 0))
            {
                float lane = Mathf.Clamp(fordLane, -fordLength * 0.5f, fordLength * 0.5f);
                if (TryCrossing(start, destination, startSide, needsCrossing, lane, waypoints)) return true;
                return lane != 0f && TryCrossing(start, destination, startSide, needsCrossing, 0f, waypoints);
            }

            AddWaypoint(waypoints, destination);
            if (SegmentsAreWalkable(start, waypoints)) return true;
            waypoints.Clear();

            int bankSide = destinationSide != 0 ? destinationSide : startSide;
            if (bankSide == 0) bankSide = destinationCross < 0f ? -1 : 1;

            if (IsInsideFord(start))
                AddWaypoint(waypoints, new Vector3(0f, 0f, CenterlineOffsetAt(0f) + bankSide * FordApproachZ));
            else
                AddWaypoint(waypoints, new Vector3(start.x, 0f, CenterlineOffsetAt(start.x) + bankSide * 8.45f));

            AddWaypoint(waypoints, new Vector3(destination.x, 0f, CenterlineOffsetAt(destination.x) + bankSide * 8.45f));
            AddWaypoint(waypoints, destination);
            return SegmentsAreWalkable(start, waypoints);
        }

        private bool TryCrossing(Vector3 start, Vector3 destination, int startSide, bool crossing, float lane,
            List<Vector3> waypoints)
        {
            waypoints.Clear();
            float fordCenter = CenterlineOffsetAt(lane);
            bool withinFord = IsInsideFord(start);
            if (!withinFord)
                AddWaypoint(waypoints, new Vector3(lane, 0f, fordCenter + startSide * FordApproachZ));
            if (crossing)
            {
                if (!withinFord)
                    AddWaypoint(waypoints, new Vector3(lane, 0f, fordCenter + startSide * 3.7f));
                AddWaypoint(waypoints, new Vector3(lane, 0f, fordCenter - startSide * 3.7f));
                AddWaypoint(waypoints, new Vector3(lane, 0f, fordCenter - startSide * FordApproachZ));
            }
            AddWaypoint(waypoints, destination);
            return SegmentsAreWalkable(start, waypoints);
        }

        private bool IsInsideFord(Vector3 position)
        {
            return Mathf.Abs(position.x) <= fordLength * 0.5f + 0.5f
                && Mathf.Abs(position.z - CenterlineOffsetAt(position.x)) <= 6.5f;
        }

        private bool SegmentsAreWalkable(Vector3 start, List<Vector3> points)
        {
            Vector3 from = start;
            for (int i = 0; i < points.Count; i++)
            {
                if (!SegmentIsWalkable(from, points[i]))
                {
                    if (!TrySceneryDetour(from, points[i], out Vector3 first, out Vector3 second)) return false;
                    points.Insert(i++, first);
                    if (second != first) points.Insert(i++, second);
                }
                from = points[i];
            }
            return true;
        }

        private bool SegmentIsWalkable(Vector3 from, Vector3 to)
        {
            float distance = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
            int samples = Mathf.Max(2, Mathf.CeilToInt(distance / 0.30f));
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector3 point = Vector3.Lerp(from, to, t);
                if (!CanStandAt(point)) return false;
            }
            return true;
        }

        private bool TrySceneryDetour(Vector3 start, Vector3 destination, out Vector3 first, out Vector3 second)
        {
            first = second = default;
            float best = float.PositiveInfinity;
            Vector3 delta = destination - start;
            foreach (Collider obstacle in sceneryObstacles)
            {
                if (obstacle == null || !obstacle.enabled) continue;
                Bounds bounds = obstacle.bounds;
                bounds.Expand(SceneryClearance * 2f + 0.5f);
                var ray = new Ray(new Vector3(start.x, bounds.center.y, start.z), delta.normalized);
                if (!bounds.IntersectRay(ray, out float distance) || distance > delta.magnitude) continue;

                var corners = new[]
                {
                    new Vector3(bounds.min.x, 0f, bounds.min.z), new Vector3(bounds.min.x, 0f, bounds.max.z),
                    new Vector3(bounds.max.x, 0f, bounds.max.z), new Vector3(bounds.max.x, 0f, bounds.min.z)
                };
                for (int a = 0; a < corners.Length; a++)
                {
                    if (!SegmentIsWalkable(start, corners[a])) continue;
                    for (int b = 0; b < corners.Length; b++)
                    {
                        float length = Vector3.Distance(start, corners[a]) + Vector3.Distance(corners[a], corners[b])
                            + Vector3.Distance(corners[b], destination);
                        if (length >= best || !SegmentIsWalkable(corners[b], destination)) continue;
                        if (a != b && !SegmentIsWalkable(corners[a], corners[b])) continue;
                        first = corners[a];
                        second = corners[b];
                        best = length;
                    }
                }
            }
            return !float.IsPositiveInfinity(best);
        }

        private static void AddWaypoint(List<Vector3> waypoints, Vector3 point)
        {
            if (waypoints.Count > 0)
            {
                Vector3 previous = waypoints[waypoints.Count - 1];
                if ((new Vector2(previous.x - point.x, previous.z - point.z)).sqrMagnitude < 0.01f) return;
            }
            waypoints.Add(point);
        }
    }
}
