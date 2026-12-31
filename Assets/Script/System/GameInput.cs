using UnityEngine;

/// <summary>
/// Esc 키를 여러 곳(설정 닫기, 상점 나가기, 연출 건너뛰기, 일시정지)에서 쓰기 때문에,
/// 한 번 누른 Esc가 한 프레임에 두 가지 일을 하지 않도록 "이미 썼음"을 기록한다.
/// </summary>
public static class GameInput
{
    private static int _escapeUsedFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _escapeUsedFrame = -1;
    }

    /// <summary>이번 프레임에 Esc가 눌렸고 아직 아무도 쓰지 않았으면 true. 돌려주면서 "썼음"으로 표시한다.</summary>
    public static bool TakeEscape()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return false;
        if (_escapeUsedFrame == Time.frameCount) return false;

        _escapeUsedFrame = Time.frameCount;
        return true;
    }

    /// <summary>원래부터 Esc에 반응하던 곳(설정 닫기, 상점 나가기)이 Esc를 처리했을 때 부른다.</summary>
    public static void MarkEscapeUsed()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) _escapeUsedFrame = Time.frameCount;
    }
}
