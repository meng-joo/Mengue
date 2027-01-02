// Built-in 렌더 파이프라인의 Standard 셰이더와 같은 결과를 내는 URP 셰이더.
//
// 왜 필요한가
//   이 게임은 감마 색 공간이고, 블록·캐릭터 재질이 대부분 "Metallic 1, Smoothness 0" 이다.
//   Built-in Standard 는 감마 공간에서 하이라이트에 제곱근을 씌워 눌러 주는데 URP/Lit 에는 그 보정이 없다.
//   그래서 URP/Lit 으로 바꾸면 블록은 절반 이하로 어두워지고, 매끄러운 재질은 하이라이트가 수십 배로 튄다.
//   2022년 완성본의 밝기·블룸을 그대로 두려고 Standard 의 계산(BRDF1_Unity_PBS)을 그대로 옮겼다.
//
// 쓰는 법
//   속성 이름이 Standard 와 같다 (_Color, _MainTex, _Metallic, _Glossiness, _EmissionColor ...).
//   스크립트의 material.color, SetColor("_EmissionColor") 가 그대로 동작하고 인스펙터도 Standard 와 같다.
//
// 더한 것
//   _SelfGlow: 그림(_MainTex x _Color)이 제 색 그대로 스스로 빛나는 세기. 0 이면 Standard 와 똑같다.
//   주인공·적·코인·특별한 칸의 재질에만 준다. 바닥과 벽은 0 이다.
//
// 옮기지 않은 것 (이 게임에 없음): 라이트맵, 라이트 프로브 볼륨, 리플렉션 프로브 블렌딩·박스 투영.
// 점·스폿 조명은 같은 식으로 계산하지만 감쇠 곡선은 URP 것을 따른다.
Shader "Mengue/Standard (Built-in Look)"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1)
        _MainTex("Albedo", 2D) = "white" {}

        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        _Glossiness("Smoothness", Range(0.0, 1.0)) = 0.5
        _GlossMapScale("Smoothness Scale", Range(0.0, 1.0)) = 1.0
        [Enum(Metallic Alpha,0,Albedo Alpha,1)] _SmoothnessTextureChannel("Smoothness texture channel", Float) = 0

        [Gamma] _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _MetallicGlossMap("Metallic", 2D) = "white" {}

        [ToggleOff] _SpecularHighlights("Specular Highlights", Float) = 1.0
        [ToggleOff] _GlossyReflections("Glossy Reflections", Float) = 1.0

        _BumpScale("Scale", Float) = 1.0
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}

        _Parallax("Height Scale", Range(0.005, 0.08)) = 0.02
        _ParallaxMap("Height Map", 2D) = "black" {}

        _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        _OcclusionMap("Occlusion", 2D) = "white" {}

        _EmissionColor("Color", Color) = (0,0,0)
        _EmissionMap("Emission", 2D) = "white" {}

        // Standard 에는 없는 값. 그림이 제 색 그대로 스스로 빛난다 (Emission 은 번쩍임이 쓴다)
        _SelfGlow("Self Glow", Range(0.0, 1.0)) = 0.0

        _DetailMask("Detail Mask", 2D) = "white" {}

        _DetailAlbedoMap("Detail Albedo x2", 2D) = "grey" {}
        _DetailNormalMapScale("Scale", Float) = 1.0
        [Normal] _DetailNormalMap("Normal Map", 2D) = "bump" {}

        [Enum(UV0,0,UV1,1)] _UVSec("UV Set for secondary textures", Float) = 0

        // 블렌딩 상태 (Standard 인스펙터의 Rendering Mode 가 채운다)
        [HideInInspector] _Mode("__mode", Float) = 0.0
        [HideInInspector] _SrcBlend("__src", Float) = 1.0
        [HideInInspector] _DstBlend("__dst", Float) = 0.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
        }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // 모든 패스가 같은 묶음을 써야 SRP Batcher 가 동작한다
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _DetailAlbedoMap_ST;
            half4 _Color;
            half4 _EmissionColor;
            half _Cutoff;
            half _Glossiness;
            half _GlossMapScale;
            half _Metallic;
            half _BumpScale;
            half _DetailNormalMapScale;
            half _Parallax;
            half _OcclusionStrength;
            half _UVSec;
            half _SelfGlow;
        CBUFFER_END

        TEXTURE2D(_MainTex);            SAMPLER(sampler_MainTex);
        TEXTURE2D(_MetallicGlossMap);   SAMPLER(sampler_MetallicGlossMap);
        TEXTURE2D(_BumpMap);            SAMPLER(sampler_BumpMap);
        TEXTURE2D(_ParallaxMap);        SAMPLER(sampler_ParallaxMap);
        TEXTURE2D(_OcclusionMap);       SAMPLER(sampler_OcclusionMap);
        TEXTURE2D(_EmissionMap);        SAMPLER(sampler_EmissionMap);
        TEXTURE2D(_DetailMask);         SAMPLER(sampler_DetailMask);
        TEXTURE2D(_DetailAlbedoMap);    SAMPLER(sampler_DetailAlbedoMap);
        TEXTURE2D(_DetailNormalMap);    SAMPLER(sampler_DetailNormalMap);

        // UnityStandardInput.cginc : Alpha
        half StdAlpha(float2 uv)
        {
        #if defined(_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A)
            return _Color.a;
        #else
            return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * _Color.a;
        #endif
        }
        ENDHLSL

        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex StdVertex
            #pragma fragment StdFragment

            // 재질 키워드 (Standard 와 같은 이름)
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _ _ALPHATEST_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _METALLICGLOSSMAP
            #pragma shader_feature_local_fragment _DETAIL_MULX2
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _GLOSSYREFLECTIONS_OFF
            #pragma shader_feature_local _PARALLAXMAP

            // URP 키워드
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareExposureTexture.hlsl"
            #include "MengueStage.hlsl"

            // UnityCG.cginc : unity_ColorSpaceDielectricSpec, unity_ColorSpaceDouble
            #ifdef UNITY_COLORSPACE_GAMMA
                #define STD_DIELECTRIC_SPEC half4(0.220916301, 0.220916301, 0.220916301, 1.0 - 0.220916301)
                #define STD_COLORSPACE_DOUBLE half3(2.0, 2.0, 2.0)
            #else
                #define STD_DIELECTRIC_SPEC half4(0.04, 0.04, 0.04, 1.0 - 0.04)
                #define STD_COLORSPACE_DOUBLE half3(4.59479380, 4.59479380, 4.59479380)
            #endif
            #define STD_PI     3.14159265359f
            #define STD_INV_PI 0.31830988618f

            // Standard 의 _TANGENT_TO_WORLD 와 같은 조건
            #if defined(_NORMALMAP) || defined(_PARALLAXMAP)
                #define STD_TANGENT_TO_WORLD 1
            #endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv0        : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv         : TEXCOORD0;    // xy: 기본 텍스처, zw: 디테일 텍스처
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
            #ifdef STD_TANGENT_TO_WORLD
                float3 tangentWS   : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
            #endif
            #ifdef _PARALLAXMAP
                float3 viewDirForParallax : TEXCOORD5;
            #endif
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3 vertexLight : TEXCOORD6;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // ── UnityStandardBRDF.cginc ─────────────────────────────────────
            half StdPow5(half x) { return x * x * x * x * x; }

            float3 StdSafeNormalize(float3 inVec)
            {
                float dp3 = max(0.001f, dot(inVec, inVec));
                return inVec * rsqrt(dp3);
            }

            half3 StdFresnelTerm(half3 F0, half cosA)
            {
                half t = StdPow5(1 - cosA);
                return F0 + (1 - F0) * t;
            }

            half3 StdFresnelLerp(half3 F0, half3 F90, half cosA)
            {
                half t = StdPow5(1 - cosA);
                return lerp(F0, F90, t);
            }

            half StdDisneyDiffuse(half NdotV, half NdotL, half LdotH, half perceptualRoughness)
            {
                half fd90 = 0.5 + 2 * LdotH * LdotH * perceptualRoughness;
                half lightScatter = (1 + (fd90 - 1) * StdPow5(1 - NdotL));
                half viewScatter = (1 + (fd90 - 1) * StdPow5(1 - NdotV));
                return lightScatter * viewScatter;
            }

            float StdSmithJointGGXVisibilityTerm(float NdotL, float NdotV, float roughness)
            {
                float a = roughness;
                float lambdaV = NdotL * (NdotV * (1 - a) + a);
                float lambdaL = NdotV * (NdotL * (1 - a) + a);
                return 0.5f / (lambdaV + lambdaL + 1e-5f);
            }

            float StdGGXTerm(float NdotH, float roughness)
            {
                float a2 = roughness * roughness;
                float d = (NdotH * a2 - NdotH) * NdotH + 1.0f;
                return STD_INV_PI * a2 / (d * d + 1e-7f);
            }

            struct StdSurface
            {
                half3 diffColor;
                half3 specColor;
                half oneMinusReflectivity;
                half smoothness;
                float3 normalWS;
                float3 viewDir;
            };

            // BRDF1_Unity_PBS 에서 조명 하나가 만드는 부분 (확산 + 하이라이트)
            half3 StdDirectLight(StdSurface s, half3 lightDir, half3 lightColor)
            {
                float perceptualRoughness = 1 - s.smoothness;
                float3 halfDir = StdSafeNormalize(float3(lightDir) + s.viewDir);

                half nv = abs(dot(s.normalWS, s.viewDir));
                float nl = saturate(dot(s.normalWS, lightDir));
                float nh = saturate(dot(s.normalWS, halfDir));
                half lh = saturate(dot(lightDir, halfDir));

                half diffuseTerm = StdDisneyDiffuse(nv, nl, lh, perceptualRoughness) * nl;

                float roughness = perceptualRoughness * perceptualRoughness;
                roughness = max(roughness, 0.002);
                float V = StdSmithJointGGXVisibilityTerm(nl, nv, roughness);
                float D = StdGGXTerm(nh, roughness);

                float specularTerm = V * D * STD_PI;
            #ifdef UNITY_COLORSPACE_GAMMA
                // 감마 공간에서 하이라이트를 눌러 주는 보정. URP/Lit 에는 없다
                specularTerm = sqrt(max(1e-4f, specularTerm));
            #endif
                specularTerm = max(0, specularTerm * nl);
            #if defined(_SPECULARHIGHLIGHTS_OFF)
                specularTerm = 0.0;
            #endif
                specularTerm *= any(s.specColor) ? 1.0 : 0.0;

                return s.diffColor * (lightColor * diffuseTerm)
                     + specularTerm * lightColor * StdFresnelTerm(s.specColor, lh);
            }

            // BRDF1_Unity_PBS 에서 환경광(확산)과 환경 반사가 만드는 부분
            half3 StdIndirect(StdSurface s, half3 giDiffuse, half3 giSpecular)
            {
                float perceptualRoughness = 1 - s.smoothness;
                float roughness = max(perceptualRoughness * perceptualRoughness, 0.002);
                half nv = abs(dot(s.normalWS, s.viewDir));

                half surfaceReduction;
            #ifdef UNITY_COLORSPACE_GAMMA
                surfaceReduction = 1.0 - 0.28 * roughness * perceptualRoughness;
            #else
                surfaceReduction = 1.0 / (roughness * roughness + 1.0);
            #endif
                half grazingTerm = saturate(s.smoothness + (1 - s.oneMinusReflectivity));

                return s.diffColor * giDiffuse
                     + surfaceReduction * giSpecular * StdFresnelLerp(s.specColor, grazingTerm, nv);
            }

            // ── UnityStandardInput.cginc ────────────────────────────────────
            half2 StdMetallicGloss(float2 uv)
            {
                half2 mg;
            #ifdef _METALLICGLOSSMAP
                #ifdef _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
                    mg.r = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv).r;
                    mg.g = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
                #else
                    mg = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv).ra;
                #endif
                mg.g *= _GlossMapScale;
            #else
                mg.r = _Metallic;
                #ifdef _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
                    mg.g = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * _GlossMapScale;
                #else
                    mg.g = _Glossiness;
                #endif
            #endif
                return mg;
            }

            half3 StdAlbedo(float4 uv)
            {
                half3 albedo = _Color.rgb * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv.xy).rgb;
            #ifdef _DETAIL_MULX2
                half mask = SAMPLE_TEXTURE2D(_DetailMask, sampler_DetailMask, uv.xy).a;
                half3 detailAlbedo = SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, uv.zw).rgb;
                albedo *= (1 - mask) + detailAlbedo * STD_COLORSPACE_DOUBLE * mask;   // LerpWhiteTo
            #endif
                return albedo;
            }

            // UnityStandardUtils.cginc : UnpackScaleNormal (DXT5nm / BC5)
            half3 StdUnpackScaleNormal(half4 packednormal, half bumpScale)
            {
            #if defined(UNITY_NO_DXT5nm)
                half3 n = packednormal.xyz * 2 - 1;
                n.xy *= bumpScale;
                return n;
            #else
                packednormal.x *= packednormal.w;
                half3 n;
                n.xy = packednormal.xy * 2 - 1;
                n.xy *= bumpScale;
                n.z = sqrt(1.0 - saturate(dot(n.xy, n.xy)));
                return n;
            #endif
            }

            // ── UnityStandardCore.cginc : vertForwardBase ───────────────────
            Varyings StdVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;

                o.uv.xy = TRANSFORM_TEX(v.uv0, _MainTex);
                o.uv.zw = TRANSFORM_TEX(((_UVSec == 0) ? v.uv0 : v.uv1), _DetailAlbedoMap);

                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.normalWS = normalWS;

            #ifdef STD_TANGENT_TO_WORLD
                float3 tangentWS = TransformObjectToWorldDir(v.tangentOS.xyz);
                float tangentSign = v.tangentOS.w * GetOddNegativeScale();
                o.tangentWS = tangentWS;
                o.bitangentWS = cross(normalWS, tangentWS) * tangentSign;
            #endif

            #ifdef _PARALLAXMAP
                // TANGENT_SPACE_ROTATION + ObjSpaceViewDir
                float3 binormalOS = cross(normalize(v.normalOS), normalize(v.tangentOS.xyz)) * v.tangentOS.w;
                float3x3 rotation = float3x3(v.tangentOS.xyz, binormalOS, v.normalOS);
                float3 objSpaceViewDir = TransformWorldToObject(_WorldSpaceCameraPos) - v.positionOS.xyz;
                o.viewDirForParallax = mul(rotation, objSpaceViewDir);
            #endif

            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                o.vertexLight = VertexLighting(pos.positionWS, normalWS);
            #endif
                return o;
            }

            // ── UnityStandardCore.cginc : fragForwardBaseInternal ───────────
            void StdFragment(
                Varyings i
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float4 uv = i.uv;
            #ifdef _PARALLAXMAP
                // ParallaxOffset1Step
                half h = SAMPLE_TEXTURE2D(_ParallaxMap, sampler_ParallaxMap, uv.xy).g;
                h = h * _Parallax - _Parallax / 2.0;
                half3 pv = normalize(i.viewDirForParallax);
                pv.z += 0.42;
                float2 parallaxOffset = h * (pv.xy / pv.z);
                uv += parallaxOffset.xyxy;
            #endif

                half alpha = StdAlpha(uv.xy);
            #if defined(_ALPHATEST_ON)
                clip(alpha - _Cutoff);
            #endif

                // MetallicSetup
                half2 metallicGloss = StdMetallicGloss(uv.xy);
                half3 albedo = StdAlbedo(uv);

                StdSurface s;
                s.specColor = lerp(STD_DIELECTRIC_SPEC.rgb, albedo, metallicGloss.x);
                s.oneMinusReflectivity = STD_DIELECTRIC_SPEC.a - metallicGloss.x * STD_DIELECTRIC_SPEC.a;
                s.diffColor = albedo * s.oneMinusReflectivity;
                s.smoothness = metallicGloss.y;

                // PerPixelWorldNormal
            #ifdef _NORMALMAP
                half3 normalTS = StdUnpackScaleNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv.xy), _BumpScale);
                #ifdef _DETAIL_MULX2
                    half detailMask = SAMPLE_TEXTURE2D(_DetailMask, sampler_DetailMask, uv.xy).a;
                    half3 detailNormalTS = StdUnpackScaleNormal(SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailNormalMap, uv.zw), _DetailNormalMapScale);
                    half3 blended = normalize(half3(normalTS.xy + detailNormalTS.xy, normalTS.z * detailNormalTS.z));   // BlendNormals
                    normalTS = lerp(normalTS, blended, detailMask);
                #endif
                s.normalWS = normalize(i.tangentWS * normalTS.x + i.bitangentWS * normalTS.y + i.normalWS * normalTS.z);
            #else
                s.normalWS = normalize(i.normalWS);
            #endif

                // Standard 는 직교 카메라에서도 "카메라 위치 → 픽셀" 방향을 시선으로 쓴다. 필드 화면의 밝기가 여기서 정해진다
                s.viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);

                // PreMultiplyAlpha
            #if defined(_ALPHAPREMULTIPLY_ON)
                s.diffColor *= alpha;
                alpha = 1 - s.oneMinusReflectivity + alpha * s.oneMinusReflectivity;
            #endif

            #if defined(_ALPHABLEND_ON) || defined(_ALPHAPREMULTIPLY_ON)
                bool isTransparent = true;
            #else
                bool isTransparent = false;
            #endif

                // Occlusion
                half occ = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, uv.xy).g;
                half occlusion = (1 - _OcclusionStrength) + occ * _OcclusionStrength;   // LerpOneTo

                // 조명 반복문의 매크로가 이 이름을 쓴다 (Forward+)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = s.normalWS;
                inputData.viewDirectionWS = s.viewDir;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                uint meshRenderingLayers = GetMeshRenderingLayer();
                half4 shadowMask = half4(1, 1, 1, 1);

                // 주 조명
                float4 shadowCoord = MainLightShadowsAvailable() ? TransformWorldToShadowCoord(i.positionWS, isTransparent) : float4(0, 0, 0, 0);
                Light mainLight = GetMainLight(shadowCoord, i.positionWS, shadowMask, true, isTransparent);

                URP_LIGHT_ACCUM3 color = URP_LIGHT_ACCUM3(0, 0, 0);
                if (IsMatchingLightLayer(mainLight, meshRenderingLayers))
                    color += StdDirectLight(s, mainLight.direction, mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation));

                // 환경광 + 환경 반사 (FragmentGI)
                half3 giDiffuse = max(half3(0, 0, 0), EvaluateAmbientProbeSRGB(s.normalWS)) * occlusion;
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                giDiffuse += i.vertexLight;
            #endif
                half3 reflectVector = reflect(-s.viewDir, s.normalWS);
            #ifdef _GLOSSYREFLECTIONS_OFF
                half3 giSpecular = GlossyEnvironmentReflection(reflectVector, 1 - s.smoothness, occlusion, false);
            #else
                half3 giSpecular = GlossyEnvironmentReflection(reflectVector, 1 - s.smoothness, occlusion, true);
            #endif
                color += StdIndirect(s, giDiffuse, giSpecular);

                // 추가 조명 (Standard 의 ForwardAdd 패스에 해당)
            #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();

                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint dirLightIndex = 0; dirLightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirLightIndex++)
                {
                    Light dirLight = GetAdditionalLight(dirLightIndex, i.positionWS, shadowMask, true);
                    if (IsMatchingLightLayer(dirLight, meshRenderingLayers))
                        color += StdDirectLight(s, dirLight.direction, dirLight.color * (dirLight.distanceAttenuation * dirLight.shadowAttenuation));
                }
                #endif

                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, i.positionWS, shadowMask, true);
                    if (IsMatchingLightLayer(light, meshRenderingLayers))
                        color += StdDirectLight(s, light.direction, light.color * (light.distanceAttenuation * light.shadowAttenuation));
                LIGHT_LOOP_END
            #endif

                // 은은한 빛: 빛을 받지 않는 곳에서도 그림이 제 색으로 보이고, 밝은 곳은 번진다
                color += albedo * _SelfGlow;

                // Emission
            #ifdef _EMISSION
                color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv.xy).rgb * _EmissionColor.rgb;
            #endif

                color = ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(color, i.positionCS));
                color *= MengueStageFade(i.positionWS);     // 전투 중에만: 먼 곳은 검게

                // OutputForward
            #if defined(_ALPHABLEND_ON) || defined(_ALPHAPREMULTIPLY_ON)
                outColor = half4(color, alpha);
            #else
                outColor = half4(color, 1.0);
            #endif

            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment

            #pragma shader_feature_local_fragment _ _ALPHATEST_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // 그림자를 만드는 조명의 방향·위치 (URP 가 채운다)
            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv0        : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);

                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                o.positionCS = ApplyShadowClamping(positionCS);
                o.uv = TRANSFORM_TEX(v.uv0, _MainTex);
                return o;
            }

            half4 ShadowFragment(Varyings i) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(i);
            #if defined(_ALPHATEST_ON)
                clip(StdAlpha(i.uv) - _Cutoff);
            #endif
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // 카메라 깊이 텍스처용 (소프트 파티클이 읽는다)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            #pragma shader_feature_local_fragment _ _ALPHATEST_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0        : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv0, _MainTex);
                return o;
            }

            half DepthFragment(Varyings i) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(_ALPHATEST_ON)
                clip(StdAlpha(i.uv) - _Cutoff);
            #endif
                return i.positionCS.z;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // 움직인 오브젝트의 모션 벡터 (MengueMotionBlur 가 읽는다). 식은 URP 의 ObjectMotionVectors.hlsl 과 같다.
        // Built-in 에서는 엔진이 알아서 그려 주던 것이다. 움직이지 않은 오브젝트는 카메라 움직임만으로 계산된다
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }

            ColorMask RG

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex MotionVertex
            #pragma fragment MotionFragment

            #pragma shader_feature_local_fragment _ _ALPHATEST_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"

            struct Attributes
            {
                float4 positionOS  : POSITION;
                float2 uv0         : TEXCOORD0;
                float3 positionOld : TEXCOORD4;     // 스킨 메시의 직전 프레임 위치
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS                 : SV_POSITION;
                float4 positionCSNoJitter         : POSITION_CS_NO_JITTER;
                float4 previousPositionCSNoJitter : PREV_POSITION_CS_NO_JITTER;
                float2 uv                         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings MotionVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.positionCSNoJitter = mul(_NonJitteredViewProjMatrix, mul(UNITY_MATRIX_M, v.positionOS));

                float4 prevPos = (unity_MotionVectorsParams.x == 1) ? float4(v.positionOld, 1) : v.positionOS;
                o.previousPositionCSNoJitter = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, prevPos));
                o.uv = TRANSFORM_TEX(v.uv0, _MainTex);
                return o;
            }

            float4 MotionFragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(_ALPHATEST_ON)
                clip(StdAlpha(i.uv) - _Cutoff);
            #endif
                return float4(CalcNdcMotionVectorFromCsPositions(i.positionCSNoJitter, i.previousPositionCSNoJitter), 0, 0);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // 깊이 + 법선 텍스처용 (SSAO 같은 렌더러 기능을 켰을 때 쓰인다)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #pragma shader_feature_local_fragment _ _ALPHATEST_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv0        : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv0, _MainTex);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            void DepthNormalsFragment(
                Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(_ALPHATEST_ON)
                clip(StdAlpha(i.uv) - _Cutoff);
            #endif
                outNormalWS = half4(PackNormalWSToTexture(normalize(i.normalWS)), 0.0);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }
    }

    CustomEditor "MengueStandardGUI"
}
