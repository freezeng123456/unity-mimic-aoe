using UnityEngine;

namespace Frontier
{
    public enum UnitPoseState { Idle,Move,Gather,Build,Repair,PreparingAttack,Fire,Reloading,Deploying,Death,Heal }
    public struct AnimationPose
    {
        public UnitPoseState state;
        public WorkerTool tool;
        public bool moving,melee,bow,polearm,deployed,reloading;
        public bool shielded,loadedCargo,sweepingMelee,stealth,grenadeLauncher,sovnya;
        public float locomotionPhase,actionPhase,hurt,death,sprintPhaseRate;
    }
    // Read-only pose evaluation. Event times come from the incremental presentation
    // event cursor, while cooldown/assembly timers remain simulation-owned.
    public static class UnitAnimation
    {
        public static AnimationPose Evaluate(EntityState entity,float time,float firedAt=-1000,float hurtAt=-1000,float deathAt=-1000,EntityState workTarget=null,bool assault=false,float attackWindup=-1,float attackPeriod=-1)
        {
            var pose=new AnimationPose{state=UnitPoseState.Idle};if(entity==null)return pose;
            float windup=attackWindup>=0?attackWindup:entity.def.windup;
            // ToggleMode changes the next attack's preference, while the simulation keeps
            // shotMelee locked for the prepared strike and its committed recovery period.
            bool committedAttack=entity.fireAt>=0||time<entity.attackReadyAt||time-firedAt>=0&&time-firedAt<.22f;
            pose.melee=assault||(committedAttack?entity.shotMelee:entity.forceMelee)||entity.def.damageKind==DamageKind.Melee;
            pose.bow=ProceduralArt.UsesBow(entity.def.id);pose.polearm=entity.def.id=="pike"||entity.def.id=="escort"||entity.def.id=="shield_guard"||entity.def.id=="halberdier"||entity.def.id=="ally_pontoon_pike"||entity.def.id=="ally_prairie_lancer"||entity.def.id=="ally_highland_guard"||entity.def.id=="ally_river_pike"||entity.def.id=="ally_coastal_marine"||entity.def.id=="lancer"||entity.def.id=="uhlan"||entity.def.id=="naginata"||entity.def.id=="consulate_yamabushi"||entity.def.id=="consulate_tercio"||entity.def.id=="consulate_garrochista"||entity.def.id=="meiji_uhlan"||entity.def.id=="qiang_pikeman"||entity.def.id=="mahout_lancer"||entity.def.id=="lakota_tokala"||entity.def.id=="lakota_war_chief"||entity.def.id is World.MexicanVaquero or World.PolishLancer or World.PolishOrderFootman;pose.deployed=entity.isDeployed;
            pose.polearm|=entity.def.id is "consulate_mission_terco" or "consulate_mission_lancers";
            pose.polearm|=entity.def.id=="lifidi_knight"||entity.def.id=="azap"&&pose.melee;
            pose.polearm|=pose.melee&&ProceduralArt.EthiopianJavelin122(entity.def.id);
            pose.polearm|=pose.melee&&entity.def.id==World.IncaRunner;
            pose.polearm|=entity.def.id is World.RussianPoleGuard or World.ItalianBillman or World.AztecCausewayGuard or World.AztecSapper or
                World.HaudGuard or World.IncaGuard or World.IncaWallCrew or World.SwissHalberdier or World.SavoyardLancer or World.PassSpearman or World.SennarHorseman or World.RoyalHorseman;
            pose.stealth=entity.stealth;
            pose.shielded=entity.shielded;pose.loadedCargo=entity.cargoPaid.food+entity.cargoPaid.wood+entity.cargoPaid.coin>0;
            pose.sweepingMelee=entity.def.meleeSplash>0;
            pose.hurt=Mathf.Clamp01(1-(time-hurtAt)/.2f);
            if(!entity.Alive){pose.state=UnitPoseState.Death;pose.death=Mathf.Clamp01((time-deathAt)/.65f);return pose;}
            bool moving=(entity.status=="Moving"||entity.status=="Scouting"||entity.def.id=="caravan")&&(entity.position-entity.previousPosition).sqrMagnitude>.0001f;
            float gaitSpeed=entity.def.speed*(entity.stealth&&entity.def.canStealth?entity.def.stealthSpeedMultiplier:1);
            if(World.RavineSprintActive(entity,time))pose.sprintPhaseRate=World.RavineSprintSpeed*2.2f;
            if(ProceduralArt.IsIndianElephant118(entity.def.id))gaitSpeed*=.65f;
            pose.moving=moving;pose.locomotionPhase=time*Mathf.Max(.5f,gaitSpeed)*2.2f+entity.id*.6f;
            pose.reloading=entity.fireAt<0&&time<entity.attackReadyAt;
            if(time-firedAt>=0&&time-firedAt<.22f)
            {pose.state=UnitPoseState.Fire;pose.actionPhase=(time-firedAt)/.22f;}
            else if(entity.fireAt>=time&&entity.fireAt>=0)
            {pose.state=UnitPoseState.PreparingAttack;pose.actionPhase=1-Mathf.Clamp01((entity.fireAt-time)/Mathf.Max(.1f,windup));}
            else if(entity.deployUntil>time&&!entity.isDeployed)
            {pose.state=UnitPoseState.Deploying;pose.actionPhase=1-Mathf.Clamp01((entity.deployUntil-time)/2);}
            else if(moving)pose.state=UnitPoseState.Move;
            else if(entity.IsWorkingAt(time)&&(entity.work.kind is WorkKind.Heal or WorkKind.Convert)||
                entity.def.id==World.Griot&&entity.status=="Inspiring")
            {pose.state=UnitPoseState.Heal;pose.actionPhase=Mathf.Repeat(time*.65f+entity.id*.13f,1);}
            else if(entity.IsWorkingAt(time))
            {
                pose.state=entity.work.kind==WorkKind.Gather?UnitPoseState.Gather:entity.work.kind==WorkKind.Build||entity.work.kind==WorkKind.Manufacture?UnitPoseState.Build:UnitPoseState.Repair;
                pose.tool=entity.work.kind!=WorkKind.Gather?WorkerTool.Hammer:workTarget?.def.id=="tree"?WorkerTool.Axe:
                    workTarget?.def.id is "mine" or "mountain_monastery"?WorkerTool.Pick:WorkerTool.Basket;
                pose.actionPhase=Mathf.Repeat(time*(pose.tool==WorkerTool.Hammer?1.3f:pose.tool==WorkerTool.Pick?.85f:1.1f)+entity.id*.13f,1);
            }
            else if(pose.reloading)pose.state=UnitPoseState.Reloading;
            if(pose.reloading&&pose.state!=UnitPoseState.Fire&&pose.state!=UnitPoseState.PreparingAttack&&pose.tool==WorkerTool.None)
            {
                float period=attackPeriod>=0?attackPeriod:World.AttackInterval(entity.def,pose.melee);
                float began=entity.attackReadyAt-Mathf.Max(period,windup+.1f)+windup;
                pose.actionPhase=Mathf.InverseLerp(began,entity.attackReadyAt,time);
            }
            if(entity.Worker&&(entity.def.id!="coureur"||pose.melee)&&(pose.state==UnitPoseState.PreparingAttack||pose.state==UnitPoseState.Fire||pose.state==UnitPoseState.Reloading))pose.tool=WorkerTool.Axe;
            return pose;
        }
        public static void Apply(UnitRig rig,AnimationPose pose,float simulationTime=float.NaN)
        {
            if(rig==null)return;
            bool mountChanged=rig.Mount!=null&&rig.Mount.PreparePose(pose,simulationTime);
            if(!rig.BeginPose(pose,mountChanged))return;
            rig.Mount?.BeginRiderPose();
            rig.WorkerEquipment?.Show(pose.tool);
            SetActive(rig.RepairWeapon,pose.tool==WorkerTool.None);
            SetActive(rig.WorkerFirearm,pose.tool==WorkerTool.None);
            bool collectingSupplies=rig.SupplyCollectorWeapon!=null&&pose.state==UnitPoseState.Gather;
            SetActive(rig.SupplyCollectorWeapon,!collectingSupplies);
            SetActive(rig.HealerBook,pose.state!=UnitPoseState.Gather);
            if(rig.MeleeWeapon!=null)
            {
                bool combatEquipment=!collectingSupplies&&(pose.tool==WorkerTool.None||rig.ConstructionToolGrip==null);
                SetActive(rig.Weapon,combatEquipment&&!pose.melee&&!pose.grenadeLauncher);
                SetActive(rig.MeleeWeapon,combatEquipment&&pose.melee);
                SetActive(rig.GrenadeLauncher,combatEquipment&&!pose.melee&&pose.grenadeLauncher);
                SetActive(rig.StandardSidearm,!pose.sovnya);
                SetActive(rig.SovnyaSidearm,pose.sovnya);
            }
            SetActive(rig.Cargo,pose.loadedCargo);
            if(rig.Shield!=null&&rig.FoldingPavise)
            {rig.Shield.localPosition=pose.shielded?new Vector3(0,.68f,.51f):new Vector3(-.48f,.90f,.06f);rig.Shield.localRotation=Quaternion.Euler(0,pose.shielded?0:65,0);}
            foreach(var wheel in rig.CartWheels)if(pose.moving)Rotate(wheel,0,pose.locomotionPhase*57,0);
            float stride=Mathf.Sin(pose.locomotionPhase),recoil=pose.state==UnitPoseState.Fire?Mathf.Sin(pose.actionPhase*Mathf.PI):0;
            bool mounted=rig.LeftHorseLeg!=null,gun=rig.Barrel!=null;
            if(mounted&&pose.moving)
            {
                float step=stride*(rig.ElephantMount?14:24);
                Rotate(rig.LeftHorseLeg,step,0,0);Rotate(rig.RearRightHorseLeg,step,0,0);
                Rotate(rig.RightHorseLeg,-step,0,0);Rotate(rig.RearLeftHorseLeg,-step,0,0);
                Rotate(rig.HorseHead,stride*3,0,0);Rotate(rig.HorseTail,0,stride*12,0);
            }
            if(rig.ElephantMount&&pose.melee&&(pose.state==UnitPoseState.PreparingAttack||pose.state==UnitPoseState.Fire))
            {
                float stamp=pose.state==UnitPoseState.PreparingAttack?pose.actionPhase:1-pose.actionPhase;
                Rotate(rig.HorseHead,-13*stamp,0,0);
                Rotate(rig.LeftHorseLeg,15*stamp,0,0);Rotate(rig.RightHorseLeg,11*stamp,0,0);
            }
            if(gun)
            {
                if(rig.Barrel!=null){rig.Barrel.localPosition-=(rig.Barrel.localRotation*Vector3.up)*recoil*rig.ArtilleryRecoil;rig.Barrel.localRotation*=Quaternion.Euler(pose.deployed?0:pose.state==UnitPoseState.Deploying?rig.ArtilleryTravelTilt*(1-pose.actionPhase):rig.ArtilleryTravelTilt,0,0);}
                if(pose.moving){Rotate(rig.LeftWheel,0,pose.locomotionPhase*57,0);Rotate(rig.RightWheel,0,pose.locomotionPhase*57,0);}
                if(rig.TroopPose!=null)
                {
                    Rotate(rig.LeftShoulder,-recoil*9,0,0);
                    Rotate(rig.RightShoulder,-recoil*12,0,0);
                    rig.TroopPose.Apply(pose);
                }
                return;
            }
            if(pose.stealth&&rig.ScoutBody!=null)
            {
                rig.ScoutBody.localPosition+=Vector3.down*.13f;
                Rotate(rig.LeftLeg,-16,0,0);Rotate(rig.RightLeg,-16,0,0);
                Rotate(rig.LeftKnee,28,0,0);Rotate(rig.RightKnee,28,0,0);
            }
            if(pose.moving&&!mounted)
            {
                Rotate(rig.LeftLeg,stride*28,0,0);Rotate(rig.RightLeg,-stride*28,0,0);
                if(rig.RavineStride&&rig.TroopPose==null)
                {
                    float lift=Mathf.Cos(pose.locomotionPhase);
                    Rotate(rig.LeftKnee,Mathf.Max(0,lift)*43,0,0);
                    Rotate(rig.RightKnee,Mathf.Max(0,-lift)*43,0,0);
                }
            }
            if(rig.DogJaw!=null)
            {
                float bite=pose.state==UnitPoseState.PreparingAttack?pose.actionPhase:pose.state==UnitPoseState.Fire?1-pose.actionPhase:0;
                Rotate(rig.DogJaw,29*bite,0,0);
                Rotate(rig.HorseHead,-11*bite,0,0);
                rig.HorseHead.localPosition+=Vector3.forward*(.10f*bite);
                return;
            }
            if(pose.state==UnitPoseState.Heal)
            {
                // Medical work is a book and open-hand gesture, never a repair hammer.
                float breath=Mathf.Sin(pose.actionPhase*Mathf.PI*2);
                float reach=Mathf.Cos(pose.actionPhase*Mathf.PI*2);
                if(rig.HealerBody!=null)rig.HealerBody.localPosition+=Vector3.up*(breath*.012f);
                Arm(rig,true,new Vector3(-.23f,1.03f,.39f));
                // A small, readable forward reach accompanies the raised palm.
                // Two axes avoid the near-static sine trough of the old 3.5 cm
                // vertical-only breath; all targets remain inside arm reach.
                Arm(rig,false,new Vector3(.27f+reach*.035f,1.23f+breath*.07f,.47f+reach*.10f));
                if(rig.HealerBook!=null)rig.HealerBook.rotation=rig.transform.rotation*Quaternion.Euler(-18,0,-8);
            }
            else if(pose.state==UnitPoseState.Gather||pose.state==UnitPoseState.Build||pose.state==UnitPoseState.Repair)
            {
                WorkerPose(rig,pose);
            }
            else if(pose.state==UnitPoseState.PreparingAttack||pose.state==UnitPoseState.Fire)
            {
                if(pose.polearm)
                {
                    float thrust=pose.state==UnitPoseState.Fire?.1f*Mathf.Sin(pose.actionPhase*Mathf.PI):0;
                    Arm(rig,false,new Vector3(mounted?.31f:.18f,1.07f,.3f+thrust));
                    Arm(rig,true,mounted?new Vector3(-.2f,1.04f,.45f):new Vector3(.18f,1.07f,.51f+thrust));
                    WeaponRotation(rig,Quaternion.Euler(90,0,0));
                }
                else if(pose.melee)
                {
                    float swing=pose.state==UnitPoseState.Fire?pose.actionPhase:0;
                    if(rig.Unarmed)
                    {
                        Arm(rig,true,new Vector3(-.23f,1.19f,.30f));
                        Arm(rig,false,new Vector3(.21f,1.20f,.29f+.35f*Mathf.Sin(swing*Mathf.PI)));
                    }
                    else if(rig.HeavyMaul)
                    {
                        float lift=pose.state==UnitPoseState.PreparingAttack?pose.actionPhase:1;
                        Vector3 grip=Vector3.Lerp(new Vector3(.25f,1.12f,.35f),new Vector3(.37f,1.56f,.20f),lift);
                        Arm(rig,false,Vector3.Lerp(grip,new Vector3(-.15f,1.18f,.47f),swing));
                        WeaponRotation(rig,Quaternion.Euler(Mathf.Lerp(31,10,lift)+swing*92,
                            Mathf.Lerp(10,-53,lift)+swing*108,-25));
                    }
                    else
                    {
                        Arm(rig,false,new Vector3(.24f+(pose.sweepingMelee?.3f*Mathf.Sin(swing*Mathf.PI):0),1.48f-.5f*swing,.3f));
                        var swingRotation=Quaternion.Euler(Mathf.Lerp(20,125,swing),pose.sweepingMelee?Mathf.Lerp(-40,40,swing):0,-20);
                        WeaponRotation(rig,swingRotation);
                        if(pose.sovnya&&rig.SovnyaSidearm!=null)
                            rig.MeleeWeapon.rotation=rig.transform.rotation*swingRotation;
                        if(rig.DualBlades)
                            Arm(rig,true,Vector3.Lerp(new Vector3(-.38f,1.09f,.21f),new Vector3(-.27f,1.47f,.61f),Mathf.Sin(swing*Mathf.PI)));
                    }
                }
                else if(pose.bow)
                {
                    float draw=pose.state==UnitPoseState.Fire?1-recoil:Mathf.Clamp01(pose.actionPhase);
                    Arm(rig,true,new Vector3(-.22f,1.28f,.65f));
                    WeaponRotation(rig,Quaternion.identity);
                    var grip=rig.transform.InverseTransformPoint(rig.LeftHand.position);
                    var nock=new Vector3(grip.x,grip.y,grip.z+rig.BowUpperTip.z-.32f*draw);
                    Arm(rig,false,nock-new Vector3(0,RiderHeight(rig),0));
                }
                else if(rig.CrossbowGuide!=null)
                {
                    var grip=new Vector3(.11f,1.24f,.34f-.025f*recoil);
                    Arm(rig,false,grip);
                    Arm(rig,true,grip+new Vector3(0,-.027f,.31f));
                    WeaponRotation(rig,Quaternion.identity);
                }
                else if(rig.SlingThrow)
                {
                    bool releasing=pose.state==UnitPoseState.Fire;
                    float spin=Mathf.Clamp01(pose.actionPhase)*Mathf.PI*4;
                    float phase=releasing?pose.actionPhase:0;
                    Arm(rig,false,Vector3.Lerp(new Vector3(.31f,1.67f,-.04f),new Vector3(.36f,1.44f,.64f),phase));
                    Arm(rig,true,new Vector3(-.31f,1.23f,.34f));
                    WeaponRotation(rig,releasing?Quaternion.Euler(65+phase*52,0,-23):
                        Quaternion.Euler(36,spin*Mathf.Rad2Deg,22));
                }
                else if(rig.JavelinThrow)
                {
                    float release=pose.state==UnitPoseState.Fire?pose.actionPhase:0;
                    Arm(rig,false,Vector3.Lerp(new Vector3(.31f,1.64f,.032f),new Vector3(.29f,1.43f,.66f),release));
                    WeaponRotation(rig,Quaternion.Euler(Mathf.Lerp(58,109,release),0,-4));
                }
                else if(rig.GrenadeThrow&&!pose.grenadeLauncher)
                {
                    float release=pose.state==UnitPoseState.Fire?pose.actionPhase:0;
                    Arm(rig,false,Vector3.Lerp(new Vector3(.31f,1.67f,-.13f),new Vector3(.25f,1.41f,.61f),release));
                    Arm(rig,true,new Vector3(-.27f,1.16f,.25f));
                    WeaponRotation(rig,Quaternion.Euler(release*45,0,0));
                }
                else
                {
                    Arm(rig,false,new Vector3(.12f,1.18f,.31f-recoil*.06f));Arm(rig,true,new Vector3(.12f,1.18f,.57f-recoil*.06f));
                    WeaponRotation(rig,Quaternion.identity);
                }
            }
            else if(pose.reloading)
            {
                float load=Mathf.Sin(pose.actionPhase*Mathf.PI*4);
                if(pose.melee){Arm(rig,false,new Vector3(.24f,1.05f,.3f));WeaponRotation(rig,Quaternion.Euler(pose.polearm?12:25,0,0));}
                else if(pose.bow){Arm(rig,true,new Vector3(-.22f,1.1f,.35f));Arm(rig,false,new Vector3(-.12f,1.15f,.14f));WeaponRotation(rig,Quaternion.Euler(0,0,-12));}
                else if(rig.CrossbowGuide!=null)
                {
                    float draw=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.66f,pose.actionPhase));
                    Arm(rig,false,new Vector3(.24f,1.01f,.32f));
                    Arm(rig,true,Vector3.Lerp(new Vector3(-.10f,.81f,.63f),new Vector3(.15f,1.02f,.26f),draw));
                    WeaponRotation(rig,Quaternion.Euler(32,-13,0));
                }
                else{Arm(rig,false,new Vector3(.2f,.96f,.35f));Arm(rig,true,new Vector3(.17f,1.36f+load*.12f,.4f));WeaponRotation(rig,Quaternion.Euler(-65,0,0));}
            }
            else if(mounted)
            {
                // Keep the seated leg pose and reins hand while the horse walks.
                if(rig.HealerBook!=null)
                {
                    Arm(rig,true,new Vector3(-.23f,1.02f,.25f));
                    rig.HealerBook.rotation=rig.transform.rotation*Quaternion.Euler(-25,0,-8);
                }
                else Arm(rig,true,new Vector3(-.2f,1.04f,.45f));
                Arm(rig,false,new Vector3(.24f,1.10f,.26f));
                WeaponRotation(rig,pose.polearm?Quaternion.Euler(29,0,-8):pose.melee?Quaternion.Euler(15,0,-16):Quaternion.Euler(-28,0,0));
            }
            else if(rig.CrossbowGuide!=null)
            {
                Arm(rig,false,new Vector3(.23f,1.03f+stride*.035f,.28f));
                Arm(rig,true,new Vector3(-.13f,1.07f+stride*.035f,.42f));
                WeaponRotation(rig,Quaternion.Euler(8,-54,-4));
            }
            else if(rig.RavineStride&&pose.moving)
            {
                Arm(rig,true,new Vector3(-.28f,1.15f+stride*.12f,.20f+stride*.20f));
                Arm(rig,false,new Vector3(.30f,1.13f-stride*.12f,.19f-stride*.19f));
                WeaponRotation(rig,Quaternion.Euler(22+stride*18,0,-24));
            }
            else if(rig.HealerBook!=null)
            {Arm(rig,true,new Vector3(-.23f,1.02f,.24f));rig.HealerBook.rotation=rig.transform.rotation*Quaternion.Euler(-25,0,-8);Rotate(rig.RightShoulder,-18,0,-6);}
            else
            {Rotate(rig.RightShoulder,-18,0,-6);Rotate(rig.LeftShoulder,-12,0,6);}
            if(rig.SwordAndShield)
            {
                bool braced=pose.state==UnitPoseState.PreparingAttack||pose.state==UnitPoseState.Fire;
                Arm(rig,true,new Vector3(-.33f,braced?1.17f:1.05f,braced?.53f:.37f));
                rig.Shield.rotation=rig.transform.rotation*Quaternion.Euler(-8,-16,6);
            }
            if(rig.TwoHandedBlade)
            {
                if(pose.state==UnitPoseState.Idle||pose.state==UnitPoseState.Move)
                {
                    Arm(rig,false,new Vector3(.24f,1.09f,.42f));
                    WeaponRotation(rig,Quaternion.Euler(18,8,22));
                }
                var lowerGrip=rig.WeaponPivot.TransformPoint(Vector3.down*.28f);
                Arm(rig,true,rig.transform.InverseTransformPoint(lowerGrip));
            }
            rig.TroopPose?.Apply(pose);
            if(rig.BowStringUpper!=null)
            {
                Vector3 nock=new Vector3(0,0,rig.BowUpperTip.z);
                if(rig.CrossbowGuide!=null)
                {
                    float drawn=pose.state==UnitPoseState.Fire?0:pose.reloading?
                        Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.66f,pose.actionPhase)):1;
                    nock=new Vector3(0,.084f,Mathf.Lerp(.364f,-.10f,drawn));
                }
                else if(pose.state==UnitPoseState.PreparingAttack||pose.state==UnitPoseState.Fire)
                    nock=rig.Weapon.InverseTransformPoint(rig.TroopPose?.RightGrip??rig.RightHand.position);
                StringSegment(rig.BowStringUpper,rig.BowUpperTip,nock);
                StringSegment(rig.BowStringLower,rig.BowLowerTip,nock);
            }
            if(rig.RidingCrew!=null)
            {
                bool aiming=pose.state==UnitPoseState.PreparingAttack;
                Apply(rig.RidingCrew,new AnimationPose{state=aiming?UnitPoseState.PreparingAttack:UnitPoseState.Idle,
                    bow=true,actionPhase=pose.actionPhase});
            }
            rig.Mount?.FinishPose();
        }
        internal static bool SameRigPose(AnimationPose a,AnimationPose b)
        {
            return a.state==b.state&&a.tool==b.tool&&a.moving==b.moving&&a.melee==b.melee&&a.bow==b.bow&&a.polearm==b.polearm&&a.deployed==b.deployed&&a.reloading==b.reloading&&a.shielded==b.shielded&&a.loadedCargo==b.loadedCargo&&a.sweepingMelee==b.sweepingMelee&&a.stealth==b.stealth&&a.grenadeLauncher==b.grenadeLauncher&&a.sovnya==b.sovnya
                &&(!a.moving||a.locomotionPhase==b.locomotionPhase)
                &&((!a.reloading&&(a.state==UnitPoseState.Idle||a.state==UnitPoseState.Move||a.state==UnitPoseState.Death))||a.actionPhase==b.actionPhase);
        }
        private static void SetActive(Transform part,bool active)
        {if(part!=null&&part.gameObject.activeSelf!=active)part.gameObject.SetActive(active);}
        private static void WorkerPose(UnitRig rig,AnimationPose pose)
        {
            float lift=.5f-.5f*Mathf.Cos(pose.actionPhase*Mathf.PI*2);
            if(pose.tool==WorkerTool.Basket)
            {
                Arm(rig,true,new Vector3(-.42f,.87f,.27f));
                Arm(rig,false,Vector3.Lerp(new Vector3(.38f,.9f,.57f),new Vector3(-.15f,.9f,.3f),lift));
                rig.WorkerEquipment?.KeepBasketUpright(rig.transform.rotation);
            }
            else if(pose.tool==WorkerTool.Hammer)
            {
                Arm(rig,false,new Vector3(.38f,1.05f+lift*.27f,.5f-lift*.08f));
                var grip=rig.ConstructionToolGrip??rig.WeaponPivot;
                if(grip!=null)grip.rotation=rig.transform.rotation*Quaternion.Euler(Mathf.Lerp(100,10,lift),0,-8);
                Arm(rig,true,new Vector3(-.26f,1.02f,.57f));
            }
            else
            {
                bool pick=pose.tool==WorkerTool.Pick;
                Arm(rig,false,new Vector3(.4f,Mathf.Lerp(pick?.93f:1.14f,1.67f,lift),Mathf.Lerp(.51f,.16f,lift)));
                WeaponRotation(rig,Quaternion.Euler(Mathf.Lerp(pick?140:95,-25,lift),0,-12));
                Arm(rig,true,new Vector3(-.26f,pick?.88f:1.08f,.35f));
            }
        }
        private static float RiderHeight(UnitRig rig)=>rig.LeftHorseLeg!=null?rig.RiderSeatHeight:0;
        // Rigid two-link arm: solve actual geometry, then place the weapon in model space.
        // Target coordinates are authored in the standing figure's frame; riders inherit their seat offset.
        private static void Arm(UnitRig rig,bool left,Vector3 target)
        {
            var shoulder=left?rig.LeftShoulder:rig.RightShoulder;var elbow=left?rig.LeftElbow:rig.RightElbow;
            if(shoulder==null||elbow==null)return;target.y+=RiderHeight(rig);
            var start=rig.transform.InverseTransformPoint(shoulder.position);var delta=target-start;
            float distance=Mathf.Clamp(delta.magnitude,.021f,.699f);var direction=delta.normalized;
            float along=(.36f*.36f-.34f*.34f+distance*distance)/(2*distance);
            float height=Mathf.Sqrt(Mathf.Max(0,.36f*.36f-along*along));
            var bend=Vector3.ProjectOnPlane(new Vector3(left?-1:1,-.5f,-.5f),direction).normalized;
            var middle=start+direction*along+bend*height;var end=start+direction*distance;
            shoulder.rotation=rig.transform.rotation*Quaternion.FromToRotation(Vector3.down,middle-start);
            elbow.rotation=rig.transform.rotation*Quaternion.FromToRotation(Vector3.down,end-middle);
        }
        private static void WeaponRotation(UnitRig rig,Quaternion rotation){if(rig.WeaponPivot!=null)rig.WeaponPivot.rotation=rig.transform.rotation*rotation;}
        private static void StringSegment(Transform segment,Vector3 end,Vector3 nock)
        {if(segment==null)return;var delta=end-nock;segment.localPosition=(end+nock)*.5f;segment.localRotation=Quaternion.FromToRotation(Vector3.up,delta);segment.localScale=new Vector3(.014f,delta.magnitude,.014f);}
        private static void Rotate(Transform target,float x,float y,float z){if(target!=null)target.localRotation*=Quaternion.Euler(x,y,z);}
    }
}
