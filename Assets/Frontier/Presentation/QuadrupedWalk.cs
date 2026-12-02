using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // The stance portion travels backwards relative to the body at the same
    // rate as the body travels forwards. Only the swing portion lifts the hoof.
    public sealed class QuadrupedWalk : MonoBehaviour
    {
        private const float Stance=.64f;
        private readonly List<Leg> legs=new List<Leg>(4);
        private Vector3 previousPosition;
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
            phase=entity*.217f;
            blend=0;
            initialized=true;
            foreach(var leg in legs)leg.Apply(phase,0,strideLength,toeClearance);
        }

        internal void Observe(Vector3 position,float deltaTime)
        {
            var movement=position-previousPosition;
            previousPosition=position;
            movement.y=0;
            if(!initialized||movement.sqrMagnitude>4)
            {
                ResetMotion(position,0);
                return;
            }

            float distance=movement.magnitude;
            bool moving=distance>.001f;
            if(!moving&&blend<=0)return;
            if(moving)phase=Mathf.Repeat(phase+distance/strideLength,1);
            blend=Mathf.MoveTowards(blend,moving?1:0,deltaTime*8);
            foreach(var leg in legs)leg.Apply(phase,blend,strideLength,toeClearance);
        }

        private sealed class Leg
        {
            private readonly Transform hip,knee,hoof;
            private readonly Vector3 upper,lower;
            private readonly float phaseOffset,upperLength,lowerLength,bend;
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

            public void Apply(float phase,float weight,float stride,float lift)
            {
                if(weight<=0)
                {
                    hip.localRotation=knee.localRotation=hoof.localRotation=Quaternion.identity;
                    return;
                }

                float step=Mathf.Repeat(phase+phaseOffset,1);
                float swing=Mathf.InverseLerp(Stance,1,step);
                float travel=step<Stance?Stance*.5f-step:
                    Mathf.Lerp(-Stance*.5f,Stance*.5f,swing*swing*(3-2*swing));
                var target=upper+lower+new Vector3(0,Mathf.Sin(swing*Mathf.PI)*lift*weight,travel*stride*weight);
                float distance=Mathf.Clamp(target.magnitude,Mathf.Abs(upperLength-lowerLength)+.001f,upperLength+lowerLength-.001f);
                var axis=target.normalized;
                float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
                float height=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
                var joint=axis*along+new Vector3(0,-axis.z,axis.y)*height*bend;
                var upperTurn=Quaternion.FromToRotation(upper,joint);
                var lowerTurn=Quaternion.FromToRotation(lower,axis*distance-joint);
                hip.localRotation=upperTurn;
                knee.localRotation=Quaternion.Inverse(upperTurn)*lowerTurn;
                hoof.localRotation=Quaternion.Inverse(lowerTurn)*Quaternion.Euler(-Mathf.Sin(swing*Mathf.PI)*18*weight,0,0);
            }
        }
    }
}
