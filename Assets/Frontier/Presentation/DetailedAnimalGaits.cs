using UnityEngine;

namespace Frontier
{
    public static partial class DetailedEnvironment
    {
        internal static QuadrupedWalk AnimalGait(Transform root,float stride,float lift)
        {
            var gait=root.gameObject.AddComponent<QuadrupedWalk>();
            gait.strideLength=stride;
            gait.toeClearance=lift;
            return gait;
        }

        internal static void AddAnimalLeg(QuadrupedWalk gait,int side,bool hind,Vector3 hip,Vector3 knee,Vector3 foot,
            float thigh,float shin,float hoofWidth,Color coat,Color hoofColor)
        {
            string label=(side<0?"Left ":"Right ")+(hind?"hind":"front");
            var upper=Pivot(gait.transform,label+" hip",hip);
            var lower=Pivot(upper,label+" knee",knee-hip);
            var hoof=Pivot(lower,label+" hoof",foot-knee);
            var thighMesh=new Model(upper,0);
            thighMesh.Layer("Tapered upper leg",coat).Tube(Vector3.zero,knee-hip,thigh,shin*1.2f,9);
            thighMesh.Flush();
            var shinMesh=new Model(lower,0);
            shinMesh.Layer("Joint and lower leg",coat).Ovoid(Vector3.zero,new Vector3(shin*1.22f,shin*1.36f,shin*1.12f),9,5);
            shinMesh.Layer("Joint and lower leg",coat).Tube(Vector3.zero,foot-knee+Vector3.up*.028f,shin*1.02f,shin*.72f,8);
            shinMesh.Flush();
            var hoofMesh=new Model(hoof,0);
            for(int toe=-1;toe<=1;toe+=2)
                hoofMesh.Layer("Cloven hoof",hoofColor).Ovoid(new Vector3(toe*hoofWidth*.27f,0,hoofWidth*.16f),
                    new Vector3(hoofWidth*.245f,foot.y,hoofWidth*.64f),8,5);
            hoofMesh.Flush();
            // Four contacts spread evenly around the cycle.
            gait.AddLeg(upper,lower,hoof,hind?(side<0?.25f:.75f):(side<0?0:.5f));

            static Transform Pivot(Transform parent,string name,Vector3 local)
            {
                var t=new GameObject(name).transform;
                t.SetParent(parent,false);
                t.localPosition=local;
                return t;
            }
        }

        private static void SheepModel(Model model,int owner)
        {
            var cream=model.Layer("Ivory fleece",new Color(.81f,.77f,.66f));
            var white=model.Layer("Raised wool",new Color(.88f,.86f,.76f));
            var shade=model.Layer("Warm fleece shadow",new Color(.63f,.58f,.49f));
            var charcoal=model.Layer("Dark face and ears",new Color(.23f,.22f,.20f));
            var dark=model.Layer("Eyes and muzzle",new Color(.10f,.095f,.085f));
            cream.LoftZ(new[]{
                new Section(new Vector3(0,.53f,-.51f),.093f,.15f),
                new Section(new Vector3(0,.58f,-.37f),.265f,.255f),
                new Section(new Vector3(0,.61f,-.10f),.309f,.28f),
                new Section(new Vector3(0,.62f,.20f),.278f,.255f),
                new Section(new Vector3(0,.66f,.40f),.144f,.182f)},14);
            for(int i=0;i<15;i++)
            {
                float angle=i*2.39996f;
                var position=new Vector3(Mathf.Cos(angle)*model.Range(.18f,.23f),
                    .64f+Mathf.Sin(angle)*.16f,model.Range(-.37f,.29f));
                (position.y>.62f?white:shade).Ovoid(position,new Vector3(.136f,.13f,.148f),10,5);
            }
            cream.Ovoid(new Vector3(0,.72f,.37f),new Vector3(.175f,.212f,.21f),12,7);
            charcoal.LoftZ(new[]{
                new Section(new Vector3(0,.80f,.44f),.091f,.103f),
                new Section(new Vector3(0,.78f,.58f),.103f,.113f),
                new Section(new Vector3(0,.70f,.72f),.071f,.067f)},12);
            dark.Ovoid(new Vector3(0,.708f,.735f),new Vector3(.069f,.04f,.028f),10,6);
            white.Ovoid(new Vector3(0,.885f,.495f),new Vector3(.115f,.085f,.128f),10,6);
            shade.Tube(new Vector3(0,.63f,-.43f),new Vector3(0,.48f,-.54f),.065f,.034f,8);
            if(owner>=0)
                model.Layer("Flock collar",ProceduralArt.OwnerColor(owner)).LoftZ(new[]{
                    new Section(new Vector3(0,.755f,.381f),.143f,.17f),
                    new Section(new Vector3(0,.749f,.419f),.147f,.172f)},12);
            var gait=AnimalGait(model.Root,.65f,.10f);
            for(int side=-1;side<=1;side+=2)
            {
                dark.Ovoid(new Vector3(side*.094f,.814f,.592f),new Vector3(.019f,.020f,.021f),8,5);
                var ear=new Vector3(side*.09f,.827f,.51f);
                LeafBlade(charcoal,shade,ear,ear+new Vector3(side*.153f,-.025f,-.039f),.047f);
                for(int end=-1;end<=1;end+=2)
                {
                    bool hind=end<0;
                    float x=side*.170f,z=hind?-.315f:.248f;
                    AddAnimalLeg(gait,side,hind,new Vector3(x,.54f,z),
                        new Vector3(x,.235f,z+(hind?-.077f:.038f)),new Vector3(x,.049f,z+.012f),
                        .066f,.032f,.077f,shade.color,dark.color);
                }
            }
        }
    }
}
