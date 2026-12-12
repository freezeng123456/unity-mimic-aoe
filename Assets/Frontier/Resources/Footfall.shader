Shader "Frontier/Footfall"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-12" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Point { float4 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; half2 uv:TEXCOORD0; };
            Varyings vert(Point i)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(i.positionOS.xyz);
                o.color=i.color;
                o.uv=i.uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half falloff=saturate(1-dot(i.uv,i.uv));
                if(i.color.r>.3)
                    falloff*=.78+.22*sin(i.uv.x*9+sin(i.uv.y*8)*2);
                return half4(i.color.rgb,i.color.a*falloff*falloff);
            }
            ENDHLSL
        }
    }
}
