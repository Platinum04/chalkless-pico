using System;
using System.Collections.Generic;
using ChalkLess.Core;
using UnityEngine;
using UnityEngine.XR;

namespace ChalkLess
{
    /// <summary>
    /// After Lock, compares the pattern's four fabric corners with where they were locked, measured in the headset's
    /// tracking space (the room). It catches the pattern sliding, turning or changing height in the room. It cannot
    /// see the cloth itself slip, so the tailor still re-aligns when the fabric moves.
    /// </summary>
    public sealed class FabricDriftWatch : IDisposable
    {
        private static readonly Vector3[] LocalCorners =
        {
            new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f),
            new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)
        };

        private readonly Transform fabric, room;
        private readonly Vector3[] locked = new Vector3[LocalCorners.Length];
        private readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
        private DriftMonitor monitor = new DriftMonitor();
        private bool recentred;

        public DriftStatus Status { get; private set; } = DriftStatus.Unverified;
        /// <summary>Largest corner movement since Lock.</summary>
        public double MovedMm { get; private set; }

        /// <param name="fabric">The fabric panel the pattern lies on.</param>
        /// <param name="room">The headset's tracking space, or null on desktop, where nothing is tracked.</param>
        public FabricDriftWatch(Transform fabric, Transform room)
        {
            this.fabric = fabric;
            this.room = room;
            if (!room) return;
            SubsystemManager.GetSubsystems(inputs);
            foreach (var input in inputs) input.trackingOriginUpdated += OnRecentred;
        }

        public void Dispose()
        {
            foreach (var input in inputs) input.trackingOriginUpdated -= OnRecentred;
            inputs.Clear();
        }

        /// <summary>Call at Lock: remembers where the corners are now.</summary>
        public void Begin()
        {
            for (int i = 0; i < locked.Length; i++) locked[i] = InRoom(i);
            monitor = new DriftMonitor();
            recentred = false;
            Tick(0);
        }

        /// <summary>Call every frame while locked and not re-aligning.</summary>
        public void Tick(double deltaSeconds)
        {
            double moved = 0;
            for (int i = 0; i < locked.Length; i++)
                moved = Math.Max(moved, Units.MetresToMm(Vector3.Distance(locked[i], InRoom(i))));
            MovedMm = moved;
            // After a recentre the old room frame is gone, and without head tracking there is nothing to measure against.
            Status = monitor.Update(recentred || !RoomTracked ? (double?)null : moved, deltaSeconds);
        }

        private Vector3 InRoom(int corner)
        {
            var world = fabric.TransformPoint(LocalCorners[corner]);
            return room ? room.InverseTransformPoint(world) : world;
        }

        private bool RoomTracked
        {
            get
            {
                if (!room) return true;
                const InputTrackingState pose = InputTrackingState.Position | InputTrackingState.Rotation;
                return InputDevices.GetDeviceAtXRNode(XRNode.Head).TryGetFeatureValue(CommonUsages.trackingState, out var state)
                    && (state & pose) == pose;
            }
        }

        private void OnRecentred(XRInputSubsystem _) => recentred = true;
    }
}
