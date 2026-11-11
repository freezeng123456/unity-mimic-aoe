using UnityEngine;

namespace Frontier
{
    // The bow follows the skinned hand. The arrows in WorldView still follow the simulation.
    public sealed class LongbowVisual : MonoBehaviour
    {
        public Transform grip, drawHand, stave, launch, shaft;
        public SkinnedMeshRenderer limbs;
        public LineRenderer stringLine;

        public const float TipHeight = .82f;
        public const float RelaxedTip = -.094f;
        public const float DrawnTip = -.222f;

        public void Apply(AnimationPose pose, Transform facing)
        {
            bool aiming = !pose.melee && pose.state == UnitPoseState.PreparingAttack;
            bool firing = !pose.melee && pose.state == UnitPoseState.Fire;
            bool reloading = !pose.melee && pose.state == UnitPoseState.Reloading;
            float draw = aiming ? Mathf.SmoothStep(0, 1, pose.actionPhase) :
                firing ? Mathf.SmoothStep(1, 0, Mathf.Clamp01(pose.actionPhase * 6)) : 0;
            float raised = aiming || firing ? 1 : reloading ? .6f : 0;
            stave.SetPositionAndRotation(grip.position, facing.rotation *
                Quaternion.Euler(Mathf.Lerp(29, 0, raised), 0, Mathf.Lerp(42, 0, raised)));
            limbs.SetBlendShapeWeight(0, draw * 100);
            float tip = Mathf.Lerp(RelaxedTip, DrawnTip, draw);
            float height = TipHeight - draw * .035f;
            Vector3 freeString = new Vector3(0, 0, tip);
            Vector3 pulledString = stave.InverseTransformPoint(drawHand.position);
            Vector3 nock = Vector3.Lerp(freeString, pulledString, draw);
            stringLine.SetPosition(0, new Vector3(0, -height, tip));
            stringLine.SetPosition(1, nock);
            stringLine.SetPosition(2, new Vector3(0, height, tip));

            bool showArrow = aiming || reloading && pose.actionPhase > .68f;
            if (shaft.gameObject.activeSelf != showArrow) shaft.gameObject.SetActive(showArrow);
            if (!showArrow) return;
            Vector3 tail = stave.TransformPoint(nock);
            Vector3 along = launch.position - tail;
            if (along.sqrMagnitude < .0001f) return;
            shaft.SetPositionAndRotation(tail, Quaternion.LookRotation(along, facing.up));
            shaft.localScale = new Vector3(1, 1, along.magnitude + .21f);
        }
    }
}
