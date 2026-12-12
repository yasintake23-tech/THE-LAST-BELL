using System;
using UnityEngine;
using TheLastBell.Player;

namespace TheLastBell.Interaction
{
    public enum DeviceGripAction { Pickup, Carry, Inspect, ElectricalSeat, ElevatorSeat, Turn, Withdraw, Pocket }

    public enum GraspSurface { Authored, Flashlight, Festek }

    public enum AuthoredGrip { Relaxed, Open, Flashlight, DoorLever, DoorPull, Switch, Pickup, Carry, Seat, Turn, Withdraw, Pocket, Release, Button, Paper, CardPinch }

    [Serializable]
    public struct HandGripProfile
    {
        public AuthoredGrip pose;
        public GraspSurface surface;
        [Range(0f, 1f)] public float closure;
        public Vector3 elbowOffset;
        [Min(0f)] public float objectRadius;

        public float gripAheadOfKnuckles;
        public float palmPad;
        public float frontBias;

        public static HandGripProfile Handle => Make(AuthoredGrip.DoorPull, new Vector3(0.38f, 0.98f, 0.06f), 0.012f, 0.019f, 0.013f, 0.53f);
        public static HandGripProfile DoorLever => Make(AuthoredGrip.DoorLever, new Vector3(0.36f, 0.98f, 0.12f), 0.014f, 0.019f, 0.013f, 0.62f);
        public static HandGripProfile Lever => Make(AuthoredGrip.Switch, new Vector3(0.32f, 0.98f, 0.17f), 0.020f, 0.021f, 0.012f, 1f);
        public static HandGripProfile Button => Make(AuthoredGrip.Button, new Vector3(0.33f, 0.95f, 0.14f), 0.02f, 0f, 0f, 0f);
        public static HandGripProfile Card => Make(AuthoredGrip.CardPinch, new Vector3(.34f,.99f,.14f), .012f, 0f, 0f, 0f);
        public static HandGripProfile Paper => Make(AuthoredGrip.Paper, new Vector3(.34f, .91f, .18f), .02f, 0f, 0f, 0f);
        public static HandGripProfile Flashlight => Make(AuthoredGrip.Flashlight, new Vector3(0.37f, 0.95f, 0.09f), 0.0225f, 0.023f, 0.013f, 0f, GraspSurface.Flashlight);
        public static HandGripProfile Device => Make(AuthoredGrip.Carry, new Vector3(0.34f, 0.94f, 0.12f), 0.017f, 0.024f, 0.015f, 0f, GraspSurface.Festek);

        private static HandGripProfile Make(AuthoredGrip pose, Vector3 elbow, float radius, float ahead, float pad, float front, GraspSurface surface = GraspSurface.Authored) =>
            new HandGripProfile
            {
                pose = pose, surface = surface, closure = 1f, elbowOffset = elbow, objectRadius = radius,
                gripAheadOfKnuckles = ahead, palmPad = pad, frontBias = front
            };

        public static HandGripProfile ForDevice(DeviceGripAction action)
        {
            var grip = Device;
            switch (action)
            {
                case DeviceGripAction.Pickup:
                    grip.pose = AuthoredGrip.Pickup;
                    grip.elbowOffset = new Vector3(0.38f, 0.55f, 0.17f);
                    break;
                case DeviceGripAction.ElectricalSeat:
                case DeviceGripAction.ElevatorSeat:
                    grip.pose = AuthoredGrip.Seat;
                    grip.elbowOffset = new Vector3(0.32f, 0.96f, 0.17f);
                    break;
                case DeviceGripAction.Turn:
                case DeviceGripAction.Inspect:
                    grip.pose = AuthoredGrip.Turn;
                    break;
                case DeviceGripAction.Withdraw:
                    grip.pose = AuthoredGrip.Withdraw;
                    break;
                case DeviceGripAction.Pocket:
                    grip.pose = AuthoredGrip.Pocket;
                    break;
            }
            return grip;
        }

        public HandGripProfile Close(float factor)
        {
            var grip = this;
            grip.closure = Mathf.Clamp01(factor);
            return grip;
        }
    }

    public enum PhysicalContactPhase { Reserved, Approach, Align, Reach, Contact, Execute, Recover, Complete, Failed }

    // Owns the input lock while a mechanism approaches, reaches and follows a live contact point.
    public sealed class PhysicalContact
    {
        private readonly GameObject player;
        private readonly ProtagonistAnimationController animation;
        private readonly InteractionTarget profile;
        private readonly InteractionFocus focus;
        private readonly Component owner;
        private readonly PreferredInteractionHand hand;
        private Transform point;
        private readonly Transform heldDevice;
        private readonly InteractionApproach approach;
        private readonly FirstPersonController movement;
        private readonly bool wasCrouching;
        private static readonly AnimationCurve PickupWeight = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.36f, 0.62f, 1.65f, 1.65f),
            new Keyframe(0.72f, 0.97f, 0.55f, 0.55f), new Keyframe(1f, 1f, 0f, 0f));
        private float phaseTime;
        private float releaseWeight = 1f;

        public PhysicalContactPhase Phase { get; private set; }
        public bool Failed => Phase == PhysicalContactPhase.Failed;
        public bool Ready => Phase == PhysicalContactPhase.Contact || Phase == PhysicalContactPhase.Execute;
        public InteractionFocus Focus => focus;
        public static string ObstructionMessage => "Yol kapalı; etkileşim tamamlanamadı.";

        private PhysicalContact(GameObject actor, InteractionTarget target, InteractionFocus session, Component requester,
            Transform grip, Transform device)
        {
            player = actor;
            animation = actor.GetComponentInChildren<ProtagonistAnimationController>(true);
            profile = target;
            focus = session;
            owner = requester;
            point = grip;
            heldDevice = device;
            hand = target.PreferredHand == PreferredInteractionHand.Right ? PreferredInteractionHand.Right : PreferredInteractionHand.Left;
            approach = new InteractionApproach(actor, target, grip, session);
            movement = actor.GetComponent<FirstPersonController>();
            wasCrouching = movement != null && movement.IsCrouching;
        }

        public static PhysicalContact TryBegin(GameObject actor, InteractionTarget target, Component owner, Transform device = null, bool allowOccupiedHand = false, Transform doorFrame = null)
        {
            if (actor == null || target == null) return null;
            var animation = actor.GetComponentInChildren<ProtagonistAnimationController>(true);
            if (animation == null || (!allowOccupiedHand && animation.IsHoldingFestek && target.PreferredHand != PreferredInteractionHand.Right)) return null;
            Transform grip = target.GetHandTarget(actor.transform.position);
            var focus = InteractionFocus.Begin(actor, grip, owner, reserveHeading: true);
            if (doorFrame != null) focus?.FrameDoor(doorFrame);
            return focus == null ? null : new PhysicalContact(actor, target, focus, owner, grip, device);
        }

        public void FollowGrip(Transform grip)
        {
            if (Ready && grip != null) point = grip;
        }

        public void Step(float dt)
        {
            if (Failed || Phase == PhysicalContactPhase.Complete || dt <= 0f) return;
            if (profile == null || player == null || point == null || focus == null || !focus.IsOwnedBy(owner))
            {
                Fail("Etkileşim kesildi");
                return;
            }

            phaseTime += dt;
            switch (Phase)
            {
                case PhysicalContactPhase.Reserved:
                    SetPhase(PhysicalContactPhase.Approach);
                    return;
                case PhysicalContactPhase.Approach:
                    approach.Step(dt);
                    if (approach.Blocked) { Fail(approach.Failure ?? "Geçiş engellendi"); return; }
                    if (!approach.Arrived) return;
                    focus.AlignOnce(point.position);
                    if (movement != null && profile.RequiredPosture != RequiredInteractionPosture.Any)
                        movement.SetCrouch(profile.RequiredPosture == RequiredInteractionPosture.Crouching);
                    SetPhase(PhysicalContactPhase.Align);
                    return;
                case PhysicalContactPhase.Align:
                    // One shortest-arc turn. The deadline starts the reach without scheduling another walk or turn.
                    if (focus.HeadingError > 8f && phaseTime < 1.45f) return;
                    focus.FrameMovingContact();
                    SetPhase(PhysicalContactPhase.Reach);
                    return;
                case PhysicalContactPhase.Reach:
                    StepReach();
                    return;
                case PhysicalContactPhase.Contact:
                    SetPhase(PhysicalContactPhase.Execute);
                    break;
            }
            Pose(1f, 1f);
        }

        private void StepReach()
        {
            float duration = heldDevice != null ? 0.82f : Mathf.Max(0.50f, profile.ReachDuration);
            float progress = Mathf.Clamp01(phaseTime / duration);
            Vector3 timing = profile.HandTiming;
            float extension = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(timing.x, timing.y, progress));
            float closure = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(timing.z, 1f, progress));
            if (heldDevice == null)
            {
                // Read the previous evaluated IK pose before letting the fingers close.
                bool precise = profile.Grip.pose is AuthoredGrip.Button or AuthoredGrip.Paper or AuthoredGrip.CardPinch;
                float gap = profile.Grip.surface == GraspSurface.Flashlight && animation.RightHandSocket != null
                    ? Vector3.Distance(animation.RightHandSocket.position, point.position)
                    : animation.GripDistance(hand, point.position);
                bool touching = phaseTime > duration * 0.7f && gap <= (precise ? 0.024f : 0.050f);
                if (!touching && phaseTime < duration + 0.22f) closure = 0f;
                if (precise && !touching && phaseTime >= duration + 0.30f)
                {
                    // The clear-reach plan is the gameplay authority. A finger pose that misses a
                    // few centimetres must not cancel a mandatory button, card or paper action.
                    if (!InteractionApproach.HasClearReach(player, profile, point, report: true))
                    {
                        Fail("Parmak teması kurulamadı");
                        return;
                    }
                    touching = true;
                    closure = 1f;
                }
                Pose(extension, closure);
                if ((precise && !touching) || (closure < 0.99f && phaseTime < duration + 0.30f)) return;
            }
            else Pose(extension, closure);
            if (heldDevice != null) animation.SetLowReach(PickupWeight.Evaluate(progress));
            if (progress < 1f) return;

            // The planned, unobstructed stance is gameplay authority. Retargeted hand bones are presentation only.
            if (heldDevice != null && !InteractionApproach.HasClearReach(player, profile, point, report: true))
            {
                Fail("Parçaya uzanma yolu kapanmış");
                return;
            }
            SetPhase(PhysicalContactPhase.Contact);
        }

        private void Pose(float weight, float closure)
        {
            weight *= releaseWeight;
            HandGripProfile grip = profile.Grip.Close(closure * releaseWeight);
            bool touched;
            if (heldDevice != null)
            {
                animation.SetLowReach(weight);
                animation.PoseLeftHandForDevice(point.position, heldDevice.rotation, weight, grip);
                touched = animation.LeftHandFestekSocket != null &&
                    Vector3.Distance(animation.LeftHandFestekSocket.position, point.position) <= 0.115f;
            }
            else
            {
                if (profile.GuidedBend > 0f)
                    animation.SetLowReach(profile.GuidedBend * weight);
                if (hand == PreferredInteractionHand.Right && grip.surface == GraspSurface.Flashlight)
                {
                    animation.PoseRightHandForFlashlight(point.position, point.rotation, grip, weight);
                    touched = animation.RightHandSocket != null &&
                        Vector3.Distance(animation.RightHandSocket.position, point.position) <= .050f;
                }
                else
                {
                    animation.SetPhysicalContact(hand, point, grip, weight);
                    touched = animation.GripDistance(hand, point.position) <= 0.050f;
                }
            }
            focus.ReportContact(weight, touched);
        }

        public void BeginExecution() => SetPhase(PhysicalContactPhase.Execute);
        public void Interrupt(string reason) => Fail(reason);

        private void SetPhase(PhysicalContactPhase phase)
        {
            if (Phase == phase) return;
            Phase = phase;
            phaseTime = 0f;
            focus.Report(phase.ToString());
        }

        private void Fail(string reason)
        {
            Phase = PhysicalContactPhase.Failed;
            if (focus != null) focus.Report("Başarısız", reason);
        }

        public void Recover()
        {
            if (!Failed) SetPhase(PhysicalContactPhase.Recover);
            animation.ClearPhysicalContact(hand);
            if (heldDevice != null || profile.GuidedBend > 0f) animation.SetLowReach(0f);
            if (movement != null && movement.IsCrouching != wasCrouching &&
                profile.RequiredPosture != RequiredInteractionPosture.Any)
                movement.SetCrouch(wasCrouching);
        }

        public void RefreshGrip()
        {
            if (Ready) Pose(1f, 1f);
        }

        public void FadeContact(float amount)
        {
            releaseWeight = Mathf.Min(releaseWeight, Mathf.Clamp01(amount));
        }

        public void End(Transform nextFocus = null)
        {
            if (animation != null && profile != null) Recover();
            if (!Failed && focus != null) SetPhase(PhysicalContactPhase.Complete);
            if (focus == null || !focus.IsOwnedBy(owner)) return;
            if (nextFocus == null) focus.End();
            else focus.Follow(nextFocus);
        }
    }
}
