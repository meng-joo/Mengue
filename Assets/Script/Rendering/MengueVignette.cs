using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Post Processing Stack v2 의 비네트(Classic)와 같은 모양을 내는 Volume 효과.
// URP 의 기본 Vignette 에는 roundness(모서리를 얼마나 네모나게 할지)가 없어서 이 게임의
// "양옆이 어둡고 가운데가 평평한" 화면 테두리를 만들 수 없다. 그래서 같은 식을 따로 둔다.
// 실제로 그리는 쪽은 MenguePostFeature (렌더러에 붙는 패스) + Assets/Shader/MenguePost.shader.
[Serializable, VolumeComponentMenu("Mengue/Vignette (PPv2)")]
[SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
public sealed class MengueVignette : VolumeComponent
{
    [Tooltip("테두리 색")]
    public ColorParameter color = new ColorParameter(Color.black, false, false, true);

    [Tooltip("중심 (0.5, 0.5 가 화면 가운데)")]
    public Vector2Parameter center = new Vector2Parameter(new Vector2(0.5f, 0.5f));

    [Tooltip("세기. 0 이면 꺼진다")]
    public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);

    [Tooltip("테두리가 번지는 정도")]
    public ClampedFloatParameter smoothness = new ClampedFloatParameter(0.2f, 0.01f, 1f);

    [Tooltip("1 이면 둥글고, 낮을수록 네모에 가까워진다")]
    public ClampedFloatParameter roundness = new ClampedFloatParameter(1f, 0f, 1f);

    [Tooltip("켜면 화면 비율과 상관없이 원 모양을 유지한다")]
    public BoolParameter rounded = new BoolParameter(false);

    public bool IsActive()
    {
        return active && intensity.value > 0f;
    }
}
