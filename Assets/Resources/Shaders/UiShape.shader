// 画面の上に重ねる帯や図形。頂点の色で塗り、網点・ストライプなどの模様を画面の位置から作る。
// 模様の種類は UV2.x、模様の大きさなどは UV2.y で、頂点ごとに渡す（1つのメッシュに違う模様を混ぜられる）。
Shader "PingGame/UiShape"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Ui"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END
            // 画面の1ピクセルが、720を基準にした長さのいくつ分か（Ui が毎フレーム入れる）
            float _PingUiScale;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 pattern : TEXCOORD1;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 pattern : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.pattern = input.pattern;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float2 px = input.positionCS.xy / max(_PingUiScale, 0.001);
                float kind = input.pattern.x;
                float size = max(input.pattern.y, 1.0);
                half mask = 1.0;

                if (kind > 0.5 && kind < 1.5)
                {
                    // 網点：左（uv.x = 0）で大きく、右へ行くほど小さくなって消える
                    float2 grid = float2(px.x + px.y, px.x - px.y) * 0.7071 / size;
                    float2 cell = frac(grid) - 0.5;
                    float radius = (1.0 - input.uv.x) * 0.72;
                    mask = 1.0 - smoothstep(radius - 0.06, radius + 0.06, length(cell));
                }
                else if (kind > 1.5 && kind < 2.5)
                {
                    // 斜めのストライプ（ゆっくり流れる）
                    float band = frac((px.x + px.y) / size + _Time.y * 0.6);
                    mask = smoothstep(0.46, 0.5, band) * (1.0 - smoothstep(0.96, 1.0, band)) + step(band, 0.0);
                }
                else if (kind > 2.5 && kind < 3.5)
                {
                    // 右へ向かって消える
                    mask = 1.0 - input.uv.x;
                }
                else if (kind > 3.5 && kind < 4.5)
                {
                    // 下へ向かって消える
                    mask = 1.0 - input.uv.y;
                }
                else if (kind > 4.5 && kind < 5.5)
                {
                    // 細い横線（走査線）
                    mask = 0.55 + 0.45 * step(0.5, frac(px.y / size));
                }
                else if (kind > 5.5 && kind < 6.5)
                {
                    // 丸（uv の中心から）
                    float d = length(input.uv - 0.5) * 2.0;
                    mask = 1.0 - smoothstep(0.92, 1.0, d);
                }
                else if (kind > 6.5 && kind < 7.5)
                {
                    // 輪（太さは size / 100）
                    float d = length(input.uv - 0.5) * 2.0;
                    float inner = 1.0 - size / 100.0;
                    mask = (1.0 - smoothstep(0.94, 1.0, d)) * smoothstep(inner - 0.04, inner, d);
                }
                color.a *= mask;
                return color;
            }
            ENDHLSL
        }
    }
}
