using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // View-only boat animation. The owner supplies an evaluated simulation pose;
    // this component never moves the unit root or expands its collision radius.
    public sealed class BoatPresentationMotion : MonoBehaviour
    {
        public Transform SternOar,FishingGear,Rudder;
        public MeshRenderer Wake;
        public float HullLength=1.64f;
        internal const float SinkingSeconds=2.45f;
        internal const float DamagedThreshold=.70f;
        internal const float FloodingThreshold=.35f;
        internal static float ListSide(int entityId)=>(entityId&1)==0?1f:-1f;
        private Vector3 muzzle;
        internal bool HasMuzzle { get; private set; }
        internal bool FiresBroadside { get; private set; }

        internal void SetMuzzle(Vector3 localMuzzle, bool broadside = false)
        {
            muzzle=localMuzzle;
            FiresBroadside=broadside;
            HasMuzzle=true;
        }

        internal void SetMuzzle(Transform barrel, float boreLength)
        {
            SetMuzzle(transform.InverseTransformPoint(barrel.TransformPoint(Vector3.up*boreLength)));
        }

        internal Quaternion GunneryHeading(Quaternion bearing, Quaternion previousHeading)
        {
            if(!FiresBroadside)return bearing;
            var starboard=bearing*Quaternion.Euler(0,-90,0);
            var port=bearing*Quaternion.Euler(0,90,0);
            return Quaternion.Angle(previousHeading,starboard)<=Quaternion.Angle(previousHeading,port)?starboard:port;
        }

        internal Vector3 ShotOffset(Quaternion heading, Quaternion bearing,Quaternion hullAttitude)
        {
            var localMuzzle=muzzle;
            if(FiresBroadside&&Vector3.Dot(heading*Vector3.right,bearing*Vector3.forward)<0)
                localMuzzle.x=-localMuzzle.x;
            return heading*hullAttitude*localMuzzle;
        }
        readonly List<UnitRig> crew=new List<UnitRig>();
        readonly List<FittingMesh> fittings=new List<FittingMesh>();
        sealed class FittingMesh
        {
            internal Mesh Mesh;
            internal int[][] Intact,Damaged;
            internal float Threshold;
            internal bool ShowingDamage;
        }
        Quaternion oarRotation,gearRotation,rudderRotation;
        Vector3 gearPosition;
        MaterialPropertyBlock wakeProperties;
        static readonly int Phase=Shader.PropertyToID("_Phase");
        internal void RegisterFittings(Mesh mesh,int[][] intact,int[][] damaged,float threshold)
        {
            fittings.Add(new FittingMesh{Mesh=mesh,Intact=intact,Damaged=damaged,Threshold=threshold});
        }

        void ApplyFittingDamage(float health,bool sinking)
        {
            foreach(var fitting in fittings)
            {
                bool showDamage=sinking||health<=fitting.Threshold;
                if(showDamage==fitting.ShowingDamage)continue;
                var triangles=showDamage?fitting.Damaged:fitting.Intact;
                for(int i=0;i<triangles.Length;i++)
                    if(triangles[i]!=null)fitting.Mesh.SetTriangles(triangles[i],i,false);
                fitting.Mesh.RecalculateTangents();
                fitting.ShowingDamage=showDamage;
            }
        }
        internal void AddCrew(ArchitecturalGeometry fittings,Vector3 station,int owner,bool seated,string bodyId="deck_sailor")
        {
            var sailor=ProceduralArt.AddDeckCrew(transform,station,owner,seated,bodyId);
            if(sailor==null)return;
            crew.Add(sailor);
            if(seated)
                fittings.Box(station+new Vector3(0,.132f,-.04f),new Vector3(.31f,.264f,.30f),
                    ArchitecturalMaterials.Get(ArchitecturalMaterials.Surface.Wood,new Color(.30f,.20f,.12f)));

        }

        public void Capture()
        {
            if(SternOar!=null)oarRotation=SternOar.localRotation;
            if(FishingGear!=null){gearRotation=FishingGear.localRotation;gearPosition=FishingGear.localPosition;}
            if(Rudder!=null)rudderRotation=Rudder.localRotation;
            wakeProperties=new MaterialPropertyBlock();
        }
        public void Apply(AnimationPose pose,float simulationTime,bool fullSteam=false)
        {
            float stroke=Mathf.Sin(pose.locomotionPhase);
            if(SternOar!=null)SternOar.localRotation=oarRotation*Quaternion.Euler(pose.moving?stroke*10:0,pose.moving?Mathf.Cos(pose.locomotionPhase)*9:0,0);
            if(Rudder!=null)Rudder.localRotation=rudderRotation*Quaternion.Euler(0,pose.moving?stroke*8:0,0);
            if(FishingGear!=null)
            {
                float gather=pose.state==UnitPoseState.Gather?Mathf.Sin(pose.actionPhase*Mathf.PI*2):0;
                FishingGear.localRotation=gearRotation*Quaternion.Euler(gather*16,0,gather*4);
                FishingGear.localPosition=gearPosition+Vector3.up*gather*.09f;
            }
            for(int i=0;i<crew.Count;i++)
            {
                var sailor=crew[i];
                var crewPose=pose;
                if(!sailor.BeginPose(crewPose))continue;
                crewPose.moving=false;
                float reach=pose.state switch
                {
                    UnitPoseState.Gather=>Mathf.Sin(pose.actionPhase*2*Mathf.PI)*20,
                    UnitPoseState.Fire=>Mathf.Sin(pose.actionPhase*Mathf.PI)*-11,
                    _=>pose.moving?stroke*(i==0?7:-5):0
                };
                sailor.RightShoulder.localRotation*=Quaternion.Euler(reach,0,0);
                sailor.LeftShoulder.localRotation*=Quaternion.Euler(reach*.64f,0,0);
                sailor.TroopPose.Apply(crewPose);
            }
            if(Wake!=null)
            {
                bool show=pose.moving&&pose.state!=UnitPoseState.Death;
                Wake.enabled=show;
                if(show)
                {
                    Wake.transform.localScale=fullSteam?new Vector3(1.12f,1,1.3f):Vector3.one;
                    wakeProperties.SetFloat(Phase,simulationTime);
                    Wake.SetPropertyBlock(wakeProperties);
                }
            }
        }

        internal void ApplyHullPose(Quaternion heading,AnimationPose pose,float health,float deathElapsed,float time,int id)
        {
            float size=Mathf.InverseLerp(1.6f,2.55f,HullLength);
            float side=ListSide(id);
            bool sinking=pose.state==UnitPoseState.Death;
            ApplyFittingDamage(health,sinking);
            if(sinking)
            {
                float elapsed=Mathf.Clamp01(deathElapsed/SinkingSeconds);
                float growth=Mathf.SmoothStep(0,1,elapsed);
                float roll=side*Mathf.Lerp(74,49,size)*growth;
                float pitch=Mathf.Lerp(15,36,size)*growth;
                transform.localPosition=new Vector3(0,-HullLength*Mathf.Pow(elapsed,1.7f)*1.65f,0);
                transform.rotation=heading*Quaternion.Euler(pitch,0,roll);
                return;
            }
            float flooding=Mathf.SmoothStep(0,1,Mathf.InverseLerp(DamagedThreshold,.15f,health));
            float swell=Mathf.Sin(time*1.8f+id*.73f);
            float list=side*(flooding*Mathf.Lerp(16,12,size)+pose.hurt*5);
            transform.localPosition=new Vector3(0,swell*.023f-flooding*HullLength*.11f,0);
            transform.rotation=heading*Quaternion.Euler(pose.hurt*-4+swell*.9f,0,list+swell*1.4f);
            if(Wake!=null&&Wake.enabled)
                Wake.transform.SetPositionAndRotation(transform.parent.position,heading);
        }
    }
}
