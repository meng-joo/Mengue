using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Post Processing Stack v2 의 Bloom(Fast Mode)과 같은 계산을 하는 Volume 효과.
// URP 의 기본 Bloom 은 문턱값 아래를 완전히 잘라 내고 번지는 폭도 달라서, 이 게임의 "어두운 색에도 은은하게,
// 밝을수록 강하게" 번지는 빛을 만들 수 없다. 그래서 같은 식을 따로 둔다. 값의 뜻은 PPv2 의 Bloom 과 같다.
// 실제로 그리는 쪽은 MenguePostFeature (렌더러에 붙는 패스) + Assets/Shader/MenguePost.shader.
[Serializable, VolumeComponentMenu("Mengue/Bloom (PPv2)")]
[SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
public sealed class MengueBloom : VolumeComponent
{
    [Tooltip("세기. 0 이면 꺼진다")]
    public MinFloatParameter intensity = new MinFloatParameter(0f, 0f);

    [Tooltip("이 밝기(감마 값)보다 어두운 색은 덜 번진다")]
    public MinFloatParameter threshold = new MinFloatParameter(1f, 0f);

    [Tooltip("문턱값 아래를 얼마나 부드럽게 이을지. 1 이면 검은색부터 서서히 번진다")]
    public ClampedFloatParameter softKnee = new ClampedFloatParameter(0.5f, 0f, 1f);

    [Tooltip("번지게 할 밝기의 최댓값")]
    public FloatParameter clamp = new FloatParameter(65472f);

    [Tooltip("번지는 넓이. 화면 해상도가 높을수록 같은 값에서 단계가 하나씩 늘어난다 (PPv2 와 같다)")]
    public ClampedFloatParameter diffusion = new ClampedFloatParameter(7f, 1f, 10f);

    [Tooltip("가로(+) 또는 세로(-)로 늘이는 정도")]
    public ClampedFloatParameter anamorphicRatio = new ClampedFloatParameter(0f, -1f, 1f);

    [Tooltip("번지는 빛의 색")]
    public ColorParameter color = new ColorParameter(Color.white, true, false, true);

    public bool IsActive()
    {
        return active && intensity.value > 0f;
    }
}
