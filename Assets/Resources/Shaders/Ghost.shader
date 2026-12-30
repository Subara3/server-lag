// 手元の入力が先に着いた場所に立つ、半透明の自分。輪郭が明るく、体に横線が流れる。
// _Glitch を上げると、体が横にずれて乱れる（パケットロスの間と、転んで消えるとき）。
Shader "PingGame/Ghost"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Glitch ("Glitch", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Glitch;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                // 高さを帯に分け、帯ごとに違う幅だけ横へずらす
                float band = floor(world.y * 9.0) + floor(_Time.y * 14.0) * 7.0;
                float jump = frac(sin(band * 12.9898) * 43758.5453) - 0.5;
                world.x += jump * _Glitch * 0.7;
                output.positionWS = world;
                output.positionCS = TransformWorldToHClip(world);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = normalize(GetCameraPositionWS() - input.positionWS);
                half facing = saturate(dot(normalize(input.normalWS), view));
                half rim = (1.0 - facing) * (1.0 - facing);
                half lines = 0.8 + 0.2 * sin(input.positionWS.y * 70.0 - _Time.y * 8.0);
                return half4(_Color.rgb, saturate(_Color.a * (0.3 + 0.9 * rim) * lines));
            }
            ENDHLSL
        }
    }
}
