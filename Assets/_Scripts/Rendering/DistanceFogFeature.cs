using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

public sealed class DistanceFogFeature : ScriptableRendererFeature
{
    [Header("Fog Colors")]
    [ColorUsage(false, true)] public Color fogColorNear = new Color(0.75f, 0.88f, 0.95f, 1f);
    [ColorUsage(false, true)] public Color fogColorFar = new Color(0.7f, 0.85f, 0.92f, 1f);

    [Header("Fog Shape")]
    [Tooltip("World-space center of the fog circle. Auto-set from BlockSpawner.MapCenter at runtime if Use Map Center is enabled.")]
    public Vector3 fogCenter = Vector3.zero;
    public bool useMapCenter = true;
    [Tooltip("Distance from center where fog starts appearing.")]
    public float fogStartDistance = 30f;
    [Tooltip("Distance from center where fog is fully opaque.")]
    public float fogEndDistance = 120f;
    [Range(0.2f, 5f)] public float fogPower = 1.5f;
    [Range(0f, 1f)] public float fogDensity = 1f;

    [Header("Height")]
    [Tooltip("How quickly fog fades with height above center. 0 = no height fade.")]
    [Range(0f, 0.1f)] public float fogHeightFade = 0.01f;

    [Header("Skybox")]
    [Range(0f, 1f)] public float skyboxFogAmount = 0.8f;

    private Material _material;
    private DistanceFogPass _pass;

    private static readonly int FogColorNearID = Shader.PropertyToID("_FogColorNear");
    private static readonly int FogColorFarID = Shader.PropertyToID("_FogColorFar");
    private static readonly int FogCenterID = Shader.PropertyToID("_FogCenter");
    private static readonly int FogStartDistanceID = Shader.PropertyToID("_FogStartDistance");
    private static readonly int FogEndDistanceID = Shader.PropertyToID("_FogEndDistance");
    private static readonly int FogPowerID = Shader.PropertyToID("_FogPower");
    private static readonly int FogHeightFadeID = Shader.PropertyToID("_FogHeightFade");
    private static readonly int FogDensityID = Shader.PropertyToID("_FogDensity");
    private static readonly int SkyboxFogAmountID = Shader.PropertyToID("_SkyboxFogAmount");
    private static readonly int InverseVPID = Shader.PropertyToID("_InverseVP");

    public override void Create()
    {
        Shader shader = Shader.Find("Custom/URP/DistanceFog");
        if (shader == null)
        {
            Debug.LogWarning("DistanceFogFeature: Could not find 'Custom/URP/DistanceFog' shader.");
            return;
        }

        _material = CoreUtils.CreateEngineMaterial(shader);
        _pass = new DistanceFogPass(_material);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (_material == null || _pass == null)
            return;

        if (renderingData.cameraData.cameraType != CameraType.Game)
            return;

        Vector3 center = (useMapCenter && Application.isPlaying) ? BlockSpawner.MapCenter : fogCenter;

        Camera cam = renderingData.cameraData.camera;
        Matrix4x4 vp = cam.projectionMatrix * cam.worldToCameraMatrix;
        Matrix4x4 invVP = vp.inverse;

        _material.SetColor(FogColorNearID, fogColorNear);
        _material.SetColor(FogColorFarID, fogColorFar);
        _material.SetVector(FogCenterID, center);
        _material.SetFloat(FogStartDistanceID, fogStartDistance);
        _material.SetFloat(FogEndDistanceID, fogEndDistance);
        _material.SetFloat(FogPowerID, fogPower);
        _material.SetFloat(FogHeightFadeID, fogHeightFade);
        _material.SetFloat(FogDensityID, fogDensity);
        _material.SetFloat(SkyboxFogAmountID, skyboxFogAmount);
        _material.SetMatrix(InverseVPID, invVP);

        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
    }

    private sealed class DistanceFogPass : ScriptableRenderPass
    {
        private readonly Material _material;

        public DistanceFogPass(Material material)
        {
            _material = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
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
                renderGraph, desc, "_DistanceFogTemp", false, FilterMode.Bilinear
            );

            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("DistanceFog_Apply", out PassData passData))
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

            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("DistanceFog_CopyBack", out PassData copyData))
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
