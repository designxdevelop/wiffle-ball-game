Shader "PlasticBallLab/PrototypeTrail"
{
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex VertexProgram
            #pragma fragment FragmentProgram
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct VertexInput
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
            };

            struct VertexOutput
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
            };

            VertexOutput VertexProgram(VertexInput input)
            {
                VertexOutput output;
                output.position = TransformObjectToHClip(input.vertex.xyz);
                output.color = input.color;
                return output;
            }

            half4 FragmentProgram(VertexOutput input) : SV_Target
            {
                return input.color;
            }
            ENDHLSL
        }
    }
}

