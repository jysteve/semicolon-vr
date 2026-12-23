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
<<<<<<< Updated upstream
=======
        private static readonly AimState LeftAim = new();
        private static readonly AimState RightAim = new();

        private sealed class AimState
        {
            public bool hasNativeCalibration, hasOpenAim, pressed, jointPressed, waitForRelease = true;
            public Pose nativeInPalm, lastOpenAim, heldAim;
            public Pose sampledAim;
            public bool sampled, sampledPressed;
            public int frame = -1;
            public void ResetTransient()
            {
                hasOpenAim = pressed = jointPressed = false;
                waitForRelease = true;
                frame = -1;
            }
        }
>>>>>>> Stashed changes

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
            var state = left ? LeftAim : RightAim;
            if (!TryGetTrackedHand(left, out XRHand hand) ||
                !hand.GetJoint(XRHandJointID.Palm).TryGetPose(out palm))
            {
                state.jointPressed = false;
                return false;
            }
            if (!TryReadJointPinch(hand, state, out pinching))
                pinching = FindAimHand(left, true)?.indexPressed.isPressed == true;
            return true;
        }

        private static bool TryReadJointPinch(XRHand hand, AimState state, out bool pinching)
        {
            pinching = false;
            if (!hand.isTracked ||
                !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose index) ||
                !hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out Pose thumb))
            {
                state.jointPressed = false;
                return false;
            }
            float distance = Vector3.Distance(index.position, thumb.position);
            if (float.IsNaN(distance) || float.IsInfinity(distance)) return false;
            pinching = distance < (state.jointPressed ? .045f : .027f);
            state.jointPressed = pinching;
            return true;
        }

        public static bool TryGetTrackedHand(bool left, out XRHand hand)
        {
            // The OpenXR feature's current subsystem is authoritative after a session restart.
            var current = HandTracking.subsystem;
            if (current != null && current.running)
            {
                if (hands != current)
                {
                    hands = current;
                    LeftAim.ResetTransient();
                    RightAim.ResetTransient();
                }
                hand = left ? current.leftHand : current.rightHand;
                return hand.isTracked;
            }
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

<<<<<<< Updated upstream
        private static bool ValidAim(MetaAimHand device) => device != null && device.added &&
            device.isTracked.isPressed && ((MetaAimFlags)device.aimFlags.ReadValue() & MetaAimFlags.Valid) != 0;
=======
        private static bool TrackedAim(MetaAimHand device, bool requireValid)
        {
            // A MetaAimHand can remain registered with its last state after the XR session pauses.
            if (device == null || !device.added || !device.enabled ||
                Time.realtimeSinceStartupAsDouble - device.lastUpdateTime > .5) return false;
            var flags = (MetaAimFlags)device.aimFlags.ReadValue();
            if (!requireValid) return (flags & (MetaAimFlags.Computed | MetaAimFlags.MenuPressed)) != 0;
            if (!device.isTracked.isPressed || (flags & MetaAimFlags.Valid) == 0) return false;
            Vector3 position = device.devicePosition.ReadValue();
            Quaternion rotation = device.deviceRotation.ReadValue();
            return !float.IsNaN(position.sqrMagnitude) && !float.IsInfinity(position.sqrMagnitude) &&
                Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .1f;
        }

        // MenuPressed is a button event recognized by the Quest runtime.
        public static bool LeftSystemMenuPressed()
        {
            var device = FindAimHand(true, false);
            return device != null && ((MetaAimFlags)device.aimFlags.ReadValue() & MetaAimFlags.MenuPressed) != 0;
        }
>>>>>>> Stashed changes

        public static bool TryGetAim(bool left, out Pose aim, out bool pinching)
        {
            aim = default;
            pinching = false;
<<<<<<< Updated upstream
            MetaAimHand device = FindAimHand(left);
=======
            var device = FindAimHand(left, true);
            bool hasPalm = TryGetPalm(left, out var palm, out bool jointPinch);
            // Fresh joint data takes precedence over the native button, which can stay pressed after resume.
            bool pressed = hasPalm ? jointPinch : device != null && device.indexPressed.isPressed;
            if (device != null && hasPalm &&
                (device.devicePosition.ReadValue() - palm.position).sqrMagnitude > .25f)
                device = null;

            if (device == null && !hasPalm)
            {
                state.pressed = state.hasOpenAim = false;
                state.waitForRelease = true;
                return false;
            }

>>>>>>> Stashed changes
            if (device != null)
            {
                aim = new Pose(device.devicePosition.ReadValue(), device.deviceRotation.ReadValue());
                pinching = device.indexPressed.isPressed;
                if (TryGetPalm(left, out _, out bool jointPinch)) pinching |= jointPinch;
                return true;
            }
<<<<<<< Updated upstream
            if (!TryGetPalm(left, out Pose palm, out pinching)) return false;
            XRHand hand = left ? hands.leftHand : hands.rightHand;
            if (!hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose index)) return false;
            Vector3 forward = index.position - palm.position;
            if (forward.sqrMagnitude < .0001f) return false;
            aim = new Pose(palm.position, Quaternion.LookRotation(forward.normalized, Vector3.up));
=======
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
                var camera = QuestConnectionPanel.Instance?.ViewCamera;
                if (camera)
                {
                    headPosition = camera.transform.localPosition;
                    headRotation = camera.transform.localRotation;
                    hasHead = true;
                }
                Vector3 direction = hasHead
                    ? palm.position - (headPosition + headRotation * new Vector3(left ? -.13f : .13f, -.24f, -.12f))
                    : palm.rotation * Vector3.forward;
                if (direction.sqrMagnitude < .0001f) direction = palm.rotation * Vector3.forward;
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
>>>>>>> Stashed changes
            return true;
        }
    }
}
