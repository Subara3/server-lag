// 光の筋や床の光だまり。色を足すだけで、奥のものを隠さない。
// 頂点色のアルファで濃さを変える。_Soft を上げると、筒の縁（視線と平行な面）が薄くなる。
Shader "PingGame/Additive"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Soft ("Edge Softness", Range(0, 4)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Additive"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Soft;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half strength = input.color.a * _Color.a;
                if (_Soft > 0.001)
                {
                    float3 view = normalize(GetCameraPositionWS() - input.positionWS);
                    half facing = saturate(abs(dot(normalize(input.normalWS), view)));
                    strength *= pow(facing, _Soft);
                }
                return half4(_Color.rgb * input.color.rgb * strength, 1);
            }
            ENDHLSL
        }
    }
}
