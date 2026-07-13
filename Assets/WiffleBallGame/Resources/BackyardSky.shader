Shader "PlasticBallLab/BackyardSky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.16, 0.38, 0.62, 1)
        _Horizon ("Horizon", Color) = (0.68, 0.78, 0.76, 1)
        _Ground ("Ground", Color) = (0.19, 0.23, 0.18, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertexProgram
            #pragma fragment FragmentProgram
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct VertexInput { float4 vertex : POSITION; };
            struct VertexOutput { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            half4 _Zenith;
            half4 _Horizon;
            half4 _Ground;

            VertexOutput VertexProgram(VertexInput input)
            {
                VertexOutput output;
                output.position = TransformObjectToHClip(input.vertex.xyz);
                output.direction = input.vertex.xyz;
                return output;
            }

            half4 FragmentProgram(VertexOutput input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float skyBlend = smoothstep(-0.03, 0.82, direction.y);
                half3 color = direction.y >= 0
                    ? lerp(_Horizon.rgb, _Zenith.rgb, skyBlend)
                    : lerp(_Horizon.rgb, _Ground.rgb, saturate(-direction.y * 3.5));
                float3 sunDirection = normalize(float3(-0.44, 0.52, -0.72));
                float sun = pow(saturate(dot(direction, sunDirection)), 520.0);
                float glow = pow(saturate(dot(direction, sunDirection)), 18.0);
                color += half3(1.0, 0.58, 0.22) * glow * 0.12 + half3(1.0, 0.9, 0.7) * sun;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
