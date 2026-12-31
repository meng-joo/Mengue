using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 같은 길이의 WaitForSeconds를 한 번만 만들어 돌려 쓴다.
/// (코루틴에서 매번 new WaitForSeconds를 하면 생기는 가비지 할당을 없애기 위함. 대기 시간 자체는 그대로다)
/// </summary>
public static class Waits
{
    private static readonly Dictionary<float, WaitForSeconds> _cache = new Dictionary<float, WaitForSeconds>();

    public static WaitForSeconds Seconds(float seconds)
    {
        WaitForSeconds wait;
        if (!_cache.TryGetValue(seconds, out wait))
        {
            wait = new WaitForSeconds(seconds);
            _cache.Add(seconds, wait);
        }
        return wait;
    }
}
