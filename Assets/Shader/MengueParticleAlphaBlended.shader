// Built-in 의 "Legacy Shaders/Particles/Alpha Blended" 와 같은 결과를 내는 URP 셰이더. 속성 이름도 같다.
// 계산은 MengueLegacyParticle.hlsl 에 있다.
Shader "Mengue/Particles/Alpha Blended"
{
    Properties
    {
        _TintColor("Tint Color", Color) = (0.5, 0.5, 0.5, 0.5)
        _MainTex("Particle Texture", 2D) = "white" {}
        _InvFade("Soft Particles Factor", Range(0.01, 3.0)) = 1.0
        [Toggle(_SOFTPARTICLES_ON)] _SoftParticles("Soft Particles", Float) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ParticleVertex
            #pragma fragment ParticleFragment
            #pragma shader_feature_local _SOFTPARTICLES_ON
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #define MENGUE_PARTICLE_ALPHABLENDED 1
            #include "MengueLegacyParticle.hlsl"
            ENDHLSL
        }
    }
}
