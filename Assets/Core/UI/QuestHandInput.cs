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
        private static readonly AimState LeftAim = new();
        private static readonly AimState RightAim = new();

        private sealed class AimState
        {
            public bool hasNativeCalibration, hasOpenAim, pressed, waitForRelease = true;
            public Pose nativeInPalm, lastOpenAim, heldAim;
            public Pose sampledAim;
            public bool sampled, sampledPressed;
            public int frame = -1;
            public void ResetTransient()
            {
                hasOpenAim = pressed = false;
                waitForRelease = true;
                frame = -1;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            LeftAim.hasNativeCalibration = RightAim.hasNativeCalibration = false;
            Refresh();
        }

        public static void Refresh()
        {
            hands = null;
            Subsystems.Clear();
            LeftAim.ResetTransient();
            RightAim.ResetTransient();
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

        private static MetaAimHand FindAimHand(bool left, bool requireValid)
        {
            var device = left ? MetaAimHand.left : MetaAimHand.right;
            if (TrackedAim(device, requireValid)) return device;
            var usage = left ? UnityEngine.InputSystem.CommonUsages.LeftHand : UnityEngine.InputSystem.CommonUsages.RightHand;
            foreach (var candidate in InputSystem.devices)
            {
                if (candidate is not MetaAimHand aim || !TrackedAim(aim, requireValid)) continue;
                foreach (var candidateUsage in aim.usages)
                    if (candidateUsage == usage) return aim;
            }
            return null;
        }

        private static bool TrackedAim(MetaAimHand device, bool requireValid) => device != null && device.added &&
            device.isTracked.isPressed &&
            (!requireValid || ((MetaAimFlags)device.aimFlags.ReadValue() & MetaAimFlags.Valid) != 0);

        // MenuPressed is a button event recognized by the Quest runtime.
        public static bool LeftSystemMenuPressed()
        {
            var device = FindAimHand(true, false);
            return device != null && ((MetaAimFlags)device.aimFlags.ReadValue() & MetaAimFlags.MenuPressed) != 0;
        }

        public static bool TryGetAim(bool left, out Pose aim, out bool pinching)
        {
            var state = left ? LeftAim : RightAim;
            if (state.frame != Time.frameCount)
            {
                state.frame = Time.frameCount;
                state.sampled = SampleAim(left, state, out state.sampledAim, out state.sampledPressed);
            }
            aim = state.sampledAim;
            pinching = state.sampledPressed;
            return state.sampled && !(left && LeftSystemMenuPressed());
        }

        private static bool SampleAim(bool left, AimState state, out Pose aim, out bool pinching)
        {
            aim = default;
            pinching = false;
            var device = FindAimHand(left, true);
            bool hasPalm = TryGetPalm(left, out var palm, out _);
            bool pressed = device != null && device.indexPressed.isPressed;
            if (hasPalm && TryGetTrackedHand(left, out var hand) &&
                hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var index) &&
                hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb))
                pressed |= Vector3.Distance(index.position, thumb.position) < (state.pressed ? .045f : .027f);

            if (device == null && !hasPalm)
            {
                state.pressed = state.hasOpenAim = false;
                state.waitForRelease = true;
                return false;
            }

            if (device != null)
            {
                aim = new Pose(device.devicePosition.ReadValue(), device.deviceRotation.ReadValue());
                if (hasPalm && !pressed)
                {
                    Quaternion inverse = Quaternion.Inverse(palm.rotation);
                    state.nativeInPalm = new Pose(inverse * (aim.position - palm.position), inverse * aim.rotation);
                    state.hasNativeCalibration = true;
                }
            }
            else if (state.hasNativeCalibration)
            {
                aim = new Pose(palm.position + palm.rotation * state.nativeInPalm.position,
                    palm.rotation * state.nativeInPalm.rotation);
            }
            else
            {
                // A shoulder-to-palm ray remains steady as the index and thumb curl.
                var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                bool hasHead = head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 headPosition);
                head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion headRotation);
                if (!hasHead) return false;
                Vector3 shoulder = headPosition + headRotation * new Vector3(left ? -.13f : .13f, -.24f, -.12f);
                Vector3 direction = palm.position - shoulder;
                if (direction.sqrMagnitude < .0001f) return false;
                aim = new Pose(palm.position, Quaternion.LookRotation(direction.normalized, Vector3.up));
            }

            if (state.waitForRelease)
            {
                if (!pressed) state.waitForRelease = false;
                else return true;
            }
            if (pressed)
            {
                if (!state.pressed) state.heldAim = state.hasOpenAim ? state.lastOpenAim : aim;
                aim = state.heldAim;
            }
            else
            {
                state.lastOpenAim = aim;
                state.hasOpenAim = true;
            }
            state.pressed = pressed;
            pinching = pressed;
            return true;
        }
    }
}
