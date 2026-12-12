Shader "Frontier/Boat Wake"
{
    Properties {[MainColor] _BaseColor("Foam",Color)=(.56,.73,.66,.44) _Phase("Simulation phase",Float)=0}
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1,-1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;float _Phase;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o;}
            half4 frag(Varyings i):SV_Target
            {
                float t=i.uv.y*27-_Phase*5.4;
                float curl=sin(t+i.uv.x*6+sin(t*.36)*2);
                float side=i.uv.x-.51+.12*sin(t*.54)+.055*curl;
                half plume=1-smoothstep(.07,.45,abs(side));
                half streak=1-smoothstep(.012,.095,abs(side-.25));
                half froth=smoothstep(-.83,.72,curl+sin(t*2.63+i.uv.x*24)*.57);
                half alpha=(plume*(.43+.69*froth)+streak*.83)*(1-smoothstep(.31,1,i.uv.y));
                return half4(_BaseColor.rgb*(1+froth*.28),_BaseColor.a*alpha);
            }
            ENDHLSL
        }
    }
}
