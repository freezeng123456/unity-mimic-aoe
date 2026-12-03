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
            public int healer,patient;public bool fire,dust,heavy,navalFire,waterImpact;public float variation;public Color color;
            public readonly Transform[] smoke=new Transform[3];public readonly Renderer[] smokeRenderers=new Renderer[3];
        }
        private World world;private Transform parent;private int observer,eventCursor;
        private System.Func<int,float,Vector3?> muzzleOrigin;
        private readonly List<Effect> active=new List<Effect>();
        private readonly Stack<Effect> pool=new Stack<Effect>();
        private readonly Dictionary<int,float> healingShownAt=new Dictionary<int,float>();
        private readonly Dictionary<int,Effect> buildingFires=new Dictionary<int,Effect>();
        private readonly HashSet<int> visibleFires=new HashSet<int>();
        private readonly List<int> extinguishedFires=new List<int>();
        private Material material,smokeMaterial,foamMaterial,sprayMaterial;
        private Texture2D smokeTexture,flashTexture,foamTexture,sprayTexture;
        public const int Capacity=48;
        public int ActiveCount=>active.Count;
        public int PooledCount=>pool.Count;
        public int BurningBuildingCount=>buildingFires.Count;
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
            }
            UpdateBuildingFires();
            if(world.Paused)return;
            for(;eventCursor<world.Events.Count;eventCursor++)
            {
                var ev=world.Events[eventCursor];float duration;Vector3 scale;Color color;
                bool heavy=false,navalFire=false,waterImpact=false;
                if(ev.kind=="Fire"&&!IsMeleeFire(ev))
                {
                    var source=world.Get(ev.entity);
                    if(ev.message==World.RidgeJavelinFire||ProceduralArt.FiresArrow(source?.def.id)||ProceduralArt.EthiopianJavelin122(source?.def.id)||
                        source?.def.id=="meiji_grenadier"||source?.def.id==World.Humbaraci&&!world.HasGrenadeLaunchers(source))continue;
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
                {duration=.85f;scale=Vector3.one*.72f;color=new Color(.48f,.42f,.32f);}
                else if(ev.kind=="Heal"&&ev.hasHealing&&ev.healing!=null&&ev.healing.actual>0)
                {
                    if(!world.IsVisible(observer,world.Get(ev.entity))||!world.IsVisible(observer,world.Get(ev.target)))continue;
                    if(healingShownAt.TryGetValue(ev.target,out float shown)&&ev.time-shown<.7f)continue;
                    duration=.36f;scale=new Vector3(.32f,.12f,.32f);color=new Color(.77f,.88f,.72f);
                }
                else continue;
                if(world.Time-ev.time>=duration||!CanDisplay(world,observer,ev)||active.Count+buildingFires.Count>=Capacity)continue;
                var effect=pool.Count>0?pool.Pop():Create();effect.go.name="Pooled combat feedback";effect.start=ev.time;effect.duration=duration;effect.scale=scale;
                effect.fire=ev.kind=="Fire";effect.dust=ev.kind is "Impact" or "RidgeJavelinImpact" or "Death";effect.heavy=heavy;effect.color=color;
                effect.navalFire=navalFire;effect.waterImpact=waterImpact;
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
                    if(active.Count+buildingFires.Count>=Capacity)continue;
                    effect=pool.Count>0?pool.Pop():Create();
                    effect.go.name="Burning building";
                    effect.waterImpact=false;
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
            while(pool.Count>0){var effect=pool.Pop();if(effect.go!=null)Destroy(effect.go);}
            if(foamMaterial!=null)Destroy(foamMaterial);if(sprayMaterial!=null)Destroy(sprayMaterial);
            if(foamTexture!=null)Destroy(foamTexture);if(sprayTexture!=null)Destroy(sprayTexture);
            foamMaterial=null;sprayMaterial=null;foamTexture=null;sprayTexture=null;
            if(material!=null)Destroy(material);if(smokeMaterial!=null)Destroy(smokeMaterial);if(smokeTexture!=null)Destroy(smokeTexture);if(flashTexture!=null)Destroy(flashTexture);material=null;smokeMaterial=null;smokeTexture=null;flashTexture=null;world=null;eventCursor=0;healingShownAt.Clear();
        }
        private void OnDestroy(){Dispose();}
    }
}
