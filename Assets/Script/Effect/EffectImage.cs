using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class EffectImage : MonoBehaviour
{
    Material m;
    MeshFilter mf = null;
    // GameObject afterImageObj = null;
    private readonly TaskSlot _fade = new TaskSlot();
    float originAlpha = 0f;
    public Mesh mesh { get { return mf.mesh; } }

    public void InitAfterImage(Material material)
    {
        // afterImageObj = new GameObject();
        MeshRenderer mr = gameObject.AddComponent<MeshRenderer>();

        m = new Material(material);
        originAlpha = m.color.a;
        mr.material = m;
        mf = gameObject.AddComponent<MeshFilter>();

        gameObject.SetActive(false);
    }

    public void CreateAfterImage(Vector3 position, Quaternion rot, float time)
    {
        if (!_fade.IsRunning)
        {
            gameObject.SetActive(true);
            gameObject.transform.position = position;
            gameObject.transform.rotation = rot;

            mf.mesh = mesh;
            FadeOut(time, _fade.Begin(this)).Forget();
        }
    }

    private async UniTaskVoid FadeOut(float time, CancellationToken stop)
    {
        while (time > 0f)
        {
            time -= Time.deltaTime;
            m.color = new Color(m.color.r, m.color.g, m.color.b, originAlpha * time);
            await Waits.Frame(stop);
        }

        gameObject.SetActive(false);
        _fade.End(stop);
    }
}
