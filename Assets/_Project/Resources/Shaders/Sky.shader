Shader "UF/Sky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.015, 0.035, 0.09, 1)
        _HorizonColor ("Horizon", Color) = (0.10, 0.16, 0.30, 1)
        _GroundColor ("Ground", Color) = (0.03, 0.04, 0.06, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Background"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
        }

        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off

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
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _HorizonColor;
                float4 _GroundColor;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float height = normalize(input.positionWS).y;
                float3 color;

                if (height > 0.0)
                {
                    color = lerp(_HorizonColor.rgb, _TopColor.rgb, saturate(height * 1.6));
                }
                else
                {
                    color = lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-height * 2.5));
                }

                // Subtle horizon glow from the floodlights.
                float glow = pow(saturate(1.0 - abs(height) * 6.0), 3.0) * 0.06;
                color += float3(0.6, 0.75, 1.0) * glow;

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
