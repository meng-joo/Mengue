using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ActiveEffect : MonoBehaviour
{
    public GameObject _Onparticle;
    public Material _playerMat;
    public GameObject _disParticle;

    private readonly TaskSlot _flash = new TaskSlot();
    private GameObject _lastPop;        // 방금 사라지면서 낸 불꽃

    private void OnEnable()
    {
        // 로딩창 뒤에서 켜지고 꺼질 때의 불꽃은 만들지 않는다 (게임이 멈춰 있어서, 걷힌 뒤에 한꺼번에 터진다)
        GameObject pop = _Onparticle;
        if (!RetroDesktop.IsLoading) Instantiate(pop, transform.position, Quaternion.identity);
        transform.rotation = Quaternion.Euler(0, 180, 0);
        transform.position = Vector3.zero;

        PlayerEffect(_flash.Begin(this)).Forget();
    }

    private async UniTaskVoid PlayerEffect(CancellationToken stop)
    {
        Color _color = Color.white;
        _color.a = 1;

        for (int i = 0; i < 20; i++)
        {
            _playerMat.SetColor("_EmissionColor", _color);
            _color.r -= 0.05f;
            _color.g -= 0.05f;
            _color.b -= 0.05f;

            await Waits.RealSeconds(0.01f, stop);
        }
        _flash.End(stop);
    }

    // 밝아졌다 어두워지는 효과가 끝났을 때의 색 (위 반복문의 마지막 값과 같다)
    private static Color EndColor()
    {
        Color color = Color.white;
        for (int i = 0; i < 19; i++)
        {
            color.r -= 0.05f;
            color.g -= 0.05f;
            color.b -= 0.05f;
        }
        return color;
    }

    private void OnDisable()
    {
        _flash.Stop();

        // 효과가 끝나기 전에 꺼지면(씬 전환, 에디터에서 플레이 중지) 재질 에셋이 밝은 채로 남는다. 끝난 상태로 맞춰 둔다
        if (_playerMat != null) _playerMat.SetColor("_EmissionColor", EndColor());

        if (!gameObject.scene.isLoaded) return;   // 씬이 닫히는 중에는 이펙트를 만들지 않는다
        if (RetroDesktop.IsLoading) return;

        GameObject pop = _disParticle;
        _lastPop = Instantiate(pop, transform.position, Quaternion.identity);
    }

    /// <summary>사라지면서 낸 불꽃을 치운다 (층을 옮긴 뒤에 지난 곳의 불꽃이 남아 있지 않게).</summary>
    public void ClearPop()
    {
        if (_lastPop != null) Destroy(_lastPop);
        _lastPop = null;
    }
}
