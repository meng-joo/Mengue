#ifndef MENGUE_MOTION_BLUR_INCLUDED
#define MENGUE_MOTION_BLUR_INCLUDED

// Post Processing Stack v2 의 Motion Blur (Shaders/Builtins/MotionBlur.shader) 를 그대로 옮긴 것.
// MenguePost.shader 의 모션 블러 패스들이 포함한다. 그리는 순서는 MenguePostFeature 의 MotionBlurPass 에 있다.
//
// 하는 일: 화면의 각 점이 직전 프레임에서 얼마나 움직였는지(모션 벡터)를 읽어, 그 방향으로 화면을 늘여 흐린다.
//   1) Velocity       : 모션 벡터를 화소 단위로 바꾸고 최대 길이(화면 높이의 5%)로 자른 뒤 깊이와 함께 담는다
//   2) TileMax (4번)  : 타일마다 가장 빠른 속도를 고른다
//   3) NeighborMax    : 이웃 타일까지 포함해 가장 빠른 속도를 고른다
//   4) Reconstruction : 그 속도 방향으로 몇 점을 찍어 섞는다. 속도가 2화소보다 작으면 아무것도 하지 않는다
//
// 고치지 말 것 (2022년 화면과 달라진다)
// - 속도 그림은 10/10/10/2 비트여야 한다. 그 정밀도로 반올림된 값으로 계산하는 것까지가 원본이다.
// - MbLinear01Depth 는 PPv2 StdLib.hlsl 의 식 그대로다. 직교 카메라(필드)에서는 깊이가 거의 0 으로만 나오는데,
//   원본이 그 값으로 앞뒤를 가렸으므로 그대로 둔다.
// - 색은 부드럽게(LinearClamp), 속도와 타일은 점으로(PointClamp) 읽는다. PPv2 의 임시 그림 설정과 같다.

TEXTURE2D(_MengueMbDepthTex);           // 카메라 깊이 (Velocity 패스)
TEXTURE2D(_MengueMbVelocityTex);        // 화소마다의 속도(화소 단위)와 깊이
TEXTURE2D(_MengueMbNeighborMaxTex);     // 타일 주변에서 가장 빠른 속도

float4 _MengueMb_Params;        // x: 셔터 각도 / 360, y: 최대 흐림 반지름(화소), z: 1 / y, w: 한쪽 방향으로 찍는 점의 수
float4 _MengueMb_Tile;          // xy: 마지막 TileMax 가 읽기 시작하는 위치(화소), z: 한 변에 읽는 칸 수
float4 _MengueMb_ScreenSize;    // xy: 화면 크기(화소), zw: 화면의 한 화소
float4 _MengueMb_NeighborTexel; // xy: NeighborMax 그림의 한 화소

// PPv2 StdLib.hlsl : Linear01Depth
float MbLinear01Depth(float z)
{
    float isOrtho = unity_OrthoParams.w;
    float isPers = 1.0 - unity_OrthoParams.w;
    z *= _ZBufferParams.x;
    return (1.0 - isOrtho * z) / (isPers * z + _ZBufferParams.y);
}

// PPv2 StdLib.hlsl : GradientNoise (화소마다 다른 0~1 값)
float MbGradientNoise(float2 uv)
{
    uv = floor(uv * _MengueMb_ScreenSize.xy);
    float f = dot(float2(0.06711056, 0.00583715), uv);
    return frac(52.9829189 * frac(f));
}

// -----------------------------------------------------------------------------
// (1) 속도 그림 만들기. _BlitTexture = URP 의 모션 벡터 그림
half4 FragMbVelocity(Varyings input) : SV_Target
{
    float2 uv = input.texcoord;

    // 직전 프레임에서 이번 프레임까지 화면 위에서 움직인 양 (화면 전체가 1)
    float2 v = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0.0).rg;

    // 셔터가 열려 있는 시간만큼 줄이고 화소 단위로 바꾼다
    v *= (_MengueMb_Params.x * 0.5) * _MengueMb_ScreenSize.xy;

    // 최대 흐림 반지름으로 자른다
    v /= max(1.0, length(v) * _MengueMb_Params.z);

    half d = MbLinear01Depth(SAMPLE_TEXTURE2D_LOD(_MengueMbDepthTex, sampler_PointClamp, uv, 0.0).r);

    // 10/10/10/2 비트에 담는다
    return half4((v * _MengueMb_Params.z + 1.0) * 0.5, d, 0.0);
}

half2 MbMaxV(half2 v1, half2 v2)
{
    return dot(v1, v1) < dot(v2, v2) ? v2 : v1;
}

// (2-1) TileMax: 절반 크기로 줄이며 네 화소 중 가장 빠른 것. 담아 둔 값을 화소 단위 속도로 되돌린다
half4 FragMbTileMax1(Varyings input) : SV_Target
{
    float4 d = _BlitTexture_TexelSize.xyxy * float4(-0.5, -0.5, 0.5, 0.5);

    half2 v1 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.xy, 0.0).rg;
    half2 v2 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.zy, 0.0).rg;
    half2 v3 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.xw, 0.0).rg;
    half2 v4 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.zw, 0.0).rg;

    v1 = (v1 * 2.0 - 1.0) * _MengueMb_Params.y;
    v2 = (v2 * 2.0 - 1.0) * _MengueMb_Params.y;
    v3 = (v3 * 2.0 - 1.0) * _MengueMb_Params.y;
    v4 = (v4 * 2.0 - 1.0) * _MengueMb_Params.y;

    return half4(MbMaxV(MbMaxV(MbMaxV(v1, v2), v3), v4), 0.0, 0.0);
}

// (2-2) TileMax: 절반 크기로 줄이며 네 화소 중 가장 빠른 것
half4 FragMbTileMax2(Varyings input) : SV_Target
{
    float4 d = _BlitTexture_TexelSize.xyxy * float4(-0.5, -0.5, 0.5, 0.5);

    half2 v1 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.xy, 0.0).rg;
    half2 v2 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.zy, 0.0).rg;
    half2 v3 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.xw, 0.0).rg;
    half2 v4 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.zw, 0.0).rg;

    return half4(MbMaxV(MbMaxV(MbMaxV(v1, v2), v3), v4), 0.0, 0.0);
}

// (2-3) TileMax: 타일 하나 크기로 줄이며 그 안에서 가장 빠른 것
half4 FragMbTileMaxV(Varyings input) : SV_Target
{
    float2 uv0 = input.texcoord + _BlitTexture_TexelSize.xy * _MengueMb_Tile.xy;

    float2 du = float2(_BlitTexture_TexelSize.x, 0.0);
    float2 dv = float2(0.0, _BlitTexture_TexelSize.y);

    half2 vo = 0.0;
    int loop = (int)_MengueMb_Tile.z;

    UNITY_LOOP
    for (int ix = 0; ix < loop; ix++)
    {
        UNITY_LOOP
        for (int iy = 0; iy < loop; iy++)
        {
            float2 uv = uv0 + du * ix + dv * iy;
            vo = MbMaxV(vo, SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0.0).rg);
        }
    }

    return half4(vo, 0.0, 0.0);
}

// (3) NeighborMax: 둘레 여덟 타일까지 포함해 가장 빠른 것
half4 FragMbNeighborMax(Varyings input) : SV_Target
{
    const half cw = 1.01; // 가운데 타일을 살짝 우선한다

    float4 d = _BlitTexture_TexelSize.xyxy * float4(1.0, 1.0, -1.0, 0.0);

    half2 v1 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord - d.xy, 0.0).rg;
    half2 v2 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord - d.wy, 0.0).rg;
    half2 v3 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord - d.zy, 0.0).rg;

    half2 v4 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord - d.xw, 0.0).rg;
    half2 v5 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, 0.0).rg * cw;
    half2 v6 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.xw, 0.0).rg;

    half2 v7 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.zy, 0.0).rg;
    half2 v8 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.wy, 0.0).rg;
    half2 v9 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord + d.xy, 0.0).rg;

    half2 va = MbMaxV(v1, MbMaxV(v2, v3));
    half2 vb = MbMaxV(v4, MbMaxV(v5, v6));
    half2 vc = MbMaxV(v7, MbMaxV(v8, v9));

    return half4(MbMaxV(va, MbMaxV(vb, vc)) * (1.0 / cw), 0.0, 0.0);
}

// -----------------------------------------------------------------------------
// (4) 다시 그리기

// 주어진 간격마다 참/거짓이 바뀐다
bool MbInterval(half phase, half interval)
{
    return frac(phase / interval) > 0.499;
}

// 타일 경계가 눈에 띄지 않게 읽는 위치를 화소마다 조금씩 흔든다
float2 MbJitterTile(float2 uv)
{
    float rx, ry;
    sincos(MbGradientNoise(uv + float2(2.0, 0.0)) * TWO_PI, ry, rx);
    return float2(rx, ry) * _MengueMb_NeighborTexel.xy * 0.25;
}

half3 MbSampleVelocity(float2 uv)
{
    half3 v = SAMPLE_TEXTURE2D_LOD(_MengueMbVelocityTex, sampler_PointClamp, uv, 0.0).xyz;
    return half3((v.xy * 2.0 - 1.0) * _MengueMb_Params.y, v.z);
}

// _BlitTexture = 화면 색
half4 FragMbReconstruction(Varyings input) : SV_Target
{
    float2 texcoord = input.texcoord;

    // 이 화소의 색
    const half4 c_p = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, texcoord, 0.0);

    // 이 화소의 속도와 깊이
    const half3 vd_p = MbSampleVelocity(texcoord);
    const half l_v_p = max(length(vd_p.xy), 0.5);
    const half rcp_d_p = 1.0 / vd_p.z;

    // 주변에서 가장 빠른 속도
    const half2 v_max = SAMPLE_TEXTURE2D_LOD(_MengueMbNeighborMaxTex, sampler_PointClamp, texcoord + MbJitterTile(texcoord), 0.0).xy;
    const half l_v_max = length(v_max);

    // 충분히 느리면 그대로 둔다
    if (l_v_max < 2.0) return c_p;

    // 두 번째로 찍을 방향: 이 화소의 속도 (너무 작으면 쓰지 않는다). 길이는 v_max 에 맞춘다
    const half2 v_alt = (l_v_p * 2.0 > l_v_max) ? vd_p.xy * (l_v_max / l_v_p) : v_max;

    // 찍는 점의 수
    const half sc = floor(min(_MengueMb_Params.w, l_v_max * 0.5));

    // 바깥쪽 점부터 찍는다
    const half dt = 1.0 / sc;
    const half t_offs = (MbGradientNoise(texcoord) - 0.5) * dt;
    half t = 1.0 - dt * 0.5;
    half count = 0.0;

    // 뒤쪽(배경)에서 본 가장 빠른 속도
    half l_v_bg = max(l_v_p, 1.0);

    half4 acc = 0.0;

    UNITY_LOOP
    while (t > dt * 0.25)
    {
        // 찍는 방향 (두 점마다 바꾼다)
        const half2 v_s = MbInterval(count, 4.0) ? v_alt : v_max;

        // 찍는 위치 (한 점마다 반대쪽으로)
        const half t_s = (MbInterval(count, 2.0) ? -t : t) + t_offs;

        // 그 점까지의 거리
        const half l_t = l_v_max * abs(t_s);

        const float2 uv0 = texcoord + v_s * t_s * _MengueMb_ScreenSize.zw;
        const float2 uv1 = texcoord + v_s * t_s * _MengueMb_ScreenSize.zw;

        const half3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv0, 0.0).rgb;
        const half3 vd = MbSampleVelocity(uv1);

        // 앞/뒤 가리기
        const half fg = saturate((vd_p.z - vd.z) * 20.0 * rcp_d_p);

        // 그 점의 속도 길이
        const half l_v = lerp(l_v_bg, length(vd.xy), fg);

        // 무게: (거리 안에 드는가) * (움직여서 퍼지는 만큼) * (삼각형 창)
        const half w = saturate(l_v - l_t) / l_v * (1.2 - t);

        acc += half4(c, 1.0) * w;

        l_v_bg = max(l_v_bg, l_v);

        // 다음 점으로
        t = MbInterval(count, 2.0) ? t - dt : t;
        count += 1.0;
    }

    // 가운데 점을 더한다
    acc += half4(c_p.rgb, 1.0) * (1.2 / (l_v_bg * sc * 2.0));

    return half4(acc.rgb / acc.a, c_p.a);
}

#endif // MENGUE_MOTION_BLUR_INCLUDED
