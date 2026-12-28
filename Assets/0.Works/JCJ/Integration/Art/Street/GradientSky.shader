// 위아래 세 색이 이어지는 하늘에 뭉게구름을 띄운다. 구름은 원을 겹쳐 그려 텍스처가 없고 해상도가 달라도 경계가 또렷하다.
Shader "JCJ/Gradient Sky"
{
    Properties
    {
        _TopColor("Top", Color) = (0.36, 0.63, 0.9, 1)
        _MiddleColor("Middle", Color) = (0.6, 0.82, 0.96, 1)
        _HorizonColor("Horizon", Color) = (0.88, 0.95, 0.97, 1)
        _MiddleHeight("Middle Height", Range(0.05, 1)) = 0.3
        _CloudColor("Cloud", Color) = (1, 1, 1, 1)
        _CloudShadeColor("Cloud Shade", Color) = (0.8, 0.89, 0.97, 1)
        _CloudDrift("Cloud Drift (rad/s)", Range(0, 0.01)) = 0.0005
    }

    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Sky"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SkyVertex
            #pragma fragment SkyFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MiddleColor;
                half4 _HorizonColor;
                half4 _CloudColor;
                half4 _CloudShadeColor;
                float _MiddleHeight;
                float _CloudDrift;
            CBUFFER_END

            #define PUFF_COUNT 14
            #define CLOUD_COUNT 9

            // 구름 한 덩이를 이루는 원(중심 x, 중심 y, 반지름). 뒤에서 앞 순서로 덮어 그린다.
            static const float3 Puffs[PUFF_COUNT] =
            {
                float3(0.15, 1.18, 0.52), float3(-0.45, 0.95, 0.46), float3(0.72, 0.9, 0.46),
                float3(-0.98, 0.58, 0.42), float3(1.22, 0.52, 0.4), float3(0.12, 0.66, 0.58),
                float3(-0.5, 0.46, 0.48), float3(0.74, 0.42, 0.46), float3(-1.48, 0.2, 0.34),
                float3(1.72, 0.18, 0.3), float3(-0.98, 0.14, 0.4), float3(1.18, 0.12, 0.38),
                float3(-0.22, 0.16, 0.46), float3(0.5, 0.08, 0.42)
            };

            // 구름의 방위각(라디안, 0이 +Z), 바닥 높이(고도의 탄젠트), 크기, 눌린 정도(음수면 좌우 반전)
            static const float4 Clouds[CLOUD_COUNT] =
            {
                float4(-0.3, 0.17, 0.13, 1.0), float4(0.34, 0.2, 0.1, -1.25), float4(0.04, 0.4, 0.06, -1.7),
                float4(-0.72, 0.42, 0.1, -1.5), float4(0.78, 0.44, 0.12, 1.4), float4(1.5, 0.2, 0.2, 1.0),
                float4(-1.55, 0.22, 0.18, -1.1), float4(2.4, 0.3, 0.16, 1.3), float4(-2.5, 0.26, 0.2, -1.2)
            };

            struct SkyAttributes
            {
                float4 positionOS : POSITION;
            };

            struct SkyVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            SkyVaryings SkyVertex(SkyAttributes input)
            {
                SkyVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            // 해가 오른쪽 위에 있으므로 원마다 왼쪽 아래에 그늘이 진다.
            half3 DrawCloud(half3 sky, float2 position, float pixel)
            {
                half3 color = _CloudColor.rgb;
                half cover = 0.0;
                for (int i = 0; i < PUFF_COUNT; i++)
                {
                    float2 offset = position - Puffs[i].xy;
                    float radius = Puffs[i].z;
                    half inside = saturate((radius - length(offset)) / pixel + 0.5);
                    float shadeEdge = length(offset - radius * float2(0.2, 0.34)) - radius * 0.94;
                    half shade = saturate(shadeEdge / (pixel + 0.02) + 0.5);
                    color = lerp(color, lerp(_CloudColor.rgb, _CloudShadeColor.rgb, shade), inside);
                    cover = max(cover, inside);
                }
                return lerp(sky, color, cover * smoothstep(-0.12, 0.42, position.y));
            }

            half4 SkyFragment(SkyVaryings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float height = direction.y / max(length(direction.xz), 0.001);
                half3 color = lerp(_HorizonColor.rgb, _MiddleColor.rgb, smoothstep(0.0, _MiddleHeight, height));
                color = lerp(color, _TopColor.rgb, smoothstep(_MiddleHeight * 0.5, _MiddleHeight * 4.0, height));

                // 방위각은 뒤쪽에서 끊기므로 경계 굵기는 끊기지 않는 방향 벡터에서 구한다.
                float pixel = length(fwidth(direction));
                float azimuth = atan2(direction.x, direction.z) - _Time.y * _CloudDrift;
                for (int i = 0; i < CLOUD_COUNT; i++)
                {
                    float4 cloud = Clouds[i];
                    float2 position = float2(azimuth - cloud.x, height - cloud.y);
                    position.x -= TWO_PI * round(position.x / TWO_PI);
                    position /= cloud.z;
                    position.x /= cloud.w;
                    [branch]
                    if (abs(position.x) < 2.1 && position.y > -0.4 && position.y < 1.8)
                        color = DrawCloud(color, position, pixel / cloud.z);
                }
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
