using System;
using UnityEngine;
namespace Frontier
{
    public sealed class UnitRig:MonoBehaviour
    {
        [NonSerialized] public Transform LeftShoulder,RightShoulder,LeftElbow,RightElbow,LeftHand,RightHand,LeftLeg,RightLeg,WeaponPivot,Weapon;
        public WorkerEquipment WorkerEquipment;
        internal SkinnedTroopPose TroopPose;
        internal SkinnedMount178 Mount;
        internal Transform[] HorseSurfaces=Array.Empty<Transform>();
        internal Transform HorseBarding,HorseHeadBarding;
        internal Transform TorsoKit;
        internal Transform LeftShoulderKit,RightShoulderKit;
        internal UnitRig RidingCrew;
        public Transform BowStringUpper,BowStringLower;
        internal Transform CrossbowGuide;
        public Vector3 BowUpperTip=new Vector3(0,.88f,-.24f),BowLowerTip=new Vector3(0,-.88f,-.24f);
        public Transform ScoutBody;
        public Transform HealerBody,HealerBook;
        public bool Unarmed;
        public Transform Barrel,Carriage,LeftWheel,RightWheel,LeftHorseLeg,RightHorseLeg,RearLeftHorseLeg,RearRightHorseLeg;
        public Transform LeftKnee,RightKnee,HorseHead,HorseTail;
        public Transform DogJaw;
        public bool SwordAndShield,TwoHandedBlade,HeavyMaul,PickBody,GrenadeThrow,ElephantMount;
        public bool DualBlades,JavelinThrow,SlingThrow;
        internal bool RavineStride;
        public Transform Shield,Cargo,RepairWeapon;
        public Transform WorkerFirearm;
        public Transform SupplyCollectorWeapon;
        public Transform MeleeWeapon,GrenadeLauncher,ConstructionToolGrip;
        public Transform StandardSidearm,SovnyaSidearm;
        public Transform SecondaryWeapon;
        public Transform[] CartWheels=Array.Empty<Transform>();
        public float RiderSeatHeight=1.15f,ArtilleryTravelTilt=12,ArtilleryRecoil=.32f;
        Transform[] cached;Vector3[] initialPosition,initialScale;Quaternion[] initialRotation;
        AnimationPose lastPose;Quaternion basketOrientation;bool poseReady;
        float strideTime=float.NaN,sprintPhase;
        public int PoseApplicationCount { get; private set; }
        public bool FoldingPavise { get; private set; }
        internal void ResetStride(){strideTime=float.NaN;sprintPhase=0;}
        internal void ApplySprintStride(ref AnimationPose pose,float time)
        {
            if(!RavineStride)return;
            if(time<strideTime)ResetStride();
            if(!float.IsNaN(strideTime)&&pose.moving)
                sprintPhase+=Mathf.Min(time-strideTime,.25f)*pose.sprintPhaseRate;
            strideTime=time;
            pose.locomotionPhase+=sprintPhase;
        }
        public void CaptureInitialPose(){var bones=new System.Collections.Generic.List<Transform>{HealerBody,HealerBook,ScoutBody,LeftShoulder,RightShoulder,LeftElbow,RightElbow,LeftHand,RightHand,LeftLeg,RightLeg,LeftKnee,RightKnee,WeaponPivot,Weapon,ConstructionToolGrip,BowStringUpper,BowStringLower,Barrel,Carriage,LeftWheel,RightWheel,LeftHorseLeg,RightHorseLeg,RearLeftHorseLeg,RearRightHorseLeg,HorseHead,HorseTail,DogJaw,Shield,SecondaryWeapon};bones.AddRange(CartWheels);cached=bones.ToArray();initialPosition=new Vector3[cached.Length];initialRotation=new Quaternion[cached.Length];initialScale=new Vector3[cached.Length];for(int i=0;i<cached.Length;i++)if(cached[i]!=null){initialPosition[i]=cached[i].localPosition;initialRotation[i]=cached[i].localRotation;initialScale[i]=cached[i].localScale;}FoldingPavise=Shield!=null&&Shield.name=="Folding pavise";poseReady=false;}
        public void RestoreInitialPose(){poseReady=false;if(cached==null)return;for(int i=0;i<cached.Length;i++)if(cached[i]!=null){if(!cached[i].localPosition.Equals(initialPosition[i]))cached[i].localPosition=initialPosition[i];if(!cached[i].localRotation.Equals(initialRotation[i]))cached[i].localRotation=initialRotation[i];if(!cached[i].localScale.Equals(initialScale[i]))cached[i].localScale=initialScale[i];}}
        internal bool BeginPose(AnimationPose pose,bool mountChanged=false)
        {
            // Fixed-step simulation can present the same pose several times. A
            // basket also depends on world orientation while its carrier turns.
            var orientation=pose.tool==WorkerTool.Basket?transform.rotation:Quaternion.identity;
            if(poseReady&&!mountChanged&&UnitAnimation.SameRigPose(lastPose,pose)&&basketOrientation.Equals(orientation))return false;
            RestoreInitialPose();lastPose=pose;basketOrientation=orientation;poseReady=true;PoseApplicationCount++;return true;
        }
    }
}
