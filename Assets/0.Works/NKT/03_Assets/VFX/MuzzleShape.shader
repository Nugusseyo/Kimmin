// 총을 쏠 때 나오는 만화풍 모양들. JYG/CartoonShape와 같은 칠(평평한 색, 오른쪽 아래 그늘, 먹선)에 모양만 다르다.
Shader "Kimmin/MuzzleShape"
{
    Properties
    {
        [KeywordEnum(Burst, Puff, Paw, Feather, Hive, Drop, Claw)] _Shape ("모양", Float) = 0
        _CoreColor ("터짐의 가운데 색", Color) = (1, 0.98, 0.86, 1)
        _ShadeColor ("그늘에 곱하는 색", Color) = (0.74, 0.66, 0.92, 1)
        _ShadeWidth ("그늘의 폭 (모양의 반지름이 1)", Range(0, 0.5)) = 0.16
        _InkColor ("외곽선 색", Color) = (0.12, 0.1, 0.15, 1)
        _InkWidth ("외곽선 굵기 (모양의 반지름이 1)", Range(0, 0.4)) = 0.1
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
            #pragma shader_feature_local_fragment _SHAPE_BURST _SHAPE_PUFF _SHAPE_PAW _SHAPE_FEATHER _SHAPE_HIVE _SHAPE_DROP _SHAPE_CLAW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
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

            // 아래 식들은 모양의 가장자리까지의 거리를 준다. 안쪽이 음수다.
            float Circle(float2 p, float2 center, float radius) { return length(p - center) - radius; }

            float Segment(float2 p, float2 a, float2 b)
            {
                float2 q = p - a;
                float2 e = b - a;
                return length(q - e * saturate(dot(q, e) / dot(e, e)));
            }

            // 길고 짧은 가시가 번갈아 나는 터짐
            float Burst(float2 p, float size)
            {
                const int Count = 9;
                float angle = atan2(p.y, p.x) / TWO_PI + 0.5;
                float index = floor(angle * Count);
                float reach = lerp(0.62, 0.96, frac(sin(index * 12.9898 + 4.1) * 43758.5)) * size;
                float valley = 0.4 * size;
                float side = abs(frac(angle * Count) - 0.5) * 2;
                float2 local = length(p) * float2(cos(side * PI / Count), sin(side * PI / Count));
                float2 a = float2(reach, 0);
                float2 b = valley * float2(cos(PI / Count), sin(PI / Count));
                float2 e = b - a;
                float d = Segment(local, a, b);
                return d * sign(e.x * (local.y - a.y) - e.y * (local.x - a.x)) * -1;
            }

            float Puff(float2 p)
            {
                float d = Circle(p, float2(0, -0.05), 0.58);
                d = min(d, Circle(p, float2(-0.5, -0.12), 0.38));
                d = min(d, Circle(p, float2(0.48, -0.2), 0.4));
                d = min(d, Circle(p, float2(-0.22, 0.46), 0.4));
                return min(d, Circle(p, float2(0.36, 0.38), 0.42));
            }

            float Paw(float2 p)
            {
                p.x = abs(p.x);
                float pad = min(Circle(p, float2(0, -0.26), 0.42), Circle(p, float2(0.26, -0.44), 0.32));
                float toes = min(Circle(p, float2(0.7, 0.14), 0.24), Circle(p, float2(0.27, 0.56), 0.27));
                return min(pad, toes);
            }

            // 가로로 누운 깃털. 가운데 대가 있고 가장자리가 두 군데 갈라졌다.
            float Feather(float2 p)
            {
                float bend = p.y - 0.12 * (1 - p.x * p.x);
                float2 q = float2(p.x - 0.1, abs(bend));
                float vane = length(q + float2(0, 0.7)) - 1.1;
                float notch = min(Segment(float2(p.x, bend), float2(-0.1, 0.2), float2(-0.32, 0.6)), Segment(float2(p.x, bend), float2(0.32, -0.16), float2(0.14, -0.6)));
                vane = max(vane, 0.05 - notch);
                return min(vane, Segment(float2(p.x, bend), float2(-0.96, 0), float2(0, 0)) - 0.09);
            }

            float Hexagon(float2 p, float radius)
            {
                const float3 K = float3(-0.866025404, 0.5, 0.577350269);
                p = abs(p);
                p -= 2 * min(dot(K.xy, p), 0) * K.xy;
                p -= float2(clamp(p.x, -K.z * radius, K.z * radius), radius);
                return length(p) * sign(p.y);
            }

            float Hive(float2 p) { return abs(Hexagon(p, 0.68)) - 0.17; }

            // 오른쪽으로 날아가는 물방울
            float Drop(float2 p)
            {
                float t = saturate((p.x + 0.9) / 1.35);
                return length(p - float2(lerp(-0.9, 0.45, t), 0)) - lerp(0.05, 0.46, t);
            }

            // 가운데가 굵은 휜 발톱 자국
            float Claw(float2 p)
            {
                float outer = length(p - float2(0, -1.05)) - 1.42;
                float inner = length(p - float2(0, -1.62)) - 1.72;
                return max(outer, -inner);
            }

            float Distance(float2 p)
            {
            #if defined(_SHAPE_PUFF)
                return Puff(p);
            #elif defined(_SHAPE_PAW)
                return Paw(p);
            #elif defined(_SHAPE_FEATHER)
                return Feather(p);
            #elif defined(_SHAPE_HIVE)
                return Hive(p);
            #elif defined(_SHAPE_DROP)
                return Drop(p);
            #elif defined(_SHAPE_CLAW)
                return Claw(p);
            #else
                return Burst(p, 1);
            #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float edge = Distance(input.position);
                float blur = max(fwidth(input.position.x) + fwidth(input.position.y), 0.0002) * 0.7;
                half3 color = input.color.rgb;

            #if defined(_SHAPE_PUFF) || defined(_SHAPE_PAW) || defined(_SHAPE_FEATHER) || defined(_SHAPE_HIVE) || defined(_SHAPE_DROP)
                float lit = Distance(input.position + float2(_ShadeWidth, -_ShadeWidth)) + _InkWidth;
                color = lerp(color, color * _ShadeColor.rgb, saturate(lit / blur + 0.5));
            #elif defined(_SHAPE_BURST) || !defined(_SHAPE_CLAW)
                color = lerp(_CoreColor.rgb, color, saturate(Burst(input.position, 0.6) / blur + 0.5));
            #endif
            #if defined(_SHAPE_FEATHER)
                float shaft = input.position.y - 0.12 * (1 - input.position.x * input.position.x);
                float quill = max(abs(shaft) - 0.035, input.position.x - 0.7);
                color = lerp(_InkColor.rgb, color, saturate(quill / blur + 0.5));
            #endif

                color = lerp(color, _InkColor.rgb, saturate((edge + _InkWidth) / blur + 0.5));
                half alpha = saturate(0.5 - edge / blur) * input.color.a;
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
