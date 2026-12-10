Shader "FirstGame/Galilee/Fitted figure"
{
    Properties
    {
        [MainTexture] _BaseMap ("Registered costume", 2D) = "white" {}
        [MainColor] _Color ("Fabric tint", Color) = (1,1,1,1)
        _AnatomyMap ("Hands and feet", 2D) = "white" {}
        _HideMap ("Sandal leather", 2D) = "white" {}
        [Normal] _WeaveNormal ("Woven fibre", 2D) = "bump" {}
        _VeilWeave ("Linen fibres", 2D) = "white" {}
        _VeilTint ("Head covering dye", Color) = (.32,.42,.4,1)
        _BorderMap ("Tablet woven selvedge", 2D) = "white" {}
        _SkinBalance ("Complexion", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Name "Fitted figure"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "GalileeCastLighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_AnatomyMap); SAMPLER(sampler_AnatomyMap);
            TEXTURE2D(_HideMap); SAMPLER(sampler_HideMap);
            TEXTURE2D(_VeilWeave); SAMPLER(sampler_VeilWeave);
            TEXTURE2D(_BorderMap); SAMPLER(sampler_BorderMap);
            TEXTURE2D(_WeaveNormal); SAMPLER(sampler_WeaveNormal);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _SkinBalance, _VeilTint;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 grain : TEXCOORD0;
                float4 frontBack : TEXCOORD1;
                float4 profileWeights : TEXCOORD2;
                half4 surface : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                float4 frontBack : TEXCOORD3;
                float4 profileWeights : TEXCOORD4;
                float2 grain : TEXCOORD5;
                half fog : TEXCOORD6;
                half4 surface : COLOR;
            };
            half3 CostumeLight(half3 dye, half3 normal, half3 warp, half3 view,
                half skin, half leather, half metal, half textile, Light light)
            {
                half3 halfway = SafeNormalize(view + light.direction);
                half nl = dot(normal, light.direction);
                half nh = saturate(dot(normal, halfway));
                half wrap = saturate((nl + .21h) / 1.21h);
                half visibility = saturate(light.shadowAttenuation);
                half skinLobe = .025h * pow(nh,22.h) + .024h * pow(nh,78.h);
                if (skin >= .999h)
                    return CastIlluminance(light) * (.91h * dye * CastSkinDiffuse(nl) * lerp(.19h,1.h,visibility)
                        + skinLobe * visibility * saturate(nl * 3.h));
                half3 diffuse = lerp(half3(wrap,wrap,wrap), CastSkinDiffuse(nl), skin);
                half3 body = dye * diffuse * lerp(.19h, 1.h, visibility) * lerp(.92h, .48h, metal);

                // Carded wool and linen have a broad glow across grazing folds; a turned
                // fold loses this highlight as its warp leaves the light. Leather and
                // the bronze clasp have their own continuous, smoother reflections.
                half alongWarp = dot(warp, halfway);
                half satin = 1.h - alongWarp * alongWarp;
                half grazing = 1.h - saturate(dot(view, halfway));
                grazing *= grazing;
                half3 fibers = (.016h + dye * .24h) * textile * saturate(satin * satin)
                    * (.055h + .95h * grazing) * wrap;
                half3 specular = fibers + skin * skinLobe
                    + leather * half3(.082h,.061h,.048h) * pow(nh, 31.h)
                    + metal * half3(.58h,.36h,.17h) * pow(nh, 64.h);
                return CastIlluminance(light) * (body + specular * visibility * saturate(nl * 4.h));
            }
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(input.tangentOS.xyz),input.tangentOS.w*GetOddNegativeScale());
                o.grain=input.grain; o.frontBack=input.frontBack; o.profileWeights=input.profileWeights;
                o.surface=input.surface; o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half3 normal = SafeNormalize(i.normalWS)*IS_FRONT_VFACE(facing,1,-1);
                half skin=saturate(i.surface.r), leather=saturate(i.surface.g), metal=smoothstep(.75h,.99h,i.surface.b);
                half border=step(.35h,i.surface.b)*(1.h-step(.75h,i.surface.b));
                // The three static UV sets are sewn to the moving vertices. Visibility was measured in the fitting pose.
                half2 ab=saturate(i.profileWeights.zw);
                half3 diffuse=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.frontBack.xy).rgb*ab.x
                    + SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.frontBack.zw).rgb*ab.y
                    + SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.profileWeights.xy).rgb*saturate(1-ab.x-ab.y);
                float2 grainDx = ddx(i.grain), grainDy = ddy(i.grain);
                if (i.surface.a > .001h)
                {
                    half3 fittedSurface = SAMPLE_TEXTURE2D_GRAD(_AnatomyMap,sampler_AnatomyMap,
                        i.grain,grainDx,grainDy).rgb;
                    if (leather > .001h)
                    {
                        half3 hide = SAMPLE_TEXTURE2D_GRAD(_HideMap,sampler_HideMap,
                            i.grain,grainDx,grainDy).rgb * half3(.34h,.20h,.12h);
                        fittedSurface = leather >= .999h ? hide : lerp(fittedSurface,hide,leather);
                    }
                    // A projected side view can have no usable pigment at the edge
                    // of a hand. Even a zero lerp coefficient propagates a NaN.
                    if (i.surface.a >= .999h || !all(diffuse >= 0.h) || !all(diffuse <= 1.01h))
                        diffuse = fittedSurface;
                    else
                        diffuse = lerp(diffuse, fittedSurface, i.surface.a);
                }
                half veil=step(.15h,i.surface.b)*(1.h-step(.34h,i.surface.b));
                half textile=saturate(1-max(skin,max(leather,metal)));
                if (textile > .001h)
                {
                    float2 repeats = lerp(float2(2.6,3.2), float2(3.8,8), veil);
                    half3 thread = SAMPLE_TEXTURE2D_GRAD(_VeilWeave,sampler_VeilWeave,i.grain*repeats,
                        grainDx*repeats,grainDy*repeats).rgb;
                    half yarn = dot(thread,half3(.24h,.57h,.19h));
                    // The flax scan has measured mean .38 in linear space. Its
                    // mipmaps average to the original dye as a figure recedes.
                    half threadValue = clamp(2.05h * (yarn - .38h), -.15h, .16h);
                    diffuse *= 1.h + textile * threadValue;
                    if (veil > .5h)
                    {
                        // The crown and the shoulder are cut from one piece; its
                        // distinct selvedge is sampled independently below.
                        // The registered rear chart follows the weave across the
                        // full cut, including its pressed ridges and shaded valleys.
                        // Retain those long folds instead of filling the hood with
                        // one uniform pigment as the camera approaches its side.
                        half3 dyedLinen = _VeilTint.rgb * (1.15h + threadValue);
                        diffuse = lerp(dyedLinen, diffuse, .73h);
                        // A narrow secondary woven guard lies just inside the
                        // hem. Its antialiasing follows screen footprint on WebGL.
                        float edge = min(i.grain.x,1.-i.grain.x);
                        float footprint = max(.001, fwidth(edge));
                        half guard = 1.h - smoothstep(.0016, .0016 + footprint, abs(edge-.047));
                        half guardPair = 1.h - smoothstep(.0009, .0009 + footprint, abs(edge-.057));
                        half strength = .53h * (guard + .68h*guardPair)
                            * (1.h - smoothstep(.91h,.976h,i.grain.y));
                        diffuse = lerp(diffuse, diffuse*half3(1.36h,1.11h,.77h)
                            + half3(.060h,.042h,.016h), saturate(strength));
                    }
                }
                if(border>.5h) diffuse=SAMPLE_TEXTURE2D_GRAD(_BorderMap,sampler_BorderMap,i.grain,grainDx,grainDy).rgb*half3(.63h,.60h,.53h);
                diffuse*=lerp(_Color.rgb,_SkinBalance.rgb,skin);
                half3 tangent=SafeNormalize(i.tangentWS.xyz-normal*dot(i.tangentWS.xyz,normal));
                half3 bitangent=cross(normal,tangent)*i.tangentWS.w;
                if (veil > .5h)
                {
                    // U follows the length around the head; V is standing height.
                    // Pleats release from the temples and open towards the shoulder.
                    // Using cloth coordinates keeps the relief attached as she turns.
                    float u = i.grain.x, v = i.grain.y;
                    float drape = 6.28319 * (6.5 * u + .46 * v) + .62 * sin(12.56637 * u - 2.2 * v);
                    half flank = cos(drape) + .25h * cos(2 * drape + .48);
                    half depth = lerp(.19h, .045h, smoothstep(.82h, .98h, v));
                    normal = SafeNormalize(normal - tangent * (flank * depth));
                    diffuse *= 1.h - .095h * (1.h - cos(drape)) * (.5h + depth);
                }
                half3 broadNormal = normal;
                // The normal map has trilinear mipmaps; retire individual fibers once
                // a pixel covers a repeat, leaving the folds visible on distant walkers.
                float2 weaveUV = i.grain * 6;
                half visibleGrain = 1.h - smoothstep(.20h, .85h, max(fwidth(weaveUV.x), fwidth(weaveUV.y)));
                if (textile > .001h)
                {
                    half3 fibre = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_WeaveNormal,sampler_WeaveNormal,weaveUV,
                        grainDx*6,grainDy*6), .32h * textile * visibleGrain);
                    normal = SafeNormalize(normal*fibre.z+tangent*fibre.x+bitangent*fibre.y);
                }
                half3 view = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                half3 ambient = CastAmbient(broadNormal);
                half3 result = diffuse * ambient;
                Light key = GetMainLight(TransformWorldToShadowCoord(i.positionWS + broadNormal * .0018));
                result += CostumeLight(diffuse, normal, tangent, view, skin, leather, metal, textile, key);
                #ifdef _ADDITIONAL_LIGHTS
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex, i.positionWS);
                        result += CostumeLight(diffuse, normal, tangent, view, skin, leather, metal, textile, lamp);
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(max(result,0),i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
