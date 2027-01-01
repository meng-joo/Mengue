using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 픽셀 이펙트. 조잡한 옛날 게임처럼 보이게 하는 규칙 네 가지를 지킨다.
///   1. 그림은 굵은 픽셀 (흐리게 늘리지 않는다)
///   2. 서서히 사라지지 않는다 (있다가 없어진다)
///   3. 크기는 계단처럼 뚝뚝 바뀐다
///   4. 움직이는 그림은 1초에 12장
///
/// 세 가지로 이루어진다.
///   - 클립(Play): 프레임 여러 장이 이어지는 그림. Assets/Resources/PixelFx 의 띠(한 줄에 프레임이 늘어선 그림)를 읽는다.
///     밝기 3단계의 단색이고, 색은 부를 때 입힌다. 출처와 라이선스는 그 폴더의 NOTICE.txt
///   - 아이콘(Icon): 무슨 일이 일어났는지 알려 주는 작은 그림 (PixelArt). 화면에서 늘 같은 크기로 톡 튀어나온다
///   - 조각(Chips 등): 네모난 픽셀 몇 개
/// 전투에 쓰는 묶음(타격, 회복, 패링...)은 BattleFx 에 있다.
/// </summary>
public static class Fx
{
    public enum Shape { Dot, Ring, Star, Square, Frame, Slash, Plus }

    /// <summary>프레임이 이어지는 그림. 순서는 ClipFiles 와 같다.</summary>
    public enum Clip { Slash, Cross, Claw, Thrust, Spark, Parry, Guard, Poof, Pickup, Land, Burst, Sparkle, Bolt, Dust }

    /// <summary>이펙트의 화소 하나가 월드에서 차지하는 크기 (배율 1일 때). 클립·아이콘·조각이 같은 굵기로 보이게 한다.</summary>
    public const float Pixel = 0.075f;

    private const float ClipFps = 12f;
    private const int ShapeCount = 7;

    private static readonly string[] ClipFiles =
    {
        "slash", "cross", "claw", "thrust", "spark", "parry", "guard", "poof", "pickup", "land", "burst", "sparkle", "bolt", "dust",
    };

    private static Texture2D[] _textures;
    private static Sprite[] _sprites;
    private static Material[] _additive;
    private static Material[] _blended;
    private static Texture2D _chipTexture;
    private static Material _chipMaterial;
    private static TMP_FontAsset _font;

    private static Texture2D[] _clipTextures;
    private static int[] _clipCells;            // 한 프레임의 한 변 (화소)
    private static int[] _clipFrames;
    private static bool[] _clipMissing;

    private static Transform _root;
    private static ParticleSystem[] _clipSystems;                   // [클립 x 2 + (바닥에 눕힘 ? 1 : 0)]
    private static Dictionary<Texture, ParticleSystem> _iconSystems;
    private static ParticleSystem _chips;       // 튀는 네모 조각
    private static ParticleSystem _floaters;    // 천천히 떠오르는 네모 조각
    private static ParticleSystem _stars;       // 픽셀 별
    private static ParticleSystem _rings;       // 카메라를 보는 고리
    private static ParticleSystem _groundRings; // 바닥에 누운 고리
    private static ParticleSystem _flashes;     // 한순간 번쩍이는 원
    private static ParticleSystem _slashes;     // 베는 자국
    private static ParticleSystem _pluses;      // 떠오르는 십자
    private static ParticleSystem _bolts;       // 한 곳에서 다른 곳으로 날아가는 조각

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _textures = null;
        _sprites = null;
        _additive = null;
        _blended = null;
        _chipTexture = null;
        _chipMaterial = null;
        _font = null;
        _clipTextures = null;
        _root = null;
        _clipSystems = null;
        _iconSystems = null;
    }

    #region 그림, 재질, 글꼴
    public static Texture2D Texture(Shape shape)
    {
        EnsureAssets();
        return _textures[(int)shape];
    }

    /// <summary>UI(Image)에 쓸 수 있는 스프라이트.</summary>
    public static Sprite Sprite(Shape shape)
    {
        EnsureAssets();
        int i = (int)shape;
        if (_sprites[i] == null)
        {
            int size = _textures[i].width;
            _sprites[i] = UnityEngine.Sprite.Create(_textures[i], new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
        }
        return _sprites[i];
    }

    /// <summary>빛을 더하는 재질 (바닥 칸의 빛). 여러 곳이 함께 쓰므로 값을 바꾸지 말 것. 색은 정점 색이나 MaterialPropertyBlock 으로.</summary>
    public static Material Additive(Shape shape)
    {
        EnsureAssets();
        return _additive[(int)shape];
    }

    /// <summary>그림 그대로 덮어 그리는 재질 (픽셀 이펙트, 바닥 표시).</summary>
    public static Material Blended(Shape shape)
    {
        EnsureAssets();
        return _blended[(int)shape];
    }

    /// <summary>그림 하나를 덮어 그리는 재질을 새로 만든다 (바닥에 놓는 아이콘, 클립).</summary>
    public static Material NewBlended(Texture2D texture, string name)
    {
        Shader blended = Shader.Find("Mengue/Particles/Alpha Blended");
        if (blended == null) blended = Shader.Find("Sprites/Default");
        return NewMaterial(blended, texture, name);
    }

    /// <summary>게임 글꼴. 씬에 있는 글자에서 찾아 쓴다.</summary>
    public static TMP_FontAsset Font
    {
        get
        {
            if (_font == null) _font = PauseMenu.FindFont();
            return _font;
        }
    }

    private static void EnsureAssets()
    {
        if (_textures != null && _textures[0] != null && _additive[0] != null && _chipMaterial != null) return;

        _textures = new Texture2D[ShapeCount];
        _sprites = new Sprite[ShapeCount];
        _additive = new Material[ShapeCount];
        _blended = new Material[ShapeCount];

        Shader additive = Shader.Find("Mengue/Particles/Additive");
        Shader blended = Shader.Find("Mengue/Particles/Alpha Blended");
        if (additive == null) additive = Shader.Find("Sprites/Default");
        if (blended == null) blended = Shader.Find("Sprites/Default");

        for (int i = 0; i < ShapeCount; i++)
        {
            _textures[i] = Draw((Shape)i);
            _additive[i] = NewMaterial(additive, _textures[i], "Fx_" + (Shape)i + "_Add");
            _blended[i] = NewMaterial(blended, _textures[i], "Fx_" + (Shape)i + "_Blend");
        }

        // 네모 조각: 흰 화소 하나
        _chipTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _chipTexture.name = "Fx_Chip";
        _chipTexture.hideFlags = HideFlags.DontSave;
        _chipTexture.filterMode = FilterMode.Point;
        _chipTexture.SetPixel(0, 0, Color.white);
        _chipTexture.Apply(false, true);
        _chipMaterial = NewMaterial(blended, _chipTexture, "Fx_Chip");
    }

    private static Material NewMaterial(Shader shader, Texture2D texture, string name)
    {
        Material material = new Material(shader);
        material.name = name;
        material.hideFlags = HideFlags.DontSave;
        material.mainTexture = texture;
        // 옛 파티클 셰이더는 (정점 색 x 틴트 x 그림 x 2)를 낸다. 틴트를 0.5 로 두면 정점 색이 그대로 나온다
        if (material.HasProperty("_TintColor")) material.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        // 바닥에 붙는 이펙트가 깊이 차이 때문에 사라지지 않게 소프트 파티클은 끈다
        material.DisableKeyword("_SOFTPARTICLES_ON");
        if (material.HasProperty("_SoftParticles")) material.SetFloat("_SoftParticles", 0f);
        return material;
    }

    // 바닥 칸 표시(네모, 테두리)는 부드러운 빛 그대로 두고, 나머지는 굵은 픽셀로 그린다
    private static bool IsSmooth(Shape shape)
    {
        return shape == Shape.Square || shape == Shape.Frame;
    }

    private static int Resolution(Shape shape)
    {
        switch (shape)
        {
            case Shape.Dot: return 20;
            case Shape.Ring: return 40;
            case Shape.Star: return 7;
            case Shape.Slash: return 24;
            case Shape.Plus: return 7;
        }
        return 64;
    }

    private static Texture2D Draw(Shape shape)
    {
        int size = Resolution(shape);
        bool smooth = IsSmooth(shape);

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Fx_" + shape;
        texture.hideFlags = HideFlags.DontSave;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;

        Color32[] pixels = new Color32[size * size];
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                // 가운데가 (0, 0), 가장자리가 ±1
                float x = (px + 0.5f) / size * 2f - 1f;
                float y = (py + 0.5f) / size * 2f - 1f;
                byte alpha = smooth
                    ? (byte)Mathf.RoundToInt(Mathf.Clamp01(Alpha(shape, x, y)) * 255f)
                    : (byte)(Solid(shape, x, y, px, py) ? 255 : 0);
                pixels[py * size + px] = alpha == 0 && !smooth ? new Color32(0, 0, 0, 0) : new Color32(255, 255, 255, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    // 부드러운 모양 (바닥 칸)
    private static float Alpha(Shape shape, float x, float y)
    {
        float box = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
        if (shape == Shape.Square)
        {
            // 가장자리가 더 밝은 네모
            float edge = Mathf.Clamp01((0.96f - box) / 0.08f);
            return edge * Mathf.Lerp(0.38f, 1f, box * box);
        }
        return Mathf.Clamp01(1f - Mathf.Abs(box - 0.84f) / 0.09f);
    }

    // 픽셀 모양: 그 화소를 칠할지 말지
    private static bool Solid(Shape shape, float x, float y, int px, int py)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float ax = Mathf.Abs(x);
        float ay = Mathf.Abs(y);

        switch (shape)
        {
            case Shape.Dot:
                // 한 칸 걸러 한 칸만 칠한 원 (옛날 게임의 반투명). 패링의 가운데 빛과 번쩍임에 쓴다
                return r <= 0.94f && ((px + py) & 1) == 0;
            case Shape.Ring:
                return Mathf.Abs(r - 0.82f) <= 0.1f;
            case Shape.Star:
                // 가운데 마름모 + 가로세로로 뻗은 한 줄
                return ax + ay <= 0.6f || (Mathf.Min(ax, ay) < 0.12f && Mathf.Max(ax, ay) <= 1f);
            case Shape.Slash:
            {
                // 큰 원에서 오른쪽으로 밀린 원을 뺀 초승달
                float dx = x - 0.3f;
                return r <= 0.95f && Mathf.Sqrt(dx * dx + y * y) >= 0.88f && ay <= 0.86f;
            }
            case Shape.Plus:
                return Mathf.Min(ax, ay) < 0.3f && Mathf.Max(ax, ay) <= 1f;
        }
        return false;
    }
    #endregion

    #region 파티클 만들기
    private static void EnsureSystems()
    {
        if (_root != null) return;

        EnsureAssets();
        _root = new GameObject("__Fx").transform;
        _clipSystems = new ParticleSystem[ClipFiles.Length * 2];
        _iconSystems = new Dictionary<Texture, ParticleSystem>();

        // 크기가 계단처럼 바뀐다: 조각은 작아지다 사라지고, 고리는 세 번에 걸쳐 커진다
        AnimationCurve shrink = Steps(1f, 1f, 1f, 0.5f);
        AnimationCurve grow = Steps(0.4f, 0.7f, 1f);
        AnimationCurve hold = Steps(1f);

        _chips = NewSystem("Chips", _chipMaterial, ParticleSystemRenderMode.Billboard, 1.6f, 0.1f, shrink);
        _floaters = NewSystem("Floaters", _chipMaterial, ParticleSystemRenderMode.Billboard, -0.12f, 0.06f, shrink);
        _stars = NewSystem("Stars", Blended(Shape.Star), ParticleSystemRenderMode.Billboard, 0f, 0.08f, shrink);
        _rings = NewSystem("Rings", Blended(Shape.Ring), ParticleSystemRenderMode.Billboard, 0f, 0f, grow);
        _groundRings = NewSystem("GroundRings", Blended(Shape.Ring), ParticleSystemRenderMode.HorizontalBillboard, 0f, 0f, grow);
        _flashes = NewSystem("Flashes", Additive(Shape.Dot), ParticleSystemRenderMode.Billboard, 0f, 0f, hold);
        _slashes = NewSystem("Slashes", Blended(Shape.Slash), ParticleSystemRenderMode.Billboard, 0f, 0f, hold);
        _pluses = NewSystem("Pluses", Blended(Shape.Plus), ParticleSystemRenderMode.Billboard, -0.25f, 0.03f, shrink);
        _bolts = NewSystem("Bolts", _chipMaterial, ParticleSystemRenderMode.Billboard, 0f, 0f, hold);
    }

    // 같은 길이의 계단. 값이 바뀌는 순간만 아주 짧게 이어 붙인다
    private static AnimationCurve Steps(params float[] values)
    {
        const float Edge = 0.004f;
        List<Keyframe> keys = new List<Keyframe>();
        for (int i = 0; i < values.Length; i++)
        {
            float start = (float)i / values.Length;
            float end = (float)(i + 1) / values.Length;
            keys.Add(new Keyframe(start, values[i], 0f, 0f));
            keys.Add(new Keyframe(i == values.Length - 1 ? 1f : end - Edge, values[i], 0f, 0f));
        }
        return new AnimationCurve(keys.ToArray());
    }

    private static ParticleSystem NewSystem(string name, Material material, ParticleSystemRenderMode mode, float gravity, float dampen, AnimationCurve size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(_root, false);

        ParticleSystem system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 5f;
        main.startLifetime = 0.5f;
        main.startSpeed = 0f;
        main.startSize = 0.2f;
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;

        // 저절로 나오는 것은 없다. 전부 Emit 으로 넣는다
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = false;

        // 서서히 사라지지 않는다 (색은 처음 그대로). 크기만 계단처럼 바뀐다
        if (size != null)
        {
            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = system.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, size);
        }

        if (dampen > 0f)
        {
            // 처음에 세게 튀었다가 금방 느려진다
            ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0f;
            limit.dampen = dampen;
        }

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = mode;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        system.Play(true);
        return system;
    }

    private static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, Color color, float size, float life, float rotation)
    {
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
        emit.position = position;
        emit.velocity = velocity;
        emit.startColor = color;
        emit.startSize = size;
        emit.startLifetime = life;
        emit.rotation = rotation;
        system.Emit(emit, 1);
    }

    // direction 쪽으로 spread 도 안에서 퍼지는 방향. direction 이 0이면 모든 방향
    private static Vector3 Scatter(Vector3 direction, float spread)
    {
        if (direction == Vector3.zero) return Random.onUnitSphere;
        return Quaternion.AngleAxis(Random.Range(0f, spread), Random.onUnitSphere) * direction.normalized;
    }

    // 크기를 화소 굵기의 배수로 맞춘다 (어중간한 크기의 네모가 섞이지 않게)
    private static float Snap(float size)
    {
        return Mathf.Max(1f, Mathf.Round(size / Pixel)) * Pixel;
    }

    // 한 변이 texels 화소인 그림의 크기: 그림의 화소 하나가 Pixel 의 배수가 되게 한다
    private static float Texels(int texels, float size)
    {
        return texels * Pixel * Mathf.Max(1f, Mathf.Round(size / (texels * Pixel)));
    }
    #endregion

    #region 클립
    /// <summary>
    /// 프레임이 이어지는 그림을 한 번 튼다. scale 1이면 그림의 화소 하나가 Pixel 만큼이다.
    /// angle 은 화면에서 돌리는 각도(시계 방향), ground 가 true 면 바닥에 눕힌다.
    /// </summary>
    public static void Play(Clip clip, Vector3 position, Color color, float scale = 1f, float angle = 0f, bool ground = false)
    {
        ParticleSystem system = ClipSystem(clip, ground);
        if (system == null) return;

        int i = (int)clip;
        Emit(system, position, Vector3.zero, color, _clipCells[i] * Pixel * scale, _clipFrames[i] / ClipFps, angle);
    }

    /// <summary>화면에서 from 이 to 를 바라보는 각도. 방향이 있는 클립(Thrust)을 돌릴 때 쓴다.</summary>
    public static float ScreenAngle(Vector3 from, Vector3 to)
    {
        Camera view = FloatingText.ViewCamera;
        if (view == null) return 0f;

        Vector3 a = view.WorldToScreenPoint(from);
        Vector3 b = view.WorldToScreenPoint(to);
        return -Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
    }

    private static ParticleSystem ClipSystem(Clip clip, bool ground)
    {
        EnsureSystems();

        int i = (int)clip;
        int slot = i * 2 + (ground ? 1 : 0);
        if (_clipSystems[slot] != null) return _clipSystems[slot];
        if (!LoadClip(i)) return null;

        ParticleSystem system = NewSystem("Clip_" + ClipFiles[i] + (ground ? "_Ground" : ""), NewBlended(_clipTextures[i], "Fx_Clip_" + ClipFiles[i]),
            ground ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard, 0f, 0f, null);

        // 살아 있는 동안 프레임을 처음부터 끝까지 한 번 넘긴다
        ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Grid;
        sheet.numTilesX = _clipFrames[i];
        sheet.numTilesY = 1;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        sheet.startFrame = 0f;
        sheet.cycleCount = 1;

        // 방향이 없는 그림은 절반을 좌우로 뒤집어서 매번 똑같아 보이지 않게 한다
        if (clip == Clip.Slash || clip == Clip.Claw || clip == Clip.Cross || clip == Clip.Poof || clip == Clip.Land)
        {
            system.GetComponent<ParticleSystemRenderer>().flip = new Vector3(0.5f, 0f, 0f);
        }

        _clipSystems[slot] = system;
        return system;
    }

    private static bool LoadClip(int i)
    {
        if (_clipTextures == null)
        {
            _clipTextures = new Texture2D[ClipFiles.Length];
            _clipCells = new int[ClipFiles.Length];
            _clipFrames = new int[ClipFiles.Length];
            _clipMissing = new bool[ClipFiles.Length];
        }
        if (_clipTextures[i] != null) return true;
        if (_clipMissing[i]) return false;

        Texture2D texture = Resources.Load<Texture2D>("PixelFx/" + ClipFiles[i]);
        if (texture == null || texture.height <= 0 || texture.width % texture.height != 0)
        {
            // 띠는 정사각형 칸이 가로로 늘어선 그림이어야 한다 (들여올 때 크기가 바뀌면 여기서 걸린다)
            _clipMissing[i] = true;
            Debug.LogWarning("픽셀 이펙트 그림이 없거나 크기가 맞지 않습니다: Resources/PixelFx/" + ClipFiles[i]);
            return false;
        }

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        _clipTextures[i] = texture;
        _clipCells[i] = texture.height;
        _clipFrames[i] = texture.width / texture.height;
        return true;
    }
    #endregion

    #region 아이콘
    /// <summary>
    /// 작은 그림(PixelArt)이 그 자리에서 톡 튀어나와 잠깐 떠 있다가 사라진다.
    /// 어느 카메라에서 보든 화면에서 같은 크기다 (scale 1이면 그림의 화소 하나가 필드에서 Pixel 만큼).
    /// </summary>
    public static void Icon(Sprite sprite, Vector3 position, float scale = 1f, float life = 0.7f)
    {
        if (sprite == null) return;
        EnsureSystems();

        Texture2D texture = sprite.texture;
        if (!_iconSystems.TryGetValue(texture, out ParticleSystem system) || system == null)
        {
            // 튀어나올 때 잠깐 크고, 끝나기 직전에 작아진다
            system = NewSystem("Icon_" + _iconSystems.Count, NewBlended(texture, "Fx_Icon"), ParticleSystemRenderMode.Billboard, 0f, 0.12f,
                Steps(1.35f, 1f, 1f, 1f, 1f, 1f, 1f, 0.6f));
            ParticleSystem.MainModule main = system.main;
            main.startSize3D = true;
            _iconSystems[texture] = system;
        }

        float unit = Pixel * scale * FloatingText.ViewScale(FloatingText.ViewCamera, position);

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
        emit.position = position;
        emit.velocity = Vector3.up * (1.6f * unit / Pixel);
        emit.startColor = Color.white;
        emit.startSize3D = new Vector3(texture.width * unit, texture.height * unit, 1f);
        emit.startLifetime = life;
        system.Emit(emit, 1);
    }
    #endregion

    #region 조각
    /// <summary>네모 조각이 튄다. direction 을 주면 그 방향을 중심으로 spread 도 안에서 튄다.</summary>
    public static void Chips(Vector3 position, Color color, int count, float speed, float size = 0.15f, float life = 0.4f, Vector3 direction = default, float spread = 60f)
    {
        EnsureSystems();
        color.a = 1f;
        for (int i = 0; i < count; i++)
        {
            Vector3 velocity = Scatter(direction, spread) * speed * Random.Range(0.45f, 1f);
            Emit(_chips, position, velocity, color, Snap(size * Random.Range(0.6f, 1.1f)), life * Random.Range(0.6f, 1f), 0f);
        }
    }

    /// <summary>네모 조각이 천천히 떠오른다 (독, 연기).</summary>
    public static void Floaters(Vector3 position, Color color, int count, float radius, float size = 0.15f, float life = 0.8f)
    {
        EnsureSystems();
        color.a = 1f;
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-radius, radius), Random.Range(-0.2f, 0.3f), Random.Range(-radius, radius));
            Emit(_floaters, position + offset, Vector3.up * Random.Range(0.3f, 0.8f), color, Snap(size * Random.Range(0.6f, 1.1f)), life * Random.Range(0.7f, 1f), 0f);
        }
    }

    /// <summary>불똥 대신 네모 조각이 튄다.</summary>
    public static void Sparks(Vector3 position, Color color, int count, float speed, float size = 0.14f, float life = 0.4f, Vector3 direction = default, float spread = 60f)
    {
        Chips(position, color, count, speed, size, life, direction, spread);
    }

    /// <summary>빛 알갱이 대신 네모 조각이 흩어진다.</summary>
    public static void Dots(Vector3 position, Color color, int count, float speed, float size = 0.2f, float life = 0.5f, Vector3 direction = default, float spread = 60f)
    {
        Chips(position, color, count, speed, size * 0.8f, life, direction, spread);
    }

    /// <summary>픽셀 별이 흩어진다.</summary>
    public static void Stars(Vector3 position, Color color, int count, float speed, float size = 0.3f, float life = 0.5f, float radius = 0f)
    {
        EnsureSystems();
        color.a = 1f;
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = radius > 0f ? Random.insideUnitSphere * radius : Vector3.zero;
            Emit(_stars, position + offset, Random.onUnitSphere * speed * Random.Range(0.2f, 1f), color, Texels(7, size), life * Random.Range(0.6f, 1f), 0f);
        }
    }

    /// <summary>고리가 세 번에 걸쳐 커진다. ground 가 true 면 바닥에 눕는다.</summary>
    public static void Ring(Vector3 position, Color color, float size, float life = 0.35f, bool ground = false)
    {
        EnsureSystems();
        color.a = 1f;
        Emit(ground ? _groundRings : _rings, position, Vector3.zero, color, size, life, 0f);
    }

    /// <summary>한순간 번쩍인다.</summary>
    public static void Flash(Vector3 position, Color color, float size, float life = 0.12f)
    {
        EnsureSystems();
        Emit(_flashes, position, Vector3.zero, color, size, Mathf.Min(life, 0.09f), 0f);
    }

    /// <summary>베는 자국 한 장. angle 은 화면에서 돌리는 각도. (프레임이 있는 쪽은 Play(Clip.Slash))</summary>
    public static void Slash(Vector3 position, Color color, float size, float angle, float life = 0.18f)
    {
        EnsureSystems();
        color.a = 1f;
        Emit(_slashes, position, Vector3.zero, color, size, life, angle);
    }

    /// <summary>네모 조각이 줄지어 from 에서 to 로 time 초 만에 날아간다.</summary>
    public static void Bolt(Vector3 from, Vector3 to, Color color, int count, float time, float size = 0.22f, float scatter = 0.25f)
    {
        EnsureSystems();
        if (time <= 0f) return;

        color.a = 1f;
        for (int i = 0; i < count; i++)
        {
            // 뒤따르는 조각은 조금 늦게 닿는다 (점선처럼 보인다)
            Vector3 start = from + Random.insideUnitSphere * scatter;
            float life = time * (1f + 0.12f * i);
            Emit(_bolts, start, (to - start) / life, color, Snap(size * (i == 0 ? 1f : 0.7f)), life, 0f);
        }
    }

    /// <summary>회복 십자가 떠오른다.</summary>
    public static void Pluses(Vector3 position, Color color, int count, float radius, float size = 0.28f, float life = 0.9f)
    {
        EnsureSystems();
        color.a = 1f;
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-radius, radius), Random.Range(-0.2f, 0.4f), Random.Range(-radius, radius));
            Emit(_pluses, position + offset, Vector3.up * Random.Range(0.4f, 1.1f), color, Texels(7, size), life * Random.Range(0.7f, 1f), 0f);
        }
    }

    /// <summary>먼지 조각이 옆으로 퍼진다.</summary>
    public static void Dust(Vector3 position, Color color, int count, float speed, float size = 0.35f, float life = 0.45f)
    {
        EnsureSystems();
        // 반투명 대신 어두운 색으로 (서서히 사라지는 것이 없다)
        float shade = Mathf.Lerp(0.45f, 1f, color.a);
        color = new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
        for (int i = 0; i < count; i++)
        {
            Vector2 circle = Random.insideUnitCircle.normalized;
            Vector3 velocity = new Vector3(circle.x, Random.Range(0.05f, 0.3f), circle.y) * speed * Random.Range(0.4f, 1f);
            Emit(_floaters, position, velocity, color, Snap(size * 0.4f * Random.Range(0.6f, 1.1f)), life * Random.Range(0.7f, 1f), 0f);
        }
    }
    #endregion
}
