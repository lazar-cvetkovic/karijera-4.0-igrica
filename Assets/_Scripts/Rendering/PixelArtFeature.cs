using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

public sealed class PixelArtFeature : ScriptableRendererFeature
{
    [Header("Pixelation")]
    [Range(1, 16)] public int pixelSize = 4;

    [Header("Color Quantization")]
    public bool colorQuantize = false;
    [Range(4, 256)] public int colorLevels = 16;

    [Header("Outlines")]
    public bool outlines = true;
    [Range(0f, 1f)] public float outlineStrength = 0.6f;
    public Color outlineColor = new Color(0.05f, 0.03f, 0.02f, 1f);
    [Range(0.001f, 0.1f)] public float depthThreshold = 0.01f;
    [Range(0.1f, 2f)] public float normalThreshold = 0.5f;

    private Material _material;
    private PixelArtPass _pass;

    public override void Create()
    {
        Shader shader = Shader.Find("Custom/URP/PixelArt");
        if (shader == null)
        {
            Debug.LogWarning("PixelArtFeature: Could not find 'Custom/URP/PixelArt' shader.");
            return;
        }

        _material = CoreUtils.CreateEngineMaterial(shader);
        _pass = new PixelArtPass(_material);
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
        _material.SetVector("_PixelParams", new Vector2(pixelSize, pixelSize));
        _material.SetFloat("_ColorLevels", colorLevels);
        _material.SetFloat("_OutlineStrength", outlineStrength);
        _material.SetColor("_OutlineColor", outlineColor);
        _material.SetFloat("_DepthThreshold", depthThreshold);
        _material.SetFloat("_NormalThreshold", normalThreshold);

        SetKeyword("_COLOR_QUANTIZE", colorQuantize);
        SetKeyword("_OUTLINE", outlines);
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

    private sealed class PixelArtPass : ScriptableRenderPass
    {
        private readonly Material _material;

        public PixelArtPass(Material material)
        {
            _material = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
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
                renderGraph, desc, "_PixelArtTemp", false, FilterMode.Point
            );

            // Blit source -> temp with pixel art material
            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("PixelArt_Apply", out PassData passData))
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

            // Copy temp back to active color
            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("PixelArt_CopyBack", out PassData copyData))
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
