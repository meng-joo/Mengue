using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Post Processing Stack v2 의 Depth of Field 와 같은 계산을 하는 Volume 효과. 값의 뜻도 PPv2 와 같다.
// URP 의 기본 Depth Of Field 는 흐림 반지름을 구하는 식과 퍼뜨리는 모양이 달라서 같은 화면을 만들 수 없다.
//
// 이 게임에서 하는 일: 필드 화면(집·동굴·상점)의 맵이 살짝 부드럽게 보이게 한다.
// 필드의 Main Camera 는 직교 카메라인데 PPv2 는 원근 카메라용 식으로 거리를 구한다. 그래서 맵 전체가
// "카메라 바로 앞"으로 계산되어 항상 조금 흐려진다 (전투의 BattleCam 은 원근 카메라라 흐려지지 않는다).
// 2022년 원본의 화면이 그랬으므로 그 계산을 그대로 옮겼다. 자세한 것은 Assets/Shader/MengueDepthOfField.hlsl.
// 실제로 그리는 쪽은 MenguePostFeature (렌더러에 붙는 패스) + Assets/Shader/MenguePost.shader.
[Serializable, VolumeComponentMenu("Mengue/Depth Of Field (PPv2)")]
[SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
public sealed class MengueDepthOfField : VolumeComponent
{
    // 흐림을 퍼뜨릴 때 찍는 점의 수. 클수록 넓게 흐릴 수 있고 무겁다 (PPv2 의 Max Blur Size)
    public enum KernelSize
    {
        Small,
        Medium,
        Large,
        VeryLarge
    }

    [Tooltip("켜면 피사계 심도를 그린다")]
    public BoolParameter enabled = new BoolParameter(false);

    [Tooltip("초점이 맞는 거리")]
    public MinFloatParameter focusDistance = new MinFloatParameter(10f, 0.1f);

    [Tooltip("조리개 값(f-stop). 작을수록 많이 흐려진다")]
    public ClampedFloatParameter aperture = new ClampedFloatParameter(5.6f, 0.05f, 32f);

    [Tooltip("렌즈의 초점 거리(mm). 클수록 많이 흐려진다")]
    public ClampedFloatParameter focalLength = new ClampedFloatParameter(50f, 1f, 300f);

    [Tooltip("흐림의 최대 크기")]
    public EnumParameter<KernelSize> kernelSize = new EnumParameter<KernelSize>(KernelSize.Medium);

    public bool IsActive()
    {
        return active && enabled.value;
    }
}
