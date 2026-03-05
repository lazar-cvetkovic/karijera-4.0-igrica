using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

public sealed class CRTFeature : ScriptableRendererFeature
{
    [Header("Scanlines")]
    public bool scanlines = true;
    [Range(0f, 0.5f)] public float scanlineIntensity = 0.15f;
    [Range(0.1f, 2f)] public float scanlineFrequency = 0.5f;
    [Range(0f, 30f)] public float scanlineSpeed = 5f;

    [Header("Screen Curvature")]
    public bool curvature = true;
    [Range(0f, 0.15f)] public float curvatureAmount = 0.04f;

    [Header("Chromatic Aberration")]
    public bool chromaticAberration = true;
    [Range(0f, 0.03f)] public float chromaticAmount = 0.005f;

    [Header("Vignette")]
    public bool vignette = true;
    [Range(0f, 0.5f)] public float vignetteIntensity = 0.25f;
    [Range(0.2f, 1f)] public float vignetteSmoothness = 0.6f;
    [Range(0.5f, 2f)] public float vignetteRoundness = 1.2f;

    [Header("Glow")]
    [Range(0f, 4f)] public float glowBleed = 1.5f;

    [Header("Shutter / Flicker")]
    public bool shutter = true;
    [Range(0f, 0.15f)] public float shutterIntensity = 0.04f;
    [Range(1f, 20f)] public float shutterSpeed = 8f;
    [Range(1f, 30f)] public float shutterFlicker = 12f;

    private Material _material;
    private CRTPass _pass;

    private static readonly int TimeYID = Shader.PropertyToID("_Time_y");
    private static readonly int ScanlineIntensityID = Shader.PropertyToID("_ScanlineIntensity");
    private static readonly int ScanlineFrequencyID = Shader.PropertyToID("_ScanlineFrequency");
    private static readonly int ScanlineSpeedID = Shader.PropertyToID("_ScanlineSpeed");
    private static readonly int CurvatureAmountID = Shader.PropertyToID("_CurvatureAmount");
    private static readonly int ChromaticAmountID = Shader.PropertyToID("_ChromaticAmount");
    private static readonly int VignetteIntensityID = Shader.PropertyToID("_VignetteIntensity");
    private static readonly int VignetteSmoothnessID = Shader.PropertyToID("_VignetteSmoothness");
    private static readonly int VignetteRoundnessID = Shader.PropertyToID("_VignetteRoundness");
    private static readonly int GlowBleedID = Shader.PropertyToID("_GlowBleed");
    private static readonly int ShutterIntensityID = Shader.PropertyToID("_ShutterIntensity");
    private static readonly int ShutterSpeedID = Shader.PropertyToID("_ShutterSpeed");
    private static readonly int ShutterFlickerID = Shader.PropertyToID("_ShutterFlicker");

    public override void Create()
    {
        Shader shader = Shader.Find("Custom/URP/CRT");
        if (shader == null)
        {
            Debug.LogWarning("CRTFeature: Could not find 'Custom/URP/CRT' shader.");
            return;
        }

        _material = CoreUtils.CreateEngineMaterial(shader);
        _pass = new CRTPass(_material);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (_material == null || _pass == null)
            return;

        if (renderingData.cameraData.cameraType != CameraType.Game)
            return;

        UpdateMaterial();
        renderer.EnqueuePass(_pass);
    }

    private void UpdateMaterial()
    {
        _material.SetFloat(TimeYID, Time.time);
        _material.SetFloat(ScanlineIntensityID, scanlineIntensity);
        _material.SetFloat(ScanlineFrequencyID, scanlineFrequency);
        _material.SetFloat(ScanlineSpeedID, scanlineSpeed);
        _material.SetFloat(CurvatureAmountID, curvatureAmount);
        _material.SetFloat(ChromaticAmountID, chromaticAmount);
        _material.SetFloat(VignetteIntensityID, vignetteIntensity);
        _material.SetFloat(VignetteSmoothnessID, vignetteSmoothness);
        _material.SetFloat(VignetteRoundnessID, vignetteRoundness);
        _material.SetFloat(GlowBleedID, glowBleed);
        _material.SetFloat(ShutterIntensityID, shutterIntensity);
        _material.SetFloat(ShutterSpeedID, shutterSpeed);
        _material.SetFloat(ShutterFlickerID, shutterFlicker);

        SetKeyword("_SCANLINES", scanlines);
        SetKeyword("_CURVATURE", curvature);
        SetKeyword("_CHROMATIC_AB", chromaticAberration);
        SetKeyword("_VIGNETTE", vignette);
        SetKeyword("_SHUTTER", shutter);
    }

    private void SetKeyword(string keyword, bool enabled)
    {
        if (enabled)
            _material.EnableKeyword(keyword);
        else
            _material.DisableKeyword(keyword);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
    }

    private sealed class CRTPass : ScriptableRenderPass
    {
        private readonly Material _material;

        public CRTPass(Material material)
        {
            _material = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        private class PassData
        {
            public TextureHandle source;
            public Material material;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();

            if (resourceData.isActiveTargetBackBuffer)
                return;

            TextureHandle source = resourceData.activeColorTexture;

            RenderTextureDescriptor desc = cameraData.cameraTargetDescriptor;
            desc.depthBufferBits = 0;
            desc.msaaSamples = 1;

            TextureHandle tempTex = UniversalRenderer.CreateRenderGraphTexture(
                renderGraph, desc, "_CRTTemp", false, FilterMode.Bilinear
            );

            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("CRT_Apply", out PassData passData))
            {
                passData.source = source;
                passData.material = _material;

                builder.UseTexture(source, AccessFlags.Read);
                builder.SetRenderAttachment(tempTex, 0, AccessFlags.Write);

                builder.SetRenderFunc(static (PassData data, RasterGraphContext ctx) =>
                {
                    Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), data.material, 0);
                });
            }

            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("CRT_CopyBack", out PassData copyData))
            {
                copyData.source = tempTex;
                copyData.material = null;

                builder.UseTexture(tempTex, AccessFlags.Read);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);

                builder.SetRenderFunc(static (PassData data, RasterGraphContext ctx) =>
                {
                    Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), 0, false);
                });
            }
        }
    }
}
