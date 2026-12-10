Shader "FirstGame/Galilee/Portrait surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Painted surface", 2D) = "white" {}
        [MainColor] _Color("Pigment", Color) = (1,1,1,1)
        [HideInInspector] _BaseColor("Shadow tint", Color) = (1,1,1,1)
        _TailoredPigment("Registered neck and groom",2D)="white" {}
        _Relief("Fine relief", 2D) = "gray" {}
        _GroomPigment("Painted hair fibers", 2D) = "black" {}
        _HasGroomPigment("Use groom painting", Float) = 0
        _GroomHairline("Painted hairline", Float) = 0
        _StrokeOpacity("Fiber opacity", Float) = 1
        [HideInInspector] _SrcBlend("Source blend", Float) = 1
        [HideInInspector] _DstBlend("Destination blend", Float) = 0
        [HideInInspector] _ZWrite("Write depth", Float) = 1
        _ReliefStrength("Relief strength", Range(0,1)) = 0
        [Enum(Skin,0,Fiber,1,Eye,2,Enamel,3)] _SurfaceKind("Surface", Float) = 0
        _IrisCenterY("Iris atlas center Y", Float) = .298
        _Cutoff("Strand cutout", Range(0,1)) = .26
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Cutout", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Culling", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Portrait"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "GalileeCastLighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_TailoredPigment); SAMPLER(sampler_TailoredPigment);
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
            TEXTURE2D(_GroomPigment); SAMPLER(sampler_GroomPigment);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _GroomPigment_TexelSize, _Color, _BaseColor;
            float _GroomHairline, _StrokeOpacity, _SrcBlend, _DstBlend, _ZWrite;
            float _ReliefStrength, _SurfaceKind, _Cutoff, _Cull, _AlphaClip, _HasGroomPigment, _IrisCenterY;
            CBUFFER_END
            struct Vertex {float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float4 painting:TEXCOORD1; float4 fitUV:TEXCOORD2;float2 fitWeight:TEXCOORD3;};
            struct Varyings {float4 p:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1;
                half4 t:TEXCOORD2; float2 uv:TEXCOORD3; half fog:TEXCOORD4; float4 painting:TEXCOORD5;float4 fitUV:TEXCOORD6;float2 fitWeight:TEXCOORD7;};
            float3 PortraitDirection(float3 direction)
            {
                // Interpolated normals and strand tangents can cancel across the seam of a two-sided hair card.
                return direction * rsqrt(max(dot(direction, direction), 1e-8));
            }
            half3 PortraitLight(half3 pigment, half3 normal, half3 strand, half3 view,
                half glintWidth, Light light)
            {
                half3 midway = SafeNormalize(view + light.direction);
                half nl = dot(normal, light.direction);
                half nh = saturate(dot(normal, midway));
                half wrap = saturate((nl + .23h) / 1.23h);
                half visibility = saturate(light.shadowAttenuation);
                half3 incident = CastIlluminance(light);

                if (_SurfaceKind < .5h)
                {
                    half3 scatter = CastSkinDiffuse(nl) * lerp(.19h, 1.h, visibility);
                    // Broad moisture and a smaller surface reflection reveal soft changes
                    // of plane at the lid, lip and nose without a painted white stripe.
                    half spec = .030h * pow(nh, 19.h) + .031h * pow(nh, 76.h);
                    return incident * (.91h * pigment * scatter + spec * visibility * saturate(nl * 3.h));
                }
                if (_SurfaceKind < 1.5h)
                {
                    // The long highlight runs across a lock, and falls away as it turns
                    // away from the light. The width is independent of the card triangle.
                    half along = dot(strand, midway);
                    half band = pow(saturate(1.h - along * along), 24.h);
                    half reflected = dot(normalize(strand + normal * .22h), midway);
                    half warmBand = pow(saturate(1.h - reflected * reflected), 12.h);
                    half3 sheen = ((.021h + pigment * .22h) * band
                        + pigment * half3(.18h, .105h, .069h) * warmBand) * wrap;
                    return incident * (pigment * (.86h * wrap) * lerp(.22h, 1.h, visibility)
                        + sheen * visibility);
                }
                if (_SurfaceKind < 2.5h)
                {
                    // Antialias the pinpoint reflection without turning it into a broad
                    // grey film when the iris is only a few pixels wide.
                    half peak = lerp(380.h, 118.h, glintWidth);
                    half reflection = pow(nh, peak) * lerp(.62h, .105h, glintWidth);
                    return incident * visibility * (.76h * pigment * saturate((nl + .38h) / 1.38h)
                        + reflection * saturate(nl * 5.h));
                }
                return incident * visibility * (.77h * pigment * wrap + .035h * pow(nh, 42.h));
            }
            Varyings Vert(Vertex v)
            {
                Varyings o; VertexPositionInputs p=GetVertexPositionInputs(v.p.xyz);
                o.p=p.positionCS; o.world=p.positionWS; o.n=PortraitDirection(TransformObjectToWorldNormal(v.n,false));
                o.t=half4(PortraitDirection(TransformObjectToWorldDir(v.t.xyz,false)),v.t.w*GetOddNegativeScale());
                o.fitUV=v.fitUV; o.fitWeight=v.fitWeight; o.painting=v.painting; o.uv=TRANSFORM_TEX(v.uv,_BaseMap); o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            half4 Frag(Varyings i, FRONT_FACE_TYPE front : FRONT_FACE_SEMANTIC):SV_Target
            {
                bool eye = _SurfaceKind > 1.5h && _SurfaceKind < 2.5h;
                // The two fitted corneas have separate pivots and the same planar iris UV.
                float2 irisCenter = float2(.287, _IrisCenterY);
                float2 pigmentUV = eye ? irisCenter + (i.uv - irisCenter) * .97 : i.uv;
                half4 surface=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,pigmentUV)*_Color;
                half strandAlpha=surface.a;
                #if defined(_ALPHATEST_ON)
                    if (_HasGroomPigment<.5) clip(surface.a-_Cutoff);
                #endif
                if (_HasGroomPigment>.5) {
                    // Measure the footprint on the continuous head-space projection. Clamping before
                    // differentiation collapses it along hair cards at the silhouette.
                    float2 paintedUV=i.painting.xy, size=_GroomPigment_TexelSize.zw;
                    float2 dx=ddx(paintedUV)*size, dy=ddy(paintedUV)*size;
                    float mip=clamp(.5*log2(max(1.,max(dot(dx,dx),dot(dy,dy)))),0.,8.);
                    float2 inset=.5*_GroomPigment_TexelSize.xy;
                    float2 uv=clamp(paintedUV,inset,1.-inset);
                    float4 fiberPaint=SAMPLE_TEXTURE2D_LOD(_GroomPigment,sampler_GroomPigment,uv,mip);
                    // Only covered, representable pigments may replace the strand's own dyed base.
                    if (!all(fiberPaint >= 0.) || !all(fiberPaint <= 1.001))
                        fiberPaint=float4(surface.rgb,0.);
                    surface.rgb=lerp(surface.rgb,fiberPaint.rgb,fiberPaint.a*saturate(i.painting.z));
                    // Retain the volume of the back and let the painted fringe transition into real skin.
                    half faceSide=smoothstep(.15,.83,i.painting.w)*smoothstep(.16,.35,i.painting.y)*_GroomHairline;
                    surface.a*=lerp(1.,smoothstep(.12,.53,fiberPaint.a),faceSide);
                    surface.a*=1.-.94*smoothstep(.70,.93,i.painting.z)*faceSide;
                    surface.a=max(surface.a,strandAlpha*i.fitWeight.y*.86h);
                    clip(surface.a-_Cutoff);
                }
                // The cloth register ends on triangles of the moving neck. Its
                // projected coordinates and their gradients must survive that mask.
                float4 fitDx = ddx(i.fitUV), fitDy = ddy(i.fitUV);
                if (i.fitWeight.y > .001h)
                {
                    half3 baseDye = surface.rgb;
                    half3 rear = SAMPLE_TEXTURE2D_GRAD(_TailoredPigment,sampler_TailoredPigment,
                        i.fitUV.xy,fitDx.xy,fitDy.xy).rgb;
                    half3 side = SAMPLE_TEXTURE2D_GRAD(_TailoredPigment,sampler_TailoredPigment,
                        i.fitUV.zw,fitDx.zw,fitDy.zw).rgb;
                    if (!all(rear >= 0.h) || !all(rear <= 1.01h)) rear = baseDye;
                    if (!all(side >= 0.h) || !all(side <= 1.01h)) side = baseDye;
                    half3 registered = lerp(rear,side,saturate(i.fitWeight.x));
                    surface.rgb = lerp(baseDye,registered,saturate(i.fitWeight.y));
                }
                float3 n=PortraitDirection(i.n)*IS_FRONT_VFACE(front,1,-1);
                float3 broadNormal = n;
                float3 t=PortraitDirection(i.t.xyz - n * dot(n, i.t.xyz));
                float3 b=PortraitDirection(cross(n,t))*i.t.w;
                half faceVisibility = 1.h;
                if (_ReliefStrength>0) {
                    half3 relief = SAMPLE_TEXTURE2D(_Relief,sampler_Relief,i.uv).rgb;
                    half2 detail = relief.rg * 2.h - 1.h;
                    // Blue stores the short-range visibility baked from this head.
                    // Restrict it to indirect light so the eyelids, nostrils and
                    // the turn under the jaw still respond to actual scene lights.
                    if (_SurfaceKind < .5h) faceVisibility = lerp(.58h, 1.h, relief.b);
                    n=PortraitDirection(n+_ReliefStrength*(detail.x*t+detail.y*b));
                }

                half3 view = SafeNormalize(GetWorldSpaceViewDir(i.world));
                half glintWidth = saturate(length(fwidth(n)) * 1.8h);
                half3 ambient = CastAmbient(broadNormal) * faceVisibility;
                half3 pigment = surface.rgb;
                Light key = GetMainLight(TransformWorldToShadowCoord(i.world + broadNormal * .0015));
                if (eye)
                {
                    half iris = 1.h - smoothstep(.102h, .128h, length(pigmentUV - irisCenter));
                    // The pigment atlas contains a photographed reflection. Compress its
                    // brightest flecks before adding the reflection of this scene's lights.
                    half luminance = Luminance(pigment);
                    pigment *= lerp(1.h, min(1.h, .42h / max(luminance, .001h)), iris);
                    float radius = length((pigmentUV - irisCenter) / .115);
                    float edge = clamp(.5 * fwidth(radius), .025, .12);
                    float pupilRadius = lerp(.42, .34, saturate(Luminance(key.color) * key.shadowAttenuation));
                    half pupil = 1.h - smoothstep(pupilRadius-edge, pupilRadius+edge, radius);
                    half limbus = smoothstep(.78h,.94h,radius) * iris;
                    half fibers = iris * (1.h-pupil) * (1.h-limbus);
                    // The atlas supplies the striations. In linear color a little warm
                    // transmittance suffices; the aperture behind them absorbs light.
                    pigment = (pigment + half3(.014h,.006h,.002h)*fibers) * (1.h-.4h*limbus);
                    pigment = lerp(pigment, min(pigment,half3(.006h,.004h,.003h)), pupil);
                    half sclera = 1.h - iris;
                    half lid = smoothstep(.553h, .61h, i.painting.y);
                    pigment *= (1.h - .20h * lid) * lerp(half3(1,1,1), half3(.93h,.91h,.88h), sclera);
                }
                half3 rgb = pigment * ambient;
                if (eye)
                {
                    // The lower dome picks up the room and the upper dome the sky.
                    // Both follow the corneal normal as the gaze or camera moves.
                    half3 reflection = reflect(-view, n);
                    half sky = smoothstep(.58h, .95h, reflection.y);
                    half3 opening = SafeNormalize(key.direction + half3(0, .4h, 0));
                    half aperture = smoothstep(.974h, .998h, dot(reflection, opening));
                    half grazing = pow(1.h - saturate(dot(view,n)), 5.h);
                    rgb += ambient * (.018h + .18h * grazing) * (.19h * sky + aperture);
                }
                rgb += PortraitLight(pigment, n, b, view, glintWidth, key);
                #ifdef _ADDITIONAL_LIGHTS
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex, i.world);
                        rgb += PortraitLight(pigment, n, b, view, glintWidth, lamp);
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(rgb,i.fog),surface.a*_StrokeOpacity);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
