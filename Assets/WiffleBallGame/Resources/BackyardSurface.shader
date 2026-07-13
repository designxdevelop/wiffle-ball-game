Shader "PlasticBallLab/BackyardSurface"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.18, 0.38, 0.14, 1)
        _AccentColor ("Accent Color", Color) = (0.28, 0.48, 0.2, 1)
        _VariationScale ("Variation Scale", Float) = 1.0
        _Pattern ("Pattern", Range(0, 2)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.08
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex VertexProgram
            #pragma fragment FragmentProgram
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct VertexInput { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct VertexOutput
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                half3 worldNormal : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _AccentColor;
                half _VariationScale;
                half _Pattern;
                half _Smoothness;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            VertexOutput VertexProgram(VertexInput input)
            {
                VertexOutput output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.vertex.xyz);
                output.position = positions.positionCS;
                output.worldPosition = positions.positionWS;
                output.worldNormal = TransformObjectToWorldNormal(input.normal);
                output.shadowCoord = GetShadowCoord(positions);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 FragmentProgram(VertexOutput input) : SV_Target
            {
                float2 scaled = input.worldPosition.xz * max(_VariationScale, 0.05);
                float noise = 0.5 + 0.25 * sin(scaled.x * 2.1 + scaled.y * 0.7) + 0.25 * sin(scaled.y * 2.7 - scaled.x * 0.45);
                float broadNoise = 0.5 + 0.5 * sin(input.worldPosition.x * 0.17 + input.worldPosition.z * 0.11);
                float mowing = 0.5 + 0.5 * sin(input.worldPosition.x * 1.08 + sin(input.worldPosition.z * 0.06));
                float grassBlend = saturate(0.35 + mowing * 0.18 + noise * 0.12 + broadNoise * 0.08);
                float dirtBlend = saturate(0.32 + noise * 0.2 + broadNoise * 0.12);
                float blend = lerp(grassBlend, dirtBlend, saturate(_Pattern));
                half3 albedo = lerp(_BaseColor.rgb, _AccentColor.rgb, blend);

                half3 normal = normalize(input.worldNormal);
                Light mainLight = GetMainLight(input.shadowCoord);
                half diffuse = saturate(dot(normal, mainLight.direction));
                half shadow = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                half3 ambient = SampleSH(normal);
                half3 viewDirection = SafeNormalize(GetWorldSpaceViewDir(input.worldPosition));
                half3 halfDirection = SafeNormalize(mainLight.direction + viewDirection);
                half specular = pow(saturate(dot(normal, halfDirection)), 18.0h) * _Smoothness;
                half3 lighting = ambient + mainLight.color * (0.18h + diffuse * 0.82h) * shadow;
                half3 color = albedo * lighting + mainLight.color * specular * shadow;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
