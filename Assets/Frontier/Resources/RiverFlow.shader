Shader "Frontier/River Flow"
{
    Properties
    {
        _BaseMap("Fine ripples",2D)="white"{}
        _BumpMap("Ripple normals",2D)="bump"{}
        [MainColor] _BaseColor("Water tint",Color)=(1,1,1,1)
        _BumpScale("Ripple amplitude",Float)=0.42
        _Smoothness("Surface gloss",Float)=0.72
        _Metallic("Glints",Float)=0.12
        _FlowTime("Simulation flow time",Float)=0
        _RiverTheme("Estuary and tropical tint",Float)=0
        _StraightUvWidth("Original crossing UV width",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10"}
        Pass
        {
            Name "River current"
            Tags {"LightMode"="UniversalForward"}
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _FlowTime, _RiverTheme, _StraightUvWidth;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float2 uv:TEXCOORD0;float2 flow:TEXCOORD1;float4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float2 uv:TEXCOORD1;float4 color:TEXCOORD2;float2 flow:TEXCOORD3;float unionFlow:TEXCOORD4;};
            Varyings vert(Attributes v)
            {
                Varyings o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.positionWS);o.uv=v.uv;o.color=v.color;
                o.unionFlow=dot(v.flow,v.flow)>.01?1:0;
                o.flow=o.unionFlow>.5?v.flow:float2(0,1);return o;
            }
            float2 ChannelFrame(float2 p,float2 flow,float unionFlow)
            {
                if(unionFlow<.5)return p;
                // Union meshes carry the blended direction of their adjoining
                // channels. Evaluate waves in that same local frame.
                p.x/=2.4;
                float lengthSquared=dot(flow,flow);
                float2 downstream=lengthSquared>.0001?flow*rsqrt(lengthSquared):float2(0,1);
                return float2(dot(p,float2(downstream.y,-downstream.x))*2.4,dot(p,downstream));
            }
            float4 Current(float2 p)
            {
                float lane=sin(p.x*14+sin(p.y*2.7)*.9+sin(p.y*.83+p.x*2)*.6);
                float crest=sin(p.y*22+p.x*5+lane*1.4);
                float crossing=cos(p.y*36-p.x*12+lane*.9);
                float ribbon=smoothstep(.48,.93,lane)*smoothstep(-.25,.80,sin(p.y*5+p.x*8));
                return float4(lane,crest,crossing,ribbon);
            }
            float BankHash(float2 p)
            {
                float3 q=frac(float3(p.x,p.y,p.x)*.1031);
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float BankNoise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(BankHash(cell),BankHash(cell+float2(1,0)),f.x),
                    lerp(BankHash(cell+float2(0,1)),BankHash(cell+1),f.x),f.y);
            }
            half4 frag(Varyings i):SV_Target
            {
                // U crosses a channel; V is accumulated river arc length. The
                // moving ripples follow bends. Union currents use two periodic
                // phases to keep texture distortion bounded during long matches.
                float time=_FlowTime*.045,phase=i.unionFlow>.5?frac(time):time;
                float2 basis=float2(i.uv.x*2.4,i.uv.y),velocity=float2(i.flow.x*2.4,i.flow.y);
                // Shear the channels unevenly. A regular cross wave produced a
                // visible matrix of white dots at the overhead camera angle.
                float2 waterPoint=i.positionWS.xz;
                float banks=BankNoise(waterPoint*.23);
                float patch=BankNoise(waterPoint*.73);
                basis+=float2(banks-.5,patch-.5)*float2(.132,.047);
                float2 flowing=basis-velocity*phase;
                half fine=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,flowing).g;
                float4 current=Current(ChannelFrame(flowing,i.flow,i.unionFlow));
                if(i.unionFlow>.5)
                {
                    float2 other=basis-velocity*frac(phase+.5);float blend=abs(phase*2-1);
                    fine=lerp(fine,SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,other).g,blend);
                    current=lerp(current,Current(ChannelFrame(other,i.flow,i.unionFlow)),blend);
                }
                half tropical=saturate(1-abs(_RiverTheme-.45)/.45);
                half estuary=saturate((_RiverTheme-.45)/.55);
                // Broken patches of ripples in world metres keep the bends
                // from stretching the arc-length ripples into parallel stripes.
                half tidalMouth=estuary*smoothstep(79,109,waterPoint.y);
                float phaseOffset=banks*8.3;
                float distortion=phaseOffset+sin(dot(waterPoint,float2(.62,.37)))*1.4;
                float roll=_FlowTime*.92;
                // Lengthwise streaks in the channel and shorter wind wrinkles.
                float riffle=BankNoise(waterPoint*float2(1.71,3.27)+float2(banks,roll*-.38));
                half first=sin(dot(waterPoint,float2(1.52,7.94))+distortion+riffle*3.4-roll);
                half second=sin(dot(waterPoint,float2(-2.06,10.5))-distortion+patch*5.1-roll*1.36);
                half third=sin(dot(waterPoint,float2(3.19,14.37))+phaseOffset*.6+riffle*4.5-roll*1.72);
                half roughness=smoothstep(.16,.82,patch)*lerp(1,.59,tidalMouth);
                half shortWave=(first*.45+second*.36+third*.19)*roughness;
                half3 n=normalize(half3(first*.088*roughness+third*.039,1,second*.093*roughness-first*.024));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half lit=.58+.42*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
                half3 view=normalize(GetWorldSpaceViewDir(i.positionWS));
                half fresnel=.045+pow(1-saturate(dot(n,view)),3)*.52;
                half specular=saturate(dot(n,normalize(view+sun.direction)));
                half glint=(pow(specular,20)*.060+pow(specular,94)*.29)*sun.shadowAttenuation;
                // Depth on curved and merged rivers is supplied by the mesh.
                // The original crossing is a single quad and uses its width.
                half depth=saturate(i.color.r);
                if(_StraightUvWidth>0)
                    depth=sqrt(saturate(1-abs(i.uv.x/_StraightUvWidth*2-1)));
                half3 shallow=lerp(half3(.19,.32,.25),half3(.29,.50,.38),tropical);
                shallow=lerp(shallow,half3(.31,.39,.32),estuary);
                shallow=lerp(shallow,half3(.26,.38,.30),tidalMouth);
                half3 deep=lerp(half3(.040,.145,.175),half3(.035,.23,.26),tropical);
                deep=lerp(deep,half3(.047,.135,.18),estuary);
                deep=lerp(deep,half3(.052,.162,.157),tidalMouth);
                half siltDepth=saturate(depth + (patch-.48)*.165 + (banks-.5)*.22 + shortWave*.057);
                shallow=lerp(shallow,half3(.285,.35,.205),.42*(1-tropical));
                deep*=lerp(half3(.72,.85,.88),half3(1.17,1.14,1.14),banks);
                half3 col=lerp(shallow,deep,smoothstep(.035,.81,siltDepth))*lit;
                col*=1+current.x*.021+current.y*.017+shortWave*.094+(patch-.5)*.135;
                // A sky-coloured sheen and moving sun glints are evaluated on
                // the ripple normal, without a second reflection render.
                half3 sky=lerp(half3(.25,.38,.43),half3(.29,.42,.52),estuary);
                sky*=.91+shortWave*.09+current.z*.025;
                half reflection=smoothstep(.33,.75,banks*.73+patch*.27+shortWave*.125);
                col=lerp(col,sky,(fresnel+.17*reflection)*(.55+.45*sun.shadowAttenuation));
                col+=sun.color*glint*lerp(1,.77,tidalMouth)+(fine-.08)*.038;
                col+=half3(.13,.22,.22)*current.w*roughness*(.065+.045*tropical);
                // Short crests break into individual flashes rather than
                // stretching the larger curved UV bands across the channel.
                half crest=smoothstep(.27,.66,shortWave+current.y*.083)*smoothstep(.31,.73,riffle);
                col+=half3(.56,.65,.66)*crest*(.215+.08*tropical)*sun.shadowAttenuation;

                if(depth<.42)
                {
                    // Fragmented foam remains within the real shallow zone,
                    // including where two tributaries share a single boundary.
                    half fleck=BankNoise(waterPoint*3.8);
                    half silt=(1-smoothstep(.06,.42,depth))*(patch-.48);
                    col*=1+silt*.34;
                    half foamCenter=.056+patch*.114+shortWave*.028+(riffle-.5)*.054;
                    half lace=1-smoothstep(.006,.056,abs(depth-foamCenter));
                    half breaks=smoothstep(.39,.70,patch*.52+fleck*.48+shortWave*.14);
                    half foam=lace*breaks*lerp(.43,.59,tropical)*lerp(1,.72,estuary);
                    col=lerp(col,half3(.59,.74,.65)*lit,foam);
                }
                return half4(saturate(col*_BaseColor.rgb),1);
            }
            ENDHLSL
        }
    }
}
