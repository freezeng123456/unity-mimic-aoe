using UnityEngine;

namespace Frontier
{
    public sealed partial class WorldView
    {
        private Transform signalBeacon;
        private Renderer beaconPennant;
        private LineRenderer beaconRing;

        private void ResetSignalBeacon(World world)
        {
            if(signalBeacon!=null)Destroy(signalBeacon.gameObject);
            signalBeacon=null;
            beaconPennant=null;
            beaconRing=null;
            if(world?.MapObjective.mode!=World.BeaconHoldMode)return;

            var point=world.MapObjective.center;
            signalBeacon=new GameObject("Signal beacon").transform;
            signalBeacon.SetParent(terrain,false);
            signalBeacon.position=new Vector3(point.x,world.SurfaceHeight(point),point.y);
            var stone=new Color(.37f,.36f,.32f);
            var bronze=new Color(.58f,.41f,.22f);
            ProceduralArt.Part(signalBeacon,"Stone plinth",PrimitiveType.Cylinder,
                new Vector3(0,.14f,0),new Vector3(2.2f,.14f,2.2f),stone);
            ProceduralArt.Part(signalBeacon,"Bronze mast footing",PrimitiveType.Cylinder,
                new Vector3(0,.33f,0),new Vector3(.64f,.15f,.64f),bronze);
            ProceduralArt.Part(signalBeacon,"Timber signal mast",PrimitiveType.Cylinder,
                new Vector3(0,2.08f,0),new Vector3(.18f,1.9f,.18f),new Color(.28f,.19f,.13f));
            ProceduralArt.Part(signalBeacon,"Mast finial",PrimitiveType.Sphere,
                new Vector3(0,4.05f,0),Vector3.one*.31f,bronze);
            var cloth=ProceduralArt.MeshPart(signalBeacon,"Signal pennant",new[]{
                new Vector3(.07f,3.77f,0),new Vector3(.07f,2.75f,0),new Vector3(1.95f,3.27f,.12f)},
                new[]{0,1,2,0,2,1},Color.white);
            beaconPennant=cloth.GetComponent<Renderer>();

            beaconRing=NewLine("Beacon capture boundary",.105f,signalBeacon);
            beaconRing.loop=true;
            beaconRing.positionCount=64;
            for(int i=0;i<beaconRing.positionCount;i++)
            {
                float angle=i*2*Mathf.PI/beaconRing.positionCount;
                Vector2 edge=point+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*World.BeaconRadius;
                beaconRing.SetPosition(i,new Vector3(edge.x,world.SurfaceHeight(edge)+.18f,edge.y));
            }
            RefreshSignalBeacon(world);
        }

        internal static Color BeaconMarkerColor(World world)
        {
            var state=world.MapObjective;
            if(state.contested)return new Color(.96f,.69f,.36f);
            if(state.player<0)return new Color(.89f,.84f,.7f);
            for(int slot=0;slot<world.Players.Length;slot++)
                if(world.AreAllies(slot,state.player))
                    return Color.Lerp(ProceduralArt.OwnerColor(slot),Color.white,.25f);
            return new Color(.89f,.84f,.7f);
        }

        private void RefreshSignalBeacon(World world)
        {
            if(beaconRing==null)return;
            Color color=BeaconMarkerColor(world);
            if(beaconRing.startColor==color)return;
            TintLine(beaconRing,color);
            beaconPennant.sharedMaterial=ProceduralArt.Mat(color);
        }
    }
}
