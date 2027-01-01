// MengueDepthOfField (Volume 효과)의 계산식. MenguePost.shader 의 피사계 심도 패스들이 쓴다.
// Post Processing Stack v2 의 DepthOfField.hlsl 과 DiskKernels.hlsl 을 옮긴 것이다 (TAA 용 패스만 뺐다).
//
// 고치지 말 것 (숫자 하나, 계산 순서 하나가 화면을 바꾼다)
// - 거리 계산은 "원근 카메라용 식" 1 / (z * _ZBufferParams.z + _ZBufferParams.w) 을 그대로 쓴다.
//   필드 화면의 Main Camera 는 직교 카메라라서 이 식으로는 맵 전체가 "카메라 바로 앞(약 0.3)"으로 계산되고,
//   그 결과 맵과 그 위의 UI 가 살짝 흐려진다. 2022년 원본(Built-in + PPv2)의 화면이 그랬으므로 똑같이 둔다.
//   (전투 화면의 BattleCam 은 원근 카메라라서 흐려지지 않는다.)
// - 흐림 반지름은 8비트 한 채널 그림(R8)에 담는다. 8비트로 반올림된 값이 "앞쪽 흐림을 켜는 문턱"을 간신히 넘기
//   때문에, 형식이나 식을 바꾸면 흐림이 통째로 사라지거나 달라질 수 있다.
#ifndef MENGUE_DEPTH_OF_FIELD_INCLUDED
#define MENGUE_DEPTH_OF_FIELD_INCLUDED

// ── 원판 모양으로 퍼뜨릴 때 찍는 점들 (PPv2 의 DiskKernels.hlsl). 패스에서 KERNEL_... 을 정의해 고른다 ──
#if !defined(KERNEL_SMALL) && !defined(KERNEL_MEDIUM) && \
    !defined(KERNEL_LARGE) && !defined(KERNEL_VERYLARGE)

static const int kSampleCount = 1;
static const float2 kDiskKernel[1] = { float2(0, 0) };

#endif

#if defined(KERNEL_SMALL)

// rings = 2
// points per ring = 5
static const int kSampleCount = 16;
static const float2 kDiskKernel[kSampleCount] = {
    float2(0,0),
    float2(0.54545456,0),
    float2(0.16855472,0.5187581),
    float2(-0.44128203,0.3206101),
    float2(-0.44128197,-0.3206102),
    float2(0.1685548,-0.5187581),
    float2(1,0),
    float2(0.809017,0.58778524),
    float2(0.30901697,0.95105654),
    float2(-0.30901703,0.9510565),
    float2(-0.80901706,0.5877852),
    float2(-1,0),
    float2(-0.80901694,-0.58778536),
    float2(-0.30901664,-0.9510566),
    float2(0.30901712,-0.9510565),
    float2(0.80901694,-0.5877853),
};

#endif

#if defined(KERNEL_MEDIUM)

// rings = 3
// points per ring = 7
static const int kSampleCount = 22;
static const float2 kDiskKernel[kSampleCount] = {
    float2(0,0),
    float2(0.53333336,0),
    float2(0.3325279,0.4169768),
    float2(-0.11867785,0.5199616),
    float2(-0.48051673,0.2314047),
    float2(-0.48051673,-0.23140468),
    float2(-0.11867763,-0.51996166),
    float2(0.33252785,-0.4169769),
    float2(1,0),
    float2(0.90096885,0.43388376),
    float2(0.6234898,0.7818315),
    float2(0.22252098,0.9749279),
    float2(-0.22252095,0.9749279),
    float2(-0.62349,0.7818314),
    float2(-0.90096885,0.43388382),
    float2(-1,0),
    float2(-0.90096885,-0.43388376),
    float2(-0.6234896,-0.7818316),
    float2(-0.22252055,-0.974928),
    float2(0.2225215,-0.9749278),
    float2(0.6234897,-0.7818316),
    float2(0.90096885,-0.43388376),
};

#endif

#if defined(KERNEL_LARGE)

// rings = 4
// points per ring = 7
static const int kSampleCount = 43;
static const float2 kDiskKernel[kSampleCount] = {
    float2(0,0),
    float2(0.36363637,0),
    float2(0.22672357,0.28430238),
    float2(-0.08091671,0.35451925),
    float2(-0.32762504,0.15777594),
    float2(-0.32762504,-0.15777591),
    float2(-0.08091656,-0.35451928),
    float2(0.22672352,-0.2843024),
    float2(0.6818182,0),
    float2(0.614297,0.29582983),
    float2(0.42510667,0.5330669),
    float2(0.15171885,0.6647236),
    float2(-0.15171883,0.6647236),
    float2(-0.4251068,0.53306687),
    float2(-0.614297,0.29582986),
    float2(-0.6818182,0),
    float2(-0.614297,-0.29582983),
    float2(-0.42510656,-0.53306705),
    float2(-0.15171856,-0.66472363),
    float2(0.1517192,-0.6647235),
    float2(0.4251066,-0.53306705),
    float2(0.614297,-0.29582983),
    float2(1,0),
    float2(0.9555728,0.2947552),
    float2(0.82623875,0.5633201),
    float2(0.6234898,0.7818315),
    float2(0.36534098,0.93087375),
    float2(0.07473,0.9972038),
    float2(-0.22252095,0.9749279),
    float2(-0.50000006,0.8660254),
    float2(-0.73305196,0.6801727),
    float2(-0.90096885,0.43388382),
    float2(-0.98883086,0.14904208),
    float2(-0.9888308,-0.14904249),
    float2(-0.90096885,-0.43388376),
    float2(-0.73305184,-0.6801728),
    float2(-0.4999999,-0.86602545),
    float2(-0.222521,-0.9749279),
    float2(0.07473029,-0.99720377),
    float2(0.36534148,-0.9308736),
    float2(0.6234897,-0.7818316),
    float2(0.8262388,-0.56332),
    float2(0.9555729,-0.29475483),
};

#endif

#if defined(KERNEL_VERYLARGE)

// rings = 5
// points per ring = 7
static const int kSampleCount = 71;
static const float2 kDiskKernel[kSampleCount] = {
    float2(0,0),
    float2(0.2758621,0),
    float2(0.1719972,0.21567768),
    float2(-0.061385095,0.26894566),
    float2(-0.24854316,0.1196921),
    float2(-0.24854316,-0.11969208),
    float2(-0.061384983,-0.2689457),
    float2(0.17199717,-0.21567771),
    float2(0.51724136,0),
    float2(0.46601835,0.22442262),
    float2(0.32249472,0.40439558),
    float2(0.11509705,0.50427306),
    float2(-0.11509704,0.50427306),
    float2(-0.3224948,0.40439552),
    float2(-0.46601835,0.22442265),
    float2(-0.51724136,0),
    float2(-0.46601835,-0.22442262),
    float2(-0.32249463,-0.40439564),
    float2(-0.11509683,-0.5042731),
    float2(0.11509732,-0.504273),
    float2(0.32249466,-0.40439564),
    float2(0.46601835,-0.22442262),
    float2(0.7586207,0),
    float2(0.7249173,0.22360738),
    float2(0.6268018,0.4273463),
    float2(0.47299224,0.59311354),
    float2(0.27715522,0.7061801),
    float2(0.056691725,0.75649947),
    float2(-0.168809,0.7396005),
    float2(-0.3793104,0.65698475),
    float2(-0.55610836,0.51599306),
    float2(-0.6834936,0.32915324),
    float2(-0.7501475,0.113066405),
    float2(-0.7501475,-0.11306671),
    float2(-0.6834936,-0.32915318),
    float2(-0.5561083,-0.5159932),
    float2(-0.37931028,-0.6569848),
    float2(-0.16880904,-0.7396005),
    float2(0.056691945,-0.7564994),
    float2(0.2771556,-0.7061799),
    float2(0.47299215,-0.59311366),
    float2(0.62680185,-0.4273462),
    float2(0.72491735,-0.22360711),
    float2(1,0),
    float2(0.9749279,0.22252093),
    float2(0.90096885,0.43388376),
    float2(0.7818315,0.6234898),
    float2(0.6234898,0.7818315),
    float2(0.43388364,0.9009689),
    float2(0.22252098,0.9749279),
    float2(0,1),
    float2(-0.22252095,0.9749279),
    float2(-0.43388385,0.90096885),
    float2(-0.62349,0.7818314),
    float2(-0.7818317,0.62348956),
    float2(-0.90096885,0.43388382),
    float2(-0.9749279,0.22252093),
    float2(-1,0),
    float2(-0.9749279,-0.22252087),
    float2(-0.90096885,-0.43388376),
    float2(-0.7818314,-0.6234899),
    float2(-0.6234896,-0.7818316),
    float2(-0.43388346,-0.900969),
    float2(-0.22252055,-0.974928),
    float2(0,-1),
    float2(0.2225215,-0.9749278),
    float2(0.4338835,-0.90096897),
    float2(0.6234897,-0.7818316),
    float2(0.78183144,-0.62348986),
    float2(0.90096885,-0.43388376),
    float2(0.9749279,-0.22252086),
};

#endif

TEXTURE2D(_MengueDofTex);          // 절반 크기의 흐린 그림 (a: 앞쪽 흐림이 덮는 정도)
TEXTURE2D(_MengueCoCTex);          // 화소마다의 흐림 반지름 (0.5 가 초점, 그보다 작으면 앞, 크면 뒤)

float4 _MengueDof_Params;          // x: 초점 거리, y: 렌즈 계수, z: 최대 흐림 반지름 (화면 높이가 1), w: 1 / 최대 흐림 반지름
float4 _MengueDof_Params2;         // x: 1 / 화면비
float4 _MengueDof_TexelSize;       // xy: 원래 크기 그림의 한 화소, zw: 절반 크기 그림의 한 화소

// 1) 화소마다의 흐림 반지름. _BlitTexture = 깊이 그림
half4 FragDofCoC(Varyings input) : SV_Target
{
    float z = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord).r;
    float depth = rcp(_ZBufferParams.z * z + _ZBufferParams.w);     // 원근 카메라용 식 (파일 맨 위 설명)
    half coc = (depth - _MengueDof_Params.x) * _MengueDof_Params.y / max(depth, 1e-4);
    return saturate(coc * 0.5 * _MengueDof_Params.w + 0.5);
}

// 2) 절반 크기로 줄이면서 흐림 반지름을 함께 담는다. _BlitTexture = 화면
half4 FragDofPrefilter(Varyings input) : SV_Target
{
    // 이 화소가 덮는 원래 크기 화소 넷 (PPv2 는 Gather 로 같은 넷을 읽는다)
    float3 duv = _MengueDof_TexelSize.xyx * float3(0.5, 0.5, -0.5);
    float2 uv0 = input.texcoord - duv.xy;
    float2 uv1 = input.texcoord - duv.zy;
    float2 uv2 = input.texcoord + duv.zy;
    float2 uv3 = input.texcoord + duv.xy;

    half3 c0 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv0).rgb;
    half3 c1 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv1).rgb;
    half3 c2 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv2).rgb;
    half3 c3 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv3).rgb;

    half coc0 = SAMPLE_TEXTURE2D(_MengueCoCTex, sampler_PointClamp, uv0).r * 2.0 - 1.0;
    half coc1 = SAMPLE_TEXTURE2D(_MengueCoCTex, sampler_PointClamp, uv1).r * 2.0 - 1.0;
    half coc2 = SAMPLE_TEXTURE2D(_MengueCoCTex, sampler_PointClamp, uv2).r * 2.0 - 1.0;
    half coc3 = SAMPLE_TEXTURE2D(_MengueCoCTex, sampler_PointClamp, uv3).r * 2.0 - 1.0;

    // 흐림이 큰 화소일수록, 어두운 화소일수록 무겁게 (번짐과 깜빡임을 줄인다)
    float w0 = abs(coc0) / (Max3(c0.r, c0.g, c0.b) + 1.0);
    float w1 = abs(coc1) / (Max3(c1.r, c1.g, c1.b) + 1.0);
    float w2 = abs(coc2) / (Max3(c2.r, c2.g, c2.b) + 1.0);
    float w3 = abs(coc3) / (Max3(c3.r, c3.g, c3.b) + 1.0);

    half3 avg = c0 * w0 + c1 * w1 + c2 * w2 + c3 * w3;
    avg /= max(w0 + w1 + w2 + w3, 1e-4);

    // 넷 중 가장 큰 흐림 반지름
    half coc_min = min(coc0, Min3(coc1, coc2, coc3));
    half coc_max = max(coc0, Max3(coc1, coc2, coc3));
    half coc = (-coc_min > coc_max ? coc_min : coc_max) * _MengueDof_Params.z;

    avg *= smoothstep(0, _MengueDof_TexelSize.y * 2, abs(coc));

    #if UNITY_COLORSPACE_GAMMA
    avg = SRGBToLinear(avg);
    #endif

    return half4(avg, coc);
}

// 3) 원판 모양으로 퍼뜨린다. _BlitTexture = 2) 의 결과
half4 FragDofBlur(Varyings input) : SV_Target
{
    half4 samp0 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);

    half4 bgAcc = 0.0;  // 초점보다 뒤
    half4 fgAcc = 0.0;  // 초점보다 앞

    UNITY_LOOP
    for (int si = 0; si < kSampleCount; si++)
    {
        float2 disp = kDiskKernel[si] * _MengueDof_Params.z;
        float dist = length(disp);

        float2 duv = float2(disp.x * _MengueDof_Params2.x, disp.y);
        half4 samp = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord + duv);

        // 뒤: 가운데 화소와 이 점 중 흐림이 작은 쪽을 쓴다
        half bgCoC = max(min(samp0.a, samp.a), 0.0);

        // 흐림 반지름이 이 점까지의 거리보다 크면 섞는다 (경계는 조금 부드럽게)
        const half margin = _MengueDof_TexelSize.w * 2;
        half bgWeight = saturate((bgCoC   - dist + margin) / margin);
        half fgWeight = saturate((-samp.a - dist + margin) / margin);

        // 초점이 맞은 곳은 2) 에서 어두워졌으므로 앞쪽 흐림에서 뺀다
        fgWeight *= step(_MengueDof_TexelSize.w, -samp.a);

        bgAcc += half4(samp.rgb, 1.0) * bgWeight;
        fgAcc += half4(samp.rgb, 1.0) * fgWeight;
    }

    bgAcc.rgb /= bgAcc.a + (bgAcc.a == 0.0);
    fgAcc.rgb /= fgAcc.a + (fgAcc.a == 0.0);

    bgAcc.a = smoothstep(_MengueDof_TexelSize.w, _MengueDof_TexelSize.w * 2.0, samp0.a);
    fgAcc.a *= PI / kSampleCount;

    half alpha = saturate(fgAcc.a);
    half3 rgb = lerp(bgAcc.rgb, fgAcc.rgb, alpha);

    return half4(rgb, alpha);
}

// 4) 점 무늬가 보이지 않게 한 번 더 부드럽게. _BlitTexture = 3) 의 결과
half4 FragDofPostBlur(Varyings input) : SV_Target
{
    const float4 duv = _MengueDof_TexelSize.zwzw * float4(0.5, 0.5, -0.5, 0);
    half4 acc;
    acc  = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord - duv.xy);
    acc += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord - duv.zy);
    acc += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord + duv.zy);
    acc += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord + duv.xy);
    return acc / 4.0;
}

// 5) 원래 화면과 합친다. _BlitTexture = 화면
half4 FragDofCombine(Varyings input) : SV_Target
{
    half4 dof = SAMPLE_TEXTURE2D(_MengueDofTex, sampler_LinearClamp, input.texcoord);
    half coc = SAMPLE_TEXTURE2D(_MengueCoCTex, sampler_LinearClamp, input.texcoord).r;
    coc = (coc - 0.5) * 2.0 * _MengueDof_Params.z;

    // 초점보다 뒤쪽이 얼마나 흐린지
    float ffa = smoothstep(_MengueDof_TexelSize.y * 2.0, _MengueDof_TexelSize.y * 4.0, coc);

    half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);

    #if UNITY_COLORSPACE_GAMMA
    color.rgb = SRGBToLinear(color.rgb);
    #endif

    half alpha = Max3(dof.r, dof.g, dof.b);

    // lerp(lerp(color, dof, ffa), dof, dof.a)
    color = lerp(color, half4(dof.rgb, alpha), ffa + dof.a - ffa * dof.a);

    #if UNITY_COLORSPACE_GAMMA
    color.rgb = LinearToSRGB(color.rgb);
    #endif

    return color;
}

#endif // MENGUE_DEPTH_OF_FIELD_INCLUDED
