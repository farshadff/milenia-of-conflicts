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
        internal const float WalkDistance = 1.10f;
        internal const float WadeDistance = 0.88f;
        internal const float WalkStance = 0.60f;
        internal const float WadeStance = 0.64f;

        [SerializeField] private AnimationClip ready, walk, wade, turnLeft, turnRight, stop;
        [SerializeField] private bool spearBearer;

        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable readyPose, walkPose, wadePose, leftPose, rightPose, stopPose;
        private CarriedJoint weaponArm, weaponForearm;
        private Foot leftFoot, rightFoot;
        private float phase, gait, wet, turnTime = 1f, turnWeight, stopTime = 1f;
        private float carryPhaseOffset, carryAmplitude = 1f;
        private int turnDirection;
        private bool wasMoving;

        internal bool IsReady => graph.IsValid();

        public void Configure(AnimationClip readyClip, AnimationClip walkClip, AnimationClip wadeClip,
            AnimationClip leftClip, AnimationClip rightClip, AnimationClip stopClip, bool carriesSpear = false)
        {
            ready = readyClip;
            walk = walkClip;
            wade = wadeClip;
            turnLeft = leftClip;
            turnRight = rightClip;
            stop = stopClip;
            spearBearer = carriesSpear;
            if (graph.IsValid()) graph.Destroy();
            if (isActiveAndEnabled) Initialize();
        }

        private void OnEnable() => Initialize();

        private void Initialize()
        {
            if (!Application.isPlaying || graph.IsValid()) return;
            Animator animator = GetComponent<Animator>();
            SkinnedMeshRenderer skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (animator == null || skin == null || ready == null || walk == null || wade == null
                || turnLeft == null || turnRight == null || stop == null) return;
            if (!spearBearer && skin.sharedMesh != null
                && skin.sharedMesh.name.IndexOf("Sasanian", StringComparison.OrdinalIgnoreCase) >= 0)
                spearBearer = true;

            leftFoot = new Foot(skin.bones, transform, "L");
            rightFoot = new Foot(skin.bones, transform, "R");
            if (!leftFoot.IsValid || !rightFoot.IsValid) return;
            var bones = skin.bones;
            if (FindBone(bones, "RHand") == null)
            {
                weaponArm = new CarriedJoint(FindBone(bones, "RArm"), transform, 0.045f);
                weaponForearm = new CarriedJoint(FindBone(bones, "RForearm"), transform,
                    spearBearer ? 0.075f : 0.055f);
                SetCarryStyle(GetPhaseSeed());
            }
            else
            {
                weaponArm = weaponForearm = null;
            }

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
            // Keep the full authored pose so arm and forearm keys move carried gear with the gait.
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
            if (weaponArm != null) ApplyCarriedWeaponMotion(gait * idleAndGait, dt);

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

        private void ApplyCarriedWeaponMotion(float weight, float dt)
        {
            float cycle = phase * (Mathf.PI * 2f) + carryPhaseOffset;
            float rebound = Mathf.Sin(cycle * 2f - 0.82f);
            // Walk/Wade already animate the main arm swing; add only a quiet secondary carry response.
            float shoulder = rebound * (spearBearer ? 0.28f : 0.38f);
            float elbow = Mathf.Sin(cycle + (spearBearer ? 0.45f : 0.62f))
                * (spearBearer ? 0.55f : 0.78f) + rebound * 0.22f;
            float shoulderRoll = Mathf.Sin(cycle * 2f - 1.55f) * 0.36f;
            float weaponRoll = Mathf.Sin(cycle + 0.8f) * (spearBearer ? 0.48f : 0.72f);

            weaponArm.Apply(shoulder * carryAmplitude, shoulderRoll * carryAmplitude, weight, dt);
            weaponForearm.Apply(elbow * carryAmplitude, weaponRoll * carryAmplitude, weight, dt);
        }

        private void SetCarryStyle(float phaseSeed)
        {
            float variation = Mathf.Repeat(Mathf.Sin(phaseSeed * 12.9898f + 78.233f) * 43758.5453f, 1f);
            carryPhaseOffset = (variation - 0.5f) * 0.56f;
            carryAmplitude = Mathf.Lerp(0.91f, 1.10f, variation);
        }

        private float GetPhaseSeed()
        {
            DesertSoldier soldier = GetComponent<DesertSoldier>();
            if (soldier != null) return soldier.idlePhase;
            CharacterWorkshopIdle idle = GetComponent<CharacterWorkshopIdle>();
            return idle != null ? idle.phase : 0f;
        }

        private static Transform FindBone(Transform[] bones, string name)
        {
            return Array.Find(bones, bone => bone != null && bone.name == name);
        }

        private sealed class CarriedJoint
        {
            private readonly Transform bone;
            private readonly Vector3 swingAxis, rollAxis;
            private readonly float smoothTime;
            private float swing, roll, swingVelocity, rollVelocity;

            internal CarriedJoint(Transform transform, Transform root, float followTime)
            {
                bone = transform;
                smoothTime = followTime;
                if (bone != null)
                {
                    swingAxis = bone.InverseTransformDirection(root.right).normalized;
                    rollAxis = bone.InverseTransformDirection(root.forward).normalized;
                }
            }

            internal void Apply(float targetSwing, float targetRoll, float weight, float dt)
            {
                if (bone == null) return;
                float step = Mathf.Max(0.0001f, dt);
                swing = Mathf.SmoothDampAngle(swing, targetSwing * weight, ref swingVelocity,
                    smoothTime, Mathf.Infinity, step);
                roll = Mathf.SmoothDampAngle(roll, targetRoll * weight, ref rollVelocity,
                    smoothTime, Mathf.Infinity, step);
                bone.localRotation *= Quaternion.AngleAxis(swing, swingAxis)
                    * Quaternion.AngleAxis(roll, rollAxis);
            }
        }

        internal sealed class Foot
        {
            private readonly Transform root, thigh, shin, ankle;
            private readonly Vector3 soleOffset, restSole;
            private readonly Quaternion thighBind, shinBind, footBindInRoot;
            private Vector2 planted;
            private float lastPhase;
            private bool wasPlanted;

            internal Foot(Transform[] bones, Transform rootTransform, string side)
            {
                root = rootTransform;
                thigh = Find(bones, side + "Thigh");
                shin = Find(bones, side + "Shin");
                ankle = Find(bones, side + "Foot");
                if (IsValid)
                {
                    soleOffset = ankle.InverseTransformVector(root.TransformVector(new Vector3(0f, -0.105f, 0.053f)));
                    restSole = root.InverseTransformPoint(ankle.TransformPoint(soleOffset));
                    thighBind = thigh.localRotation;
                    shinBind = shin.localRotation;
                    footBindInRoot = Quaternion.Inverse(root.rotation) * ankle.rotation;
                }
            }

            internal bool IsValid => thigh != null && shin != null && ankle != null;
            internal Vector3 RestSole => restSole;

            internal Vector3 Ground(RiverBattlefield river, float phase, float stance, float weight, bool moving)
                => Conform(river, phase, stance, weight, moving, ankle.TransformPoint(soleOffset));

            internal Vector3 PoseStride(RiverBattlefield river, Vector3 strideForward, Vector3 restFootCenter,
                float phase, float stance, float weight, bool moving, Vector3 soleTravel, float roll, float toeOut)
            {
                thigh.localRotation = thighBind;
                shin.localRotation = shinBind;
                float bindSide = Mathf.Sign(restSole.x - restFootCenter.x);
                ankle.rotation = root.rotation * Quaternion.Euler(roll * weight, toeOut * bindSide * weight, 0f)
                    * footBindInRoot;

                // Give both feet the same neutral position along the path while preserving their stance width.
                Vector3 rest = root.TransformPoint(restSole);
                Vector3 toCenter = root.TransformPoint(restFootCenter) - rest;
                Vector3 scale = root.lossyScale;
                Vector3 strideRight = Vector3.Cross(Vector3.up, strideForward);
                float outward = Mathf.Sign(-Vector3.Dot(toCenter, strideRight));
                float forward = Vector3.Dot(toCenter, strideForward) + soleTravel.z * scale.z;
                Vector3 offset = strideForward * forward + strideRight * (soleTravel.x * scale.x * outward)
                    + Vector3.up * (soleTravel.y * scale.y);
                Vector3 target = rest + offset * weight;
                return Conform(river, phase, stance, weight, moving, target, strideForward);
            }

            private Vector3 Conform(RiverBattlefield river, float phase, float stance, float weight, bool moving,
                Vector3 target, Vector3? kneeHint = null)
            {
                bool planting = moving && weight > 0.48f && phase < stance;
                if (planting && (!wasPlanted || phase < lastPhase))
                    planted = new Vector2(target.x, target.z);
                wasPlanted = planting;
                lastPhase = phase;

                if (planting)
                {
                    float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(phase * 16f, (stance - phase) * 9f));
                    float plantedWeight = fade * Mathf.InverseLerp(0.48f, 0.94f, weight);
                    target.x = Mathf.Lerp(target.x, planted.x, plantedWeight);
                    target.z = Mathf.Lerp(target.z, planted.y, plantedWeight);
                }
                if (river != null)
                    target.y += Mathf.Clamp(river.GroundHeight(target) - root.position.y, -0.25f, 0.25f);

                BendTo(target - ankle.TransformVector(soleOffset), kneeHint);
                return ankle.TransformPoint(soleOffset);
            }

            private void BendTo(Vector3 target, Vector3? kneeHint)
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
                Vector3 kneePlane = Vector3.ProjectOnPlane(kneeHint ?? Vector3.ProjectOnPlane(upper, restLine), direction);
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
