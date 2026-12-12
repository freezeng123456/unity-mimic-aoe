Shader "Frontier/Road Shoulder"
{
    Properties
    {
        _BaseMap("Earth",2D)="white"{}
        _BaseColor("Earth tint",Color)=(.58,.48,.32,1)
        _WheelTracks("Caravan tracks",Float)=0
        _Paving("Masonry course",Vector)=(1,1,0,0)
    }
    SubShader
    {
        // Draw before the world fog overlay (Transparent = 3000), so softened
        // edges do not reveal terrain hidden by the player's vision.
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Name "Soft earth shoulder"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _Paving;
            half _WheelTracks;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half2 section:TEXCOORD2;};
            Varyings vert(Attributes v)
            {
                Varyings o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.section=v.color.ra;return o;
            }
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p)
            {
                float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.positionWS.xz;
                half a=saturate(i.section.y);
                half grain=noise(p*3.1)-.5;
                half wear=noise(p*.83)-.5;
                a=saturate(a+(grain+wear*.67)*1.8*a*(1-a));
                half3 earth=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p).rgb*_BaseColor.rgb;
                earth*=1+grain*.13+wear*.20;
                if(_WheelTracks>.5)
                {
                    // Follow the mesh through turns. The canted shoulder and two
                    // broken wheel lines remain inside the original dry strip.
                    float side=abs(i.section.x-.5+wear*.034+grain*.013);
                    half ruts=1-smoothstep(.024,.083,abs(side-.209));
                    half crown=1-smoothstep(.04,.155,side);
                    half verge=smoothstep(.29,.48,side+grain*.045);
                    a*=1-.56*verge-crown*(.14+wear*.24);
                    earth*=lerp(half3(1.20,1.17,1.10),half3(.72,.69,.66),ruts*(.87+grain*.25));
                    earth*=lerp(half3(1,1,1),half3(.76,.87,.65),crown);
                }
                if(_Paving.z>.01)
                {
                    // Mortar fades below a pixel. Staggered courses continue
                    // from doorsteps into roads in the same world coordinates.
                    float2 uv=p*_Paving.xy+grain*.042;
                    uv.x+=floor(uv.y)*.5;
                    float2 tile=floor(uv), local=frac(uv);
                    float2 edge=min(local,1-local)/_Paving.xy;
                    float pixel=max(length(ddx(p)),length(ddy(p)));
                    half joint=1-smoothstep(.003,.014+pixel*.75,min(edge.x,edge.y));
                    half course=(1-smoothstep(.036,.125,pixel))*saturate(.82+wear*.52);
                    half cut=hash(tile)-.5;
                    earth*=1+_Paving.z*(cut*.28-joint*.47*course+.06);
                }
                half3 n=normalize(i.normalWS);Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 illumination=SampleSH(n)+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
                return half4(earth*illumination,a);
            }
            ENDHLSL
        }
    }
}
