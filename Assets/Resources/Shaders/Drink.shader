// グラスの中の飲み物。底の色から上の色へ変わり、泡が上がる。自分で光るので、暗い会場でも残りの量が見える。
// uv.y はグラスの中での高さ（0〜1）、uv.x は水面で1。
Shader "PingGame/Drink"
{
    Properties
    {
        [HDR] _ColorA ("Bottom Color", Color) = (1, 0.25, 0.62, 1)
        [HDR] _ColorB ("Top Color", Color) = (0.16, 0.78, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ColorA;
            half4 _ColorB;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 positionOS : TEXCOORD1;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.uv = input.uv;
            output.positionOS = input.positionOS.xyz;
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Drink"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                half t = smoothstep(0.12, 0.8, input.uv.y);
                half3 c = lerp(_ColorA.rgb, _ColorB.rgb, t);

                // 側面を上がっていく泡
                float angle = atan2(input.positionOS.z, input.positionOS.x + 0.00001);
                float2 cell = floor(float2(angle * 7.0, input.uv.y * 36.0 - _Time.y * 2.2));
                float n = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
                c += step(0.95, n) * (1.0 - input.uv.x) * 0.8;

                // 水面は明るく
                c *= 1.0 + input.uv.x * 0.7;
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth

            half4 FragDepth(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
