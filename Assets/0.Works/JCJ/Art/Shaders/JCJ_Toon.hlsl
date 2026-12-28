#ifndef JCJ_TOON_INCLUDED
#define JCJ_TOON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// SRP Batcher로 묶이려면 모든 패스가 같은 상수 버퍼를 써야 한다.
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_TexelSize;
    half4 _BaseColor;
    half4 _ShadeColor;
    half4 _Overlay;
    half4 _Edge;
    half4 _OutlineColor;
    half _RimStrength;
    float _PaletteRow;
    float _Poster;
    float _OutlineWidth;
    float _OutlineMaxPixels;
CBUFFER_END

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);

// 텍스처 배치: 왼쪽 아래 칸은 색 팔레트 4줄과 고함 글자, 나머지 아랫줄은 표지판, 윗줄은 피켓 그림 4장이다.
// 머티리얼마다 팔레트 줄과 피켓 그림만 바꿔 같은 메시로 여러 복장을 만든다.
float2 AtlasUV(float2 uv)
{
    if (uv.y >= 0.5) uv.x += _Poster * 0.25;
    else if (uv.x < 0.25 && uv.y < 0.0625) uv.y += _PaletteRow * 0.0625;
    return uv;
}

// 밉이 너무 작아지면 옆 칸의 색이 섞이므로 두 단계까지만 쓴다.
half4 SampleAtlas(float2 uv)
{
    float2 texel = uv * _BaseMap_TexelSize.zw;
    float2 dx = ddx(texel);
    float2 dy = ddy(texel);
    float lod = 0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 0.0001));
    return SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, clamp(lod, 0.0, 2.0));
}

struct ToonAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    // 접선 자리에 모서리까지 이어지는 평균 법선을 담아 둔다. 스키닝을 함께 받아 팔다리가 움직여도 맞는다.
    float4 smoothNormalOS : TANGENT;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct ToonVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    half3 normalWS : TEXCOORD2;
    half fogFactor : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

ToonVaryings ToonVertex(ToonAttributes input)
{
    ToonVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.uv = AtlasUV(input.uv);
    output.fogFactor = ComputeFogFactor(output.positionCS.z);
    return output;
}

// 밝음과 그늘 두 단계로만 칠한다. 만화풍이라 추가 조명과 반사는 쓰지 않는다.
half4 ToonFragment(ToonVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    half4 base = SampleAtlas(input.uv);
    half3 albedo = base.rgb * _BaseColor.rgb;
    half3 normalWS = normalize(input.normalWS);
    half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));

    half facing = dot(normalWS, light.direction);
    half lit = smoothstep(-0.02, 0.06, facing) * smoothstep(0.35, 0.65, light.shadowAttenuation);
    half rim = smoothstep(0.62, 0.7, 1.0 - saturate(dot(normalWS, viewWS))) * saturate(facing + 0.4) * _RimStrength;

    half3 ambient = SampleSH(half3(0.0, 1.0, 0.0)) * 0.45;
    // Forward+에서는 거리 감쇠 값이 채워지지 않아, PropertyBlock으로 물들인 적이 통째로 어두워진다. 해는 줄어들지 않으므로 뺀다.
    half3 light3 = light.color * 0.82;
    // 그늘은 색을 조금 더 진하게 해 살색이 회색으로 죽지 않게 한다.
    half3 shade = pow(albedo, 1.3) * _ShadeColor.rgb;
    half3 color = albedo * ambient + light3 * lerp(shade, albedo, lit);
    color += light3 * rim * lerp(albedo, 1.0, 0.35) * lerp(0.35, 1.0, lit);

    // 팔레트의 알파는 스스로 빛나는 정도다(보스의 눈, 총구).
    color = lerp(color, base.rgb * 1.5, base.a);
    // 원래 밝기에 따라 덧칠해 번쩍일 때도 음영과 무늬가 남는다.
    half tone = lerp(0.45, 1.2, saturate(dot(color, half3(0.3, 0.59, 0.11))));
    color = lerp(color, _Overlay.rgb * tone, _Overlay.a);
    return half4(MixFog(color, input.fogFactor), 1.0);
}

struct OutlineVaryings
{
    float4 positionCS : SV_POSITION;
    half fogFactor : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

// 뒤집은 껍질을 화면에서 일정한 굵기만큼 부풀린다. 멀어도 사라지지 않고 가까워도 지나치게 굵어지지 않는다.
OutlineVaryings OutlineVertex(ToonAttributes input)
{
    OutlineVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float4 positionCS = TransformObjectToHClip(input.positionOS.xyz);
    float2 normalCS = TransformWorldToHClipDir(TransformObjectToWorldNormal(input.smoothNormalOS.xyz)).xy;
    normalCS = normalize(normalCS * _ScreenParams.xy + 0.00001);
    float pixelsPerMeter = abs(UNITY_MATRIX_P._m11) * _ScreenParams.y * 0.5 / max(0.01, positionCS.w);
    // 해상도가 달라도 1080p에서 본 굵기와 같게 한다.
    float unit = _ScreenParams.y / 1080.0;
    float pixels = clamp(_OutlineWidth * pixelsPerMeter, 1.1 * unit, _OutlineMaxPixels * unit);
    // 정예와 공격 예고는 외곽선을 더 굵게 칠한다. 멀어서 작게 보일 때는 몸을 덮지 않을 만큼만 굵어진다.
    pixels += _Edge.a * clamp(0.05 * pixelsPerMeter, 1.5 * unit, 4.0 * unit);
    positionCS.xy += normalCS * pixels * 2.0 / _ScreenParams.xy * positionCS.w;
    output.positionCS = positionCS;
    output.fogFactor = ComputeFogFactor(positionCS.z);
    return output;
}

half4 OutlineFragment(OutlineVaryings input) : SV_Target
{
    return half4(MixFog(lerp(_OutlineColor.rgb, _Edge.rgb, _Edge.a), input.fogFactor), 1.0);
}

struct DepthVaryings
{
    float4 positionCS : SV_POSITION;
    half3 normalWS : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

DepthVaryings DepthVertex(ToonAttributes input)
{
    DepthVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    return output;
}

half DepthFragment(DepthVaryings input) : SV_Target
{
    return input.positionCS.z;
}

half4 DepthNormalsFragment(DepthVaryings input) : SV_Target
{
    return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
}

float3 _LightDirection;

DepthVaryings ShadowVertex(ToonAttributes input)
{
    DepthVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.positionCS = ApplyShadowClamping(
        TransformWorldToHClip(ApplyShadowBias(positionWS, output.normalWS, _LightDirection)));
    return output;
}

half4 ShadowFragment(DepthVaryings input) : SV_Target
{
    return 0;
}

#endif
