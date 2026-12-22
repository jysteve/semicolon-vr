using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;

namespace Semicolon.Core
{
    // OpenXR aim poses can disappear when Quest switches between hands and controllers.
    // Joint poses remain usable for pointing and pinching when the aim device is absent.
    [NoAutoStaticsCleanup]
    public static class QuestHandInput
    {
        private static readonly List<XRHandSubsystem> Subsystems = new();
        private static XRHandSubsystem hands;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() { Refresh(); }

        public static void Refresh()
        {
            hands = null;
            Subsystems.Clear();
        }

        public static bool TryGetPalm(bool left, out Pose palm, out bool pinching)
        {
            palm = default;
            pinching = false;
            if (!TryGetTrackedHand(left, out XRHand hand) ||
                !hand.GetJoint(XRHandJointID.Palm).TryGetPose(out palm)) return false;
            if (hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose index) &&
                hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out Pose thumb))
                pinching = Vector3.Distance(index.position, thumb.position) < .035f;
            return true;
        }

        public static bool TryGetTrackedHand(bool left, out XRHand hand)
        {
            // The OpenXR feature's current subsystem is authoritative after a session restart.
            var current = HandTracking.subsystem;
            if (current != null && current.running) hands = current;
            if (hands != null && hands.running)
            {
                hand = left ? hands.leftHand : hands.rightHand;
                if (hand.isTracked) return true;
            }
            Subsystems.Clear();
            SubsystemManager.GetSubsystems(Subsystems);
            foreach (var subsystem in Subsystems)
            {
                if (!subsystem.running || subsystem == hands) continue;
                hand = left ? subsystem.leftHand : subsystem.rightHand;
                if (!hand.isTracked) continue;
                hands = subsystem;
                return true;
            }
            hand = default;
            return false;
        }

        private static MetaAimHand FindAimHand(bool left)
        {
            var device = left ? MetaAimHand.left : MetaAimHand.right;
            if (ValidAim(device)) return device;
            var usage = left ? UnityEngine.InputSystem.CommonUsages.LeftHand : UnityEngine.InputSystem.CommonUsages.RightHand;
            foreach (var candidate in InputSystem.devices)
            {
                if (candidate is not MetaAimHand aim || !ValidAim(aim)) continue;
                foreach (var candidateUsage in aim.usages)
                    if (candidateUsage == usage) return aim;
            }
            return null;
        }

        private static bool ValidAim(MetaAimHand device) => device != null && device.added &&
            device.isTracked.isPressed && ((MetaAimFlags)device.aimFlags.ReadValue() & MetaAimFlags.Valid) != 0;

        public static bool TryGetAim(bool left, out Pose aim, out bool pinching)
        {
            aim = default;
            pinching = false;
            MetaAimHand device = FindAimHand(left);
            if (device != null)
            {
                aim = new Pose(device.devicePosition.ReadValue(), device.deviceRotation.ReadValue());
                pinching = device.indexPressed.isPressed;
                if (TryGetPalm(left, out _, out bool jointPinch)) pinching |= jointPinch;
                return true;
            }
            if (!TryGetPalm(left, out Pose palm, out pinching)) return false;
            XRHand hand = left ? hands.leftHand : hands.rightHand;
            if (!hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose index)) return false;
            Vector3 forward = index.position - palm.position;
            if (forward.sqrMagnitude < .0001f) return false;
            aim = new Pose(palm.position, Quaternion.LookRotation(forward.normalized, Vector3.up));
            return true;
        }
    }
}
