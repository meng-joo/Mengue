using System;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 시간을 두고 이어지는 일(연출, 전투 진행, 글자 찍기 ...)의 기다리기. 코루틴 대신 UniTask 의 async 메서드를 쓴다:
///     private async UniTaskVoid Blink(CancellationToken stop)
///     {
///         await Waits.Seconds(0.5f, stop);
///         ...
///     }
///     Blink(destroyCancellationToken).Forget();
/// stop 은 "그만" 신호다. 신호가 오면 기다리던 자리에서 끝나고 그 뒤는 실행되지 않는다. 오브젝트가 사라질 때까지 도는 일에는
/// destroyCancellationToken 을, 도중에 멈추거나 다시 시작하는 일에는 <see cref="TaskSlot"/> 이 준 것을 넘긴다.
/// (코루틴과 달리 오브젝트를 끄는 것만으로는 멈추지 않는다)
///
/// 셋 다 그 프레임의 Update 가 모두 끝난 뒤, LateUpdate 앞에서 이어진다. 코루틴의 yield 와 같은 때라서
/// 키 입력과 카메라의 순서가 예전과 같다. UniTask 를 바로 부르면 기본이 Update 앞이라 순서가 달라지므로 꼭 이 셋으로 기다린다.
/// </summary>
public static class Waits
{
    private const PlayerLoopTiming Timing = PlayerLoopTiming.LastUpdate;

    /// <summary>다음 프레임까지.</summary>
    public static UniTask Frame(CancellationToken stop)
    {
        return UniTask.NextFrame(Timing, stop);
    }

    /// <summary>게임의 시간으로 seconds 초. 게임이 멈춰 있으면 흐르지 않고, 전투 속도를 따라 빨라진다.</summary>
    public static UniTask Seconds(float seconds, CancellationToken stop)
    {
        return UniTask.Delay(Span(seconds), DelayType.DeltaTime, Timing, stop);
    }

    /// <summary>실제 시간으로 seconds 초. 게임이 멈춰 있어도 흐른다.</summary>
    public static UniTask RealSeconds(float seconds, CancellationToken stop)
    {
        return UniTask.Delay(Span(seconds), DelayType.Realtime, Timing, stop);
    }

    // TimeSpan.FromSeconds 는 1/1000초로 반올림한다
    private static TimeSpan Span(float seconds)
    {
        return TimeSpan.FromTicks((long)(Math.Max(0.0, seconds) * TimeSpan.TicksPerSecond));
    }
}
