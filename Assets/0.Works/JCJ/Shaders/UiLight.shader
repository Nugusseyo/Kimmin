// UI에 빛을 그린다. 뒤의 색에 더해져 어두운 곳에서는 빛나고, 밝은 하늘 앞에서는 Cover만큼 덮어 색이 남는다.
Shader "JCJ/UI Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Cover ("뒤를 덮는 정도", Range(0, 1)) = 0.6
        _Intensity ("밝기", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; half4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; half4 color : COLOR; };

            half _Cover;
            half _Intensity;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                // 끝으로 갈수록 빠르게 사라져야 도형이 아니라 빛으로 보인다.
                half a = pow(i.color.a, 1.4);
                return half4(i.color.rgb * a * _Intensity, a * _Cover);
            }
            ENDHLSL
        }
    }
}
