using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 게임(MainGame·END 씬)을 어디에 그릴지 정한다. 씬은 그대로 두고 카메라의 그릴 곳만 바꾼다.
///   - 창 안(Place): 카메라들이 화면과 같은 크기의 그림 한 장에, 창이 있는 바로 그 자리에 그린다. 창은 그 그림에서 자기 자리를 오려 보여 준다.
///     화면의 좌표와 그림의 좌표가 같아서 마우스가 그대로 맞는다.
///   - 화면 가득(Fill): 카메라들이 화면에 바로 그린다. 창이 없던 때와 완전히 같은 그림이다.
/// </summary>
public class GameView
{
    private const float Aspect = 16f / 9f;

    private readonly List<Camera> _cameras = new List<Camera>();
    private readonly List<Volume> _volumes = new List<Volume>();
    private readonly List<VolumeProfile> _copies = new List<VolumeProfile>();
    private float _hiddenTop;
    private RectInt _frame;

    /// <summary>창 안에 그릴 때의 그림. 화면 가득일 때는 null.</summary>
    public RenderTexture Picture { get; private set; }

    public bool InWindow
    {
        get { return Picture != null; }
    }

    /// <summary>
    /// 새로 열린 씬의 카메라들을 맡는다. 어디에 그릴지는 뒤이어 Place 나 Fill 로 정한다.
    /// hiddenTop: 창 안에서는 잘라 내는 위쪽의 비율. MainGame 의 위에는 2022년의 창 제목 줄이 그려져 있는데, 창 안에서는 진짜 창의 제목 줄이 그 자리에 온다.
    /// </summary>
    public void Adopt(Scene scene, float hiddenTop)
    {
        Release();
        _hiddenTop = hiddenTop;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            _cameras.AddRange(roots[i].GetComponentsInChildren<Camera>(true));      // 꺼져 있는 전투 카메라도
            _volumes.AddRange(roots[i].GetComponentsInChildren<Volume>(true));
        }
    }

    /// <summary>맡은 것을 모두 놓는다 (씬이 사라졌을 때).</summary>
    public void Release()
    {
        _cameras.Clear();
        _volumes.Clear();
        DropCopies();
        DropPicture();
    }

    /// <summary>창 안에 그린다. client 는 창에서 게임이 보이는 칸 (화면의 픽셀). 자리가 그대로면 아무것도 하지 않는다.</summary>
    public void Place(Rect client)
    {
        bool fresh = MakePicture();
        RectInt frame = FrameFor(client);
        if (!fresh && frame.Equals(_frame)) return;
        _frame = frame;

        // 칸 밖(옛 자리)에 남은 그림을 지운다
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = Picture;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = before;

        Rect rect = new Rect(frame.x / (float)Picture.width, frame.y / (float)Picture.height, frame.width / (float)Picture.width, frame.height / (float)Picture.height);
        for (int i = 0; i < _cameras.Count; i++)
        {
            if (_cameras[i] == null) continue;
            _cameras[i].targetTexture = Picture;
            _cameras[i].rect = rect;
        }
        if (fresh) ShareEffects();
    }

    /// <summary>화면에 바로 그린다.</summary>
    public void Fill()
    {
        for (int i = 0; i < _cameras.Count; i++)
        {
            if (_cameras[i] == null) continue;
            _cameras[i].targetTexture = null;
            _cameras[i].rect = new Rect(0f, 0f, 1f, 1f);
        }
        DropCopies();
        DropPicture();
    }

    // 16:9 인 게임 화면이 창 안의 칸에 꼭 맞는 자리. 잘라 내는 위쪽은 칸의 위로 나간다
    private RectInt FrameFor(Rect client)
    {
        float shown = 1f - _hiddenTop;
        float width = Mathf.Min(client.width, client.height * Aspect / shown);
        float height = width / Aspect;

        int w = Mathf.Clamp(Mathf.RoundToInt(width), 1, Picture.width);
        int h = Mathf.Clamp(Mathf.RoundToInt(height), 1, Picture.height);
        int x = Mathf.RoundToInt(client.center.x - width * 0.5f);
        int y = Mathf.RoundToInt(client.yMin + (client.height - height * shown) * 0.5f);
        // 화면 밖으로 나간 자리에는 그릴 수 없다 (Unity 가 잘라서 그림이 찌그러진다)
        x = Mathf.Clamp(x, 0, Picture.width - w);
        y = Mathf.Clamp(y, 0, Picture.height - h);
        return new RectInt(x, y, w, h);
    }

    #region 그림
    private bool MakePicture()
    {
        int width = Mathf.Max(1, Screen.width), height = Mathf.Max(1, Screen.height);
        if (Picture != null && Picture.width == width && Picture.height == height) return false;

        RenderTexture old = Picture;
        // 밝기를 1 에서 자르지 않는다. 번지는 빛은 창을 그리는 바탕화면의 카메라가 이 그림을 보고 만든다
        Picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGBHalf);
        Picture.name = "MENGUE.exe";
        Picture.Create();

        for (int i = 0; i < _cameras.Count; i++) if (_cameras[i] != null) _cameras[i].targetTexture = Picture;
        Free(old);
        return true;
    }

    private void DropPicture()
    {
        RenderTexture old = Picture;
        Picture = null;
        _frame = default;
        Free(old);
    }

    private static void Free(RenderTexture texture)
    {
        if (texture == null) return;
        texture.Release();
        Object.Destroy(texture);
    }
    #endregion

    #region 후처리
    // 창 안에서는 모니터의 효과(번지는 빛, 가장자리의 어둠, 화면의 굴곡과 색 번짐)를 바탕화면의 카메라가 화면 전체에 한 번 건다.
    // 게임에도 걸면 두 번 걸리므로 그동안만 끈다. 에셋이 아니라 이 씬의 복사본을 고친다
    private void ShareEffects()
    {
        if (_copies.Count > 0) return;
        for (int i = 0; i < _volumes.Count; i++)
        {
            if (_volumes[i] == null || _volumes[i].sharedProfile == null) continue;
            VolumeProfile copy = _volumes[i].profile;
            _copies.Add(copy);
            for (int k = 0; k < copy.components.Count; k++)
            {
                VolumeComponent effect = copy.components[k];
                if (effect is MengueBloom || effect is MengueVignette || effect is LensDistortion || effect is ChromaticAberration) effect.active = false;
            }
        }
    }

    private void DropCopies()
    {
        for (int i = 0; i < _volumes.Count; i++) if (_volumes[i] != null) _volumes[i].profile = null;      // 에셋으로 돌아간다
        for (int i = 0; i < _copies.Count; i++) DestroyProfile(_copies[i]);
        _copies.Clear();
    }

    /// <summary>실행 중에 만든 후처리 값의 복사본을 지운다.</summary>
    public static void DestroyProfile(VolumeProfile copy)
    {
        if (copy == null) return;
        for (int i = 0; i < copy.components.Count; i++) Object.Destroy(copy.components[i]);
        Object.Destroy(copy);
    }
    #endregion
}
