Shader "Custom/URP/DistanceFog"
{
    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "DistanceFogPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _FogColorNear;
            float4 _FogColorFar;
            float3 _FogCenter;
            float _FogStartDistance;
            float _FogEndDistance;
            float _FogPower;
            float _FogHeightFade;
            float _FogDensity;
            float _SkyboxFogAmount;

            float4x4 _InverseVP;

            float3 ReconstructWorldPos(float2 uv, float rawDepth)
            {
                #if UNITY_REVERSED_Z
                    float depth = rawDepth;
                #else
                    float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
                #endif

                float4 clipPos = float4(uv * 2.0 - 1.0, depth, 1.0);

                #if UNITY_UV_STARTS_AT_TOP
                    clipPos.y = -clipPos.y;
                #endif

                float4 worldPos = mul(_InverseVP, clipPos);
                return worldPos.xyz / worldPos.w;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float3 sceneColor = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;

                float rawDepth = SampleSceneDepth(uv);
                float3 worldPos = ReconstructWorldPos(uv, rawDepth);

                // Circular XZ distance from fog center
                float2 offset = worldPos.xz - _FogCenter.xz;
                float xzDistance = length(offset);

                // Height factor — fog is stronger at lower elevations
                float heightAboveCenter = worldPos.y - _FogCenter.y;
                float heightFade = saturate(1.0 - heightAboveCenter * _FogHeightFade);

                // Distance fog factor with power curve for smooth falloff
                float distNorm = saturate((xzDistance - _FogStartDistance) / max(0.001, _FogEndDistance - _FogStartDistance));
                float fogFactor = pow(distNorm, _FogPower) * _FogDensity;
                fogFactor *= heightFade;
                fogFactor = saturate(fogFactor);

                // Detect skybox (at far plane)
                #if UNITY_REVERSED_Z
                    bool isSky = rawDepth < 0.0001;
                #else
                    bool isSky = rawDepth > 0.9999;
                #endif

                // Sky gets fogged too but with separate control
                if (isSky)
                {
                    // For sky, use view direction to estimate "distance"
                    // Lower on the horizon = more fog
                    float3 viewDir = normalize(worldPos - GetCameraPositionWS());
                    float horizonFactor = 1.0 - saturate(abs(viewDir.y) * 2.0);
                    fogFactor = horizonFactor * _SkyboxFogAmount;
                }

                // Blend between near and far fog colors based on distance
                float colorBlend = saturate(distNorm);
                float3 fogColor = lerp(_FogColorNear.rgb, _FogColorFar.rgb, colorBlend);

                // For sky, always use far fog color
                if (isSky)
                    fogColor = _FogColorFar.rgb;

                float3 finalColor = lerp(sceneColor, fogColor, fogFactor);
                return half4(finalColor, 1.0);
            }

            ENDHLSL
        }
    }
}
