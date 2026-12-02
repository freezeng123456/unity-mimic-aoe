using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // The imported horse owns its skeleton. Rider weapons and gameplay still use UnitRig.
    public sealed class SkinnedMount178 : MonoBehaviour
    {
        static SkinnedUnitAsset installed;
        UnitRig driver;
        SkinnedUnitAnimation playback;
        Transform socket, rider;
        Vector3 pelvisAnchor;
        Quaternion saddleRest;
        float gaitSpeed, lastTime = float.NaN;
        UnitPoseState lastState;

        public Transform Horse => playback.transform;
        public Vector3 SaddlePosition => socket.position;
        public Transform Rider => rider;
        public SkinnedUnitAnimation Playback => playback;

        internal static void CaptureLegacySurfaces(Transform root, UnitRig rig)
        {
            var parts = new List<Transform>();
            foreach (Transform child in root) parts.Add(child);
            rig.HorseSurfaces = parts.ToArray();
        }

        internal static bool TryAttach(Transform root, UnitRig rig, EntityState entity)
        {
            if (rig.HorseSurfaces.Length == 0) return false;
            if (installed == null) installed = Resources.Load<SkinnedUnitAsset>("UnitVisuals/Warhorse178");
            if (installed == null || !installed.IsUsable(out _)) return false;

            var mount = root.gameObject.AddComponent<SkinnedMount178>();
            mount.driver = rig;
            mount.gaitSpeed = Mathf.Max(.5f, entity.def.speed) * 2.2f;
            mount.playback = installed.Create(root, entity.owner);
            mount.playback.ResetPlayback(0, entity.id);
            foreach (var bone in mount.playback.GetComponentsInChildren<Transform>())
                if (bone.name == "saddle_socket") mount.socket = bone;
            if (mount.socket == null) throw new System.InvalidOperationException("Warhorse requires saddle_socket");
            mount.saddleRest = Quaternion.Inverse(root.rotation) * mount.socket.rotation;

            // Keep civilization-specific horse clothing on the imported skeleton.
            foreach (var bone in mount.playback.GetComponentsInChildren<Transform>())
            {
                if (bone.name == "spine_01" && rig.HorseBarding != null)
                    rig.HorseBarding.SetParent(bone, true);
                if (bone.name == "head" && rig.HorseHeadBarding != null)
                    rig.HorseHeadBarding.SetParent(bone, true);
            }

            // Hide before batching so old tack cannot merge into the rider's armour.
            foreach (var surface in rig.HorseSurfaces)
                foreach (var renderer in surface.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (Transform child in root)
                if (child.name.StartsWith("Horse", System.StringComparison.Ordinal) ||
                    child.name is "Dark mane" or "Team saddle blanket" or "Saddle leather" or "Reins")
                    foreach (var renderer in child.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            rig.Mount = mount;
            return true;
        }

        internal void BindRider()
        {
            pelvisAnchor = driver.transform.InverseTransformPoint(driver.TroopPose.PelvisPosition);
            rider = new GameObject("Rider saddle follower").transform;
            rider.SetParent(driver.transform, false);
            var parts = new HashSet<Transform>
            {
                driver.TroopPose.Body.transform, driver.LeftShoulder, driver.RightShoulder,
                driver.LeftLeg, driver.RightLeg
            };
            foreach (Transform child in driver.transform)
                if (child.name == "Batched rig surface") parts.Add(child);
            foreach (var part in parts)
                if (part != null && part.parent == driver.transform) part.SetParent(rider, true);
            FinishPose();
        }

        internal bool PreparePose(AnimationPose pose, float simulationTime)
        {
            if (float.IsNaN(simulationTime)) simulationTime = pose.locomotionPhase / gaitSpeed;
            if (pose.state == UnitPoseState.Death) simulationTime = 0;
            // The shared player's unused Gather slot holds this mount's walking clip.
            var state = UnitPoseState.Idle;
            if (pose.moving) state = pose.stealth ? UnitPoseState.Gather : UnitPoseState.Move;
            if (lastTime == simulationTime && lastState == state) return false;
            playback.Apply(new AnimationPose { state = state }, simulationTime);
            lastTime = simulationTime;
            lastState = state;
            return true;
        }

        internal void BeginRiderPose()
        {
            if (rider == null) return;
            rider.localPosition = Vector3.zero;
            rider.localRotation = Quaternion.identity;
        }

        internal void FinishPose()
        {
            if (rider == null) return;
            var seat = driver.transform.InverseTransformPoint(socket.position);
            var orientation = Quaternion.Inverse(driver.transform.rotation) * socket.rotation;
            rider.localRotation = Quaternion.Slerp(Quaternion.identity, orientation * Quaternion.Inverse(saddleRest), .6f);
            rider.localPosition = seat + Vector3.up * .08f - rider.localRotation * pelvisAnchor;
        }
    }
}
