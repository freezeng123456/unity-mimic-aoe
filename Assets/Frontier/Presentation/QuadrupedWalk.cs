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
        private bool initialized;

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
            if(!moving&&blend<=0)return;
            if(moving)phase=Mathf.Repeat(phase+stepDistance/strideLength,1);
            blend=Mathf.MoveTowards(blend,moving?1:0,deltaTime*8);
            // A small crouch gives the knees enough reach for a planted stride.
            transform.localPosition=Vector3.down*(strideLength*.095f*blend);
            if(blend<=0)
            {
                foreach(var leg in legs)leg.Reset();
                return;
            }

            var lead=distance>.001f?movement/distance*(strideLength*Stance*.5f):Vector3.zero;
            foreach(var leg in legs)leg.Apply(phase,blend,lead,toeClearance,terrain);
        }

        private sealed class Leg
        {
            private readonly Transform hip,knee,hoof;
            private readonly Vector3 upper,lower;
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
                upperLength=upper.magnitude;
                lowerLength=lower.magnitude;
                bend=Mathf.Sign(upper.z*lower.y-upper.y*lower.z);
            }

            public void Reset()
            {
                hasContact=wasSwinging=false;
                hip.localRotation=knee.localRotation=hoof.localRotation=Quaternion.identity;
            }

            public void Apply(float phase,float weight,Vector3 lead,float lift,MapLayout terrain)
            {
                var body=hip.parent;
                var rest=hip.localPosition+upper+lower;
                var neutral=body.TransformPoint(rest);
                var landing=neutral+lead;
                float step=Mathf.Repeat(phase+phaseOffset,1);
                float swing=Mathf.InverseLerp(Stance,1,step);
                bool swinging=swing>0;
                if(!hasContact||wasSwinging&&!swinging)
                {
                    contact=hasContact?landing:neutral;
                    contact.y=terrain.GroundHeight(new Vector2(contact.x,contact.z))+rest.y;
                    hasContact=true;
                }
                wasSwinging=swinging;

                var foot=contact;
                float arc=Mathf.Sin(swing*Mathf.PI);
                if(swinging)
                {
                    foot=Vector3.Lerp(contact,landing,swing*swing*(3-2*swing));
                    foot.y=terrain.GroundHeight(new Vector2(foot.x,foot.z))+rest.y+arc*lift;
                }
                var target=body.InverseTransformPoint(Vector3.Lerp(neutral,foot,weight))-hip.localPosition;
                float distance=Mathf.Clamp(target.magnitude,Mathf.Abs(upperLength-lowerLength)+.001f,upperLength+lowerLength-.001f);
                var axis=target.normalized;
                float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
                float height=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
                var joint=axis*along+Vector3.ProjectOnPlane(Vector3.back,axis).normalized*(height*bend);
                var upperTurn=Quaternion.FromToRotation(upper,joint);
                var lowerTurn=Quaternion.FromToRotation(lower,axis*distance-joint);
                hip.localRotation=upperTurn;
                knee.localRotation=Quaternion.Inverse(upperTurn)*lowerTurn;
                hoof.localRotation=Quaternion.Inverse(lowerTurn)*Quaternion.Euler(-arc*18*weight,0,0);
            }
        }
    }
}
