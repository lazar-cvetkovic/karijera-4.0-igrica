Shader "Custom/URP/CRT"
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
            Name "CRTPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile_local _ _SCANLINES
            #pragma multi_compile_local _ _CURVATURE
            #pragma multi_compile_local _ _CHROMATIC_AB
            #pragma multi_compile_local _ _VIGNETTE
            #pragma multi_compile_local _ _SHUTTER

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Time_y;

            // Scanlines
            float _ScanlineIntensity;
            float _ScanlineFrequency;
            float _ScanlineSpeed;

            // Curvature
            float _CurvatureAmount;

            // Chromatic aberration
            float _ChromaticAmount;

            // Vignette
            float _VignetteIntensity;
            float _VignetteSmoothness;
            float _VignetteRoundness;

            // Glow / bloom bleed
            float _GlowBleed;

            // Shutter
            float _ShutterIntensity;
            float _ShutterSpeed;
            float _ShutterFlicker;

            // ─── Barrel distortion ───
            float2 CurveUV(float2 uv)
            {
                #ifdef _CURVATURE
                    float2 centered = uv * 2.0 - 1.0;
                    float2 offset = centered.yx * centered.yx * _CurvatureAmount;
                    centered += centered * offset;
                    return centered * 0.5 + 0.5;
                #else
                    return uv;
                #endif
            }

            // Check if UV is out of screen bounds (for curved edges)
            float InsideScreen(float2 uv)
            {
                float2 s = step(0.0, uv) * step(uv, 1.0);
                return s.x * s.y;
            }

            // ─── Scanline pattern ───
            float Scanline(float2 uv)
            {
                #ifdef _SCANLINES
                    float resolution = _BlitTexture_TexelSize.w;
                    float scanPos = uv.y * resolution * _ScanlineFrequency;
                    // Scrolling scanline
                    scanPos += _Time_y * _ScanlineSpeed;
                    // Sine-based scanline with sharp falloff
                    float scanVal = sin(scanPos * 3.14159265) * 0.5 + 0.5;
                    scanVal = pow(scanVal, 1.5);
                    return 1.0 - scanVal * _ScanlineIntensity;
                #else
                    return 1.0;
                #endif
            }

            // ─── RGB phosphor subpixel pattern ───
            float3 PhosphorMask(float2 uv)
            {
                float2 pixelCoord = uv * _BlitTexture_TexelSize.zw;
                int col = (int)floor(pixelCoord.x) % 3;

                // Subtle phosphor pattern - each pixel emphasizes one channel
                float3 mask = float3(0.85, 0.85, 0.85);
                if (col == 0)      mask.r = 1.0;
                else if (col == 1) mask.g = 1.0;
                else               mask.b = 1.0;

                return mask;
            }

            // ─── Chromatic aberration ───
            float3 SampleChromatic(float2 uv)
            {
                #ifdef _CHROMATIC_AB
                    float2 dir = uv - 0.5;
                    float dist = length(dir);
                    float2 offset = dir * dist * _ChromaticAmount;

                    float r = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv + offset, 0).r;
                    float g = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).g;
                    float b = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv - offset, 0).b;

                    return float3(r, g, b);
                #else
                    return SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
                #endif
            }

            // ─── Vignette ───
            float Vignette(float2 uv)
            {
                #ifdef _VIGNETTE
                    float2 centered = uv - 0.5;
                    centered.x *= _VignetteRoundness;
                    float dist = length(centered);
                    float vig = smoothstep(_VignetteSmoothness, _VignetteSmoothness - _VignetteIntensity, dist);
                    return vig;
                #else
                    return 1.0;
                #endif
            }

            // ─── Glow / soft bloom bleed ───
            float3 SoftGlow(float2 uv, float3 baseColor)
            {
                float2 texel = _BlitTexture_TexelSize.xy * _GlowBleed;

                float3 glow = float3(0, 0, 0);
                glow += SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(-texel.x, 0), 0).rgb;
                glow += SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv + float2( texel.x, 0), 0).rgb;
                glow += SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(0, -texel.y), 0).rgb;
                glow += SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(0,  texel.y), 0).rgb;
                glow *= 0.25;

                return lerp(baseColor, max(baseColor, glow), 0.3);
            }

            // ─── Shutter / flicker ───
            float ShutterEffect(float2 uv)
            {
                #ifdef _SHUTTER
                    // Rolling shutter band
                    float band = sin(uv.y * 6.28318 + _Time_y * _ShutterSpeed) * 0.5 + 0.5;
                    band = pow(band, 8.0);

                    // Random flicker using time-based noise
                    float t = _Time_y * _ShutterFlicker;
                    float noise = frac(sin(floor(t) * 43758.5453) * 12345.6789);
                    float flicker = lerp(1.0, noise, 0.15);

                    // Combine: subtle brightness variation
                    float shutter = 1.0 - band * _ShutterIntensity;
                    return shutter * flicker;
                #else
                    return 1.0;
                #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;

                // Apply barrel distortion
                float2 curvedUV = CurveUV(uv);

                // Black outside curved screen
                float inside = InsideScreen(curvedUV);

                // Sample with chromatic aberration
                float3 color = SampleChromatic(curvedUV);

                // Soft glow / bloom bleed
                color = SoftGlow(curvedUV, color);

                // Apply RGB phosphor subpixel mask
                color *= PhosphorMask(curvedUV);

                // Scanlines
                color *= Scanline(curvedUV);

                // Shutter / flicker
                color *= ShutterEffect(curvedUV);

                // Vignette
                color *= Vignette(curvedUV);

                // Slight brightness boost to compensate for darkening effects
                color *= 1.15;

                // Mask out-of-bounds from curvature
                color *= inside;

                return half4(color, 1.0);
            }

            ENDHLSL
        }
    }
}
