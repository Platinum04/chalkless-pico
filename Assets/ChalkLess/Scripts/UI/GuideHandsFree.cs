using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Hands;
using Command = ChalkLess.ChalkLessWorkspace.GuideCommand;

namespace ChalkLess.UI
{
    public sealed class GuideHandsFree : MonoBehaviour
    {
        private const float DwellSeconds = 1.25f;
        private const float PokeApproachMetres = 0.06f;
        private const float PokeReleaseMetres = 0.035f;
        private const float PokePressMetres = 0.007f;

        private ChalkLessWorkspace workspace;
        private Camera view;
        private Target[] tableTargets, wristTargets;
        private GameObject wristMenu;
        private TextMeshProUGUI dwellLabel;
        private Button dwellToggle;
        private bool dwellEnabled, wristVisible;
        private Target dwellTarget, completedDwell;
        private float dwellElapsed;
        private PokeState leftPoke, rightPoke;

        public void Configure(ChalkLessWorkspace owner, Camera camera, RectTransform guide, Button back, Button next)
        {
            workspace = owner;
            view = camera;
            tableTargets = new[] { new Target(back, Command.Back), new Target(next, Command.Next) };
            dwellToggle = SpatialUI.Button(guide, "Dwell off", 24, 4, 110, 28, ButtonKind.Secondary,
                () => { dwellEnabled = !dwellEnabled; ResetDwell(); }, fontSize: ChalkLessTheme.Small);
            dwellLabel = dwellToggle.GetComponentInChildren<TextMeshProUGUI>();

            var rect = SpatialUI.Panel("Wrist guide menu", transform, camera, new Vector2(300, 156),
                Vector3.zero, Quaternion.identity, null, out var group);
            wristMenu = group.gameObject;
            SpatialUI.Text(rect, "Wrist guide menu", 16, 10, 268, 25, ChalkLessTheme.Caption, ChalkLessTheme.TextPrimary);
            wristTargets = new[]
            {
                WristButton(rect, "Back", 16, 40, Command.Back),
                WristButton(rect, "Repeat", 106, 40, Command.Repeat),
                WristButton(rect, "Next", 196, 40, Command.Next),
                WristButton(rect, "Stitches", 16, 94, Command.ToggleStitchLines),
                WristButton(rect, "Labels", 106, 94, Command.ToggleLabels),
                WristButton(rect, "Pause", 196, 94, Command.Menu)
            };
        }

        private Target WristButton(RectTransform panel, string label, float x, float y, Command command)
        {
            var button = SpatialUI.Button(panel, label, x, y, 86, 50, ButtonKind.Secondary,
                () => workspace.DispatchGuideGesture(command));
            return new Target(button, command);
        }

        public bool UpdateTargets(Transform trackingSpace, XRHand left, XRHand right, bool enabled)
        {
            bool active = enabled && trackingSpace && view && workspace.CanAdvance;
            dwellToggle.interactable = active;
            UpdateWrist(trackingSpace, left, active);
            if (!active)
            {
                ResetDwell();
                leftPoke.Reset();
                rightPoke.Reset();
                return false;
            }

            bool nearLeft = UpdatePoke(trackingSpace, left, false, ref leftPoke);
            bool nearRight = UpdatePoke(trackingSpace, right, wristVisible, ref rightPoke);
            bool targeting = wristVisible || nearLeft || nearRight;
            if (!targeting && workspace.CanUseGuideGestures) targeting = UpdateDwell();
            else ResetDwell();
            return targeting;
        }

        private void UpdateWrist(Transform trackingSpace, XRHand hand, bool active)
        {
            wristVisible = false;
            if (active && hand.isTracked && Joint(hand, XRHandJointID.Wrist, out var wrist) &&
                Joint(hand, XRHandJointID.IndexProximal, out var index) && Joint(hand, XRHandJointID.LittleProximal, out var little))
            {
                var forward = (index + little) * 0.5f - wrist;
                var palmNormal = trackingSpace.TransformDirection(Vector3.Cross(index - little, forward).normalized);
                Vector3 position = trackingSpace.TransformPoint(wrist) + Vector3.up * 0.09f;
                Vector3 awayFromView = position - view.transform.position;
                wristVisible = Vector3.Dot(palmNormal, Vector3.up) > 0.65f &&
                    Vector3.Dot(awayFromView, view.transform.forward) > 0.15f && awayFromView.sqrMagnitude < 0.9f;
                if (wristVisible)
                {
                    wristMenu.transform.SetPositionAndRotation(position, Quaternion.LookRotation(awayFromView, view.transform.up));
                    wristMenu.transform.localScale = Vector3.one * (ChalkLessTheme.CanvasScale / transform.lossyScale.x);
                }
            }
            if (wristMenu.activeSelf != wristVisible) wristMenu.SetActive(wristVisible);
        }

        private bool UpdatePoke(Transform trackingSpace, XRHand hand, bool useWrist, ref PokeState state)
        {
            if (!hand.isTracked || !Joint(hand, XRHandJointID.IndexTip, out var position))
            {
                state.Reset();
                return false;
            }
            Vector3 finger = trackingSpace.TransformPoint(position);
            foreach (var target in useWrist ? wristTargets : tableTargets)
            {
                if (!target.Usable || !target.Contains(finger)) continue;
                float distance = -Vector3.Dot(finger - target.Rect.position, target.Rect.forward);
                if (distance < -PokePressMetres || distance > PokeApproachMetres) continue;
                if (state.Update(target, distance)) workspace.DispatchGuideGesture(target.Command);
                return true;
            }
            state.Reset();
            return false;
        }

        private bool UpdateDwell()
        {
            if (!dwellEnabled || !InputDevices.GetDeviceAtXRNode(XRNode.Head).TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || !tracked)
            {
                ResetDwell();
                return false;
            }
            var ray = new Ray(view.transform.position, view.transform.forward);
            Target lookedAt = null;
            foreach (var target in tableTargets)
            {
                if (target.Usable && new Plane(-target.Rect.forward, target.Rect.position).Raycast(ray, out float distance) &&
                    distance <= 2f && target.Contains(ray.GetPoint(distance)))
                {
                    lookedAt = target;
                    break;
                }
            }
            if (lookedAt != completedDwell) completedDwell = null;
            if (lookedAt != dwellTarget)
            {
                dwellTarget = lookedAt;
                dwellElapsed = 0;
            }
            if (dwellTarget == null || dwellTarget == completedDwell)
            {
                dwellLabel.text = "Dwell on";
                return lookedAt != null;
            }
            dwellElapsed += Time.unscaledDeltaTime;
            dwellLabel.text = $"Dwell {Mathf.Min(100, (int)(100 * dwellElapsed / DwellSeconds))}%";
            if (dwellElapsed >= DwellSeconds)
            {
                completedDwell = dwellTarget;
                workspace.DispatchGuideGesture(dwellTarget.Command);
            }
            return true;
        }

        private void ResetDwell()
        {
            dwellTarget = null;
            dwellElapsed = 0;
            dwellLabel.text = dwellEnabled ? "Dwell on" : "Dwell off";
        }

        private static bool Joint(XRHand hand, XRHandJointID id, out Vector3 position)
        {
            bool valid = hand.GetJoint(id).TryGetPose(out var pose);
            position = pose.position;
            return valid;
        }

        private sealed class Target
        {
            private readonly Button button;
            public RectTransform Rect => (RectTransform)button.transform;
            public bool Usable => button.IsActive() && button.IsInteractable();
            public Command Command { get; }

            public Target(Button target, Command command)
            {
                button = target;
                Command = command;
            }

            public bool Contains(Vector3 world)
            {
                var local = Rect.InverseTransformPoint(world);
                return Rect.rect.Contains(new Vector2(local.x, local.y));
            }
        }

        private struct PokeState
        {
            private Target target;
            private bool armed;

            public bool Update(Target current, float distance)
            {
                if (target != current) armed = false;
                target = current;
                if (distance >= PokeReleaseMetres) armed = true;
                if (!armed || distance > PokePressMetres) return false;
                armed = false;
                return true;
            }

            public void Reset() { target = null; armed = false; }
        }
    }
}
