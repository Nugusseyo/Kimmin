// 굵은 외곽선과 두 단계 음영을 쓰는 만화풍 셰이더. 적과 소품이 팔레트 텍스처 한 장을 나눠 쓴다.
Shader "JCJ/Toon"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Atlas (A = Glow)", 2D) = "white" {}
        [IntRange] _PaletteRow("Palette Row", Range(0, 3)) = 0
        [IntRange] _Poster("Picket Poster", Range(0, 3)) = 0
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _ShadeColor("Shade Tint", Color) = (0.64, 0.54, 0.68, 1)
        _RimStrength("Rim", Range(0, 1)) = 0.3
        [HideInInspector] _Overlay("Overlay (A = Amount)", Color) = (0, 0, 0, 0)
        [HideInInspector] _Edge("Outline Highlight (A = Amount)", Color) = (0, 0, 0, 0)
        _OutlineColor("Outline Color", Color) = (0.08, 0.05, 0.07, 1)
        _OutlineWidth("Outline Width (m)", Range(0, 0.2)) = 0.016
        _OutlineMaxPixels("Outline Max (px at 1080p)", Range(1, 12)) = 4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ToonVertex
            #pragma fragment ToonFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include "JCJ_Toon.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex OutlineVertex
            #pragma fragment OutlineFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include "JCJ_Toon.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #include "JCJ_Toon.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #include "JCJ_Toon.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #include "JCJ_Toon.hlsl"
            ENDHLSL
        }
    }
}
