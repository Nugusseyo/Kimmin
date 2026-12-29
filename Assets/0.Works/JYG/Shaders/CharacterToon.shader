// 플레이어 캐릭터에 쓰는 만화풍 셰이더. 적이 쓰는 JCJ/Toon과 음영 단계, 그늘 색, 외곽선의 굵기 계산을 똑같이 맞췄다.
// 캐릭터는 부위마다 단색이므로 텍스처 대신 색 하나만 받는다.
Shader "JYG/CharacterToon"
{
    Properties
    {
        [MainColor] _BaseColor ("색", Color) = (1, 1, 1, 1)
        _ShadeColor ("그늘에 곱하는 색", Color) = (0.64, 0.54, 0.68, 1)
        _RimStrength ("가장자리 빛의 세기", Range(0, 1)) = 0.3
        _GlossStrength ("반짝임의 세기 (쇠나 금. 0이면 없음)", Range(0, 1)) = 0
        _GlossSize ("반짝임의 크기", Range(0.01, 0.5)) = 0.08

        [Header(Outline)]
        _OutlineColor ("외곽선 색", Color) = (0.08, 0.05, 0.07, 1)
        _OutlineWidth ("외곽선 굵기(m)", Range(0, 0.05)) = 0.018
        _OutlineMaxPixels ("외곽선의 최대 굵기 (1080p에서의 픽셀)", Range(1, 12)) = 4.5
        _OutlineDepth ("외곽선을 뒤로 미는 거리(m)", Range(0, 0.3)) = 0.03
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        // SRP Batcher로 묶이려면 모든 패스가 같은 상수 버퍼를 써야 한다.
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadeColor;
            half4 _OutlineColor;
            half _RimStrength;
            half _GlossStrength;
            half _GlossSize;
            float _OutlineWidth;
            float _OutlineMaxPixels;
            float _OutlineDepth;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half fogFactor : TEXCOORD2;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.fogFactor = ComputeFogFactor(output.positionCS.z);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            // 밝은 곳과 그늘, 두 단계로만 칠한다.
            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));

                half facing = dot(normal, light.direction);
                half lit = smoothstep(-0.02, 0.06, facing) * smoothstep(0.35, 0.65, light.shadowAttenuation);
                half rim = smoothstep(0.62, 0.7, 1 - saturate(dot(normal, view))) * saturate(facing + 0.4) * _RimStrength;

                half3 ambient = SampleSH(half3(0, 1, 0)) * 0.45;
                half3 sun = light.color * 0.82;
                // 그늘은 색을 조금 더 진하게 해서 회색으로 죽지 않게 한다.
                half3 shade = pow(saturate(_BaseColor.rgb), 1.3) * _ShadeColor.rgb;

                half3 color = _BaseColor.rgb * ambient + sun * lerp(shade, _BaseColor.rgb, lit);
                color += sun * rim * lerp(_BaseColor.rgb, 1, 0.35) * lerp(0.35, 1, lit);

                // 번지지 않고 또렷하게 끊어지는 만화식 반짝임.
                half gloss = dot(normal, normalize(light.direction + view));
                gloss = smoothstep(1 - _GlossSize, 1 - _GlossSize * 0.8, gloss) * lit * _GlossStrength;
                color = lerp(color, sun * lerp(_BaseColor.rgb, 1, 0.75), gloss);
                return half4(MixFog(color, input.fogFactor), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            // 뒷면만 그린 껍질을 화면에서 일정한 굵기만큼 부풀린다. 멀어도 사라지지 않고, 가까워도 지나치게 굵어지지 않는다.
            Varyings OutlineVert(Attributes input)
            {
                Varyings output = Vert(input);

                float2 normal = TransformWorldToHClipDir(output.normalWS).xy;
                normal = normalize(normal * _ScreenParams.xy + 0.00001);

                // 해상도가 달라도 1080p에서 본 굵기와 같게 한다.
                float unit = _ScreenParams.y / 1080;
                float pixelsPerMeter = abs(UNITY_MATRIX_P._m11) * _ScreenParams.y * 0.5 / max(0.01, output.positionCS.w);
                float pixels = clamp(_OutlineWidth * pixelsPerMeter, 1.1 * unit, _OutlineMaxPixels * unit);
                output.positionCS.xy += normal * pixels * 2 / _ScreenParams.xy * output.positionCS.w;

                // 꼬리나 머리카락처럼 겹쳐진 면이 서로 뚫고 나온 자리까지 먹칠되지 않도록, 껍질의 깊이만 뒤로 민다.
                float3 pushedWS = output.positionWS - GetWorldSpaceNormalizeViewDir(output.positionWS) * _OutlineDepth;
                float4 pushed = TransformWorldToHClip(pushedWS);
                output.positionCS.z = pushed.z / pushed.w * output.positionCS.w;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment Frag

            float3 _LightDirection;

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = Vert(input);
                output.positionCS = ApplyShadowClamping(
                    TransformWorldToHClip(ApplyShadowBias(output.positionWS, output.normalWS, _LightDirection)));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half Frag(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
