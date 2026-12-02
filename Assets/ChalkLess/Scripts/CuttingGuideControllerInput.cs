using UnityEngine;
using UnityEngine.XR;

namespace ChalkLess
{
    public sealed class CuttingGuideControllerInput : MonoBehaviour
    {
        private ChalkLessWorkspace workspace;
        private bool nextHeld;
        private bool backHeld;

        public void Bind(ChalkLessWorkspace target)
        {
            workspace = target;
        }

        private void OnEnable()
        {
            nextHeld = true;
            backHeld = true;
        }

        private void Update()
        {
            if (!workspace) return;
            var controller = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!controller.isValid)
            {
                nextHeld = true;
                backHeld = true;
                return;
            }

            bool nextPressed = RisingEdge(controller, CommonUsages.primaryButton, ref nextHeld);
            bool backPressed = RisingEdge(controller, CommonUsages.secondaryButton, ref backHeld);
            if (workspace.PickingCorners && nextPressed) workspace.ConfirmAimedCorner();
            if (!workspace.IsGuideVisible || nextPressed == backPressed) return;
            if (nextPressed) workspace.NextGuideStep();
            else workspace.PreviousGuideStep();
        }

        private static bool RisingEdge(InputDevice device, InputFeatureUsage<bool> usage, ref bool held)
        {
            if (!device.TryGetFeatureValue(usage, out bool pressed))
            {
                held = true;
                return false;
            }
            bool rising = pressed && !held;
            held = pressed;
            return rising;
        }
    }
}
