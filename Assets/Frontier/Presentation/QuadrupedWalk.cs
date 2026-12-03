using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // Keep each supporting hoof on the terrain while the body walks or turns.
    public sealed class QuadrupedWalk : MonoBehaviour
    {
        private const float Stance=.64f;
        private readonly List<Leg> legs=new List<Leg>(4);
        private Vector3 previousPosition;
        private Quaternion previousRotation;
        private float phase,blend;
        private bool initialized,standingPoseReady;

        internal float strideLength=1;
        internal float toeClearance=.13f;

        internal void AddLeg(Transform hip,Transform knee,Transform hoof,float offset)
        {
            legs.Add(new Leg(hip,knee,hoof,offset));
        }

        internal void ResetMotion(Vector3 position,int entity)
        {
            previousPosition=position;
            previousRotation=transform.rotation;
            transform.localPosition=Vector3.zero;
            phase=Mathf.Repeat(entity*.217f,1);
            blend=0;
            initialized=true;
            standingPoseReady=false;
            foreach(var leg in legs)leg.Reset();
        }

        internal void Observe(Vector3 position,float deltaTime,MapLayout terrain)
        {
            var movement=position-previousPosition;
            float turn=Quaternion.Angle(previousRotation,transform.rotation)*Mathf.Deg2Rad;
            previousPosition=position;
            previousRotation=transform.rotation;
            movement.y=0;
            if(!initialized||movement.sqrMagnitude>4)
            {
                ResetMotion(position,0);
                return;
            }

            float distance=movement.magnitude;
            float stepDistance=Mathf.Max(distance,turn*.45f);
            bool moving=stepDistance>.001f;
            if(!moving&&standingPoseReady)return;
            if(moving)
            {
                phase=Mathf.Repeat(phase+stepDistance/strideLength,1);
                standingPoseReady=false;
            }
            blend=Mathf.MoveTowards(blend,moving?1:0,deltaTime*8);
            float standingDrop=0;
            if(blend<1)
            {
                // Keep the downhill hoof within reach as the other knees bend.
                foreach(var leg in legs)
                    standingDrop=Mathf.Max(standingDrop,position.y-leg.RestGroundHeight(terrain));
                standingDrop=Mathf.Min(standingDrop,strideLength*.26f);
            }
            transform.localPosition=Vector3.down*Mathf.Lerp(standingDrop,strideLength*.095f,blend);
            if(blend<=0)
            {
                foreach(var leg in legs)leg.Stand(terrain);
                standingPoseReady=true;
                return;
            }

            var lead=distance>.001f?movement/distance*(strideLength*Stance*.5f):Vector3.zero;
            foreach(var leg in legs)leg.Apply(phase,blend,lead,toeClearance,terrain);
        }

        private sealed class Leg
        {
            private readonly Transform hip,knee,hoof;
            private readonly Vector3 upper,lower,rest;
            private readonly float phaseOffset,upperLength,lowerLength,bend;
            private Vector3 contact;
            private bool hasContact,wasSwinging;
            public Leg(Transform hip,Transform knee,Transform hoof,float phaseOffset)
            {
                this.hip=hip;
                this.knee=knee;
                this.hoof=hoof;
                this.phaseOffset=phaseOffset;
                upper=knee.localPosition;
                lower=hoof.localPosition;
                rest=hip.localPosition+upper+lower;
                upperLength=upper.magnitude;
                lowerLength=lower.magnitude;
                bend=Mathf.Sign(upper.z*lower.y-upper.y*lower.z);
            }

            public void Reset()
            {
                hasContact=wasSwinging=false;
                hip.localRotation=knee.localRotation=hoof.localRotation=Quaternion.identity;
            }

            public float RestGroundHeight(MapLayout terrain)
            {
                return GroundHeight(terrain,hip.parent.TransformPoint(rest));
            }

            public void Stand(MapLayout terrain)
            {
                Reset();
                var neutral=hip.parent.TransformPoint(rest);
                var foot=Grounded(terrain,neutral);
                if(Mathf.Abs(neutral.y-foot.y)>.001f)Pose(foot,0);
            }

            public void Apply(float phase,float weight,Vector3 lead,float lift,MapLayout terrain)
            {
                var neutral=hip.parent.TransformPoint(rest);
                var landing=neutral+lead;
                float step=Mathf.Repeat(phase+phaseOffset,1);
                float swing=Mathf.InverseLerp(Stance,1,step);
                bool swinging=swing>0;
                if(!hasContact||wasSwinging&&!swinging)
                {
                    contact=Grounded(terrain,hasContact?landing:neutral);
                    hasContact=true;
                }
                wasSwinging=swinging;

                var foot=contact;
                float arc=Mathf.Sin(swing*Mathf.PI);
                if(swinging)
                {
                    foot=Vector3.Lerp(contact,landing,swing*swing*(3-2*swing));
                    foot=Grounded(terrain,foot)+Vector3.up*(arc*lift);
                }
                Pose(weight<1?Vector3.Lerp(Grounded(terrain,neutral),foot,weight):foot,arc*18*weight);
            }

            private Vector3 Grounded(MapLayout terrain,Vector3 point)
            {
                point.y=GroundHeight(terrain,point)+rest.y;
                return point;
            }

            private static float GroundHeight(MapLayout terrain,Vector3 point)
            {
                return terrain.GroundHeight(new Vector2(point.x,point.z));
            }

            private void Pose(Vector3 foot,float pitch)
            {
                var target=hip.parent.InverseTransformPoint(foot)-hip.localPosition;
                float distance=Mathf.Clamp(target.magnitude,Mathf.Abs(upperLength-lowerLength)+.001f,upperLength+lowerLength-.001f);
                var axis=target.normalized;
                float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
                float height=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
                var joint=axis*along+Vector3.ProjectOnPlane(Vector3.back,axis).normalized*(height*bend);
                var upperTurn=Quaternion.FromToRotation(upper,joint);
                var lowerTurn=Quaternion.FromToRotation(lower,axis*distance-joint);
                hip.localRotation=upperTurn;
                knee.localRotation=Quaternion.Inverse(upperTurn)*lowerTurn;
                hoof.localRotation=Quaternion.Inverse(lowerTurn)*Quaternion.Euler(-pitch,0,0);
            }
        }
    }
}
