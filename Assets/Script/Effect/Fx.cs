using TMPro;
using UnityEngine;

/// <summary>
/// 코드로만 만드는 이펙트. 그림(점, 고리, 별, 네모, 초승달, 십자)도 재질도 파티클도 실행 중에 만들기 때문에
/// 에셋 파일이 없다. 모양은 전부 이 게임에서 직접 그린 것이라 저작권 걱정 없이 쓸 수 있다.
///
/// 쓰는 법: Fx.Sparks(위치, 색, 개수, 속도) 처럼 한 번 부르면 그 자리에 튀고 사라진다.
/// 파티클은 종류마다 하나씩 만들어 둔 것에 Emit 으로 끼워 넣으므로, 부를 때마다 오브젝트가 생기지 않는다.
/// 전투에 쓰는 묶음(타격, 회복, 패링...)은 BattleFx 에 있다.
/// </summary>
public static class Fx
{
    public enum Shape { Dot, Ring, Star, Square, Frame, Slash, Plus }

    private const int TextureSize = 64;
    private const int ShapeCount = 7;

    private static Texture2D[] _textures;
    private static Sprite[] _sprites;
    private static Material[] _additive;
    private static Material[] _blended;
    private static TMP_FontAsset _font;

    private static Transform _root;
    private static ParticleSystem _sparks;      // 속도 방향으로 늘어나는 불똥
    private static ParticleSystem _dots;        // 둥근 빛 알갱이
    private static ParticleSystem _stars;       // 반짝이는 별
    private static ParticleSystem _rings;       // 카메라를 보는 고리 (퍼지는 충격파)
    private static ParticleSystem _groundRings; // 바닥에 누운 고리
    private static ParticleSystem _flashes;     // 순간 번쩍임
    private static ParticleSystem _slashes;     // 베는 자국
    private static ParticleSystem _pluses;      // 회복 십자
    private static ParticleSystem _dust;        // 먼지 (더하지 않고 섞는다)
    private static ParticleSystem _bolts;       // 한 곳에서 다른 곳으로 날아가는 빛줄기

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _textures = null;
        _sprites = null;
        _additive = null;
        _blended = null;
        _font = null;
        _root = null;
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
            _sprites[i] = UnityEngine.Sprite.Create(_textures[i], new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        return _sprites[i];
    }

    /// <summary>빛을 더하는 재질 (밝은 이펙트). 여러 곳이 함께 쓰므로 값을 바꾸지 말 것. 색은 정점 색이나 MaterialPropertyBlock 으로.</summary>
    public static Material Additive(Shape shape)
    {
        EnsureAssets();
        return _additive[(int)shape];
    }

    /// <summary>반투명으로 섞는 재질 (먼지, 바닥 표시).</summary>
    public static Material Blended(Shape shape)
    {
        EnsureAssets();
        return _blended[(int)shape];
    }

    /// <summary>그림 하나를 반투명으로 그리는 재질을 새로 만든다 (바닥에 놓는 아이콘).</summary>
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
        if (_textures != null && _textures[0] != null && _additive[0] != null) return;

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

    private static Texture2D Draw(Shape shape)
    {
        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.name = "Fx_" + shape;
        texture.hideFlags = HideFlags.DontSave;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[TextureSize * TextureSize];
        for (int py = 0; py < TextureSize; py++)
        {
            for (int px = 0; px < TextureSize; px++)
            {
                // 가운데가 (0, 0), 가장자리가 ±1
                float x = (px + 0.5f) / TextureSize * 2f - 1f;
                float y = (py + 0.5f) / TextureSize * 2f - 1f;
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(Alpha(shape, x, y)) * 255f);
                pixels[py * TextureSize + px] = new Color32(255, 255, 255, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static float Alpha(Shape shape, float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float ax = Mathf.Abs(x);
        float ay = Mathf.Abs(y);
        float box = Mathf.Max(ax, ay);

        switch (shape)
        {
            case Shape.Dot:
            {
                float a = Mathf.Clamp01(1f - r);
                return a * a;
            }
            case Shape.Ring:
                return Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) / 0.13f) * Mathf.Clamp01((1f - r) / 0.06f);
            case Shape.Star:
            {
                // 가로세로로 뾰족한 네 갈래 별 + 가운데 빛
                float arms = Mathf.Clamp01(1f - 26f * ax * ay - 0.9f * r);
                float core = Mathf.Clamp01(1f - r * 2.6f);
                return Mathf.Max(arms, core * core) * Mathf.Clamp01((1f - box) / 0.1f);
            }
            case Shape.Square:
            {
                // 가장자리가 더 밝은 네모 (바닥 칸 표시)
                float edge = Mathf.Clamp01((0.96f - box) / 0.08f);
                return edge * Mathf.Lerp(0.38f, 1f, box * box);
            }
            case Shape.Frame:
                return Mathf.Clamp01(1f - Mathf.Abs(box - 0.84f) / 0.09f);
            case Shape.Slash:
            {
                // 큰 원에서 오른쪽으로 밀린 원을 뺀 초승달. 양 끝으로 갈수록 가늘고 흐려진다
                float outer = Mathf.Clamp01((0.95f - r) / 0.05f);
                float dx = x - 0.3f;
                float inner = Mathf.Clamp01((Mathf.Sqrt(dx * dx + y * y) - 0.82f) / 0.12f);
                return outer * inner * Mathf.Clamp01(1.15f - ay * 1.1f);
            }
            case Shape.Plus:
            {
                float bar = Mathf.Min(ax, ay);
                return Mathf.Clamp01((0.24f - bar) / 0.06f) * Mathf.Clamp01((0.82f - box) / 0.06f);
            }
        }
        return 0f;
    }
    #endregion

    #region 파티클 만들기
    private static void EnsureSystems()
    {
        if (_root != null) return;

        EnsureAssets();
        _root = new GameObject("__Fx").transform;

        _sparks = NewSystem("Sparks", Additive(Shape.Dot), ParticleSystemRenderMode.Stretch, 1.6f, 0.1f, true);
        _dots = NewSystem("Dots", Additive(Shape.Dot), ParticleSystemRenderMode.Billboard, 0f, 0.08f, true);
        _stars = NewSystem("Stars", Additive(Shape.Star), ParticleSystemRenderMode.Billboard, 0f, 0.06f, true);
        _rings = NewSystem("Rings", Additive(Shape.Ring), ParticleSystemRenderMode.Billboard, 0f, 0f, false);
        _groundRings = NewSystem("GroundRings", Additive(Shape.Ring), ParticleSystemRenderMode.HorizontalBillboard, 0f, 0f, false);
        _flashes = NewSystem("Flashes", Additive(Shape.Dot), ParticleSystemRenderMode.Billboard, 0f, 0f, true);
        _slashes = NewSystem("Slashes", Additive(Shape.Slash), ParticleSystemRenderMode.Billboard, 0f, 0f, false);
        _pluses = NewSystem("Pluses", Additive(Shape.Plus), ParticleSystemRenderMode.Billboard, -0.25f, 0.03f, true);
        _dust = NewSystem("Dust", Blended(Shape.Dot), ParticleSystemRenderMode.Billboard, -0.05f, 0.1f, false);
        _bolts = NewSystem("Bolts", Additive(Shape.Dot), ParticleSystemRenderMode.Stretch, 0f, 0f, true);
    }

    /// <param name="shrink">true: 사라지면서 작아진다. false: 사라지면서 커진다 (고리, 먼지, 베는 자국)</param>
    private static ParticleSystem NewSystem(string name, Material material, ParticleSystemRenderMode mode, float gravity, float dampen, bool shrink)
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
        main.maxParticles = 800;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;

        // 저절로 나오는 것은 없다. 전부 Emit 으로 넣는다
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = false;

        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(shrink ? 0.9f : 0.55f, 0.45f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve curve = shrink
            ? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 0.85f), new Keyframe(1f, 0f))
            : new AnimationCurve(new Keyframe(0f, 0.25f, 0f, 3.2f), new Keyframe(0.4f, 0.82f), new Keyframe(1f, 1f, 0.15f, 0f));
        size.size = new ParticleSystem.MinMaxCurve(1f, curve);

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
        if (mode == ParticleSystemRenderMode.Stretch)
        {
            renderer.velocityScale = 0.09f;
            renderer.lengthScale = 1.4f;
        }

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
    #endregion

    #region 이펙트 하나씩
    /// <summary>불똥이 튄다. direction 을 주면 그 방향을 중심으로 spread 도 안에서 튄다.</summary>
    public static void Sparks(Vector3 position, Color color, int count, float speed, float size = 0.14f, float life = 0.4f, Vector3 direction = default, float spread = 60f)
    {
        EnsureSystems();
        for (int i = 0; i < count; i++)
        {
            Vector3 velocity = Scatter(direction, spread) * speed * Random.Range(0.45f, 1f);
            Emit(_sparks, position, velocity, color, size * Random.Range(0.6f, 1f), life * Random.Range(0.6f, 1f), 0f);
        }
    }

    /// <summary>빛 알갱이가 흩어진다.</summary>
    public static void Dots(Vector3 position, Color color, int count, float speed, float size = 0.2f, float life = 0.5f, Vector3 direction = default, float spread = 60f)
    {
        EnsureSystems();
        for (int i = 0; i < count; i++)
        {
            Vector3 velocity = Scatter(direction, spread) * speed * Random.Range(0.3f, 1f);
            Emit(_dots, position, velocity, color, size * Random.Range(0.5f, 1f), life * Random.Range(0.6f, 1f), 0f);
        }
    }

    /// <summary>별이 반짝이며 흩어진다.</summary>
    public static void Stars(Vector3 position, Color color, int count, float speed, float size = 0.3f, float life = 0.5f, float radius = 0f)
    {
        EnsureSystems();
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = radius > 0f ? Random.insideUnitSphere * radius : Vector3.zero;
            Emit(_stars, position + offset, Random.onUnitSphere * speed * Random.Range(0.2f, 1f), color, size * Random.Range(0.5f, 1f), life * Random.Range(0.6f, 1f), Random.Range(0f, 90f));
        }
    }

    /// <summary>고리가 퍼진다. ground 가 true 면 바닥에 눕는다.</summary>
    public static void Ring(Vector3 position, Color color, float size, float life = 0.35f, bool ground = false)
    {
        EnsureSystems();
        Emit(ground ? _groundRings : _rings, position, Vector3.zero, color, size, life, 0f);
    }

    /// <summary>한순간 번쩍인다.</summary>
    public static void Flash(Vector3 position, Color color, float size, float life = 0.12f)
    {
        EnsureSystems();
        Emit(_flashes, position, Vector3.zero, color, size, life, 0f);
    }

    /// <summary>베는 자국. angle 은 화면에서 돌리는 각도.</summary>
    public static void Slash(Vector3 position, Color color, float size, float angle, float life = 0.18f)
    {
        EnsureSystems();
        Emit(_slashes, position, Vector3.zero, color, size, life, angle);
    }

    /// <summary>빛줄기가 from 에서 to 로 time 초 만에 날아간다.</summary>
    public static void Bolt(Vector3 from, Vector3 to, Color color, int count, float time, float size = 0.22f, float scatter = 0.25f)
    {
        EnsureSystems();
        if (time <= 0f) return;

        for (int i = 0; i < count; i++)
        {
            Vector3 start = from + Random.insideUnitSphere * scatter;
            float life = time * Random.Range(0.8f, 1f);
            Emit(_bolts, start, (to - start) / life, color, size * Random.Range(0.6f, 1f), life, 0f);
        }
    }

    /// <summary>회복 십자가 떠오른다.</summary>
    public static void Pluses(Vector3 position, Color color, int count, float radius, float size = 0.28f, float life = 0.9f)
    {
        EnsureSystems();
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-radius, radius), Random.Range(-0.2f, 0.4f), Random.Range(-radius, radius));
            Emit(_pluses, position + offset, Vector3.up * Random.Range(0.4f, 1.1f), color, size * Random.Range(0.6f, 1f), life * Random.Range(0.7f, 1f), 0f);
        }
    }

    /// <summary>먼지가 옆으로 퍼진다.</summary>
    public static void Dust(Vector3 position, Color color, int count, float speed, float size = 0.35f, float life = 0.45f)
    {
        EnsureSystems();
        for (int i = 0; i < count; i++)
        {
            Vector2 circle = Random.insideUnitCircle.normalized;
            Vector3 velocity = new Vector3(circle.x, Random.Range(0.05f, 0.3f), circle.y) * speed * Random.Range(0.4f, 1f);
            Emit(_dust, position, velocity, color, size * Random.Range(0.6f, 1f), life * Random.Range(0.7f, 1f), 0f);
        }
    }
    #endregion
}
