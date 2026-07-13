Shader "BackyardWiffle/PrototypeColor"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct VertexInput
            {
                float4 vertex : POSITION;
            };

            struct VertexOutput
            {
                float4 position : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            VertexOutput VertexProgram(VertexInput input)
            {
                VertexOutput output;
                output.position = TransformObjectToHClip(input.vertex.xyz);
                return output;
            }

            half4 FragmentProgram(VertexOutput input) : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
