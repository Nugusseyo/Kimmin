// 바닥에 얇게 깔리는 만화풍 독 안개. 동그라미를 뭉쳐 가장자리가 몽글몽글한 구름을 만들고, 평평한 색 두 가지와 먹선으로만 칠한다.
// 면 한 장이지만, 시선이 지나는 높이마다 구름을 겹쳐 봐서 낮은 두께가 있는 것처럼 그린다. 그래서 서 있는 캐릭터를 가리지 않는다.
Shader "JYG/PoisonMist"
{
    Properties
    {
        [Header(Color)]
        _TopColor ("윗면 안쪽 (알파가 불투명도)", Color) = (0.72, 1, 0.25, 0.1)
        _RimColor ("윗면 가장자리 띠 (알파가 불투명도)", Color) = (0.72, 1, 0.25, 0.4)
        _RimWidth ("가장자리 띠의 폭(m)", Range(0, 1)) = 0.12
        _SideColor ("옆면 (알파가 불투명도)", Color) = (0.36, 0.2, 0.5, 0.5)
        _InkColor ("외곽선 (알파가 불투명도)", Color) = (0.09, 0.085, 0.11, 0.65)
        _InkWidth ("외곽선 굵기 (1080p에서의 픽셀)", Range(0, 8)) = 2.5

        [Header(Cloud)]
        _LobeSize ("구름을 이루는 동그라미 하나의 크기(m)", Float) = 1.1
        _PatchSize ("구름 조각 하나의 크기(m)", Float) = 7
        _Coverage ("바닥을 덮는 정도", Range(0, 1)) = 0.46
        _Height ("두께(m)", Range(0, 1)) = 0.18
        _FlowSpeed ("흐르는 속도(m/s)", Float) = 0.5
        _FrontWidth ("퍼져 나가는 물결의 폭(m)", Float) = 3

        // 퍼지기 시작한 곳, 퍼진 거리, 진하기는 PoisonZone이 넣는다.
        [HideInInspector] _Origin ("Origin", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Radius ("Radius", Float) = 1000
        [HideInInspector] _Density ("Density", Float) = 1
    }

    SubShader
    {
        // 무기가 투명 큐에 있어서, 그보다 먼저 그린다.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _RimColor;
                float _RimWidth;
                half4 _SideColor;
                half4 _InkColor;
                half _InkWidth;
                float _LobeSize;
                float _PatchSize;
                half _Coverage;
                float _Height;
                float _FlowSpeed;
                float _FrontWidth;
                float4 _Origin;
                float _Radius;
                half _Density;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float3 Hash(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(0.1031, 0.103, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yzz) * p.zyx);
            }

            // 바닥을 덮는 정도. 옅어질수록 구름 조각이 가장자리부터 줄어들어서, 다 걷히면 하나도 남지 않는다.
            float GetCoverage()
            {
                return lerp(-0.15, _Coverage, _Density);
            }

            // 구름이 모이는 곳은 1, 비는 곳은 0. 서로 다른 방향으로 흐르는 물결을 더해서 모양이 천천히 바뀐다.
            float Patch(float2 position)
            {
                float2 p = position * TWO_PI / _PatchSize;
                float time = _Time.y * _FlowSpeed * TWO_PI / _PatchSize;
                float wave = sin(p.x * 0.9 + p.y * 0.4 + time) + sin(p.y * 1.1 - p.x * 0.5 - time * 0.8)
                    + sin(p.x * 0.35 - p.y * 0.75 + time * 1.3 + 2);
                return smoothstep(-0.15, 0.15, wave / 6 + GetCoverage() - 0.5);
            }

            // 물결이 지나간 뒤로 멀어진 거리(m). 아직 물결이 오지 않은 곳은 음수다.
            float GetBehind(float2 position)
            {
                return _Radius - distance(position, _Origin.xz);
            }

            // 구름 가장자리에서 안쪽으로 들어온 거리(m). 바깥은 음수다.
            float Cloud(float2 position)
            {
                float2 p = position / _LobeSize;
                float2 cell = floor(p);
                float inside = -1;
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float3 random = Hash(cell + float2(x, y));
                        float2 center = cell + float2(x, y) + 0.5 + (random.xy - 0.5) * 0.7;

                        // 물결이 지나는 자리는 빈틈없이 부풀었다가, 지나가면 구름이 모이는 곳만 남는다.
                        float behind = GetBehind(center * _LobeSize) / _FrontWidth;
                        float front = saturate(2 - behind * 2) * saturate(_Density * 2);
                        float grow = behind > 0 ? max(Patch(center * _LobeSize), front) : 0;
                        float size = lerp(-0.4, 0.6 + random.z * 0.35, grow);
                        inside = max(inside, size - distance(p, center));
                    }
                }
                return inside * _LobeSize;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 ground = input.positionWS.xz;
                float3 toCamera = _WorldSpaceCameraPos - input.positionWS;
                float2 slope = toCamera.xz / max(toCamera.y, 0.01);
                // 멀수록 시선이 누워 위층이 크게 밀려난다. 동그라미 하나보다 더 밀리면 옆면이 끊기므로 두께를 줄인다.
                float2 shift = slope * min(_Height, _LobeSize * 0.8 / max(length(slope), 0.01));

                float top = Cloud(ground + shift);
                float outer = max(top, max(Cloud(ground + shift * 0.5), Cloud(ground)));

                // 거리를 픽셀로 바꿔서, 외곽선이 가까이서나 멀리서나 같은 굵기로 보이게 한다.
                float insidePixels = outer / max(fwidth(outer), 0.0001);
                float topWidth = max(fwidth(top), 0.0001);
                float ink = 1 - saturate(insidePixels - _InkWidth * _ScreenParams.y / 1080);

                half4 color = lerp(_RimColor, _TopColor, saturate((top - _RimWidth) / topWidth + 0.5));
                color = lerp(_SideColor, color, saturate(top / topWidth + 0.5));
                color = lerp(color, _InkColor, ink);
                color.a *= saturate(insidePixels + 0.5);
                color.rgb *= color.a;

                // 아주 먼 곳은 구름이 몇 픽셀로 눌려 외곽선만 자글거리므로, 옅은 색만 남긴다.
                float footprint = length(fwidth(ground));
                half4 haze = half4(_TopColor.rgb, 1) * _TopColor.a * saturate(GetCoverage()) * saturate(GetBehind(ground) / _FrontWidth);
                return lerp(color, haze, smoothstep(0.06, 0.24, footprint / _LobeSize));
            }
            ENDHLSL
        }
    }
}
