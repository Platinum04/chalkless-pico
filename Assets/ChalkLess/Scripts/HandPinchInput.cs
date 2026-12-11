using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace ChalkLess
{
    /// <summary>
    /// Hands-free step control during guide setup: pinch and hold with the right hand for Next, the left hand for Back.
    /// The hold (not a quick pinch) keeps ordinary pinch-to-click on panels from skipping steps; a pinch must be
    /// released before it can fire again. Progress is exposed so the guide panel can draw a fill.
    /// </summary>
    public sealed class HandPinchInput : MonoBehaviour
    {
        public const float HoldSeconds = 0.6f;
        private const float PinchOn = 0.015f;
        private const float PinchOff = 0.03f;

        private readonly List<XRHandSubsystem> subsystems = new List<XRHandSubsystem>();
        private ChalkLessWorkspace workspace;
        private XRHandSubsystem hands;
        private Hold right, left;
        private UI.GuideHandsFree controls;
        private Transform trackingSpace;

        public void BindControls(UI.GuideHandsFree target, Transform space)
        {
            controls = target;
            trackingSpace = space;
        }

        public float NextProgress => right.Progress;
        public float BackProgress => left.Progress;
        public bool HandsTracked { get; private set; }

        public void Bind(ChalkLessWorkspace target) => workspace = target;

        private void Update()
        {
            if (hands == null || !hands.running)
            {
                subsystems.Clear();
                SubsystemManager.GetSubsystems(subsystems);
                hands = subsystems.Find(subsystem => subsystem.running);
            }
            bool active = workspace != null && workspace.CanUseGuideGestures && Application.isFocused;
            var rightHand = hands != null ? hands.rightHand : default;
            var leftHand = hands != null ? hands.leftHand : default;
            HandsTracked = rightHand.isTracked || leftHand.isTracked;
            bool targeted = controls && controls.UpdateTargets(trackingSpace, leftHand, rightHand, active);
            bool next = right.Update(active && !targeted ? rightHand : default);
            bool back = left.Update(active && !targeted ? leftHand : default);
            if (next && !back) workspace.DispatchGuideGesture(ChalkLessWorkspace.GuideCommand.Next);
            if (back && !next) workspace.DispatchGuideGesture(ChalkLessWorkspace.GuideCommand.Back);
        }

        private struct Hold
        {
            private bool pinched, fired, armed;
            private float held;

            public float Progress => pinched && !fired ? Mathf.Clamp01(held / HoldSeconds) : 0;

            /// <summary>Returns true once per pinch, when it has been held long enough.</summary>
            public bool Update(XRHand hand)
            {
                if (!hand.isTracked || !Distance(hand, out float distance))
                {
                    pinched = fired = armed = false;
                    held = 0;
                    return false;
                }
                if (!armed)
                {
                    armed = distance > PinchOff;
                    return false;
                }
                if (!pinched && distance < PinchOn)
                {
                    pinched = true;
                    held = 0;
                }
                else if (pinched && distance > PinchOff)
                {
                    pinched = fired = false;
                    held = 0;
                }
                if (!pinched || fired) return false;
                held += Time.unscaledDeltaTime;
                if (held < HoldSeconds) return false;
                fired = true;
                return true;
            }

            private static bool Distance(XRHand hand, out float distance)
            {
                distance = 0;
                if (!hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb) ||
                    !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var index)) return false;
                distance = Vector3.Distance(thumb.position, index.position);
                return true;
            }
        }
    }
}
