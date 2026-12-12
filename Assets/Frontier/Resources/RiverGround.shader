Shader "Frontier/River Ground"
{
    Properties
    {
        _GroundCover("Visible canopy, footfall and foundations",2D)="black"{}
        _GrassMap("Meadow texture",2D)="white"{}
        _GrassNormals("Meadow normals",2D)="bump"{}
        _MeadowDetail("Original painted meadow",2D)="white"{}
        _PaintedStrength("Painted surface blend",Range(0,1))=0
        _MeadowOnly("Use legacy meadow surface",Float)=0
        _RiparianDetail("River valley colour variation",Range(0,1))=0
        _BrokenShore("Uneven wet sand and turf on winding banks",Range(0,1))=0
        _SoilMap("Soil and sand texture",2D)="white"{}
        _SoilNormals("Soil normals",2D)="bump"{}
        _SurfaceGrass("Photographed grass and stones",2D)="white"{}
        _SurfaceGrassNormal("Grass RGB normal",2D)="bump"{}
        _SurfaceSoil("Photographed soil detail",2D)="white"{}
        _SurfaceSoilNormal("Soil RGB normal",2D)="bump"{}
        _SurfaceStrength("Photographed surface blend",Range(0,1))=0
        _SurfaceGrassMetres("Grass texture metres",Float)=40
        _SurfaceSoilMetres("Soil texture metres",Float)=9
        _SurfaceGrassTint("Photographed grass tint",Color)=(.88,1.00,1.04,1)
        _SurfaceNormalStrength("Photographed normal strength",Range(0,1))=.32
        _SurfaceSoilDetail("Soil detail contrast",Range(0,1))=.30
        _TurfTint("Meadow tint",Color)=(1,1,1,1)
        _MudColor("Wet soil tint",Color)=(.39,.335,.225,1)
        _SandColor("Dry sand tint",Color)=(.62,.555,.37,1)
        _DetailOrigin("Deterministic landscape variation",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Name "Continuous riverbank layers"
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_GroundCover); SAMPLER(sampler_GroundCover);
            TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);
            TEXTURE2D(_GrassNormals); SAMPLER(sampler_GrassNormals);
            TEXTURE2D(_MeadowDetail); SAMPLER(sampler_MeadowDetail);
            TEXTURE2D(_SoilMap); SAMPLER(sampler_SoilMap);
            TEXTURE2D(_SoilNormals); SAMPLER(sampler_SoilNormals);
            TEXTURE2D(_SurfaceGrass); SAMPLER(sampler_SurfaceGrass);
            TEXTURE2D(_SurfaceGrassNormal); SAMPLER(sampler_SurfaceGrassNormal);
            TEXTURE2D(_SurfaceSoil); SAMPLER(sampler_SurfaceSoil);
            TEXTURE2D(_SurfaceSoilNormal); SAMPLER(sampler_SurfaceSoilNormal);
            CBUFFER_START(UnityPerMaterial)
            half4 _TurfTint,_MudColor,_SandColor,_SurfaceGrassTint;
            float4 _DetailOrigin;
            half _PaintedStrength,_MeadowOnly,_RiparianDetail,_BrokenShore;
            float _SurfaceGrassMetres,_SurfaceSoilMetres;
            half _SurfaceStrength,_SurfaceNormalStrength,_SurfaceSoilDetail;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half3 tangentWS:TEXCOORD2;half3 bitangentWS:TEXCOORD3;half3 layers:TEXCOORD4;};
            Varyings vert(Attributes v)
            {
                Varyings o;VertexNormalInputs basis=GetVertexNormalInputs(v.normalOS,v.tangentOS);
                o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=basis.normalWS;o.tangentWS=basis.tangentWS;o.bitangentWS=basis.bitangentWS;
                // Smooth weights interpolate across triangles. There are no
                // per-cell material cuts or thresholded terrain-texture masks.
                o.layers=v.color.rgb;return o;
            }
            half3 DecodeAuthoredNormal(half4 sampled)
            {return normalize(sampled.rgb*2-1);}
            float DetailHash(float2 p)
            {
                float3 q=frac(float3(p.x,p.y,p.x)*.1031);
                q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
            }
            float DetailNoise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(DetailHash(cell),DetailHash(cell+float2(1,0)),f.x),
                    lerp(DetailHash(cell+float2(0,1)),DetailHash(cell+1),f.x),f.y);
            }
            half4 frag(Varyings i):SV_Target
            {
                half3 weights=max(0,i.layers);weights/=max(.0001,weights.r+weights.g+weights.b);
                // Break up the sand/meadow transition in world space, while
                // keeping all terrain vertices and physical shore queries exact.
                // This only changes a surface's pigment, never the water edge.
                float2 detail=i.positionWS.xz+_DetailOrigin.xy;
                // A long, curved grain runs through adjacent meadow patches.
                // Reuse these two fields for moisture, the loam and the bank.
                float2 slope=float2(dot(detail,float2(.80,.60)),dot(detail,float2(-.60,.80)));
                half patch=DetailNoise(detail*.38);
                half broad=DetailNoise(slope*float2(.068,.115)+patch*.34);
                // The authored weights still delimit the bank. Restrict the
                // darkest wet pigment to its water-side part, with broader
                // sand/meadow fingers within that existing transition zone.
                half turfBreak=lerp((patch-.48)*1.48,(broad*.58+patch*.42-.425)*3.85,_BrokenShore);
                half pebbles=0;
                if(_RiparianDetail>.5 && weights.b<.999)
                {
                    pebbles=DetailNoise(detail*3.4)-.5;
                    turfBreak+=(patch-.48)*.88+pebbles*.84;
                }
                half turf=saturate(weights.b+turfBreak*weights.g);
                half wetEdge=weights.r+(patch-.5)*weights.r*.4+(broad-.5)*weights.r*.24+pebbles*.16;
                half wet=min(1-turf,smoothstep(lerp(.66,.52,_BrokenShore),1.17,wetEdge));
                weights=half3(wet,max(0,1-wet-turf),turf);
                weights=lerp(weights,half3(0,0,1),saturate(_MeadowOnly));
                half surfaceStrength=saturate(_SurfaceStrength);
                half3 albedo=0,tangentN=half3(0,0,1);
                if(surfaceStrength<1)
                {
                    float2 meadowUV=i.positionWS.xz/128,soilUV=i.positionWS.xz*.5;
                    half3 grass=SAMPLE_TEXTURE2D(_GrassMap,sampler_GrassMap,meadowUV).rgb*_TurfTint.rgb;
                    // Independent scales soften obvious tiling; broad pigment and
                    // authored shoreline weights remain shared with the map.
                    float2 paintedUV=(i.positionWS.xz+_DetailOrigin.xy)/14;
                    half3 painted=SAMPLE_TEXTURE2D(_MeadowDetail,sampler_MeadowDetail,paintedUV).rgb;
                    half3 turned=SAMPLE_TEXTURE2D(_MeadowDetail,sampler_MeadowDetail,float2(-paintedUV.y,paintedUV.x)*.63+float2(.31,.57)).rgb;
                    painted=lerp(painted,turned,.28);
                    half paintedValue=dot(painted,half3(.2126,.7152,.0722));
                    painted=lerp(paintedValue.xxx,painted,.65)*.92;
                    grass=lerp(grass,painted*_TurfTint.rgb,saturate(_PaintedStrength));
                    half3 soil=SAMPLE_TEXTURE2D(_SoilMap,sampler_SoilMap,soilUV).rgb;
                    // Low-frequency cool growth patches and warm dry flecks remain
                    // readable at the ordinary strategy camera, with subdued grit.
                    half growth=smoothstep(.24,.76,broad);
                    grass*=lerp(half3(.64,.84,.69),half3(1.08,1.06,.92),growth);
                    // Patchy damp sediment breaks up the dry shoulder without
                    // placing a second painted waterline on navigable terrain.
                    half damp=smoothstep(.38,.80,1-patch)*.28;
                    half3 sand=lerp(_SandColor.rgb,_MudColor.rgb,damp)*lerp(.88,1.08,patch);
                    half3 mud=_MudColor.rgb*lerp(.77,1.02,broad*.4+patch*.6);
                    albedo=soil*mud*weights.r+soil*sand*weights.g+grass*weights.b;
                    half3 meadowN=DecodeAuthoredNormal(SAMPLE_TEXTURE2D(_GrassNormals,sampler_GrassNormals,meadowUV));
                    half3 soilN=DecodeAuthoredNormal(SAMPLE_TEXTURE2D(_SoilNormals,sampler_SoilNormals,soilUV));
                    tangentN=normalize(lerp(soilN,meadowN,weights.b));
                    tangentN.xy*=lerp(.30,.60,weights.b);tangentN=normalize(tangentN);
                }
                if(surfaceStrength>0)
                {
                    float2 grassUV=detail/max(1,_SurfaceGrassMetres);
                    float2 grassTurn=float2(-grassUV.y,grassUV.x)*.83+float2(.37,.19);
                    float2 soilUV=detail/max(1,_SurfaceSoilMetres);
                    float2 soilTurn=float2(-soilUV.y,soilUV.x)*.73+float2(.17,.53);
                    half3 grass=lerp(SAMPLE_TEXTURE2D(_SurfaceGrass,sampler_SurfaceGrass,grassUV).rgb,
                        SAMPLE_TEXTURE2D(_SurfaceGrass,sampler_SurfaceGrass,grassTurn).rgb,.26);
                    half grassValue=dot(grass,half3(.2126,.7152,.0722));
                    grass=lerp(grassValue.xxx,grass,.65);
                    grass*=_SurfaceGrassTint.rgb*_TurfTint.rgb;
                    // Growth and dry ground form patches large enough to read
                    // from the strategy camera, using the same scanned turf.
                    half moisture=broad*.73+patch*.27;
                    half verdure=smoothstep(.30,.75,moisture);
                    half3 hay=lerp(half3(1.23,1.05,.72),half3(1.24,.99,.69),_RiparianDetail);
                    half3 clover=lerp(half3(.69,.92,.75),half3(.67,1.00,.82),_RiparianDetail);
                    grass*=lerp(hay,clover,verdure);
                    half3 soil=lerp(SAMPLE_TEXTURE2D(_SurfaceSoil,sampler_SurfaceSoil,soilUV).rgb,
                        SAMPLE_TEXTURE2D(_SurfaceSoil,sampler_SurfaceSoil,soilTurn).rgb,.24);
                    // The bank keeps its wet/dry pigment. Photographed grains
                    // add restrained contrast without multiplying two albedos.
                    half3 soilDetail=lerp(half3(1,1,1),soil*2,saturate(_SurfaceSoilDetail));
                    // Expose small, broken areas of warm earth through the short
                    // grass. Use the photographed grain to feather their edges.
                    half bare=1-smoothstep(.08,.26,moisture+(grassValue-.16)*.56+soil.g*.37);
                    half3 loam=half3(.30,.214,.112)*soilDetail;
                    grass=lerp(grass,loam,bare*.48);
                    grass*=1-.09*smoothstep(.64,.78,moisture);
                    // Wet sand nearest the water meets broken patches of high
                    // sediment rather than a single bright strip of sand.
                    half damp=lerp(smoothstep(.38,.80,1-patch)*.28,
                        saturate(weights.r*.57+smoothstep(.32,.77,1-patch)*.27),_RiparianDetail);
                    half waterline=saturate(weights.r*1.7+weights.g*.15);
                    half3 sand=lerp(_SandColor.rgb,_MudColor.rgb,saturate(damp+waterline*.26))*soilDetail;
                    sand*=.94+.31*(patch-.5)+.21*pebbles;
                    sand=lerp(sand,grass,weights.g*smoothstep(.53,.81,broad*.46+patch*.54+pebbles*.35)*.64);
                    half3 mud=lerp(_MudColor.rgb,_SandColor.rgb,.18+.15*patch)*soilDetail;
                    mud*=.92+soil.g*.55;
                    half3 photographed=grass*weights.b+sand*weights.g+mud*weights.r;

                    half3 grassN=DecodeAuthoredNormal(SAMPLE_TEXTURE2D(_SurfaceGrassNormal,sampler_SurfaceGrassNormal,grassUV));
                    half3 grassTurnN=DecodeAuthoredNormal(SAMPLE_TEXTURE2D(_SurfaceGrassNormal,sampler_SurfaceGrassNormal,grassTurn));
                    half3 soilN=DecodeAuthoredNormal(SAMPLE_TEXTURE2D(_SurfaceSoilNormal,sampler_SurfaceSoilNormal,soilUV));
                    half3 soilTurnN=DecodeAuthoredNormal(SAMPLE_TEXTURE2D(_SurfaceSoilNormal,sampler_SurfaceSoilNormal,soilTurn));
                    // UVs turn +90 degrees, so sampled tangent normals turn
                    // -90 degrees back into the original terrain basis.
                    grassTurnN.xy=half2(grassTurnN.y,-grassTurnN.x);
                    soilTurnN.xy=half2(soilTurnN.y,-soilTurnN.x);
                    grassN=normalize(lerp(grassN,grassTurnN,.26));
                    soilN=normalize(lerp(soilN,soilTurnN,.24));
                    half3 photographedN=normalize(lerp(soilN,grassN,weights.b*(1-bare*.48)));
                    photographedN.xy*=_SurfaceNormalStrength*lerp(.70,1,weights.b);
                    albedo=lerp(albedo,photographed,surfaceStrength);
                    tangentN=normalize(lerp(tangentN,normalize(photographedN),surfaceStrength));
                }
                // Local ground contact belongs to the current observer. Keep
                // the actual bank pigments and the navigable channel intact.
                half3 cover=SAMPLE_TEXTURE2D(_GroundCover,sampler_GroundCover,i.positionWS.xz/128).rgb*weights.b;
                half scrub=saturate(cover.r*(1.14+patch*.66));
                half grit=dot(albedo,half3(.27,.58,.15));
                // Only fray the soft perimeter. The immediate foundation keeps
                // contact even when it sits across a different grain of turf.
                half rim=cover.g*(1-cover.g);
                half worn=saturate(cover.g*1.29+rim*((patch-.53)*1.29+(broad-.48)*.86+(grit-.18)*1.43));
                albedo*=lerp(half3(1,1,1),half3(.40,.55,.44),scrub);
                half3 yard=half3(1.27,1.00,.68)*clamp(.089+grit*.69,.125,.31);
                albedo=lerp(albedo,yard,worn*.81);
                albedo*=1-.46*cover.b;
                half3 n=normalize(i.tangentWS*tangentN.x+i.bitangentWS*tangentN.y+i.normalWS*tangentN.z);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 illumination=SampleSH(n)+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
                return half4(albedo*illumination,1);
            }
            ENDHLSL
        }
    }
}
