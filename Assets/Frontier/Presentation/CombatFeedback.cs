using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // Visual-only consumers cannot write damage or obtain a hidden target position.
    public sealed class CombatFeedback : MonoBehaviour
    {
        private sealed class Effect
        {
            public GameObject go;public Renderer renderer;public readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
            public float start,duration;public Vector3 origin,scale;
            public int healer,patient,markedFrame;public bool fire,dust,heavy,navalFire,waterImpact,sinking;public float variation;public Color color;
            public readonly Transform[] smoke=new Transform[3];public readonly Renderer[] smokeRenderers=new Renderer[3];
            public MeshRenderer[] timbers;
        }
        private World world;private Transform parent;private int observer,eventCursor;
        private System.Func<int,float,Vector3?> muzzleOrigin;
        private readonly List<Effect> active=new List<Effect>();
        private readonly Stack<Effect> pool=new Stack<Effect>();
        private readonly Dictionary<int,float> healingShownAt=new Dictionary<int,float>();
        private readonly Dictionary<int,Effect> buildingFires=new Dictionary<int,Effect>();
        private readonly Dictionary<int,Effect> damagedHulls=new Dictionary<int,Effect>();
        private readonly List<int> unmarkedHulls=new List<int>();
        private readonly HashSet<int> visibleFires=new HashSet<int>();
        private readonly List<int> extinguishedFires=new List<int>();
        private Material material,smokeMaterial,foamMaterial,sprayMaterial;
        private Texture2D smokeTexture,flashTexture,foamTexture,sprayTexture;
        private Mesh timberMesh;
        public const int Capacity=48;
        public int ActiveCount=>active.Count;
        public int PooledCount=>pool.Count;
        public int BurningBuildingCount=>buildingFires.Count;
        private bool HasRoom=>active.Count+buildingFires.Count+damagedHulls.Count<Capacity;
        public void Bind(World value,int player,Transform effectParent,System.Func<int,float,Vector3?> fireOrigin=null)
        {
            Dispose();world=value;observer=player;parent=effectParent!=null?effectParent:transform;
            muzzleOrigin=fireOrigin;
            eventCursor=world?.Events.Count??0;
        }
        public static bool CanDisplay(World value,int player,SimEvent ev)
        {
            return value!=null&&ev!=null&&player>=0&&player<value.Players.Length
                &&(ev.visibilityMask&(1<<player))!=0&&value.Fog.At(player,ev.position)==VisibilityState.Visible;
        }
        public static bool IsMeleeFire(SimEvent ev)
        {
            // Old events have no frozen mode: retain their explicit Melee classification
            // and historic Siege feedback, never infer history from mutable entity state.
            return ev!=null&&ev.kind=="Fire"&&(ev.hasFireMode?ev.fireMelee:ev.message=="Melee");
        }
        internal static bool IsNavalCombatDeath(World at,SimEvent ev)=>ev.kind=="Death"&&ev.target>=0&&
            at.Get(ev.entity) is EntityState ship&&ship.def.kind==EntityKind.Unit&&ship.def.waterborne&&at.IsWater(ev.position);
        public void Tick()
        {
            if(world==null)return;
            for(int i=active.Count-1;i>=0;i--)
            {
                var effect=active[i];float elapsed=world.Time-effect.start;
                if(elapsed>=effect.duration||world.Fog.At(observer,new Vector2(effect.origin.x,effect.origin.z))!=VisibilityState.Visible||
                    effect.patient!=0&&(!world.IsVisible(observer,world.Get(effect.patient))||!world.IsVisible(observer,world.Get(effect.healer))))
                {Recycle(effect);active.RemoveAt(i);continue;}
                float t=Mathf.Clamp01(elapsed/effect.duration);
                Animate(effect,t);
                if(effect.sinking)AnimateTimbers(effect,t);
            }
            unmarkedHulls.Clear();
            foreach(var mark in damagedHulls)
                if(mark.Value.markedFrame!=Time.frameCount||!world.IsVisible(observer,world.Get(mark.Key)))unmarkedHulls.Add(mark.Key);
            foreach(int id in unmarkedHulls){Recycle(damagedHulls[id]);damagedHulls.Remove(id);}
            UpdateBuildingFires();
            if(world.Paused)return;
            for(;eventCursor<world.Events.Count;eventCursor++)
            {
                var ev=world.Events[eventCursor];float duration;Vector3 scale;Color color;
                bool heavy=false,navalFire=false,waterImpact=false,sinking=false;
                if(ev.kind=="Fire"&&!IsMeleeFire(ev))
                {
                    var source=world.Get(ev.entity);
                    if(ev.message==World.RidgeJavelinFire||ProceduralArt.FiresArrow(source?.def.id)||ProceduralArt.EthiopianJavelin122(source?.def.id)||
                        source?.def.id is "meiji_grenadier" or World.Griot||source?.def.id==World.Humbaraci&&!world.HasGrenadeLaunchers(source))continue;
                    navalFire=source?.def.waterborne==true;
                    heavy=navalFire||source!=null&&(source.def.tags&Tags.Artillery)!=0;
                    duration=heavy?1.8f:1.15f;scale=Vector3.one*(heavy?1.15f:.75f);color=new Color(1,.72f,.22f);
                }
                else if(ev.kind is "Impact" or "RidgeJavelinImpact")
                {
                    var target=world.Get(ev.target);
                    waterImpact=world.IsWater(ev.position)&&
                        (target?.def.waterborne==true||target==null&&!world.Layout.IsBridge(ev.position));
                    duration=waterImpact?1.05f:.75f;
                    scale=Vector3.one*(waterImpact?1:.65f);
                    color=new Color(.58f,.48f,.34f);
                }
                else if(ev.kind=="Death")
                {
                    var target=world.Get(ev.entity);
                    if(target?.def.waterborne==true&&target.def.kind==EntityKind.Unit)
                    {
                        if(!IsNavalCombatDeath(world,ev))continue;
                        sinking=waterImpact=true;
                        duration=BoatPresentationMotion.SinkingSeconds;
                        scale=Vector3.one*Mathf.Clamp(target.def.radius,.72f,1.45f);
                    }
                    else{duration=.85f;scale=Vector3.one*.72f;}
                    color=new Color(.48f,.42f,.32f);
                }
                else if(ev.kind=="Heal"&&ev.hasHealing&&ev.healing!=null&&ev.healing.actual>0)
                {
                    if(!world.IsVisible(observer,world.Get(ev.entity))||!world.IsVisible(observer,world.Get(ev.target)))continue;
                    if(healingShownAt.TryGetValue(ev.target,out float shown)&&ev.time-shown<.7f)continue;
                    duration=.36f;scale=new Vector3(.32f,.12f,.32f);color=new Color(.77f,.88f,.72f);
                }
                else continue;
                if(world.Time-ev.time>=duration||!CanDisplay(world,observer,ev)||!HasRoom)continue;
                var effect=pool.Count>0?pool.Pop():Create();effect.go.name=sinking?"Naval wreck and foam":"Pooled combat feedback";
                effect.start=ev.time;effect.duration=duration;effect.scale=scale;
                effect.fire=ev.kind=="Fire";effect.dust=ev.kind is "Impact" or "RidgeJavelinImpact" or "Death";effect.heavy=heavy;effect.color=color;
                effect.navalFire=navalFire;effect.waterImpact=waterImpact;effect.sinking=sinking;
                SetEffectMaterials(effect);
                effect.variation=Mathf.Repeat(ev.entity*.618034f+ev.position.x*.17f+ev.position.y*.23f,1);
                effect.healer=ev.kind=="Heal"?ev.entity:0;effect.patient=ev.kind=="Heal"?ev.target:0;
                if(effect.patient!=0)healingShownAt[effect.patient]=ev.time;
                var entity=world.Get(ev.kind=="Impact"||ev.kind=="Heal"?ev.target:ev.entity);
                float height=world.SurfaceHeight(ev.position,entity?.def.waterborne??false);
                string entityId=entity?.def.id;
                float muzzleHeight=ProceduralArt.AuthoredMuzzleHeight(entityId,entityId is "gunboat" or World.DanishCutter?.83f:1.2f);
                effect.origin=new Vector3(ev.position.x,height+(effect.fire?muzzleHeight:effect.dust?.16f:.6f),ev.position.y);
                if(waterImpact)effect.origin.y=world.Layout.WaterHeight+.065f;
                // The event stores the facing at fire time; never consult a hidden target.
                Vector3 facing=new Vector3(ev.facing.x,0,ev.facing.y);
                if(effect.fire&&facing.sqrMagnitude>.0001f)
                {
                    facing.Normalize();var muzzle=effect.origin+facing*.35f;
                    if(world.Fog.At(observer,new Vector2(muzzle.x,muzzle.z))==VisibilityState.Visible)effect.origin=muzzle;
                }
                if(effect.fire&&muzzleOrigin!=null)
                {
                    var authored=muzzleOrigin(ev.entity,ev.time);
                    if(authored.HasValue&&SkinnedUnitAsset.Finite(authored.Value.x)&&SkinnedUnitAsset.Finite(authored.Value.y)&&SkinnedUnitAsset.Finite(authored.Value.z)&&
                        world.Fog.At(observer,new Vector2(authored.Value.x,authored.Value.z))==VisibilityState.Visible)effect.origin=authored.Value;
                }
                effect.go.transform.SetParent(parent,false);effect.go.transform.position=effect.origin;
                effect.go.transform.rotation=facing.sqrMagnitude>.0001f?Quaternion.LookRotation(facing):Quaternion.identity;
                Animate(effect,Mathf.Clamp01((world.Time-ev.time)/duration));
                if(sinking)AnimateTimbers(effect,Mathf.Clamp01((world.Time-ev.time)/duration));
                effect.go.SetActive(true);active.Add(effect);
            }
        }
        // Brief flash, expanding powder plume and a soft ground impact have distinct
        // lifetimes. Everything is driven by recorded event time, including pause.
        private static void Animate(Effect effect,float t)
        {
            var camera=Camera.main;
            var billboard=camera!=null?Quaternion.LookRotation(camera.transform.forward,camera.transform.up):Quaternion.identity;
            effect.go.transform.position=effect.origin;effect.go.transform.localScale=effect.scale;
            if(effect.waterImpact)
            {
                AnimateWaterImpact(effect,t,billboard);
                return;
            }
            float seconds=t*effect.duration;
            float flashLength=effect.navalFire?.17f:.055f;
            float flash=1-Mathf.Clamp01(seconds/flashLength);
            effect.renderer.enabled=!effect.dust&&(!effect.fire||flash>0);
            effect.renderer.transform.rotation=billboard;
            float coreSize=effect.fire?effect.navalFire?1.45f*Mathf.Lerp(.47f,1,flash):.85f*flash:1+t*.7f;
            effect.renderer.transform.localScale=new Vector3(coreSize,coreSize,coreSize);
            effect.tint.SetColor("_BaseColor",new Color(effect.color.r,effect.color.g,effect.color.b,
                effect.fire?flash:(1-t)*.7f));
            effect.renderer.SetPropertyBlock(effect.tint);
            for(int i=0;i<effect.smoke.Length;i++)
            {
                var puff=effect.smoke[i];puff.gameObject.SetActive(effect.fire||effect.dust);
                if(!effect.fire&&!effect.dust)continue;
                float age=Mathf.Clamp01(t-i*.025f);
                float expansion=effect.fire?.50f+age*(effect.heavy?2.5f:2.2f):.32f+age*1.9f;
                float size=expansion*(1+i*.15f);
                puff.localScale=new Vector3(size,size*(.82f+i*.05f),1);
                puff.rotation=billboard*Quaternion.AngleAxis(effect.variation*93+i*73,Vector3.forward);
                float side=(i-1)*.20f+Mathf.Sin(effect.variation*6.283f+i)*age*.24f;
                // Forward blast gives way to rising smoke; no target position is read.
                float drift=effect.fire?.12f+i*.19f+(1-Mathf.Exp(-age*6))*.65f:0;
                float rise=effect.fire?.08f+age*(effect.heavy?1.15f:.75f):age*.36f;
                puff.localPosition=new Vector3(side+age*.24f,rise,drift);
                float alpha=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,1,age)))*(effect.fire?.72f:.43f)*(1-i*.12f);
                float shade=.76f+i*.035f;
                var tint=effect.fire?new Color(shade,shade*.98f,shade*.92f,alpha):
                    new Color(effect.color.r,effect.color.g,effect.color.b,alpha);
                effect.tint.SetColor("_BaseColor",tint);effect.smokeRenderers[i].SetPropertyBlock(effect.tint);
            }
        }

        private static void AnimateWaterImpact(Effect effect,float t,Quaternion billboard)
        {
            effect.renderer.enabled=true;
            effect.renderer.transform.rotation=Quaternion.Euler(90,effect.variation*360,0);
            effect.renderer.transform.localScale=Vector3.one*Mathf.Lerp(2.8f,6.2f,Mathf.Sqrt(t));
            effect.tint.SetColor("_BaseColor",new Color(.82f,.94f,.96f,.9f*(1-t)));
            effect.renderer.SetPropertyBlock(effect.tint);
            for(int i=0;i<effect.smoke.Length;i++)
            {
                var spray=effect.smoke[i];
                float age=Mathf.Clamp01((t-i*.055f)/.57f);
                bool visible=t>=i*.055f&&age<1;
                spray.gameObject.SetActive(visible);
                if(!visible)continue;
                float side=i-1;
                float lift=Mathf.Sin(age*Mathf.PI);
                spray.localPosition=new Vector3(side*(1.16f+age*.68f),.37f+lift*1.10f,i*.29f-.26f);
                spray.rotation=billboard*Quaternion.AngleAxis(side*(14+age*19),Vector3.forward);
                spray.localScale=new Vector3(.65f+age*.61f,.76f+lift*1.29f,1);
                var tint=new Color(.82f,.96f,1,(1-age)*.87f);
                effect.tint.SetColor("_BaseColor",tint);
                effect.smokeRenderers[i].SetPropertyBlock(effect.tint);
            }
        }

        private void SetEffectMaterials(Effect effect)
        {
            effect.renderer.sharedMaterial=effect.waterImpact?foamMaterial:material;
            var cloudMaterial=effect.waterImpact?sprayMaterial:smokeMaterial;
            foreach(var renderer in effect.smokeRenderers)renderer.sharedMaterial=cloudMaterial;
            if(effect.timbers!=null&&!effect.sinking)
                foreach(var timber in effect.timbers)timber.enabled=false;
        }

        internal void MarkHullDamage(int id,Transform model,Vector3 waterline,float hullLength,float health)
        {
            if(world==null)return;
            float side=BoatPresentationMotion.ListSide(id);
            var deck=model.TransformPoint(new Vector3(side*hullLength*.19f,.56f,-hullLength*.24f));
            if(world.Fog.At(observer,new Vector2(deck.x,deck.z))!=VisibilityState.Visible)return;
            if(!damagedHulls.TryGetValue(id,out var effect))
            {
                if(damagedHulls.Count>=12||!HasRoom)return;
                effect=pool.Count>0?pool.Pop():Create();
                effect.go.transform.SetParent(parent,false);
                effect.waterImpact=false;effect.sinking=false;
                SetEffectMaterials(effect);
                effect.renderer.sharedMaterial=foamMaterial;
                effect.go.SetActive(true);damagedHulls.Add(id,effect);
            }
            effect.markedFrame=Time.frameCount;
            bool critical=health<=BoatPresentationMotion.FloodingThreshold;
            effect.go.name=critical?"Flooded hull smoke and foam":"Damaged hull smoke";
            effect.go.transform.SetPositionAndRotation(waterline,Quaternion.identity);
            effect.go.transform.localScale=Vector3.one;
            effect.renderer.enabled=critical;
            var camera=Camera.main;
            var billboard=camera!=null?camera.transform.rotation:Quaternion.identity;
            if(critical)
            {
                var foam=effect.renderer.transform;
                foam.position=new Vector3(deck.x,waterline.y+.075f,deck.z);
                foam.rotation=Quaternion.Euler(90,model.rotation.eulerAngles.y,0);
                float pulse=Mathf.Sin(world.Time*4+id)*.13f;
                foam.localScale=new Vector3(hullLength*(.68f+pulse),hullLength*(1.62f+pulse),1);
                effect.tint.SetColor("_BaseColor",new Color(.75f,.90f,.92f,.46f+pulse));
                effect.renderer.SetPropertyBlock(effect.tint);
            }
            float spread=hullLength*(critical?.73f:.48f);
            for(int i=0;i<effect.smoke.Length;i++)
            {
                float time=Mathf.Repeat(world.Time*.64f+i*.333f+id*.21f,1);
                var smoke=effect.smoke[i];smoke.gameObject.SetActive(true);
                smoke.position=deck+new Vector3((time*.52f+i*.10f)*spread,.18f+time*spread*2.4f,time*spread*.32f);
                smoke.rotation=billboard*Quaternion.AngleAxis(i*71+time*34,Vector3.forward);
                smoke.localScale=Vector3.one*spread*(.52f+time*1.1f);
                float gray=critical?.32f:.55f;
                effect.tint.SetColor("_BaseColor",new Color(gray,gray*.96f,gray*.9f,Mathf.Sin(time*Mathf.PI)*(critical?.82f:.66f)));
                effect.smokeRenderers[i].SetPropertyBlock(effect.tint);
            }
        }

        private void AnimateTimbers(Effect effect,float progress)
        {
            if(effect.timbers==null)
            {
                if(timberMesh==null)
                {
                    timberMesh=new Mesh{name="Split hull timber"};
                    timberMesh.vertices=new[]{new Vector3(-.09f,0,-.48f),new Vector3(.10f,0,-.52f),
                        new Vector3(.15f,0,.32f),new Vector3(-.015f,0,.54f),new Vector3(-.14f,0,.29f),
                        new Vector3(-.09f,-.065f,-.48f),new Vector3(.10f,-.065f,-.52f),
                        new Vector3(.15f,-.065f,.32f),new Vector3(-.015f,-.065f,.54f),new Vector3(-.14f,-.065f,.29f)};
                    timberMesh.triangles=new[]{0,2,1,0,3,2,0,4,3,5,6,7,5,7,8,5,8,9,
                        0,1,6,0,6,5,1,2,7,1,7,6,2,3,8,2,8,7,3,4,9,3,9,8,4,0,5,4,5,9};
                    timberMesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,.8f),new Vector2(.48f,1),new Vector2(0,.8f),
                        new Vector2(0,0),new Vector2(1,0),new Vector2(1,.8f),new Vector2(.48f,1),new Vector2(0,.8f)};
                    timberMesh.RecalculateNormals();timberMesh.RecalculateTangents();
                }
                effect.timbers=new MeshRenderer[4];
                var wood=ArchitecturalMaterials.Get(ArchitecturalMaterials.Surface.Wood,new Color(.29f,.19f,.105f));
                for(int i=0;i<effect.timbers.Length;i++)
                {
                    var debris=new GameObject("Detached hull timber");
                    debris.transform.SetParent(effect.go.transform,false);
                    debris.AddComponent<MeshFilter>().sharedMesh=timberMesh;
                    var renderer=debris.AddComponent<MeshRenderer>();renderer.sharedMaterial=wood;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    effect.timbers[i]=renderer;
                }
            }
            float thrown=Mathf.Clamp01(progress*2.25f);
            float spread=.24f+2.4f*Mathf.Sqrt(progress);
            for(int i=0;i<effect.timbers.Length;i++)
            {
                float angle=(i*.25f+effect.variation)*Mathf.PI*2;
                var timber=effect.timbers[i];
                timber.transform.localPosition=new Vector3(Mathf.Cos(angle)*spread,.06f+Mathf.Sin(thrown*Mathf.PI)*1.02f-
                    Mathf.SmoothStep(0,.47f,Mathf.InverseLerp(.70f,1,progress)),Mathf.Sin(angle)*spread);
                timber.transform.localRotation=Quaternion.Euler(Mathf.Sin(thrown*Mathf.PI)*58,angle*Mathf.Rad2Deg+progress*62,i*21*(1-thrown));
                timber.transform.localScale=Vector3.one*(.77f+i*.18f);
                var p=timber.transform.position;
                timber.enabled=world.Fog.At(observer,new Vector2(p.x,p.z))==VisibilityState.Visible;
            }
        }

        private void UpdateBuildingFires()
        {
            visibleFires.Clear();
            foreach(var fire in world.BurningArrows)
            {
                var target=world.Get(fire.target);
                if(target?.Alive==true&&world.IsVisible(observer,target))visibleFires.Add(fire.target);
            }
            extinguishedFires.Clear();
            foreach(var id in buildingFires.Keys)if(!visibleFires.Contains(id))extinguishedFires.Add(id);
            foreach(var id in extinguishedFires)
            {
                Recycle(buildingFires[id]);buildingFires.Remove(id);
            }
            if(visibleFires.Count==0)return;

            var camera=Camera.main;
            var billboard=camera!=null?Quaternion.LookRotation(camera.transform.forward,camera.transform.up):Quaternion.identity;
            foreach(var id in visibleFires)
            {
                var target=world.Get(id);
                if(!buildingFires.TryGetValue(id,out var effect))
                {
                    if(!HasRoom)continue;
                    effect=pool.Count>0?pool.Pop():Create();
                    effect.go.name="Burning building";
                    effect.waterImpact=false;effect.sinking=false;
                    SetEffectMaterials(effect);
                    effect.go.transform.SetParent(parent,false);
                    effect.go.SetActive(true);
                    buildingFires.Add(id,effect);
                }
                float ground=world.SurfaceHeight(target.position);
                float spread=Mathf.Clamp(target.def.width*.24f,.55f,1.8f);
                float flicker=.87f+.13f*Mathf.Sin(world.Time*19+id);
                effect.go.transform.SetPositionAndRotation(new Vector3(target.position.x+spread*.68f,
                    ground+Mathf.Clamp(Mathf.Max(target.def.width,target.def.depth)*.84f,2.35f,5f),
                    target.position.y-spread*.48f),Quaternion.identity);
                effect.go.transform.localScale=Vector3.one;
                effect.renderer.enabled=true;effect.renderer.transform.rotation=billboard;
                effect.renderer.transform.localScale=new Vector3(spread,spread*1.45f*flicker,1);
                effect.tint.SetColor("_BaseColor",new Color(1,.43f,.075f,.84f*flicker));
                effect.renderer.SetPropertyBlock(effect.tint);
                for(int i=0;i<effect.smoke.Length;i++)
                {
                    float age=Mathf.Repeat(world.Time*.47f+i*.31f+id*.11f,1);
                    var puff=effect.smoke[i];puff.gameObject.SetActive(true);
                    puff.localPosition=new Vector3((i-1)*spread*.19f+age*.52f,.25f+age*2.3f,age*.22f);
                    puff.rotation=billboard*Quaternion.AngleAxis(i*60+age*80,Vector3.forward);
                    puff.localScale=Vector3.one*(spread*(.50f+age*.94f));
                    effect.tint.SetColor("_BaseColor",new Color(.22f,.18f,.16f,Mathf.Sin(age*Mathf.PI)*.73f));
                    effect.smokeRenderers[i].SetPropertyBlock(effect.tint);
                }
            }
        }

        private static Material TransparentMaterial(string name,Texture2D texture)
        {
            // Explicit alpha blending is included in the player through Resources.
            // Runtime-created URP Unlit materials may lose their transparent variant.
            var result=new Material(Resources.Load<Shader>("CombatBillboard")){name=name,renderQueue=3000,enableInstancing=true};
            result.SetTexture("_BaseMap",texture);
            return result;
        }

        private Effect Create()
        {
            if(smokeMaterial==null)
            {
                smokeTexture=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Billowing powder smoke",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                flashTexture=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Soft muzzle flash",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                var smoke=new Color32[64*64];var flash=new Color32[64*64];
                for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                {
                    float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f;
                    float r=Mathf.Sqrt(dx*dx+dy*dy),theta=Mathf.Atan2(dy,dx);
                    float edge=.83f+.08f*Mathf.Sin(theta*5+.5f)+.045f*Mathf.Cos(theta*3);
                    float billow=Mathf.Clamp01((edge-r)/.48f);
                    float grain=.60f+.40f*Mathf.PerlinNoise(x*.105f+3.1f,y*.105f+1.8f);
                    float light=Mathf.Clamp01(.80f+dy*.13f-dx*.08f)*grain;
                    smoke[y*64+x]=new Color(light,light,light,Mathf.SmoothStep(0,1,billow)*.86f);
                    float glow=Mathf.Pow(Mathf.Clamp01(1-r),3);
                    float rays=Mathf.Pow(Mathf.Max(0,1-r/(.40f+.45f*Mathf.Pow(Mathf.Abs(Mathf.Cos(theta*3)),7))),2);
                    flash[y*64+x]=new Color(1,.84f+.16f*glow,.45f+.55f*glow,Mathf.Clamp01(glow*1.5f+rays*.65f));
                }
                smokeTexture.SetPixels32(smoke);smokeTexture.Apply(false,true);
                flashTexture.SetPixels32(flash);flashTexture.Apply(false,true);
                smokeMaterial=TransparentMaterial("Frontier drifting powder smoke",smokeTexture);
                material=TransparentMaterial("Frontier soft combat flash",flashTexture);
                CreateWaterMaterials();
            }
            var go=new GameObject("Pooled combat feedback");
            var core=GameObject.CreatePrimitive(PrimitiveType.Quad);core.name="Flash or impact core";core.transform.SetParent(go.transform,false);
            var collider=core.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            var renderer=core.GetComponent<Renderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            var effect=new Effect{go=go,renderer=renderer};
            for(int i=0;i<effect.smoke.Length;i++)
            {
                var puff=GameObject.CreatePrimitive(PrimitiveType.Quad);puff.name="Powder smoke";
                puff.transform.SetParent(go.transform,false);
                var smokeCollider=puff.GetComponent<Collider>();smokeCollider.enabled=false;Destroy(smokeCollider);
                var smokeRenderer=puff.GetComponent<Renderer>();smokeRenderer.sharedMaterial=smokeMaterial;
                smokeRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;smokeRenderer.receiveShadows=false;
                puff.SetActive(false);effect.smoke[i]=puff.transform;effect.smokeRenderers[i]=smokeRenderer;
            }
            return effect;
        }

        private void CreateWaterMaterials()
        {
            const int size=64;
            foamTexture=new Texture2D(size,size,TextureFormat.RGBA32,false)
                {name="Broken impact ripples",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            sprayTexture=new Texture2D(size,size,TextureFormat.RGBA32,false)
                {name="Water spray",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var foam=new Color32[size*size];
            var spray=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f;
                float angle=Mathf.Atan2(dy,dx);
                float radius=Mathf.Sqrt(dx*dx+dy*dy)+Mathf.Sin(angle*7)*.022f;
                float crest=Mathf.Clamp01(1-Mathf.Abs(radius-.82f)/.091f);
                float inside=.40f*Mathf.Clamp01(1-Mathf.Abs(radius-.61f)/.093f);
                float gaps=Mathf.SmoothStep(.24f,1,Mathf.PerlinNoise(dx*4.3f+3,dy*4.3f+6));
                foam[y*size+x]=new Color(1,1,1,Mathf.Max(crest,inside)*gaps);

                float height=y/(size-1f);
                float width=Mathf.Lerp(.85f,.20f,height);
                float fan=Mathf.Clamp01(1-Mathf.Abs(dx)/width)*Mathf.Sin(height*Mathf.PI);
                float strands=Mathf.Pow(.5f+.5f*Mathf.Sin(44*dx/(width+.12f)+height*4),2);
                float flecks=Mathf.SmoothStep(.21f,.96f,Mathf.PerlinNoise(x*.37f+8,y*.24f+2));
                spray[y*size+x]=new Color(1,1,1,Mathf.Clamp01(fan*(.44f+strands+flecks)*1.4f));
            }
            foamTexture.SetPixels32(foam);foamTexture.Apply(false,true);
            sprayTexture.SetPixels32(spray);sprayTexture.Apply(false,true);
            foamMaterial=TransparentMaterial("Frontier impact foam ring",foamTexture);
            sprayMaterial=TransparentMaterial("Frontier impact spray",sprayTexture);
        }
        private void Recycle(Effect effect){effect.go.SetActive(false);pool.Push(effect);}
        public void Dispose()
        {
            muzzleOrigin=null;
            foreach(var effect in active)if(effect.go!=null){effect.go.SetActive(false);Destroy(effect.go);}active.Clear();
            foreach(var effect in buildingFires.Values)if(effect.go!=null){effect.go.SetActive(false);Destroy(effect.go);}
            buildingFires.Clear();visibleFires.Clear();extinguishedFires.Clear();
            foreach(var effect in damagedHulls.Values)if(effect.go!=null){effect.go.SetActive(false);Destroy(effect.go);}
            damagedHulls.Clear();unmarkedHulls.Clear();
            while(pool.Count>0){var effect=pool.Pop();if(effect.go!=null)Destroy(effect.go);}
            if(foamMaterial!=null)Destroy(foamMaterial);if(sprayMaterial!=null)Destroy(sprayMaterial);
            if(foamTexture!=null)Destroy(foamTexture);if(sprayTexture!=null)Destroy(sprayTexture);
            if(timberMesh!=null)Destroy(timberMesh);timberMesh=null;
            foamMaterial=null;sprayMaterial=null;foamTexture=null;sprayTexture=null;
            if(material!=null)Destroy(material);if(smokeMaterial!=null)Destroy(smokeMaterial);if(smokeTexture!=null)Destroy(smokeTexture);if(flashTexture!=null)Destroy(flashTexture);material=null;smokeMaterial=null;smokeTexture=null;flashTexture=null;world=null;eventCursor=0;healingShownAt.Clear();
        }
        private void OnDestroy(){Dispose();}
    }
}
