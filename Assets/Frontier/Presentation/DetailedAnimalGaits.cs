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

        private static void LlamaModel(Model model,int owner,bool packed=false)
        {
            var buff=new Color(.73f,.57f,.38f);
            var wool=model.Layer("Sandy llama fleece",buff);
            var pale=model.Layer("Pale cheek and underside",new Color(.91f,.81f,.62f));
            var sienna=model.Layer("Warm fleece shadow",new Color(.57f,.398f,.234f));
            var dark=model.Layer("Fleece face details",new Color(.18f,.135f,.107f));
            wool.LoftZ(new[]{
                new Section(new Vector3(0,.91f,-.66f),.075f,.113f),
                new Section(new Vector3(0,.94f,-.55f),.222f,.245f),
                new Section(new Vector3(0,.96f,-.19f),.295f,.266f),
                new Section(new Vector3(0,.99f,.18f),.265f,.237f),
                new Section(new Vector3(0,1.01f,.44f),.167f,.152f)},16);
            pale.Ovoid(new Vector3(0,.869f,.09f),new Vector3(.235f,.195f,.48f),14,8);
            wool.Tube(new Vector3(0,.99f,.32f),new Vector3(0,1.35f,.50f),.178f,.138f,14);
            wool.Tube(new Vector3(0,1.31f,.493f),new Vector3(0,1.76f,.60f),.136f,.093f,14);
            wool.Ovoid(new Vector3(0,1.355f,.512f),new Vector3(.139f,.20f,.150f),14,8);
            pale.LoftZ(new[]{
                new Section(new Vector3(0,1.77f,.52f),.083f,.095f),
                new Section(new Vector3(0,1.78f,.64f),.129f,.134f),
                new Section(new Vector3(0,1.73f,.825f),.085f,.095f),
                new Section(new Vector3(0,1.73f,.909f),.050f,.055f)},14);
            dark.Ovoid(new Vector3(0,1.734f,.90f),new Vector3(.058f,.05f,.044f),10,6);
            wool.Ovoid(new Vector3(0,1.88f,.63f),new Vector3(.123f,.092f,.121f),12,7);
            var gait=AnimalGait(model.Root,.89f,.115f);
            for(int side=-1;side<=1;side+=2)
            {
                var baseOfEar=new Vector3(side*.095f,1.85f,.58f);
                LeafBlade(wool,sienna,baseOfEar,baseOfEar+new Vector3(side*.104f,.255f,-.09f),.054f);
                dark.Ovoid(new Vector3(side*.109f,1.81f,.709f),new Vector3(.022f,.023f,.025f),9,5);
                var front=new Vector3(side*.166f,.769f,.329f);
                var rear=new Vector3(side*.179f,.765f,-.483f);
                var hoof=new Color(.28f,.219f,.162f);
                AddAnimalLeg(gait,side,false,front,front+new Vector3(0,-.351f,.058f),
                    new Vector3(front.x,.060f,front.z+.027f),.103f,.042f,.109f,buff,hoof);
                AddAnimalLeg(gait,side,true,rear,rear+new Vector3(0,-.343f,-.074f),
                    new Vector3(rear.x,.060f,rear.z-.021f),.109f,.042f,.11f,buff,hoof);
            }
            sienna.Tube(new Vector3(0,1.017f,-.57f),new Vector3(0,1.139f,-.749f),.067f,.03f,10);
            if(owner>=0)
                model.Layer("Woven team chest band",ProceduralArt.OwnerColor(owner)).LoftZ(new[]{
                    new Section(new Vector3(0,1.074f,.364f),.221f,.22f),
                    new Section(new Vector3(0,1.077f,.403f),.217f,.215f)},14);
            if(packed)
            {
                var felt=model.Layer("Patterned saddle blanket",ProceduralArt.OwnerColor(owner));
                var sack=model.Layer("Ridgeworks tool panniers",new Color(.53f,.34f,.18f));
                var ties=model.Layer("Woven leather bindings",new Color(.29f,.16f,.09f));
                felt.LoftZ(new[]{
                    new Section(new Vector3(0,1.045f,-.43f),.265f,.224f),
                    new Section(new Vector3(0,1.058f,-.30f),.305f,.251f),
                    new Section(new Vector3(0,1.067f,.081f),.289f,.246f),
                    new Section(new Vector3(0,1.073f,.18f),.242f,.207f)},16);
                for(int side=-1;side<=1;side+=2)
                {
                    sack.LoftZ(new[]{
                        new Section(new Vector3(side*.31f,1.093f,-.47f),.071f,.11f),
                        new Section(new Vector3(side*.36f,1.080f,-.38f),.125f,.185f),
                        new Section(new Vector3(side*.37f,1.068f,-.02f),.132f,.19f),
                        new Section(new Vector3(side*.34f,1.076f,.115f),.078f,.115f)},12);
                    ties.Tube(new Vector3(side*.12f,1.323f,-.21f),new Vector3(side*.445f,1.072f,-.35f),.022f,.022f,8);
                    ties.Tube(new Vector3(side*.12f,1.324f,-.26f),new Vector3(side*.452f,1.071f,.052f),.022f,.022f,8);
                    pale.Tube(new Vector3(side*.405f,.992f,.06f),new Vector3(side*.405f,.992f,-.40f),.038f,.043f,10);
                }
                ties.Tube(new Vector3(-.30f,1.265f,-.24f),new Vector3(.30f,1.265f,-.24f),.048f,.048f,10);
            }
        }

        private static void CattleModel(Model model,int owner)
        {
            var coat=new Color(.55f,.28f,.145f);
            var hide=model.Layer("Chestnut coat",coat);
            var cream=model.Layer("Cream face and brisket",new Color(.87f,.80f,.65f));
            var dark=model.Layer("Muzzle and eyes",new Color(.17f,.125f,.10f));
            var bone=model.Layer("Short ivory horns",new Color(.83f,.73f,.55f));
            hide.LoftZ(new[]{
                new Section(new Vector3(0,.87f,-.80f),.10f,.145f),
                new Section(new Vector3(0,.90f,-.63f),.303f,.293f),
                new Section(new Vector3(0,.93f,-.35f),.373f,.327f),
                new Section(new Vector3(0,.95f,.05f),.385f,.359f),
                new Section(new Vector3(0,.98f,.42f),.348f,.333f),
                new Section(new Vector3(0,1.01f,.64f),.228f,.238f),
                new Section(new Vector3(0,1.02f,.74f),.131f,.16f)},16);
            hide.Ovoid(new Vector3(0,.98f,.61f),new Vector3(.245f,.318f,.33f),14,9);
            cream.Ovoid(new Vector3(0,.788f,.66f),new Vector3(.167f,.188f,.254f),13,7);
            cream.LoftZ(new[]{
                new Section(new Vector3(0,1.15f,.70f),.104f,.132f),
                new Section(new Vector3(0,1.125f,.83f),.190f,.188f),
                new Section(new Vector3(0,1.046f,1.01f),.155f,.135f),
                new Section(new Vector3(0,.996f,1.17f),.116f,.079f)},14);
            dark.Ovoid(new Vector3(0,.996f,1.162f),new Vector3(.128f,.070f,.069f),12,7);
            hide.Tube(new Vector3(0,.946f,-.72f),new Vector3(.07f,.54f,-.85f),.038f,.023f,9);
            dark.Ovoid(new Vector3(.076f,.527f,-.858f),new Vector3(.030f,.08f,.028f),9,5);
            if(owner>=0)
                model.Layer("Dyed cattle halter",ProceduralArt.OwnerColor(owner)).LoftZ(new[]{
                    new Section(new Vector3(0,1.038f,1.027f),.154f,.124f),
                    new Section(new Vector3(0,1.029f,1.055f),.152f,.122f)},14);
            var gait=AnimalGait(model.Root,1.02f,.12f);
            for(int side=-1;side<=1;side+=2)
            {
                dark.Ovoid(new Vector3(side*.175f,1.184f,.895f),new Vector3(.027f,.025f,.024f),9,6);
                var ear=new Vector3(side*.145f,1.218f,.794f);
                LeafBlade(hide,cream,ear,ear+new Vector3(side*.212f,-.060f,-.021f),.075f);
                var horn=new Vector3(side*.13f,1.283f,.797f);
                var bend=horn+new Vector3(side*.091f,.047f,.004f);
                bone.Tube(horn,bend,.041f,.028f,10);
                bone.Tube(bend,bend+new Vector3(side*.071f,.095f,.008f),.028f,.005f,10);
                var front=new Vector3(side*.246f,.765f,.470f);
                var back=new Vector3(side*.259f,.752f,-.553f);
                var hoof=new Color(.23f,.17f,.13f);
                AddAnimalLeg(gait,side,false,front,front+new Vector3(0,-.352f,.065f),
                    new Vector3(front.x,.069f,front.z+.035f),.145f,.064f,.143f,coat,hoof);
                AddAnimalLeg(gait,side,true,back,back+new Vector3(0,-.335f,-.061f),
                    new Vector3(back.x,.069f,back.z-.027f),.151f,.059f,.148f,coat,hoof);
            }
        }

        private static void SheepModel(Model model,int owner,bool goat=false)
        {
            var cream=model.Layer(goat?"Short goat coat":"Ivory fleece",goat?new Color(.62f,.43f,.29f):new Color(.81f,.77f,.66f));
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
            for(int i=0;!goat&&i<15;i++)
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
            if(goat)
            {
                var horn=model.Layer("Swept goat horns",new Color(.77f,.69f,.54f));
                for(int side=-1;side<=1;side+=2)
                {
                    var basePoint=new Vector3(side*.077f,.88f,.51f);
                    var bend=new Vector3(side*.11f,1.04f,.40f);
                    horn.Tube(basePoint,bend,.036f,.024f,8);
                    horn.Tube(bend,new Vector3(side*.13f,1.18f,.27f),.024f,.006f,8);
                }
                shade.Tube(new Vector3(0,.693f,.668f),new Vector3(0,.52f,.714f),.052f,.017f,8);
            }
            else white.Ovoid(new Vector3(0,.885f,.495f),new Vector3(.115f,.085f,.128f),10,6);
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
