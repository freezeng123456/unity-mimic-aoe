Shader "Frontier/Landscape Edge"
{
    Properties { _MainTex("Terrain",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Background" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Input { float4 pos:POSITION; half4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float2 xz:TEXCOORD0; half3 tint:TEXCOORD1; };
            Output vert(Input v)
            {
                Output o;
                o.pos=TransformObjectToHClip(v.pos.xyz);
                o.xz=v.pos.xz;
                o.tint=v.color.rgb;
                return o;
            }
            half4 frag(Output f):SV_Target
            {
                float d=max(abs(f.xz.x-64),abs(f.xz.y-64))-64;
                half grain=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,f.xz/69.0).g;
                half detail=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,f.xz/10.0).g;
                half3 tint=f.tint*(.48+grain*1.65+detail*1.25);
                // Keep the scenery dimmer than the field and closer to the surrounding fog.
                tint=lerp(half3(.006,.013,.018),tint,.46-.22*smoothstep(4,60,d));
                half3 gold=half3(.35,.242,.09);
                float rim=1-smoothstep(.045,.16+fwidth(d),abs(d-.24));
                return half4(lerp(tint,gold,.66*rim),1);
            }
            ENDHLSL
        }
    }
}
