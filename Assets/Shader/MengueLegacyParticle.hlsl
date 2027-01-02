// Built-in 의 "Legacy Shaders/Particles/..." 셰이더를 URP 에서 같은 결과로 그리기 위한 공통 코드.
// 쓰는 쪽(.shader)에서 아래 중 하나를 정의하고 포함한다.
//   MENGUE_PARTICLE_ADDITIVE      : Particles/Additive        (Blend SrcAlpha One)
//   MENGUE_PARTICLE_ALPHABLENDED  : Particles/Alpha Blended   (Blend SrcAlpha OneMinusSrcAlpha)
//   MENGUE_PARTICLE_ADDITIVE_SOFT : Particles/Additive (Soft) (Blend One OneMinusSrcColor)
#ifndef MENGUE_LEGACY_PARTICLE_INCLUDED
#define MENGUE_LEGACY_PARTICLE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "MengueStage.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    half4 _TintColor;
    float _InvFade;
CBUFFER_END

TEXTURE2D(_MainTex);    SAMPLER(sampler_MainTex);

struct Attributes
{
    float4 positionOS : POSITION;
    half4 color       : COLOR;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    half4 color       : COLOR;
    float2 uv         : TEXCOORD0;
#ifdef _SOFTPARTICLES_ON
    float eyeDepth    : TEXCOORD1;
#endif
    float3 positionWS : TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings ParticleVertex(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

    float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(positionWS);
#ifdef _SOFTPARTICLES_ON
    o.eyeDepth = -TransformWorldToView(positionWS).z;   // COMPUTE_EYEDEPTH
#endif
    o.positionWS = positionWS;
    o.color = v.color;
    o.uv = TRANSFORM_TEX(v.uv, _MainTex);
    return o;
}

half4 ParticleFragment(Varyings i) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

#ifdef _SOFTPARTICLES_ON
    // 다른 물체에 닿는 부분을 흐리게. Built-in 과 같이 원근 카메라에서만 한다
    if (unity_OrthoParams.w == 0.0)
    {
        float2 screenUV = GetNormalizedScreenSpaceUV(i.positionCS);
        float sceneZ = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
        float fade = saturate(_InvFade * (sceneZ - i.eyeDepth));
        i.color.a *= fade;
    }
#endif

    i.color.a *= MengueStageFade(i.positionWS);     // 전투 중에만: 멀리 있는 칸의 빛도 사라진다

    half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);

#if defined(MENGUE_PARTICLE_ADDITIVE_SOFT)
    half4 col = i.color * tex;
    col.rgb *= col.a;
    col.rgb = BlendDistanceFogColor(col.rgb, i.positionCS, half3(0, 0, 0));     // 더하는 블렌드라 안개는 검정 쪽으로
#else
    // 옛 셰이더의 "밝기 2배". 알파는 1에서 자른다 (원본 그대로)
    half4 col = 2.0 * i.color * _TintColor * tex;
    col.a = saturate(col.a);
    #if defined(MENGUE_PARTICLE_ADDITIVE)
        col.rgb = BlendDistanceFogColor(col.rgb, i.positionCS, half3(0, 0, 0));
    #else
        col.rgb = BlendDistanceFog(col.rgb, i.positionCS);
    #endif
#endif
    return col;
}

#endif
