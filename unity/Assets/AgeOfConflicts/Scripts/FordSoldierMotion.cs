using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace AgeOfConflicts
{
    [DisallowMultipleComponent]
    public sealed class FordSoldierMotion : MonoBehaviour
    {
        // Distances and contact phases correspond to the in-place gait actions in ford_motion.py.
        private const float WalkDistance = 1.26f;
        private const float WadeDistance = 0.94f;
        private const float WalkStance = 0.61f;
        private const float WadeStance = 0.66f;

        [SerializeField] private AnimationClip ready, walk, wade, turnLeft, turnRight, stop;

        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable readyPose, walkPose, wadePose, leftPose, rightPose, stopPose;
        private Foot leftFoot, rightFoot;
        private float phase, gait, wet, turnTime = 1f, turnWeight, stopTime = 1f;
        private int turnDirection;
        private bool wasMoving;

        internal bool IsReady => graph.IsValid();

        public void Configure(AnimationClip readyClip, AnimationClip walkClip, AnimationClip wadeClip,
            AnimationClip leftClip, AnimationClip rightClip, AnimationClip stopClip)
        {
            ready = readyClip;
            walk = walkClip;
            wade = wadeClip;
            turnLeft = leftClip;
            turnRight = rightClip;
            stop = stopClip;
        }

        private void OnEnable()
        {
            Animator animator = GetComponent<Animator>();
            SkinnedMeshRenderer skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (animator == null || skin == null || ready == null || walk == null || wade == null
                || turnLeft == null || turnRight == null || stop == null) return;

            leftFoot = new Foot(skin.bones, transform, "L");
            rightFoot = new Foot(skin.bones, transform, "R");
            if (!leftFoot.IsValid || !rightFoot.IsValid) return;

            phase = 0f;
            gait = 0f;
            wet = 0f;
            wasMoving = false;
            turnTime = stopTime = 1f;
            turnWeight = 0f;
            turnDirection = 0;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create(name + " River Ford motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 6);
            readyPose = Attach(ready, 0);
            walkPose = Attach(walk, 1);
            wadePose = Attach(wade, 2);
            leftPose = Attach(turnLeft, 3);
            rightPose = Attach(turnRight, 4);
            stopPose = Attach(stop, 5);
            AnimationPlayableOutput.Create(graph, "Soldier skeleton", animator).SetSourcePlayable(mixer);
            graph.Play();
        }

        private void OnDisable()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        internal void Advance(float distance, float waterDepth, float idlePhase, float yawDelta, float dt, RiverBattlefield river)
        {
            float scale = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
            float speed = distance / (scale * Mathf.Max(0.001f, dt));
            bool moving = speed > 0.068f;
            gait = Mathf.MoveTowards(gait, Mathf.InverseLerp(0.068f, 0.68f, speed), dt * (moving ? 7f : 5f));
            wet = Mathf.MoveTowards(wet, Mathf.InverseLerp(0.04f, 0.29f, waterDepth), dt * 5.2f);

            float stride = Mathf.Lerp(WalkDistance, WadeDistance, wet) * scale;
            if (!moving && gait < 0.015f) phase = Mathf.Repeat(idlePhase * 0.73f + 0.10f, 1f);
            float previous = phase;
            float advance = distance / stride;
            phase = Mathf.Repeat(previous + advance, 1f);
            float stance = Mathf.Lerp(WalkStance, WadeStance, wet);

            float turnRate = Mathf.Abs(yawDelta) / Mathf.Max(0.001f, dt);
            bool turning = turnRate > 78f;
            if (turning)
            {
                int direction = yawDelta < 0f ? -1 : 1;
                if (turnTime >= 1f || turnDirection != direction) turnTime = 0f;
                turnDirection = direction;
            }
            AnimationClip turnClip = turnDirection < 0 ? turnLeft : turnRight;
            turnTime = Mathf.MoveTowards(turnTime, 1f, dt / turnClip.length);
            turnWeight = Mathf.MoveTowards(turnWeight, turning ? Mathf.InverseLerp(78f, 310f, turnRate) * 0.68f : 0f,
                dt * (turning ? 6.4f : 3.8f));

            if (moving) stopTime = 1f;
            else if (wasMoving) stopTime = 0f;
            stopTime = Mathf.MoveTowards(stopTime, 1f, dt / stop.length);
            wasMoving = moving;

            float turningMix = turnWeight * Mathf.SmoothStep(0f, 1f, Mathf.Min(turnTime * 5f, (1f - turnTime) * 4f));
            float stopMix = Mathf.Min(stopTime * 5.5f, 1f - stopTime) * 0.83f * (1f - turningMix);
            float idleAndGait = 1f - turningMix - stopMix;
            Sample(0, readyPose, Mathf.Repeat(idlePhase, 1f), idleAndGait * (1f - gait));
            Sample(1, walkPose, phase, idleAndGait * gait * (1f - wet));
            Sample(2, wadePose, phase, idleAndGait * gait * wet);
            Sample(3, leftPose, turnTime, turnDirection < 0 ? turningMix : 0f);
            Sample(4, rightPose, turnTime, turnDirection > 0 ? turningMix : 0f);
            Sample(5, stopPose, stopTime, stopMix);
            graph.Evaluate(0f);

            float trackWeight = gait * idleAndGait;
            float rightPhase = Mathf.Repeat(phase + 0.5f, 1f);
            Vector3 left = leftFoot.Ground(river, phase, stance, trackWeight, moving);
            Vector3 right = rightFoot.Ground(river, rightPhase, stance, trackWeight, moving);
            if (river == null || river.footsteps == null || !moving || trackWeight < 0.43f) return;
            if (previous + advance >= 1f) river.footsteps.Emit(left, river);
            if (Mathf.Repeat(previous + 0.5f, 1f) + advance >= 1f) river.footsteps.Emit(right, river);
        }

        private AnimationClipPlayable Attach(AnimationClip clip, int port)
        {
            AnimationClipPlayable sample = AnimationClipPlayable.Create(graph, clip);
            sample.SetSpeed(0.0);
            sample.SetApplyFootIK(false);
            graph.Connect(sample, 0, mixer, port);
            return sample;
        }

        private void Sample(int port, AnimationClipPlayable clip, float phaseTime, float weight)
        {
            clip.SetTime(phaseTime * clip.GetAnimationClip().length);
            mixer.SetInputWeight(port, weight);
        }

        private sealed class Foot
        {
            private readonly Transform root, thigh, shin, ankle;
            private readonly Vector3 soleOffset;
            private Vector2 planted;
            private float lastPhase;
            private bool wasPlanted;

            internal Foot(Transform[] bones, Transform rootTransform, string side)
            {
                root = rootTransform;
                thigh = Find(bones, side + "Thigh");
                shin = Find(bones, side + "Shin");
                ankle = Find(bones, side + "Foot");
                if (ankle != null)
                    soleOffset = ankle.InverseTransformVector(root.TransformVector(new Vector3(0f, -0.105f, 0.053f)));
            }

            internal bool IsValid => thigh != null && shin != null && ankle != null;

            internal Vector3 Ground(RiverBattlefield river, float phase, float stance, float weight, bool moving)
            {
                Vector3 sole = ankle.TransformPoint(soleOffset);
                bool planting = moving && weight > 0.48f && phase < stance;
                if (planting && (!wasPlanted || phase < lastPhase))
                    planted = new Vector2(sole.x, sole.z);
                wasPlanted = planting;
                lastPhase = phase;

                Vector3 target = sole;
                if (planting)
                {
                    float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(phase * 16f, (stance - phase) * 9f));
                    float plantedWeight = fade * Mathf.InverseLerp(0.48f, 0.94f, weight);
                    target.x = Mathf.Lerp(sole.x, planted.x, plantedWeight);
                    target.z = Mathf.Lerp(sole.z, planted.y, plantedWeight);
                }
                if (river != null)
                    target.y += Mathf.Clamp(river.GroundHeight(target) - root.position.y, -0.25f, 0.25f);

                BendTo(ankle.position + target - sole);
                return ankle.TransformPoint(soleOffset);
            }

            private void BendTo(Vector3 target)
            {
                Vector3 upper = shin.position - thigh.position;
                Vector3 lower = ankle.position - shin.position;
                Vector3 restLine = ankle.position - thigh.position;
                Vector3 goal = target - thigh.position;
                float a = upper.magnitude;
                float b = lower.magnitude;
                if (goal.sqrMagnitude < 0.0001f || (target - ankle.position).sqrMagnitude < 0.000004f) return;

                float length = Mathf.Clamp(goal.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
                Vector3 direction = goal.normalized;
                Vector3 kneePlane = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(upper, restLine), direction);
                if (kneePlane.sqrMagnitude < 0.00001f)
                    kneePlane = Vector3.ProjectOnPlane(root.forward, direction);
                float along = (a * a + length * length - b * b) / (2f * length);
                float bend = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
                Vector3 knee = thigh.position + direction * along + kneePlane.normalized * bend;
                Vector3 nextAnkle = thigh.position + direction * length;

                Quaternion rotation = ankle.rotation;
                thigh.rotation = Quaternion.FromToRotation(upper, knee - thigh.position) * thigh.rotation;
                shin.rotation = Quaternion.FromToRotation(ankle.position - shin.position, nextAnkle - shin.position) * shin.rotation;
                ankle.rotation = rotation;
            }

            private static Transform Find(Transform[] bones, string name)
            {
                return Array.Find(bones, bone => bone != null && bone.name == name);
            }
        }
    }
}
