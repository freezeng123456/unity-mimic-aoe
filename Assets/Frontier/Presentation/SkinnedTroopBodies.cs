using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed class SkinnedTroopBodies : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string unit;
            public string civilization;
            public string variant;
            public GameObject prefab;
            public float scale=1;
            public bool tailoredUniform;
        }

        public Entry[] entries=Array.Empty<Entry>();
        static Dictionary<(string unit,string civilization,string variant),Entry> installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCatalog()=>installed=null;

        internal static string VariantFor(string unit,PlayerState player)
            => unit=="carolean"&&player?.technologies.Contains("guard_carolean")==true?"guard":null;

        internal static Entry Resolve(string id,string civilization=null,string variant=null)
        {
            id=id switch
            {
                // Reuse the existing rig and wardrobe. Equipment, team colors and
                // animation still come from the actual contingent's weapon and tags.
                "ally_cedar_warden"=>"ally_highland_rifle",
                "ally_cedar_pioneer"=>"ally_highland_guard",
                "ally_prairie_lancer" or "consulate_mission_lancers"=>"lancer",
                "ally_prairie_outrider"=>"dragoon",
                "ally_pontoon_pike"=>"ally_river_pike",
                "ally_pontoon_arquebus"=>"arquebusier",
                "ally_sound_guard"=>"ally_coastal_guard",
                "ally_sound_marine"=>"ally_coastal_marine",
                "ally_ferry_runner"=>"ally_river_guard",
                "ally_ferry_sharpshooter" or "consulate_mission_chasseur"=>"skirmisher",
                "consulate_mission_redcoat"=>"musketeer",
                "consulate_mission_cuirass"=>"cuirassier",
                "consulate_mission_pioneer"=>"rodelero",
                "consulate_mission_reiters"=>"consulate_ruyter",
                "consulate_mission_line"=>"russian_musketeer",
                "consulate_mission_cossack"=>"cossack",
                "consulate_mission_terco"=>"consulate_tercio",
                "consulate_mission_fusil"=>"janissary",
                World.RoadCarbineer or World.WharfPistolier=> "musketeer",
                World.ForestRifleman=> "skirmisher",
                World.DesertBowman=>"fulani_archer",
                World.DuneGuard or World.LeviedGunner=>"maigadi",
                World.Griot=>World.Abun,
                World.DesertRider=>"hausa_raider",
                World.SennarHorseman or World.YorubaEsoRider=>"lifidi_knight",
                World.YorubaLegionary=>"hausa_akan_musketeer",
                World.BerberNomad=>"villager",
                World.Harquebusier or World.MountedRifleman or World.ArmoredPistoleer=>"dragoon",
                World.ContractFusilier or World.HausaRedcoat=>"musketeer",
                World.Elmetto or World.Mameluke or World.RoyalHorseman=>"cuirassier",
                World.BarbaryCorsair=>"rodelero",
                World.Ronin=>"samurai",
                World.ContractCannoneer=>"abus",
                World.Gallowglass or World.CompanyLandsknecht=>"doppelsoldner",
                World.HighlandCompanyFoot=>"musketeer",
                World.CompanyStradiot=>"hussar",
                World.CompanyZouave or World.MoroccanZouave or World.MoroccanMarksman=>"skirmisher",
                World.MoroccanMuhbir=>"native_scout",
                World.MoroccanImam=>"imam",
                World.CompanyIronTroop=>"qiang_pikeman",
                World.CompanyManchu=>"keshik",
                World.RotaryCamel or World.GatlingCamel=>World.HausaBerberCamel,
                World.KanuriGuard=>"lifidi_knight",
                World.AskariCompany=>"maigadi",
                World.DahomeyAmazon=>"skirmisher",
                World.PassSpearman=>"qiang_pikeman",
                World.SeafarerFirelock=>"musketeer",
                World.PassHorseArcher=>World.CavalryArcher,
                World.SwissHalberdier=> "halberdier",
                World.BorderRider or World.SavoyardLancer=> "hussar",
                World.TidewayScout or World.CarpathianDragoon=> "dragoon",
                World.RussianPoleGuard=>World.Strelet,
                "malta_warden"=>"musketeer",
                "malta_surgeon"=>"priest",
                World.ItalianBillman=>"pike",
                World.AztecLakeGuide=>"native_scout",
                World.AztecLakeBowman=>"lakota_cetan_bow",
                World.AztecCausewayGuard or World.AztecSapper=>"lakota_club_warrior",
                World.HaudGuide=>"native_scout",
                World.HaudArcher=>"lakota_cetan_bow",
                World.HaudGuard=>"lakota_club_warrior",
                World.HaudMarksman=>"lakota_rifle_rider",
                World.IncaBowman or World.IncaPriestess=>"lakota_cetan_bow",
                World.IncaRunner or World.IncaCourier or World.IncaGuard or World.IncaWallCrew or World.IncaSlinger or World.IncaRavineRunner or World.IncaCordThrower or World.IncaMaulguard=>"lakota_club_warrior",
                World.AmericanSurveyor=>"explorer",
                World.AmericanRegular=>"musketeer",
                World.AmericanRifleman or World.SpanishCrossbowman or World.PortugueseCrossbowman or World.PortugueseOrdinanceRifleman=>"skirmisher",
                World.AmericanDragoon or World.SpanishConquistador or World.Californio=>"dragoon",
                World.MexicanSurveyor=>"explorer",
                World.MexicanGuard or World.TexasRegular or World.TexasMinuteman or World.TexasMarine=>"musketeer",
                World.MexicanRifleman or World.TexasSharpshooter or World.TexasVolunteer=>"skirmisher",
                World.MexicanVaquero=>"hussar",
                World.TexasGeneral=>"outrider",
                World.DanishScout=>"explorer",
                World.DanishStraitGuard=>"musketeer",
                World.DanishFjordRanger=>"skirmisher",
                World.PolishHetman or World.PolishBorderHorse or World.PolishLancer=>"hussar",
                World.PolishMarksman=>"skirmisher",
                World.PolishFrontierArcher=>World.CavalryArcher,
                World.PolishOrderFootman=>"halberdier",
                World.PolishLegionLine or World.PolishContinentalMilitia=>"musketeer",
                World.PolishGrenzer or World.PolishHonved or World.PolishSharpshooter=>"skirmisher",
                World.PolishMagyarHussar or World.PolishPulaskiUhlan=>"hussar",
                _=>id
            };
            if(installed==null)
            {
                installed=new Dictionary<(string,string,string),Entry>();
                var catalog=Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
                if(catalog!=null)foreach(var entry in catalog.entries)
                {
                    if(entry==null||entry.prefab==null||string.IsNullOrEmpty(entry.unit))continue;
                    installed[(entry.unit,entry.civilization??string.Empty,entry.variant??string.Empty)]=entry;
                }
            }
            string civ=civilization??string.Empty;
            if(!string.IsNullOrEmpty(variant))
            {
                if(installed.TryGetValue((id,civ,variant),out var exact))return exact;
                if(installed.TryGetValue((id,string.Empty,variant),out var sharedVariant))return sharedVariant;
            }
            if(installed.TryGetValue((id,civ,string.Empty),out var matching))return matching;
            return installed.TryGetValue((id,string.Empty,string.Empty),out var shared)?shared:null;
        }
    }

    public sealed class SkinnedTroopPose : MonoBehaviour
    {
        sealed class Limb
        {
            readonly Transform upper,lower,end,finger;
            readonly Quaternion upperRest,lowerRest,endRest,footFacing;
            readonly float upperLength,lowerLength;
            readonly Vector3 endpointRest;

            public Limb(Dictionary<string,Transform> bones,string side,bool arm,Transform facing)
            {
                upper=bones[(arm?"upperarm_":"thigh_")+side];
                lower=bones[(arm?"lowerarm_":"calf_")+side];
                end=bones[(arm?"hand_":"foot_")+side];
                if(arm)finger=bones["middle_01_"+side];
                upperRest=upper.localRotation;lowerRest=lower.localRotation;endRest=end.localRotation;
                endpointRest=facing.InverseTransformPoint(end.position);
                footFacing=Quaternion.Inverse(facing.rotation)*end.rotation;
                upperLength=Vector3.Distance(upper.position,lower.position);
                lowerLength=Vector3.Distance(lower.position,end.position);
            }

            public Vector3 Grip=>finger!=null?Vector3.Lerp(end.position,finger.position,.66f):end.position;
            public void AttachShoulder(Transform accessory,Transform facing)
            {
                Vector3 axis=(lower.position-upper.position).normalized;
                accessory.position=upper.position+axis*.011f;
                accessory.rotation=Quaternion.FromToRotation(-facing.up,axis)*facing.rotation;
                accessory.SetParent(upper,true);
            }

            public void Reset()
            {
                upper.localRotation=upperRest;lower.localRotation=lowerRest;end.localRotation=endRest;
            }

            public void AimArm(Transform shoulder,Transform elbow,Transform hand,Transform facing)
            {
                Vector3 start=upper.position;
                var reach=(hand.position-shoulder.position)*.90f;
                var hint=elbow.position-shoulder.position;
                // Resting arms need clearance around the coat. Leave directed
                // hand poses and two-handed actions on the animation targets.
                if(Vector3.Dot(reach.normalized,facing.up)<-.92f)
                {
                    float side=Mathf.Sign(Vector3.Dot(start-facing.position,facing.right));
                    float width=Vector3.Dot(reach,facing.right);
                    reach+=facing.right*(side*.055f-width);
                    hint+=facing.right*side*.035f-facing.forward*.07f;
                }
                Solve(start+reach,start+hint,facing.forward);
            }

            public void MatchGrip(Vector3 target,Vector3 elbowHint,Vector3 forward)
            {
                // The visible palm has an offset from the wrist. Refine the
                // wrist target after each solve as that offset rotates.
                for(int step=0;step<3;step++)Solve(end.position+target-Grip,elbowHint,forward);
            }

            public void SitInSaddle(Transform seated,float side)
            {
                // The old joint guide was made for short rigid legs. Use the
                // imported pelvis frame so the knees sit below the saddle rim.
                Solve(seated.TransformPoint(new Vector3(.355f*side,.411f,.091f)),
                    seated.TransformPoint(new Vector3(.38f*side,.855f,.355f)),seated.forward);
                end.rotation=seated.rotation*Quaternion.Euler(4,side*9,0)*footFacing;
            }

            public void AimLeg(Transform knee,Transform facing)
            {
                Vector3 ankle=knee.TransformPoint(new Vector3(0,-.24f,.015f));
                Solve(ankle,knee.position,facing.forward);
                end.rotation=facing.rotation*footFacing;
            }

            public void AimRunningFoot(float phase,bool sprint,Transform facing)
            {
                var ankle=endpointRest;
                ankle.z+=Mathf.Sin(phase)*(sprint?.29f:.23f);
                ankle.y+=Mathf.Max(0,Mathf.Cos(phase))*(sprint?.27f:.18f);
                Solve(facing.TransformPoint(ankle),upper.position+facing.forward*.55f-facing.up*.25f,facing.forward);
                end.rotation=facing.rotation*footFacing;
            }

            void Solve(Vector3 target,Vector3 kneeHint,Vector3 fallback)
            {
                // Hold both original segment lengths while matching the weapon or
                // ground contact. The hint controls which side the joint bends.
                Vector3 origin=upper.position,axis=target-origin;
                if(axis.sqrMagnitude<.000001f)return;
                float distance=Mathf.Clamp(axis.magnitude,Mathf.Abs(upperLength-lowerLength)+.0001f,upperLength+lowerLength-.0001f);
                axis.Normalize();
                Vector3 bend=Vector3.ProjectOnPlane(kneeHint-origin,axis);
                if(bend.sqrMagnitude<.000001f)bend=Vector3.ProjectOnPlane(fallback,axis);
                if(bend.sqrMagnitude<.000001f)bend=Vector3.Cross(axis,Vector3.right);
                float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
                float rise=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
                Vector3 joint=origin+axis*along+bend.normalized*rise;
                RotateTowards(upper,lower.position-upper.position,joint-origin);
                RotateTowards(lower,end.position-lower.position,origin+axis*distance-lower.position);
            }

            static void RotateTowards(Transform bone,Vector3 current,Vector3 wanted)
            {
                if(current.sqrMagnitude>.000001f&&wanted.sqrMagnitude>.000001f)
                    bone.rotation=Quaternion.FromToRotation(current,wanted)*bone.rotation;
            }
        }

        UnitRig driver;
        Transform body,pelvis,spine;
        Quaternion spineRest;
        Vector3 bodyRest;
        Limb leftArm,rightArm,leftLeg,rightLeg;
        bool mounted;

        public GameObject Body=>body.gameObject;
        internal Vector3 PelvisPosition=>pelvis.position;
        public Vector3 RightGrip=>rightArm.Grip;
        public Vector3 LeftGrip=>leftArm.Grip;

        internal void AttachToTorso(Transform accessory)=>accessory.SetParent(spine,true);
        internal void AttachToShoulder(Transform accessory,bool left)
            => (left?leftArm:rightArm).AttachShoulder(accessory,transform);

        internal void Initialize(UnitRig rig,SkinnedTroopBodies.Entry entry,int owner,bool rider)
        {
            driver=rig;mounted=rider;
            body=Instantiate(entry.prefab,transform,false).transform;
            body.name="Skinned troop body";
            body.localScale=Vector3.one*entry.scale;
            var bones=new Dictionary<string,Transform>(StringComparer.Ordinal);
            foreach(var node in body.GetComponentsInChildren<Transform>(true))
                if(!bones.ContainsKey(node.name))bones.Add(node.name,node);
            pelvis=bones["pelvis"];spine=bones["spine_02"];spineRest=spine.localRotation;
            leftArm=new Limb(bones,"l",true,transform);rightArm=new Limb(bones,"r",true,transform);
            leftLeg=new Limb(bones,"l",false,transform);rightLeg=new Limb(bones,"r",false,transform);
            if(mounted)
            {
                var hips=transform.InverseTransformPoint((rig.LeftLeg.position+rig.RightLeg.position)*.5f);
                hips.y=rig.RiderSeatHeight+.57f;
                hips.z+=.02f;
                body.position+=transform.TransformPoint(hips)-pelvis.position;
            }
            bodyRest=body.localPosition;
            var color=ProceduralArt.OwnerColor(owner);
            var block=new MaterialPropertyBlock();
            foreach(var renderer in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                for(int slot=0;slot<renderer.sharedMaterials.Length;slot++)
                {
                    var material=renderer.sharedMaterials[slot];
                    if(material==null||!material.HasProperty("_TeamMaskEnabled")||material.GetFloat("_TeamMaskEnabled")<.5f)continue;
                    block.Clear();renderer.GetPropertyBlock(block,slot);
                    block.SetColor("_TeamTint",color);block.SetFloat("_TeamTintEnabled",1);
                    renderer.SetPropertyBlock(block,slot);
                }
        }

        internal void Apply(AnimationPose pose)
        {
            float stride=pose.moving?Mathf.Sin(pose.locomotionPhase):0;
            float bob=pose.moving?(mounted?.05f:.024f)*Mathf.Abs(stride):0;
            if(mounted&&driver.Mount!=null)bob=0;
            float crouch=driver.ScoutBody!=null?driver.ScoutBody.localPosition.y:0;
            body.localPosition=bodyRest+Vector3.up*(bob+crouch);
            float lean=pose.stealth?16:pose.state is UnitPoseState.Build or UnitPoseState.Repair?10:
                pose.moving?pose.sprintPhaseRate>0?12:3:0;
            spine.localRotation=spineRest*Quaternion.Euler(lean,0,stride*3);
            leftArm.Reset();rightArm.Reset();leftLeg.Reset();rightLeg.Reset();
            leftArm.AimArm(driver.LeftShoulder,driver.LeftElbow,driver.LeftHand,transform);
            rightArm.AimArm(driver.RightShoulder,driver.RightElbow,driver.RightHand,transform);
            if(mounted&&driver.Mount!=null)
            {
                leftLeg.SitInSaddle(body,-1);
                rightLeg.SitInSaddle(body,1);
            }
            else if(driver.RavineStride&&pose.moving)
            {
                bool sprint=pose.sprintPhaseRate>0;
                leftLeg.AimRunningFoot(pose.locomotionPhase,sprint,transform);
                rightLeg.AimRunningFoot(pose.locomotionPhase+Mathf.PI,sprint,transform);
            }
            else
            {
                leftLeg.AimLeg(driver.LeftKnee,transform);rightLeg.AimLeg(driver.RightKnee,transform);
            }

            MoveGrip(driver.WeaponPivot);
            MoveGrip(driver.MeleeWeapon);
            if(driver.TwoHandedBlade)
            {
                var lowerGrip=driver.WeaponPivot.TransformPoint(Vector3.down*.28f);
                leftArm.MatchGrip(lowerGrip,driver.LeftElbow.position,transform.forward);
            }
            MoveGrip(driver.ConstructionToolGrip);
            MoveGrip(driver.HealerBook);
            MoveGrip(driver.SecondaryWeapon);
            if(driver.Shield!=null&&driver.Shield.parent==driver.LeftHand)
                driver.Shield.position+=leftArm.Grip-driver.LeftHand.position;
        }

        void MoveGrip(Transform grip)
        {
            if(grip==null)return;
            if(grip.parent==driver.LeftHand)grip.position=leftArm.Grip;
            else if(grip.parent==driver.RightHand)grip.position=rightArm.Grip;
        }
    }
}
