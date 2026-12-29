// 십자, 하트, 별, 불꽃을 식으로 그리는 만화풍 파티클. 파티클의 색으로 평평하게 칠하고, 오른쪽 아래만 그늘지며, 둘레에 먹선이 있다.
Shader "JYG/CartoonShape"
{
    Properties
    {
        [KeywordEnum(Plus, Heart, Star, Spark)] _Shape ("모양", Float) = 0
        _ShadeColor ("그늘에 곱하는 색", Color) = (0.74, 0.66, 0.92, 1)
        _ShadeWidth ("그늘의 폭 (모양의 반지름이 1)", Range(0, 0.5)) = 0.16
        _InkColor ("외곽선 색", Color) = (0.12, 0.1, 0.15, 1)
        _InkWidth ("외곽선 굵기 (모양의 반지름이 1)", Range(0, 0.4)) = 0.13
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _SHAPE_PLUS _SHAPE_HEART _SHAPE_STAR _SHAPE_SPARK
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShadeColor;
                float _ShadeWidth;
                half4 _InkColor;
                float _InkWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 position : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.position = input.uv * 2 - 1;
                output.color = input.color;
                return output;
            }

            // 아래 식들은 모양의 가장자리까지의 거리를 준다. 안쪽이 음수다. (Inigo Quilez의 2D distance functions)
            float Plus(float2 p)
            {
                const float Round = 0.12;
                float2 size = float2(0.94, 0.38) - Round;
                p = abs(p);
                p = p.y > p.x ? p.yx : p.xy;
                float2 q = p - size;
                float k = max(q.y, q.x);
                float2 w = k > 0 ? q : float2(size.y - p.x, -k);
                return sign(k) * length(max(w, 0)) - Round;
            }

            float Heart(float2 p)
            {
                const float Scale = 0.62;
                p = float2(abs(p.x), p.y + 0.9) * Scale;
                float2 side = p - 0.5 * max(p.x + p.y, 0);
                float2 lobe = p - float2(0.25, 0.75);
                float2 top = p - float2(0, 1);
                float d = p.x + p.y > 1
                    ? length(lobe) - sqrt(2.0) / 4
                    : sqrt(min(dot(top, top), dot(side, side))) * sign(p.x - p.y);
                return d / Scale;
            }

            float Star(float2 p)
            {
                const float Round = 0.1;
                const float Radius = 0.86;
                const float2 K1 = float2(0.809016994, -0.587785252);
                const float2 K2 = float2(-K1.x, K1.y);
                p.x = abs(p.x);
                p -= 2 * max(dot(K1, p), 0) * K1;
                p -= 2 * max(dot(K2, p), 0) * K2;
                p.x = abs(p.x);
                p.y -= Radius;
                float2 edge = 0.52 * float2(-K1.y, K1.x) - float2(0, 1);
                float h = clamp(dot(p, edge) / dot(edge, edge), 0, Radius);
                return length(p - edge * h) * sign(p.y * edge.x - p.x * edge.y) - Round;
            }

            // 가로로 긴 마름모. 늘임 빌보드(Stretched Billboard)는 그림의 가로가 날아가는 방향이다.
            float Spark(float2 p)
            {
                const float2 Size = float2(0.96, 0.32);
                p = abs(p);
                float2 q = Size - 2 * p;
                float h = clamp((q.x * Size.x - q.y * Size.y) / dot(Size, Size), -1, 1);
                float d = length(p - 0.5 * Size * float2(1 - h, 1 + h));
                return d * sign(p.x * Size.y + p.y * Size.x - Size.x * Size.y);
            }

            float Distance(float2 p)
            {
            #if defined(_SHAPE_HEART)
                return Heart(p);
            #elif defined(_SHAPE_STAR)
                return Star(p);
            #elif defined(_SHAPE_SPARK)
                return Spark(p);
            #else
                return Plus(p);
            #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float edge = Distance(input.position);
                float lit = Distance(input.position + float2(_ShadeWidth, -_ShadeWidth)) + _InkWidth;
                float blur = max(fwidth(edge), 0.0001);

                half3 color = lerp(input.color.rgb, input.color.rgb * _ShadeColor.rgb, saturate(lit / blur + 0.5));
                color = lerp(color, _InkColor.rgb, saturate((edge + _InkWidth) / blur + 0.5));
                half alpha = saturate(0.5 - edge / blur) * input.color.a;
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
