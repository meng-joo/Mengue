/// <summary>
/// "한 프레임에 한 칸씩" 진행하던 원본 연출을, 화면 주사율과 상관없이 60프레임 때와 같은 속도로 재생하기 위한 기준 값.
/// 사용법(async 메서드 안):
///     wait += Pace.OneFrame;
///     while (wait > Pace.Epsilon) { await Waits.Frame(stop); wait -= Time.deltaTime; }
/// 60프레임에서는 원본과 똑같이 한 프레임에 한 칸 진행하고, 144프레임에서는 여러 프레임에 한 칸,
/// 30프레임에서는 한 프레임에 두 칸 진행해서 걸리는 시간이 같아진다.
/// </summary>
public static class Pace
{
    /// <summary>원본에서 WaitForSeconds(0.005f)·(0.01f)로 쉬던 구간. 60프레임에서 1프레임이었다.</summary>
    public const float OneFrame = 1f / 60f;

    /// <summary>원본에서 WaitForSeconds(0.02f)·(0.03f)로 쉬던 구간. 60프레임에서 2프레임이었다.</summary>
    public const float TwoFrames = 2f / 60f;

    /// <summary>프레임 시간이 조금 흔들려도 한 칸을 두 프레임에 걸쳐 쉬지 않게 하는 여유 (60프레임의 1/4 프레임).</summary>
    public const float Epsilon = 1f / 240f;
}
