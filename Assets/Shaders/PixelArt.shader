Shader "Custom/URP/PixelArt"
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
            Name "PixelArtPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile_local _ _COLOR_QUANTIZE
            #pragma multi_compile_local _ _OUTLINE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float2 _PixelParams;
            float _ColorLevels;
            float _OutlineStrength;
            float4 _OutlineColor;
            float _DepthThreshold;
            float _NormalThreshold;

            float2 PixelateUV(float2 uv)
            {
                float2 resolution = _BlitTexture_TexelSize.zw;
                float2 artResolution = floor(resolution / _PixelParams.xy);
                float2 snapped = floor(uv * artResolution) / artResolution;
                snapped += 0.5 / artResolution;
                return snapped;
            }

            float3 Quantize(float3 color, float levels)
            {
                return floor(color * levels + 0.5) / levels;
            }

            float SampleDepthAt(float2 uv, float2 offset)
            {
                float2 artResolution = floor(_BlitTexture_TexelSize.zw / _PixelParams.xy);
                float2 offsetUV = uv + offset / artResolution;
                return SampleSceneDepth(offsetUV);
            }

            float3 SampleNormalsAt(float2 uv, float2 offset)
            {
                float2 artResolution = floor(_BlitTexture_TexelSize.zw / _PixelParams.xy);
                float2 offsetUV = uv + offset / artResolution;
                return SampleSceneNormals(offsetUV);
            }

            float DetectEdge(float2 uv)
            {
                float depthC = SampleDepthAt(uv, float2( 0,  0));
                float depthL = SampleDepthAt(uv, float2(-1,  0));
                float depthR = SampleDepthAt(uv, float2( 1,  0));
                float depthU = SampleDepthAt(uv, float2( 0,  1));
                float depthD = SampleDepthAt(uv, float2( 0, -1));

                float depthEdge = abs(depthL - depthC) + abs(depthR - depthC)
                                + abs(depthU - depthC) + abs(depthD - depthC);

                float linearDepth = Linear01Depth(depthC, _ZBufferParams);
                float depthScale = max(0.01, linearDepth * 40.0);
                depthEdge = depthEdge / depthScale;
                float depthFactor = step(_DepthThreshold, depthEdge);

                float3 normalC = SampleNormalsAt(uv, float2( 0,  0));
                float3 normalL = SampleNormalsAt(uv, float2(-1,  0));
                float3 normalR = SampleNormalsAt(uv, float2( 1,  0));
                float3 normalU = SampleNormalsAt(uv, float2( 0,  1));
                float3 normalD = SampleNormalsAt(uv, float2( 0, -1));

                float normalEdge = 0;
                normalEdge += 1.0 - saturate(dot(normalC, normalL));
                normalEdge += 1.0 - saturate(dot(normalC, normalR));
                normalEdge += 1.0 - saturate(dot(normalC, normalU));
                normalEdge += 1.0 - saturate(dot(normalC, normalD));

                float normalFactor = step(_NormalThreshold, normalEdge);

                return saturate(max(depthFactor, normalFactor));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 pixelUV = PixelateUV(input.texcoord);

                float3 color = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, pixelUV, 0).rgb;

                #ifdef _COLOR_QUANTIZE
                    color = Quantize(color, _ColorLevels);
                #endif

                #ifdef _OUTLINE
                    float edge = DetectEdge(pixelUV);
                    color = lerp(color, _OutlineColor.rgb, edge * _OutlineStrength);
                #endif

                return half4(color, 1.0);
            }

            ENDHLSL
        }
    }
}
