Shader "PlasticBallLab/PrototypeColor"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex VertexProgram
            #pragma fragment FragmentProgram
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct VertexOutput
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                half3 worldNormal : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Smoothness;
            CBUFFER_END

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
                half3 normal = normalize(input.worldNormal);
                Light mainLight = GetMainLight(input.shadowCoord);
                half diffuse = saturate(dot(normal, mainLight.direction));
                half3 ambient = SampleSH(normal);
                half3 viewDirection = SafeNormalize(GetWorldSpaceViewDir(input.worldPosition));
                half3 halfDirection = SafeNormalize(mainLight.direction + viewDirection);
                half specular = pow(saturate(dot(normal, halfDirection)), lerp(8.0h, 64.0h, _Smoothness)) * _Smoothness;
                half shadow = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                half3 lighting = ambient + mainLight.color * (0.22h + diffuse * 0.78h) * shadow;
                half3 color = _Color.rgb * lighting + mainLight.color * specular * shadow;
                color = MixFog(color, input.fogFactor);
                return half4(color, _Color.a);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
