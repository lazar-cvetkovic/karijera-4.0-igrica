Shader "Custom/URP/SkyboxHorizonFog"
{
    Properties
    {
        [HDR]_TopColor("Top Color", Color) = (0.2, 0.4, 0.8, 1)
        [HDR]_BottomColor("Bottom Color", Color) = (0.8, 0.9, 1.0, 1)
        [HDR]_FogColor("Fog Color", Color) = (0.7, 0.8, 0.9, 1)

        _FogHeight("Fog Height", Range(0.0, 1.0)) = 0.2
        _FogSmoothness("Fog Smoothness", Range(0.1, 8.0)) = 3.0
    }

    SubShader
    {
        Tags 
        { 
            "Queue"="Background" 
            "RenderType"="Background"
            "RenderPipeline"="UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "SkyboxPass"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 directionWS : TEXCOORD0;
            };

            float4 _TopColor;
            float4 _BottomColor;
            float4 _FogColor;

            float _FogHeight;
            float _FogSmoothness;

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.directionWS = normalize(positionWS - GetCameraPositionWS());
                output.positionCS = TransformWorldToHClip(positionWS);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.directionWS);

                // Vertical sky gradient
                float t = saturate(dir.y * 0.5 + 0.5);
                float3 skyColor = lerp(_BottomColor.rgb, _TopColor.rgb, t);

                // Fog near horizon
                float horizon = saturate(1.0 - abs(dir.y));
                float fogFactor = smoothstep(_FogHeight, 1.0, horizon);
                fogFactor = pow(fogFactor, _FogSmoothness);

                float3 finalColor = lerp(skyColor, _FogColor.rgb, fogFactor);

                return float4(finalColor, 1.0);
            }

            ENDHLSL
        }
    }
}
