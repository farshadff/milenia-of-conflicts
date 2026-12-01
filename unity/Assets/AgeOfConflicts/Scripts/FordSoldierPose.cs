using System;
using UnityEngine;

namespace AgeOfConflicts
{
    internal sealed class FordSoldierPose
    {
        private readonly Joint leftThigh, rightThigh, leftShin, rightShin;
        private readonly Joint chest, leftArm, rightArm;
        private readonly Transform leftFoot, rightFoot;
        private float phase;
        private float gaitWeight;

        private FordSoldierPose(SkinnedMeshRenderer skin, Vector3 sideways)
        {
            leftThigh = new Joint(skin, "LThigh", sideways);
            rightThigh = new Joint(skin, "RThigh", sideways);
            leftShin = new Joint(skin, "LShin", sideways);
            rightShin = new Joint(skin, "RShin", sideways);
            chest = new Joint(skin, "Chest", sideways);
            leftArm = new Joint(skin, "LArm", sideways);
            rightArm = new Joint(skin, "RArm", sideways);
            leftFoot = Joint.Find(skin, "LFoot");
            rightFoot = Joint.Find(skin, "RFoot");
        }

        internal static FordSoldierPose From(Transform root)
        {
            SkinnedMeshRenderer skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null || !Array.Exists(skin.bones, bone => bone != null && bone.name == "LThigh"))
                return null;
            return new FordSoldierPose(skin, root.right);
        }

        internal Transform Update(float groundDistance, float waterDepth, float idle, float dt)
        {
            float wet = Mathf.InverseLerp(0.02f, 0.30f, waterDepth);
            float cycleLength = Mathf.Lerp(1.18f, 0.90f, wet);
            float previous = phase;
            float advanced = previous + groundDistance / cycleLength;
            phase = Mathf.Repeat(advanced, 1f);
            gaitWeight = Mathf.MoveTowards(gaitWeight, groundDistance > dt * 0.12f ? 1f : 0f, dt * 6f);
            float stride = Mathf.Lerp(26f, 20f, wet) * gaitWeight;

            SwingLeg(leftThigh, leftShin, phase, stride, wet);
            SwingLeg(rightThigh, rightShin, phase + 0.5f, stride, wet);
            float swing = Mathf.Cos(phase * Mathf.PI * 2f) * gaitWeight;
            leftArm.Set(5.5f * swing);
            rightArm.Set(-6.0f * swing);
            chest.Set(Mathf.Sin(idle) * Mathf.Lerp(1.25f, 0.40f, gaitWeight) - gaitWeight * (1.5f + wet * 1.7f));
            if (gaitWeight < 0.35f) return null;
            if (advanced >= 1f) return leftFoot;
            return previous < 0.5f && advanced >= 0.5f ? rightFoot : null;
        }

        private void SwingLeg(Joint thigh, Joint shin, float footPhase, float stride, float wet)
        {
            footPhase = Mathf.Repeat(footPhase, 1f);
            thigh.Set(-Mathf.Cos(footPhase * Mathf.PI * 2f) * stride);
            float lift = footPhase < 0.53f ? 0f : Mathf.Sin((footPhase - 0.53f) / 0.47f * Mathf.PI);
            shin.Set(lift * Mathf.Lerp(37f, 48f, wet) * gaitWeight);
        }

        private readonly struct Joint
        {
            private readonly Transform bone;
            private readonly Quaternion bindRotation;
            private readonly Vector3 bendAxis;

            internal Joint(SkinnedMeshRenderer skin, string name, Vector3 axis)
            {
                bone = Find(skin, name);
                bindRotation = bone == null ? Quaternion.identity : bone.localRotation;
                bendAxis = bone == null ? Vector3.right : bone.InverseTransformDirection(axis);
            }

            internal static Transform Find(SkinnedMeshRenderer skin, string name)
            {
                return Array.Find(skin.bones, candidate => candidate != null && candidate.name == name);
            }

            internal void Set(float angle)
            {
                if (bone != null) bone.localRotation = bindRotation * Quaternion.AngleAxis(angle, bendAxis);
            }
        }
    }
}
