using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// MengueDepthOfField / MengueMotionBlur / MengueBloom / MengueVignette (Volume 효과)를 화면에 그리는 렌더러 기능.
// Built-in 시절의 Post Processing Stack v2 와 같은 식, 같은 순서로 계산한다.
//   0) URP 후처리 전: 피사계 심도 (거리에 따라 흐리게)
//   1) URP 후처리 전: 모션 블러 (카메라가 크게 움직인 프레임에 그 방향으로 번지게)
//   2) URP 후처리 전: 화면에서 밝은 부분을 뽑아 단계별로 줄였다가 다시 키워 "번진 빛" 그림을 만든다
//   3) URP 후처리(렌즈 왜곡·색수차 등) 뒤: 번진 빛을 더하고 → 비네트를 곱한다
// 렌더러 에셋(Assets/Settings/Mengue_URP_Renderer)의 Renderer Features 에 들어 있다.
public sealed class MenguePostFeature : ScriptableRendererFeature
{
    [SerializeField] private Shader _shader;

    private Material _material;
    private MaterialPropertyBlock _block;
    private DofPass _dofPass;
    private MotionBlurPass _motionBlurPass;
    private BloomPass _bloomPass;
    private FinalPass _finalPass;

    // Assets/Shader/MenguePost.shader 의 패스 순서
    private const int PassPrefilter = 0;
    private const int PassDownsample = 1;
    private const int PassUpsample = 2;
    private const int PassFinal = 3;
    private const int PassDofCoC = 4;
    private const int PassDofPrefilter = 5;
    private const int PassDofBokehSmall = 6;    // + MengueDepthOfField.KernelSize (6 ~ 9)
    private const int PassDofPostFilter = 10;
    private const int PassDofCombine = 11;
    private const int PassMbVelocity = 12;
    private const int PassMbTileMax1 = 13;
    private const int PassMbTileMax2 = 14;
    private const int PassMbTileMaxV = 15;
    private const int PassMbNeighborMax = 16;
    private const int PassMbReconstruction = 17;

    private const int MaxPyramid = 16;

    // 35mm 필름의 세로 길이 (PPv2 DepthOfField.cs 의 k_FilmHeight)
    private const float FilmHeight = 0.024f;

    // 모션 블러가 번지는 최대 길이: 화면 높이의 5% (PPv2 MotionBlur.cs 의 kMaxBlurRadius)
    private const float MaxBlurRadius = 5f;

    // 카메라마다 모션 블러를 마지막으로 그린 프레임 (IsFirstMotionBlurFrame)
    private readonly Dictionary<Camera, int> _motionBlurFrames = new Dictionary<Camera, int>();
    private readonly List<Camera> _deadCameras = new List<Camera>();

    private static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
    private static readonly int BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
    private static readonly int BloomTexId = Shader.PropertyToID("_MengueBloomTex");
    private static readonly int BloomThresholdId = Shader.PropertyToID("_MengueBloom_Threshold");
    private static readonly int BloomParamsId = Shader.PropertyToID("_MengueBloom_Params");
    private static readonly int BloomColorId = Shader.PropertyToID("_MengueBloom_Color");
    private static readonly int VignetteColorId = Shader.PropertyToID("_MengueVignette_Color");
    private static readonly int VignetteCenterId = Shader.PropertyToID("_MengueVignette_Center");
    private static readonly int VignetteSettingsId = Shader.PropertyToID("_MengueVignette_Settings");
    private static readonly int Distortion1Id = Shader.PropertyToID("_MengueDistortion_Params1");
    private static readonly int Distortion2Id = Shader.PropertyToID("_MengueDistortion_Params2");
    private static readonly int DofTexId = Shader.PropertyToID("_MengueDofTex");
    private static readonly int CoCTexId = Shader.PropertyToID("_MengueCoCTex");
    private static readonly int DofParamsId = Shader.PropertyToID("_MengueDof_Params");
    private static readonly int DofParams2Id = Shader.PropertyToID("_MengueDof_Params2");
    private static readonly int DofTexelSizeId = Shader.PropertyToID("_MengueDof_TexelSize");
    private static readonly int MbDepthTexId = Shader.PropertyToID("_MengueMbDepthTex");
    private static readonly int MbVelocityTexId = Shader.PropertyToID("_MengueMbVelocityTex");
    private static readonly int MbNeighborMaxTexId = Shader.PropertyToID("_MengueMbNeighborMaxTex");
    private static readonly int MbParamsId = Shader.PropertyToID("_MengueMb_Params");
    private static readonly int MbTileId = Shader.PropertyToID("_MengueMb_Tile");
    private static readonly int MbScreenSizeId = Shader.PropertyToID("_MengueMb_ScreenSize");
    private static readonly int MbNeighborTexelId = Shader.PropertyToID("_MengueMb_NeighborTexel");

    private static readonly string[] LevelNames = CreateLevelNames();

    private static string[] CreateLevelNames()
    {
        var names = new string[MaxPyramid];
        for (int i = 0; i < names.Length; i++) names[i] = "_MengueBloom" + i;
        return names;
    }

    public override void Create()
    {
        _block = new MaterialPropertyBlock();
        _dofPass = new DofPass();
        _dofPass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        _dofPass.ConfigureInput(ScriptableRenderPassInput.Depth);   // 깊이 그림이 필요하다
        _motionBlurPass = new MotionBlurPass();
        _motionBlurPass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        _motionBlurPass.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Motion);   // 깊이와 모션 벡터 그림이 필요하다
        _motionBlurFrames.Clear();
        _bloomPass = new BloomPass();
        _bloomPass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        _finalPass = new FinalPass();
        _finalPass.renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
        _finalPass.requiresIntermediateTexture = true;   // 화면에 바로 그리지 않고, 후처리가 끝난 그림을 받아서 다시 그린다
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        CameraType cameraType = renderingData.cameraData.cameraType;
        if (cameraType == CameraType.Preview || cameraType == CameraType.Reflection) return;
        if (!renderingData.cameraData.postProcessEnabled) return;

        VolumeStack stack = VolumeManager.instance.stack;
        MengueDepthOfField dof = stack.GetComponent<MengueDepthOfField>();
        MengueMotionBlur motionBlur = stack.GetComponent<MengueMotionBlur>();
        MengueBloom bloom = stack.GetComponent<MengueBloom>();
        MengueVignette vignette = stack.GetComponent<MengueVignette>();
        bool dofOn = dof != null && dof.IsActive() && cameraType != CameraType.SceneView;
        // PPv2 와 같이 플레이 중인 게임 화면에만 그린다
        bool motionBlurOn = motionBlur != null && motionBlur.IsActive() && cameraType == CameraType.Game && Application.isPlaying;
        bool bloomOn = bloom != null && bloom.IsActive();
        bool vignetteOn = vignette != null && vignette.IsActive();
        if (!dofOn && !motionBlurOn && !bloomOn && !vignetteOn) return;

        if (_material == null)
        {
            if (_shader == null) return;
            _material = CoreUtils.CreateEngineMaterial(_shader);
        }

        int screenWidth = renderingData.cameraData.cameraTargetDescriptor.width;
        int screenHeight = renderingData.cameraData.cameraTargetDescriptor.height;

        #region 피사계 심도 (PPv2 DepthOfField.cs 와 같은 값). 번진 빛보다 먼저 그린다
        if (dofOn && screenWidth >= 2 && screenHeight >= 2)
        {
            int kernel = (int)dof.kernelSize.value;

            float scaledFilmHeight = FilmHeight * (screenHeight / 1080f);
            float f = dof.focalLength.value / 1000f;
            float s1 = Mathf.Max(dof.focusDistance.value, f);
            float aspect = (float)screenWidth / (float)screenHeight;
            float coeff = f * f / (dof.aperture.value * (s1 - f) * scaledFilmHeight * 2f);

            // 흐림 반지름의 최댓값 (화면 높이가 1). 화소 수로는 Small 6, Medium 10, Large 14, Very Large 18
            float radiusInPixels = (float)kernel * 4f + 6f;
            float maxCoC = Mathf.Min(0.05f, radiusInPixels / screenHeight);

            int halfWidth = screenWidth / 2;
            int halfHeight = screenHeight / 2;
            _material.SetVector(DofParamsId, new Vector4(s1, coeff, maxCoC, 1f / maxCoC));
            _material.SetVector(DofParams2Id, new Vector4(1f / aspect, 0f, 0f, 0f));
            _material.SetVector(DofTexelSizeId, new Vector4(1f / screenWidth, 1f / screenHeight, 1f / halfWidth, 1f / halfHeight));

            // PPv2 는 카메라의 HDR 체크에 따라 흐린 그림의 형식을 고른다 (HDR 이 아니면 앞쪽 흐림이 거의 사라진다)
            _dofPass.Setup(_material, _block, screenWidth, screenHeight, PassDofBokehSmall + kernel, renderingData.cameraData.camera.allowHDR);
            renderer.EnqueuePass(_dofPass);
        }
        #endregion

        #region 모션 블러 (PPv2 MotionBlur.cs 와 같은 값). 피사계 심도 다음, 번진 빛보다 먼저 그린다
        if (motionBlurOn)
        {
            // 번지는 최대 길이(화소)와, 그보다 작지 않은 8의 배수인 타일 크기
            int maxBlurPixels = (int)(MaxBlurRadius * screenHeight / 100);
            int tileSize = maxBlurPixels >= 1 ? ((maxBlurPixels - 1) / 8 + 1) * 8 : 0;
            if (tileSize >= 8 && screenWidth / tileSize >= 1 && screenHeight / tileSize >= 1)
            {
                float velocityScale = motionBlur.shutterAngle.value / 360f;
                float tileMaxOffs = (tileSize / 8f - 1f) * -0.5f;
                int tileMaxLoop = (int)(tileSize / 8f);
                int loopCount = Mathf.Clamp(motionBlur.sampleCount.value / 2, 1, 64);

                _material.SetVector(MbParamsId, new Vector4(velocityScale, maxBlurPixels, 1f / maxBlurPixels, loopCount));
                _material.SetVector(MbTileId, new Vector4(tileMaxOffs, tileMaxOffs, tileMaxLoop, 0f));
                _material.SetVector(MbScreenSizeId, new Vector4(screenWidth, screenHeight, 1f / screenWidth, 1f / screenHeight));
                _material.SetVector(MbNeighborTexelId, new Vector4(1f / (screenWidth / tileSize), 1f / (screenHeight / tileSize), 0f, 0f));

                bool first = IsFirstMotionBlurFrame(renderingData.cameraData.camera);
                _motionBlurPass.Setup(_material, _block, screenWidth, screenHeight, tileSize, first);
                renderer.EnqueuePass(_motionBlurPass);
            }
        }
        #endregion

        #region Bloom (PPv2 Bloom.cs 와 같은 값)
        if (bloomOn)
        {
            float ratio = Mathf.Clamp(bloom.anamorphicRatio.value, -1f, 1f);
            float rw = ratio < 0f ? -ratio : 0f;
            float rh = ratio > 0f ? ratio : 0f;
            int tw = Mathf.Max(Mathf.FloorToInt(screenWidth / (2f - rw)), 1);
            int th = Mathf.Max(Mathf.FloorToInt(screenHeight / (2f - rh)), 1);

            // 단계 수는 화면 크기에 따라 달라진다 (720p: 1, 1080p: 2, 4K: 3 — diffusion 2.4 일 때)
            float logs = Mathf.Log(Mathf.Max(tw, th), 2f) + Mathf.Min(bloom.diffusion.value, 10f) - 10f;
            int logsFloor = Mathf.FloorToInt(logs);
            int iterations = Mathf.Clamp(logsFloor, 1, MaxPyramid);
            float sampleScale = 0.5f + logs - logsFloor;

            float threshold = Mathf.GammaToLinearSpace(bloom.threshold.value);
            float knee = threshold * bloom.softKnee.value + 1e-5f;
            _material.SetVector(BloomThresholdId, new Vector4(threshold, threshold - knee, knee * 2f, 0.25f / knee));
            _material.SetVector(BloomParamsId, new Vector4(Mathf.GammaToLinearSpace(bloom.clamp.value), sampleScale, 0f, 0f));

            Color linearColor = bloom.color.value.linear;
            float intensity = Mathf.Pow(2f, bloom.intensity.value / 10f) - 1f;
            _material.SetVector(BloomColorId, new Vector4(linearColor.r, linearColor.g, linearColor.b, intensity));

            _bloomPass.Setup(_material, _block, tw, th, iterations);
            renderer.EnqueuePass(_bloomPass);
        }
        else
        {
            _material.SetVector(BloomParamsId, new Vector4(0f, 1f, 0f, 0f));
            _material.SetVector(BloomColorId, Vector4.zero);   // 세기 0
        }
        #endregion

        #region 비네트 (PPv2 Vignette.cs 와 같은 값)
        if (vignetteOn)
        {
            float roundness = (1f - vignette.roundness.value) * 6f + vignette.roundness.value;
            _material.SetColor(VignetteColorId, vignette.color.value);
            _material.SetVector(VignetteCenterId, vignette.center.value);
            _material.SetVector(VignetteSettingsId, new Vector4(vignette.intensity.value * 3f, vignette.smoothness.value * 5f, roundness, vignette.rounded.value ? 1f : 0f));
        }
        else
        {
            _material.SetColor(VignetteColorId, Color.black);
            _material.SetVector(VignetteCenterId, new Vector4(0.5f, 0.5f, 0f, 0f));
            _material.SetVector(VignetteSettingsId, new Vector4(0f, 1f, 1f, 0f));   // 세기 0 이면 아무것도 어두워지지 않는다
        }
        #endregion

        #region 렌즈 왜곡 (번진 빛과 비네트는 "왜곡이 걸린 좌표"로 계산한다. URP 의 LensDistortion 과 같은 값)
        LensDistortion distortion = stack.GetComponent<LensDistortion>();
        if (distortion != null && distortion.IsActive() && cameraType != CameraType.SceneView)
        {
            float amount = 1.6f * Mathf.Max(Mathf.Abs(distortion.intensity.value * 100f), 1f);
            float theta = Mathf.Deg2Rad * Mathf.Min(160f, amount);
            float sigma = 2f * Mathf.Tan(theta * 0.5f);
            Vector2 center = distortion.center.value * 2f - Vector2.one;
            _material.SetVector(Distortion1Id, new Vector4(center.x, center.y, Mathf.Max(distortion.xMultiplier.value, 1e-4f), Mathf.Max(distortion.yMultiplier.value, 1e-4f)));
            _material.SetVector(Distortion2Id, new Vector4(distortion.intensity.value >= 0f ? theta : 1f / theta, sigma, 1f / distortion.scale.value, distortion.intensity.value * 100f));
        }
        else
        {
            _material.SetVector(Distortion1Id, new Vector4(0f, 0f, 1f, 1f));
            _material.SetVector(Distortion2Id, Vector4.zero);   // w = 0 이면 왜곡 없음
        }
        #endregion

        _finalPass.Setup(_material, _block, bloomOn);
        renderer.EnqueuePass(_finalPass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
        _material = null;
        _motionBlurFrames.Clear();
    }

    // 이 카메라가 바로 앞 프레임에 그려지지 않았으면 true.
    // PPv2 는 카메라가 (다시) 켜진 뒤 처음 그리는 프레임에는 모션 블러를 그리지 않는다. 비교할 "직전 프레임"이 없기 때문이다.
    // 전투 카메라가 켜지는 순간 화면이 길게 번지지 않는 것이 이 덕분이므로 똑같이 한 프레임을 건너뛴다.
    private bool IsFirstMotionBlurFrame(Camera camera)
    {
        int frame = Time.frameCount;
        bool first = !_motionBlurFrames.TryGetValue(camera, out int last) || frame - last > 1;
        _motionBlurFrames[camera] = frame;

        // 씬이 바뀌며 사라진 카메라의 기록을 치운다
        if (_motionBlurFrames.Count > 16)
        {
            _deadCameras.Clear();
            foreach (KeyValuePair<Camera, int> pair in _motionBlurFrames)
                if (pair.Key == null) _deadCameras.Add(pair.Key);
            for (int i = 0; i < _deadCameras.Count; i++) _motionBlurFrames.Remove(_deadCameras[i]);
            _deadCameras.Clear();
        }
        return first;
    }

    #region 패스 사이에 넘기는 값
    // 번진 빛 그림. 앞 패스(BloomPass)가 만들고 뒤 패스(FinalPass)가 읽는다
    private sealed class BloomTexture : ContextItem
    {
        public TextureHandle texture;

        public override void Reset()
        {
            texture = TextureHandle.nullHandle;
        }
    }

    private sealed class BlitData
    {
        public TextureHandle source;
        public TextureHandle extra1;
        public TextureHandle extra2;
        public int extra1Id;
        public int extra2Id;
        public Material material;
        public MaterialPropertyBlock block;
        public int pass;
    }
    #endregion

    // source 를 재질의 pass 번으로 destination 에 그린다. keepDestination 이면 destination 에 있던 그림 위에 더한다
    private static void AddBlit(RenderGraph renderGraph, string passName, TextureHandle source, TextureHandle destination, bool keepDestination,
                                Material material, MaterialPropertyBlock block, int pass)
    {
        AddBlit(renderGraph, passName, source, destination, keepDestination, material, block, pass,
                TextureHandle.nullHandle, 0, TextureHandle.nullHandle, 0);
    }

    // extra1, extra2: 함께 읽을 그림 (없으면 TextureHandle.nullHandle). extra...Id 는 셰이더에서의 이름
    private static void AddBlit(RenderGraph renderGraph, string passName, TextureHandle source, TextureHandle destination, bool keepDestination,
                                Material material, MaterialPropertyBlock block, int pass,
                                TextureHandle extra1, int extra1Id, TextureHandle extra2, int extra2Id)
    {
        using (var builder = renderGraph.AddRasterRenderPass<BlitData>(passName, out BlitData data))
        {
            data.source = source;
            data.extra1 = extra1;
            data.extra2 = extra2;
            data.extra1Id = extra1Id;
            data.extra2Id = extra2Id;
            data.material = material;
            data.block = block;
            data.pass = pass;

            builder.UseTexture(source, AccessFlags.Read);
            if (extra1.IsValid()) builder.UseTexture(extra1, AccessFlags.Read);
            if (extra2.IsValid()) builder.UseTexture(extra2, AccessFlags.Read);
            builder.SetRenderAttachment(destination, 0, keepDestination ? AccessFlags.ReadWrite : AccessFlags.WriteAll);
            builder.SetRenderFunc(static (BlitData d, RasterGraphContext context) => ExecuteBlit(d, context));
        }
    }

    private static void ExecuteBlit(BlitData data, RasterGraphContext context)
    {
        // 값은 DrawProcedural 을 부르는 순간 명령에 복사되므로 블록 하나를 돌려 써도 된다
        MaterialPropertyBlock block = data.block;
        block.Clear();
        block.SetTexture(BlitTextureId, (Texture)data.source);
        block.SetVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
        block.SetTexture(BloomTexId, Texture2D.blackTexture);   // 번진 빛 그림을 넘기지 않았을 때 쓰이는 값
        if (data.extra1.IsValid()) block.SetTexture(data.extra1Id, (Texture)data.extra1);
        if (data.extra2.IsValid()) block.SetTexture(data.extra2Id, (Texture)data.extra2);
        context.cmd.DrawProcedural(Matrix4x4.identity, data.material, data.pass, MeshTopology.Triangles, 3, 1, block);
    }

    #region 0) 피사계 심도 (PPv2 DepthOfField.cs 의 Render 와 같은 순서)
    private sealed class DofPass : ScriptableRenderPass
    {
        private Material _material;
        private MaterialPropertyBlock _block;
        private int _width;
        private int _height;
        private int _bokehPass;
        private bool _hdr;

        public void Setup(Material material, MaterialPropertyBlock block, int width, int height, int bokehPass, bool hdr)
        {
            _material = material;
            _block = block;
            _width = width;
            _height = height;
            _bokehPass = bokehPass;
            _hdr = hdr;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            if (_material == null || resources.isActiveTargetBackBuffer) return;

            TextureHandle source = resources.activeColorTexture;
            TextureHandle depth = resources.cameraDepthTexture;
            if (!depth.IsValid()) return;

            // 화소마다의 흐림 반지름. 8비트 한 채널이어야 한다 (MengueDepthOfField.hlsl 맨 위 설명)
            var cocDesc = new TextureDesc(_width, _height);
            cocDesc.format = GraphicsFormat.R8_UNorm;
            cocDesc.filterMode = FilterMode.Bilinear;
            cocDesc.wrapMode = TextureWrapMode.Clamp;
            cocDesc.clearBuffer = false;
            cocDesc.name = "_MengueCoC";
            TextureHandle coc = renderGraph.CreateTexture(cocDesc);
            AddBlit(renderGraph, "Mengue DoF CoC", depth, coc, false, _material, _block, PassDofCoC);

            // 절반 크기의 흐린 그림 둘 (a 에 흐림 반지름이 들어가므로 네 채널)
            var halfDesc = new TextureDesc(_width / 2, _height / 2);
            halfDesc.format = _hdr ? GraphicsFormat.R16G16B16A16_SFloat : GraphicsFormat.R8G8B8A8_UNorm;
            halfDesc.filterMode = FilterMode.Bilinear;
            halfDesc.wrapMode = TextureWrapMode.Clamp;
            halfDesc.clearBuffer = false;
            halfDesc.name = "_MengueDof";
            TextureHandle dof = renderGraph.CreateTexture(halfDesc);
            halfDesc.name = "_MengueDofTemp";
            TextureHandle temp = renderGraph.CreateTexture(halfDesc);

            AddBlit(renderGraph, "Mengue DoF Prefilter", source, dof, false, _material, _block, PassDofPrefilter,
                    coc, CoCTexId, TextureHandle.nullHandle, 0);
            AddBlit(renderGraph, "Mengue DoF Bokeh", dof, temp, false, _material, _block, _bokehPass);
            AddBlit(renderGraph, "Mengue DoF PostFilter", temp, dof, false, _material, _block, PassDofPostFilter);

            // 원래 화면과 합친 그림
            TextureDesc desc = renderGraph.GetTextureDesc(source);
            desc.name = "_MengueDofCombined";
            desc.clearBuffer = false;
            TextureHandle destination = renderGraph.CreateTexture(desc);
            AddBlit(renderGraph, "Mengue DoF Combine", source, destination, false, _material, _block, PassDofCombine,
                    dof, DofTexId, coc, CoCTexId);

            // 이 뒤의 패스들(번진 빛, URP 후처리)은 이 그림을 쓴다
            resources.cameraColor = destination;
        }
    }
    #endregion

    #region 1) 모션 블러 (PPv2 MotionBlur.cs 의 Render 와 같은 순서)
    private sealed class MotionBlurPass : ScriptableRenderPass
    {
        private Material _material;
        private MaterialPropertyBlock _block;
        private int _width;
        private int _height;
        private int _tileSize;
        private bool _skip;

        // skip: 모션 벡터만 준비시키고 그리지는 않는다 (카메라가 켜진 뒤 첫 프레임)
        public void Setup(Material material, MaterialPropertyBlock block, int width, int height, int tileSize, bool skip)
        {
            _material = material;
            _block = block;
            _width = width;
            _height = height;
            _tileSize = tileSize;
            _skip = skip;
        }

        private static TextureHandle Create(RenderGraph renderGraph, int width, int height, GraphicsFormat format, string name)
        {
            var desc = new TextureDesc(width, height);
            desc.format = format;
            desc.filterMode = FilterMode.Point;
            desc.wrapMode = TextureWrapMode.Clamp;
            desc.clearBuffer = false;
            desc.name = name;
            return renderGraph.CreateTexture(desc);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (_skip) return;

            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            if (_material == null || resources.isActiveTargetBackBuffer) return;

            TextureHandle source = resources.activeColorTexture;
            TextureHandle depth = resources.cameraDepthTexture;
            TextureHandle motion = resources.motionVectorColor;
            if (!depth.IsValid() || !motion.IsValid()) return;

            // 화소마다의 속도(화소 단위)와 깊이. 10/10/10/2 비트여야 한다 (MengueMotionBlur.hlsl 맨 위 설명)
            TextureHandle velocity = Create(renderGraph, _width, _height, GraphicsFormat.A2B10G10R10_UNormPack32, "_MengueMbVelocity");
            AddBlit(renderGraph, "Mengue MB Velocity", motion, velocity, false, _material, _block, PassMbVelocity,
                    depth, MbDepthTexId, TextureHandle.nullHandle, 0);

            // 절반씩 세 번 줄이며 가장 빠른 속도를 고른다
            TextureHandle tile2 = Create(renderGraph, _width / 2, _height / 2, GraphicsFormat.R16G16_SFloat, "_MengueMbTile2");
            AddBlit(renderGraph, "Mengue MB TileMax 1", velocity, tile2, false, _material, _block, PassMbTileMax1);
            TextureHandle tile4 = Create(renderGraph, _width / 4, _height / 4, GraphicsFormat.R16G16_SFloat, "_MengueMbTile4");
            AddBlit(renderGraph, "Mengue MB TileMax 2", tile2, tile4, false, _material, _block, PassMbTileMax2);
            TextureHandle tile8 = Create(renderGraph, _width / 8, _height / 8, GraphicsFormat.R16G16_SFloat, "_MengueMbTile8");
            AddBlit(renderGraph, "Mengue MB TileMax 3", tile4, tile8, false, _material, _block, PassMbTileMax2);

            // 타일 하나가 한 화소가 되도록 줄인 뒤, 이웃 타일까지 포함해 가장 빠른 속도를 고른다
            TextureHandle tile = Create(renderGraph, _width / _tileSize, _height / _tileSize, GraphicsFormat.R16G16_SFloat, "_MengueMbTile");
            AddBlit(renderGraph, "Mengue MB TileMax V", tile8, tile, false, _material, _block, PassMbTileMaxV);
            TextureHandle neighborMax = Create(renderGraph, _width / _tileSize, _height / _tileSize, GraphicsFormat.R16G16_SFloat, "_MengueMbNeighborMax");
            AddBlit(renderGraph, "Mengue MB NeighborMax", tile, neighborMax, false, _material, _block, PassMbNeighborMax);

            // 속도 방향으로 번지게 다시 그린다
            TextureDesc desc = renderGraph.GetTextureDesc(source);
            desc.name = "_MengueMotionBlur";
            desc.clearBuffer = false;
            TextureHandle destination = renderGraph.CreateTexture(desc);
            AddBlit(renderGraph, "Mengue MB Reconstruction", source, destination, false, _material, _block, PassMbReconstruction,
                    velocity, MbVelocityTexId, neighborMax, MbNeighborMaxTexId);

            // 이 뒤의 패스들(번진 빛, URP 후처리)은 이 그림을 쓴다
            resources.cameraColor = destination;
        }
    }
    #endregion

    #region 2) 번진 빛 만들기
    private sealed class BloomPass : ScriptableRenderPass
    {
        private Material _material;
        private MaterialPropertyBlock _block;
        private int _width;
        private int _height;
        private int _iterations;
        private readonly TextureHandle[] _levels = new TextureHandle[MaxPyramid];

        public void Setup(Material material, MaterialPropertyBlock block, int width, int height, int iterations)
        {
            _material = material;
            _block = block;
            _width = width;
            _height = height;
            _iterations = iterations;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            if (_material == null || resources.isActiveTargetBackBuffer) return;

            TextureHandle source = resources.activeColorTexture;
            TextureDesc sourceDesc = renderGraph.GetTextureDesc(source);

            // 밝은 부분만 뽑아 절반 크기로 → 다시 절반씩
            TextureHandle last = source;
            int width = _width;
            int height = _height;
            for (int i = 0; i < _iterations; i++)
            {
                var desc = new TextureDesc(width, height);
                desc.format = sourceDesc.format;
                desc.filterMode = FilterMode.Bilinear;
                desc.wrapMode = TextureWrapMode.Clamp;
                desc.clearBuffer = false;
                desc.name = LevelNames[i];
                _levels[i] = renderGraph.CreateTexture(desc);

                AddBlit(renderGraph, i == 0 ? "Mengue Bloom Prefilter" : "Mengue Bloom Downsample", last, _levels[i], false,
                        _material, _block, i == 0 ? PassPrefilter : PassDownsample);

                last = _levels[i];
                width = Mathf.Max(width / 2, 1);
                height = Mathf.Max(height / 2, 1);
            }

            // 작은 단계부터 키워서 한 단계 위의 그림에 더한다
            TextureHandle lastUp = _levels[_iterations - 1];
            for (int i = _iterations - 2; i >= 0; i--)
            {
                AddBlit(renderGraph, "Mengue Bloom Upsample", lastUp, _levels[i], true, _material, _block, PassUpsample);
                lastUp = _levels[i];
            }

            frameData.GetOrCreate<BloomTexture>().texture = lastUp;
        }
    }
    #endregion

    #region 3) 번진 빛을 더하고 비네트를 곱한다
    private sealed class FinalPass : ScriptableRenderPass
    {
        private Material _material;
        private MaterialPropertyBlock _block;
        private bool _useBloom;

        public void Setup(Material material, MaterialPropertyBlock block, bool useBloom)
        {
            _material = material;
            _block = block;
            _useBloom = useBloom;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            if (_material == null || resources.isActiveTargetBackBuffer) return;

            TextureHandle bloom = TextureHandle.nullHandle;
            if (_useBloom && frameData.Contains<BloomTexture>()) bloom = frameData.Get<BloomTexture>().texture;

            TextureHandle source = resources.activeColorTexture;
            TextureDesc desc = renderGraph.GetTextureDesc(source);
            desc.name = "_MenguePost";
            desc.clearBuffer = false;
            TextureHandle destination = renderGraph.CreateTexture(desc);

            AddBlit(renderGraph, "Mengue Post", source, destination, false, _material, _block, PassFinal,
                    bloom, BloomTexId, TextureHandle.nullHandle, 0);

            // 이 뒤의 패스들은 이 그림을 쓴다
            resources.cameraColor = destination;
        }
    }
    #endregion
}
