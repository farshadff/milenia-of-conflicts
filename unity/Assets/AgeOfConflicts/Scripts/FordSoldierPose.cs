using System;
using UnityEngine;

namespace AgeOfConflicts
{
    internal sealed class FordSoldierPose
    {
        private readonly Joint hips, chest, head;
        private readonly Joint leftArm, rightArm, leftForearm, rightForearm, rightHand;
        private readonly Joint cloakFold, cloakHem, crest;
        private readonly FordSoldierMotion.Foot leftFootPlant, rightFootPlant;
        private readonly Transform root;
        private readonly bool spearBearer;
        private readonly float carryAmplitude;
        private readonly Vector3 restFootCenter;
        private float phase, gaitWeight, pivotWeight, wet;
        private float weaponTurnYaw, weaponTurnVelocity;

        private FordSoldierPose(SkinnedMeshRenderer skin, Transform rootTransform, bool carriesSpear, float phaseSeed)
        {
            root = rootTransform;
            spearBearer = carriesSpear;
            hips = new Joint(skin, "Hips", root);
            chest = new Joint(skin, "Chest", root);
            head = new Joint(skin, "Head", root);
            leftArm = new Joint(skin, "LArm", root);
            rightArm = new Joint(skin, "RArm", root);
            leftForearm = new Joint(skin, "LForearm", root);
            rightForearm = new Joint(skin, "RForearm", root);
            rightHand = new Joint(skin, "RHand", root);
            cloakFold = new Joint(skin, "CloakFold", root);
            cloakHem = new Joint(skin, "CloakHem", root);
            crest = new Joint(skin, "Crest", root);
            leftFootPlant = new FordSoldierMotion.Foot(skin.bones, root, "L");
            rightFootPlant = new FordSoldierMotion.Foot(skin.bones, root, "R");
            restFootCenter = (leftFootPlant.RestSole + rightFootPlant.RestSole) * 0.5f;

            phase = Mathf.Repeat(phaseSeed * 0.73f + 0.10f, 1f);
            float variation = Mathf.Repeat(Mathf.Sin(phaseSeed * 12.9898f + 78.233f) * 43758.5453f, 1f);
            carryAmplitude = Mathf.Lerp(0.96f, 1.04f, variation);
        }

        internal static FordSoldierPose From(Transform root)
        {
            foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (Joint.Find(skin, "Hips") == null) continue;

                DesertSoldier soldier = root.GetComponent<DesertSoldier>();
                float phaseSeed = soldier == null ? 0f : soldier.idlePhase;
                bool carriesSpear = skin.sharedMesh != null
                    && skin.sharedMesh.name.IndexOf("Sasanian", StringComparison.OrdinalIgnoreCase) >= 0;
                var pose = new FordSoldierPose(skin, root, carriesSpear, phaseSeed);
                if (pose.leftFootPlant.IsValid && pose.rightFootPlant.IsValid) return pose;
            }
            return null;
        }

        internal float BodyBob(float groundDistance, float idle, float dt)
        {
            float scale = Mathf.Max(0.01f, Mathf.Abs(root.lossyScale.y));
            float speed = groundDistance / (scale * Mathf.Max(0.001f, dt));
            float nextWeight = BlendGait(gaitWeight, WalkWeight(speed), dt);
            float idleBob = 0.002f + Mathf.Sin(idle) * 0.003f;
            return idleBob * (1f - nextWeight);
        }

        internal Vector3? Update(float groundDistance, Vector3 strideForward, float waterDepth, float idle, float dt,
            RiverBattlefield river, float yawDelta)
        {
            wet = Mathf.MoveTowards(wet, Mathf.InverseLerp(0.04f, 0.29f, waterDepth), dt * 5.2f);
            float scale = Mathf.Max(0.01f, Mathf.Abs(root.lossyScale.y));
            float cycleLength = Mathf.Lerp(FordSoldierMotion.WalkDistance, FordSoldierMotion.WadeDistance, wet);
            float speed = groundDistance / (scale * Mathf.Max(0.001f, dt));
            float walkWeight = WalkWeight(speed);
            float turnRate = Mathf.Abs(yawDelta) / Mathf.Max(0.001f, dt);
            float pivot = Mathf.InverseLerp(35f, 260f, turnRate) * (1f - walkWeight);
            pivotWeight = Mathf.MoveTowards(pivotWeight, pivot, dt * 7f);
            gaitWeight = BlendGait(gaitWeight, Mathf.Max(walkWeight, pivotWeight * 0.68f), dt);

            float travelShare = 1f - pivotWeight;
            float strideScale = Mathf.Max(0.48f, gaitWeight * travelShare);
            float groundAdvance = groundDistance / (cycleLength * scale * strideScale);
            float pivotAdvance = Mathf.Abs(yawDelta) / 210f * pivotWeight;
            float advance = Mathf.Max(groundAdvance, pivotAdvance);
            bool moving = speed > 0.075f || pivotAdvance > 0f;
            float previous = phase;
            float advanced = previous + advance;
            phase = Mathf.Repeat(advanced, 1f);

            float cycle = phase * (Mathf.PI * 2f);
            float stance = Mathf.Lerp(FordSoldierMotion.WalkStance, FordSoldierMotion.WadeStance, wet);

            // These stride curves follow the same weight transfer and arm opposition as ford_motion.py.
            float step = Mathf.Sin(cycle);
            float shift = Mathf.Sin(cycle - 0.73f) * Mathf.Lerp(0.018f, 0.028f, wet) * gaitWeight;
            float twist = step * Mathf.Lerp(2.4f, 3.2f, wet) * gaitWeight;
            float lean = (Mathf.Lerp(2.6f, 4.2f, wet) + Mathf.Sin(2f * cycle - 0.6f) * 0.85f) * gaitWeight;
            float drift = Mathf.Sin(2f * cycle - 1.16f) * Mathf.Lerp(2.0f, 3.0f, wet) * gaitWeight;

            hips.Set(lean * 0.31f, shift * 42f, twist * 0.37f);
            float pelvisDrop = (Mathf.Lerp(0.050f, 0.067f, wet)
                + Mathf.Cos(2f * cycle - 0.44f) * Mathf.Lerp(0.014f, 0.017f, wet)) * gaitWeight;
            hips.SetWorldOffset((root.right * shift + root.forward * (lean * 0.002f)
                - root.up * pelvisDrop) * scale);
            chest.Set(lean * 0.69f + Mathf.Sin(idle) * 0.55f * (1f - gaitWeight),
                -shift * 54f, -twist);
            head.Set(-lean * 0.44f, shift * 29f,
                -twist * 0.36f + Mathf.Sin(idle * 0.55f) * 1.8f * (1f - gaitWeight));

            float shieldSwing = Mathf.Cos(cycle) * gaitWeight;
            leftArm.Set(5.5f * shieldSwing);
            leftForearm.Set(-2.2f * shieldSwing);

            PoseWeapon(cycle, yawDelta, dt);

            cloakFold.Set((0.64f * drift - lean * 0.20f), twist * 0.61f, drift * 0.56f);
            cloakHem.Set((drift * 1.26f - lean * 0.35f), twist * 1.1f, drift);
            crest.Set(drift * (spearBearer ? -0.66f : -0.45f), -twist * 0.62f, 0f);

            Vector3 left = PoseFoot(leftFootPlant, strideForward, phase, cycleLength, stance, travelShare, moving, river);
            Vector3 right = PoseFoot(rightFootPlant, strideForward, Mathf.Repeat(phase + 0.5f, 1f), cycleLength,
                stance, travelShare, moving, river);
            if (!moving || gaitWeight < 0.43f) return null;
            if (advanced >= 1f) return left;
            return Mathf.Repeat(previous + 0.5f, 1f) + advance >= 1f ? right : null;
        }

        private static float WalkWeight(float speed) => Mathf.InverseLerp(0.04f, 0.98f, speed);

        private static float BlendGait(float current, float target, float dt)
            => Mathf.MoveTowards(current, target, (target > current ? 7.2f : 5.2f) * dt);

        private void PoseWeapon(float cycle, float yawDelta, float dt)
        {
            // Match the overlapping shoulder, elbow, and wrist timing in ford_motion.py.
            float weight = Mathf.Lerp(1f, 0.84f, wet) * carryAmplitude * gaitWeight;
            float reach = Mathf.Cos(cycle - 0.16f) * weight;
            float elbow = Mathf.Cos(cycle - 0.52f) * weight;
            float wrist = Mathf.Cos(cycle - 0.83f) * weight;
            float landing = Mathf.Sin(2f * cycle - 0.66f) * weight;
            float side = Mathf.Sin(cycle - 0.35f) * weight;
            float turnRate = yawDelta / Mathf.Max(dt, 0.001f);
            float turnTarget = -Mathf.Clamp(turnRate * (spearBearer ? 0.009f : 0.006f), -4.5f, 4.5f);
            weaponTurnYaw = Mathf.SmoothDamp(weaponTurnYaw, turnTarget, ref weaponTurnVelocity,
                spearBearer ? 0.12f : 0.085f, Mathf.Infinity, dt);

            float handPitch = spearBearer ? 2.8f * wrist + 0.22f * landing : -2.2f * wrist + 0.4f * landing;
            float handBank = side * (spearBearer ? -0.30f : -0.55f);
            float handYaw = side * (spearBearer ? -0.45f : 0.85f) + weaponTurnYaw * 0.55f;
            rightArm.Set(-reach * (spearBearer ? 6.8f : 10f), side * (spearBearer ? 0.80f : 1.5f),
                side * (spearBearer ? 0.45f : 0.8f) + weaponTurnYaw * 0.45f);
            float elbowPitch = spearBearer ? 3.6f * elbow : 4f * elbow + 0.3f * landing;
            float elbowBank = side * (spearBearer ? -0.4f : -0.5f);
            if (rightHand.IsValid)
            {
                rightForearm.Set(elbowPitch, elbowBank, 0f);
                rightHand.Set(handPitch, handBank, handYaw);
            }
            else
            {
                rightForearm.Set(elbowPitch + handPitch * 0.5f, elbowBank + handBank * 0.5f, handYaw);
            }
        }

        private Vector3 PoseFoot(FordSoldierMotion.Foot foot, Vector3 strideForward, float footPhase, float length,
            float stance, float travelShare, bool moving, RiverBattlefield river)
        {
            float leading = length * stance * 0.5f;
            float forward = leading - length * footPhase;
            float lift = 0f;
            float width = Mathf.Lerp(0.007f, 0.029f, wet);
            if (footPhase > stance)
            {
                float swing = (footPhase - stance) / (1f - stance);
                forward = Mathf.SmoothStep(-leading, leading, swing)
                    - length * (1f - stance) * swing * (1f - swing) * (1f - 2f * swing);
                float arc = Mathf.Sin(Mathf.PI * swing);
                lift = Mathf.Lerp(0.087f, 0.162f, wet) * arc * arc;
                width += arc * arc * Mathf.Lerp(0.027f, 0.010f, travelShare);
            }

            float roll = FootRoll(footPhase, stance, wet);
            lift += Mathf.Abs(roll) * Mathf.Deg2Rad * 0.082f;
            return foot.PoseStride(river, strideForward, restFootCenter, footPhase, stance, gaitWeight, moving,
                new Vector3(width, lift, forward * travelShare), roll, Mathf.Lerp(4f, 7f, wet));
        }

        private static float FootRoll(float footPhase, float stance, float wet)
        {
            footPhase = Mathf.Repeat(footPhase, 1f);
            float heelAngle = Mathf.Lerp(-7f, -5f, wet);
            float toeAngle = Mathf.Lerp(17f, 19f, wet);
            if (footPhase <= stance)
            {
                float heel = (1f - Mathf.SmoothStep(0f, 1f, footPhase / 0.12f)) * heelAngle;
                float toe = Mathf.SmoothStep(0f, 1f, (footPhase - stance + 0.15f) / 0.15f) * toeAngle;
                return heel + toe;
            }

            float swing = (footPhase - stance) / (1f - stance);
            return Mathf.Lerp(toeAngle, heelAngle, Mathf.SmoothStep(0f, 1f, swing * 1.37f));
        }

        private readonly struct Joint
        {
            private readonly Transform bone;
            private readonly Transform parent;
            private readonly Quaternion bindRotation;
            private readonly Vector3 bindPosition;
            private readonly Vector3 pitchAxis, bankAxis, yawAxis;

            internal Joint(SkinnedMeshRenderer skin, string name, Transform root)
            {
                bone = Find(skin, name);
                parent = bone == null ? null : bone.parent;
                bindRotation = bone == null ? Quaternion.identity : bone.localRotation;
                bindPosition = bone == null ? Vector3.zero : bone.localPosition;
                pitchAxis = bone == null ? Vector3.right : bone.InverseTransformDirection(root.right).normalized;
                bankAxis = bone == null ? Vector3.forward : bone.InverseTransformDirection(root.forward).normalized;
                yawAxis = bone == null ? Vector3.up : bone.InverseTransformDirection(root.up).normalized;
            }

            internal bool IsValid => bone != null;

            internal static Transform Find(SkinnedMeshRenderer skin, string name)
            {
                return Array.Find(skin.bones, candidate => candidate != null && candidate.name == name);
            }

            internal void Set(float pitch) => Set(pitch, 0f, 0f);

            internal void Set(float pitch, float bank, float yaw)
            {
                if (bone == null) return;
                Quaternion rotation = Quaternion.AngleAxis(pitch, pitchAxis)
                    * Quaternion.AngleAxis(bank, bankAxis)
                    * Quaternion.AngleAxis(yaw, yawAxis);
                bone.localRotation = bindRotation * rotation;
            }

            internal void SetWorldOffset(Vector3 worldOffset)
            {
                if (bone == null || parent == null) return;
                bone.localPosition = bindPosition + parent.InverseTransformVector(worldOffset);
            }
        }
    }
}
