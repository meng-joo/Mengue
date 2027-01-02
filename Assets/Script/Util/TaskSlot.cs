using System.Threading;
using UnityEngine;

/// <summary>
/// 한 번에 하나만 도는 일(글자 찍기, 배경음, 번쩍임 ...)의 자리. 새로 시작하면 하던 것이 멈춘다.
///     Type(text, _typing.Begin(this)).Forget();   // 하던 것을 멈추고 새로 시작
///     _typing.Stop();                             // 그만두기
/// 일의 끝에서 End(stop) 을 부르면 <see cref="IsRunning"/> 이 꺼지고, 다음에 시작할 때 신호를 새로 만들지 않고 다시 쓴다.
/// </summary>
public sealed class TaskSlot
{
    private CancellationTokenSource _source;

    public bool IsRunning { get; private set; }

    /// <summary>하던 일을 멈추고, 새 일에 넘길 "그만" 신호를 준다. owner 가 사라질 때도 신호가 온다.</summary>
    public CancellationToken Begin(MonoBehaviour owner)
    {
        if (IsRunning) Stop();
        if (_source == null) _source = CancellationTokenSource.CreateLinkedTokenSource(owner.destroyCancellationToken);
        IsRunning = true;
        return _source.Token;
    }

    /// <summary>일이 끝까지 갔다. (그 사이에 다른 일이 시작됐으면 아무것도 하지 않는다)</summary>
    public void End(CancellationToken stop)
    {
        if (_source != null && _source.Token == stop) IsRunning = false;
    }

    public void Stop()
    {
        IsRunning = false;
        if (_source == null) return;

        CancellationTokenSource source = _source;
        _source = null;
        source.Cancel();
        source.Dispose();
    }
}
