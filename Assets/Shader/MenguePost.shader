// MengueDepthOfField / MengueMotionBlur / MengueBloom / MengueVignette (Volume 효과)를 그리는 셰이더. MenguePostFeature 가 쓴다.
// 식은 Post Processing Stack v2 의 Bloom.shader (Fast Mode), Uber.shader (BLOOM_LOW, VIGNETTE Classic),
// DepthOfField.shader, MotionBlur.shader 와 같다. 피사계 심도의 식은 MengueDepthOfField.hlsl, 모션 블러의 식은 MengueMotionBlur.hlsl 에 있다.
// 패스 순서를 바꾸면 MenguePostFeature 의 Pass... 번호도 함께 바꿀 것.
Shader "Hidden/Mengue/Post"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

    TEXTURE2D(_MengueBloomTex);
    float4 _MengueBloomTex_TexelSize;

    float4 _MengueBloom_Threshold;      // x: 문턱값(선형), y: 문턱값 - knee, z: knee * 2, w: 0.25 / knee
    float4 _MengueBloom_Params;         // x: 밝기 최댓값, y: sampleScale
    float4 _MengueBloom_Color;          // rgb: 색(선형), a: 세기
    float4 _MengueVignette_Color;
    float4 _MengueVignette_Center;
    float4 _MengueVignette_Settings;    // x: 세기*3, y: 부드러움*5, z: roundness 지수, w: rounded(0/1)
    float4 _MengueDistortion_Params1;   // xy: 중심, zw: 축 배율
    float4 _MengueDistortion_Params2;   // x: theta(또는 1/theta), y: sigma, z: 1/scale, w: 세기(0 이면 없음)

    // 네 점의 평균 (PPv2 의 DownsampleBox4Tap / UpsampleBox). d = 떨어진 거리 (xy: -, zw: +)
    #define MENGUE_BOX4(tex, uv, d) ((SAMPLE_TEXTURE2D_X(tex, sampler_LinearClamp, (uv) + (d).xy) \
                                    + SAMPLE_TEXTURE2D_X(tex, sampler_LinearClamp, (uv) + (d).zy) \
                                    + SAMPLE_TEXTURE2D_X(tex, sampler_LinearClamp, (uv) + (d).xw) \
                                    + SAMPLE_TEXTURE2D_X(tex, sampler_LinearClamp, (uv) + (d).zw)) * 0.25)

    // URP UberPost.shader 의 DistortUV 와 같다 (PPv2 의 Distort 와도 같은 식)
    float2 DistortUV(float2 uv)
    {
        if (_MengueDistortion_Params2.w == 0.0) return uv;

        uv = (uv - 0.5) * _MengueDistortion_Params2.z + 0.5;
        float2 ruv = _MengueDistortion_Params1.zw * (uv - 0.5 - _MengueDistortion_Params1.xy);
        float ru = length(ruv);

        if (_MengueDistortion_Params2.w > 0.0)
        {
            float wu = ru * _MengueDistortion_Params2.x;
            ru = tan(wu) * (rcp(ru * _MengueDistortion_Params2.y + HALF_MIN));
            uv = uv + ruv * (ru - 1.0);
        }
        else
        {
            ru = rcp(ru) * _MengueDistortion_Params2.x * atan(ru * _MengueDistortion_Params2.y);
            uv = uv + ruv * (ru - 1.0);
        }
        return uv;
    }

    // 밝은 부분만 남기며 절반 크기로
    half4 FragPrefilter(Varyings input) : SV_Target
    {
        float4 d = _BlitTexture_TexelSize.xyxy * float4(-1.0, -1.0, 1.0, 1.0);
        half4 color = MENGUE_BOX4(_BlitTexture, input.texcoord, d);
        color = min(color, HALF_MAX);
        color = min(_MengueBloom_Params.x, color);

        half br = Max3(color.r, color.g, color.b);
        half rq = clamp(br - _MengueBloom_Threshold.y, 0.0, _MengueBloom_Threshold.z);
        rq = _MengueBloom_Threshold.w * rq * rq;
        color *= max(rq, br - _MengueBloom_Threshold.x) / max(br, 1.0e-4);
        return color;
    }

    half4 FragDownsample(Varyings input) : SV_Target
    {
        float4 d = _BlitTexture_TexelSize.xyxy * float4(-1.0, -1.0, 1.0, 1.0);
        return MENGUE_BOX4(_BlitTexture, input.texcoord, d);
    }

    // 키운 그림. Blend One One 으로 한 단계 위의 그림에 더해진다
    half4 FragUpsample(Varyings input) : SV_Target
    {
        float4 d = _BlitTexture_TexelSize.xyxy * float4(-1.0, -1.0, 1.0, 1.0) * (_MengueBloom_Params.y * 0.5);
        return MENGUE_BOX4(_BlitTexture, input.texcoord, d);
    }

    half4 FragFinal(Varyings input) : SV_Target
    {
        float2 uv = input.texcoord;
        float2 uvDistorted = DistortUV(uv);
        half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);

        // 밝기 계산은 선형 값으로 (Gamma 색 공간 프로젝트에서는 화면 값이 sRGB 로 들어온다)
        #if UNITY_COLORSPACE_GAMMA
        color.rgb = SRGBToLinear(color.rgb);
        #endif

        // 번진 빛
        float4 d = _MengueBloomTex_TexelSize.xyxy * float4(-1.0, -1.0, 1.0, 1.0) * (_MengueBloom_Params.y * 0.5);
        half3 bloom = (SAMPLE_TEXTURE2D(_MengueBloomTex, sampler_LinearClamp, uvDistorted + d.xy).rgb
                     + SAMPLE_TEXTURE2D(_MengueBloomTex, sampler_LinearClamp, uvDistorted + d.zy).rgb
                     + SAMPLE_TEXTURE2D(_MengueBloomTex, sampler_LinearClamp, uvDistorted + d.xw).rgb
                     + SAMPLE_TEXTURE2D(_MengueBloomTex, sampler_LinearClamp, uvDistorted + d.zw).rgb) * 0.25;
        color.rgb += bloom * _MengueBloom_Color.a * _MengueBloom_Color.rgb;

        // 비네트
        float2 v = abs(uvDistorted - _MengueVignette_Center.xy) * _MengueVignette_Settings.x;
        v.x *= lerp(1.0, _ScreenParams.x / _ScreenParams.y, _MengueVignette_Settings.w);
        v = pow(saturate(v), _MengueVignette_Settings.z);
        half vfactor = pow(saturate(1.0 - dot(v, v)), _MengueVignette_Settings.y);
        color.rgb *= lerp(_MengueVignette_Color.rgb, (1.0).xxx, vfactor);

        #if UNITY_COLORSPACE_GAMMA
        color.rgb = LinearToSRGB(color.rgb);
        #endif
        return color;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        // 0
        Pass
        {
            Name "MengueBloomPrefilter"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragPrefilter
            ENDHLSL
        }

        // 1
        Pass
        {
            Name "MengueBloomDownsample"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDownsample
            ENDHLSL
        }

        // 2
        Pass
        {
            Name "MengueBloomUpsample"
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragUpsample
            ENDHLSL
        }

        // 3
        Pass
        {
            Name "MenguePostFinal"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragFinal
            ENDHLSL
        }

        // ── 여기부터 피사계 심도 (4 ~ 11). 6 ~ 9 는 같은 계산이고 찍는 점의 수만 다르다 (Small / Medium / Large / Very Large) ──

        // 4
        Pass
        {
            Name "MengueDofCoC"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDofCoC
            #include "MengueDepthOfField.hlsl"
            ENDHLSL
        }

        // 5
        Pass
        {
            Name "MengueDofPrefilter"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDofPrefilter
            #include "MengueDepthOfField.hlsl"
            ENDHLSL
        }

        // 6
        Pass
        {
            Name "MengueDofBokehSmall"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDofBlur
            #define KERNEL_SMALL
            #include "MengueDepthOfField.hlsl"
            ENDHLSL
        }

        // 7
        Pass
        {
            Name "MengueDofBokehMedium"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDofBlur
            #define KERNEL_MEDIUM
            #include "MengueDepthOfField.hlsl"
            ENDHLSL
        }

        // 8
        Pass
        {
            Name "MengueDofBokehLarge"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDofBlur
            #define KERNEL_LARGE
            #include "MengueDepthOfField.hlsl"
            ENDHLSL
        }

        // 9
        Pass
        {
            Name "MengueDofBokehVeryLarge"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDofBlur
            #define KERNEL_VERYLARGE
            #include "MengueDepthOfField.hlsl"
            ENDHLSL
        }

        // 10
        Pass
        {
            Name "MengueDofPostFilter"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDofPostBlur
            #include "MengueDepthOfField.hlsl"
            ENDHLSL
        }

        // 11
        Pass
        {
            Name "MengueDofCombine"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDofCombine
            #include "MengueDepthOfField.hlsl"
            ENDHLSL
        }

        // ---- 모션 블러 (식은 MengueMotionBlur.hlsl) ----
        // 12
        Pass
        {
            Name "MengueMbVelocity"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMbVelocity
            #include "MengueMotionBlur.hlsl"
            ENDHLSL
        }

        // 13
        Pass
        {
            Name "MengueMbTileMax1"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMbTileMax1
            #include "MengueMotionBlur.hlsl"
            ENDHLSL
        }

        // 14
        Pass
        {
            Name "MengueMbTileMax2"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMbTileMax2
            #include "MengueMotionBlur.hlsl"
            ENDHLSL
        }

        // 15
        Pass
        {
            Name "MengueMbTileMaxV"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMbTileMaxV
            #include "MengueMotionBlur.hlsl"
            ENDHLSL
        }

        // 16
        Pass
        {
            Name "MengueMbNeighborMax"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMbNeighborMax
            #include "MengueMotionBlur.hlsl"
            ENDHLSL
        }

        // 17
        Pass
        {
            Name "MengueMbReconstruction"
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMbReconstruction
            #include "MengueMotionBlur.hlsl"
            ENDHLSL
        }
    }
}
