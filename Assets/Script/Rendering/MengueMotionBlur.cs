using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Post Processing Stack v2 의 Motion Blur 와 같은 계산을 하는 Volume 효과. 값의 뜻도 PPv2 와 같다.
// URP 의 기본 Motion Blur 는 흐림 길이를 구하는 식과 상한이 달라서 같은 화면을 만들 수 없다
// (카메라가 크게 움직이는 프레임에서 PPv2 는 화면 높이의 5%까지 번지는데, URP 는 몇 화소에서 잘린다).
//
// 이 게임에서 하는 일: 카메라가 한 프레임에 크게 움직일 때만 화면이 그 방향으로 번진다.
//   - 집 ↔ 동굴 ↔ 상점으로 카메라가 휙 넘어갈 때
//   - 전투에서 카메라가 튀거나 시야각이 한 번에 바뀔 때
// 평소 걸어 다닐 때는 움직임이 작아서(번지는 길이 2화소 미만) 아무것도 하지 않는다.
// 실제로 그리는 쪽은 MenguePostFeature (렌더러에 붙는 패스) + Assets/Shader/MenguePost.shader, 식은 Assets/Shader/MengueMotionBlur.hlsl.
[Serializable, VolumeComponentMenu("Mengue/Motion Blur (PPv2)")]
[SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
public sealed class MengueMotionBlur : VolumeComponent
{
    [Tooltip("켜면 모션 블러를 그린다")]
    public BoolParameter enabled = new BoolParameter(false);

    [Tooltip("셔터 각도. 클수록 길게 번진다 (360 이면 한 프레임 동안 움직인 거리 전체)")]
    public ClampedFloatParameter shutterAngle = new ClampedFloatParameter(270f, 0f, 360f);

    [Tooltip("찍는 점의 수. 많을수록 곱고 무겁다")]
    public ClampedIntParameter sampleCount = new ClampedIntParameter(10, 4, 32);

    public bool IsActive()
    {
        return active && enabled.value && shutterAngle.value > 0f;
    }
}
