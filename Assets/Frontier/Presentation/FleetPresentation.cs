using UnityEngine;
using Surface=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        static void BuildFleetVessel(Transform root,Color team,int owner,string role)
        {
            bool transport=role=="transport_ship",frigate=role=="frigate",ironclad=role==World.TexasIronclad;
            var rig=root.gameObject.AddComponent<UnitRig>();var motion=root.gameObject.AddComponent<BoatPresentationMotion>();
            var hull=new ArchitecturalGeometry();var deck=new ArchitecturalGeometry();
            float width=transport?.92f:frigate?1.08f:ironclad?1.17f:1.03f;
            float length=transport?2.18f:frigate?2.52f:ironclad?2.66f:2.35f;
            BuildRiverHull(hull,width,length,team,role);
            var cloth=ArchitecturalMaterials.Get(Surface.Cloth,team);
            if(transport)
            {
                // A low pitched troop canopy leaves broad open side bays,
                // unlike the opaque fighting casemate on the monitor.
                BuildTransportCanopy085(deck,cloth);
                deck.Box(new Vector3(0,.58f,-1.25f),new Vector3(1.05f,.35f,.09f),Wood);
                // A visible hatch and stowed boarding gangway distinguish the troop carrier.
                deck.Box(new Vector3(0,.43f,.55f),new Vector3(.73f,.12f,.94f),DarkWood);
                for(int i=0;i<6;i++)deck.Box(new Vector3(0,.51f,.18f+i*.13f),new Vector3(.7f,.045f,.045f),PaleWood);
                foreach(float x in new[]{-.67f,.67f})deck.Box(new Vector3(x,.57f,-.08f),new Vector3(.18f,.12f,1.45f),PaleWood);
                Barrel(deck,new Vector3(-.50f,.39f,1.22f),.17f,.39f);Barrel(deck,new Vector3(.48f,.39f,1.22f),.17f,.39f);
                motion.AddCrew(deck,new Vector3(-.32f,.40f,1.0f),owner,true);motion.AddCrew(deck,new Vector3(.27f,.40f,-.74f),owner,true);
            }
            else if(frigate)
            {
                deck.Box(new Vector3(0,.51f,-.94f),new Vector3(1.20f,.35f,1.0f),Wood);
                for(int i=0;i<3;i++)foreach(float side in new[]{-1f,1f})
                {
                    float z=-.36f+i*.65f;deck.Box(new Vector3(side*.67f,.48f,z),new Vector3(.42f,.15f,.39f),DarkWood);
                    deck.Cylinder(new Vector3(side*.9f,.65f,z),.12f,.62f,Iron,12,Quaternion.Euler(0,0,90));
                    deck.Box(new Vector3(side*.83f,.38f,z),new Vector3(.13f,.10f,.40f),DarkWood);
                }
                motion.SetMuzzle(new Vector3(.90f+.62f*.5f,.65f,-.36f+.65f),true);
                BuildFrigateRig(deck,cloth);
                motion.AddCrew(deck,new Vector3(-.23f,.40f,-1.77f),owner,true);motion.AddCrew(deck,new Vector3(.25f,.70f,-.94f),owner,true);
                var cannon=new GameObject("Frigate broadside recoil").transform;cannon.SetParent(root,false);cannon.localPosition=new Vector3(.65f,.64f,.2f);
                var iron=new ArchitecturalGeometry();iron.Cylinder(Vector3.zero,.12f,.61f,Iron,14,Quaternion.Euler(0,0,90));iron.Create(cannon,"Frigate recoil battery");rig.Barrel=cannon;rig.ArtilleryRecoil=.10f;
            }
            else if(role==World.TexasSteamer)
            {
                var ivory=ArchitecturalMaterials.Get(Surface.Wood,new Color(.76f,.68f,.53f));
                deck.Box(new Vector3(0,.66f,-.56f),new Vector3(1.36f,.56f,1.38f),ivory);
                deck.Box(new Vector3(0,.99f,-.56f),new Vector3(1.62f,.09f,1.58f),DarkWood);
                foreach(float side in new[]{-1f,1f})
                {
                    for(int i=0;i<3;i++)
                        deck.Box(new Vector3(side*.69f,.74f,-1.02f+i*.44f),new Vector3(.035f,.24f,.28f),Iron);
                    var wheel=new Vector3(side*.98f,.36f,-.03f);
                    deck.Cylinder(wheel,.49f,.28f,DarkWood,16,Quaternion.Euler(0,0,90));
                    deck.Cylinder(wheel+Vector3.right*side*.145f,.39f,.035f,ivory,16,Quaternion.Euler(0,0,90));
                    deck.Cylinder(wheel+Vector3.right*side*.17f,.14f,.03f,Iron,12,Quaternion.Euler(0,0,90));
                }
                deck.Cylinder(new Vector3(0,1.20f,.47f),.17f,1.12f,Iron,16);
                deck.Cylinder(new Vector3(0,1.76f,.47f),.22f,.075f,Iron,16);
                deck.Box(new Vector3(0,.45f,1.31f),new Vector3(.83f,.11f,.81f),PaleWood);
                deck.Cylinder(new Vector3(0,.60f,1.55f),.10f,.60f,Iron,14,Quaternion.Euler(90,0,0));
                motion.SetMuzzle(new Vector3(0,.60f,1.85f),false);
                motion.AddCrew(deck,new Vector3(.39f,.44f,.72f),owner,true);
            }
            else if(ironclad)
            {
                var armor=ArchitecturalMaterials.Get(Surface.Metal,new Color(.29f,.30f,.28f));
                deck.Box(new Vector3(0,.53f,-.17f),new Vector3(1.42f,.28f,2.58f),armor);
                deck.Box(new Vector3(0,.72f,-.17f),new Vector3(1.13f,.15f,2.41f),armor);
                foreach(float side in new[]{-1f,1f})
                {
                    deck.Beam(new Vector3(side*.72f,.64f,-1.43f),new Vector3(side*.72f,.64f,1.12f),.075f,.085f,Iron);
                    for(int i=0;i<4;i++)
                    {
                        float z=-1.14f+i*.65f;
                        deck.Box(new Vector3(side*.724f,.54f,z),new Vector3(.05f,.16f,.25f),DarkWood);
                        deck.Cylinder(new Vector3(side*.85f,.56f,z),.075f,.34f,Iron,10,Quaternion.Euler(0,0,90));
                    }
                }
                deck.Cylinder(new Vector3(0,1.20f,-.43f),.19f,.98f,Iron,16);
                deck.Cylinder(new Vector3(0,1.69f,-.43f),.24f,.09f,armor,16);
                motion.AddCrew(deck,new Vector3(.4f,.59f,1.73f),owner,true);
                var turret=new GameObject("Ironclad bow cannon recoil").transform;
                turret.SetParent(root,false);turret.localPosition=new Vector3(0,.66f,1.51f);
                var gun=new ArchitecturalGeometry();
                gun.Cylinder(new Vector3(0,0,.19f),.14f,.88f,Iron,16,Quaternion.Euler(90,0,0));
                gun.Create(turret,"Ironclad bow cannon");
                rig.Barrel=turret;rig.ArtilleryRecoil=.15f;
                motion.SetMuzzle(turret,.65f);
            }
            else
            {
                BuildMonitorCasemate(deck);
                deck.Box(new Vector3(0,.56f,.72f),new Vector3(1.05f,.28f,.92f),Wood);
                var cannon=new GameObject("Monitor siege cannon recoil").transform;cannon.SetParent(root,false);cannon.localPosition=new Vector3(0,.85f,1.04f);cannon.localRotation=Quaternion.Euler(76,0,0);
                var tube=new ArchitecturalGeometry();tube.Lathe(Vector3.zero,new[]{new Vector2(.27f,-.58f),new Vector2(.30f,-.43f),new Vector2(.22f,.46f),new Vector2(.26f,.68f),new Vector2(.16f,.68f),new Vector2(.16f,.36f)},Iron,18);
                tube.Create(cannon,"Monitor large open siege bore");rig.Barrel=cannon;rig.ArtilleryRecoil=.18f;rig.ArtilleryTravelTilt=0;
                motion.SetMuzzle(cannon,.68f);
                Barrel(deck,new Vector3(-.57f,.38f,-1.66f),.18f,.44f);motion.AddCrew(deck,new Vector3(.35f,1.02f,-.87f),owner,true);
            }
            float stern=-length*.79f;
            deck.Cylinder(new Vector3(.25f,1.18f,stern),.025f,1.72f,DarkWood,8);
            deck.Quad(new Vector3(.25f,2.02f,stern),new Vector3(.25f,1.7f,stern),new Vector3(.73f,1.73f,stern),new Vector3(.73f,1.99f,stern),cloth);
            deck.Quad(new Vector3(.73f,1.99f,stern),new Vector3(.73f,1.73f,stern),new Vector3(.25f,1.7f,stern),new Vector3(.25f,2.02f,stern),cloth);
            RefineFleetRole085(deck,role,cloth);
            hull.Create(root,role+" shaped hull and deck");
            deck.CreateBoatFittings(root,role+" role fittings and crew",motion,role=="monitor"||ironclad?BoatPresentationMotion.FloodingThreshold:BoatPresentationMotion.DamagedThreshold);
            BuildWake(root,motion,length);
            motion.HullLength=length;motion.Capture();
            rig.CaptureInitialPose();
        }
    }
}
