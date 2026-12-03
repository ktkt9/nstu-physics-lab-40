Shader "Lab40/Printed glass"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Screen print", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.42
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard alpha:fade keepalpha fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        struct Input { float2 uv_MainTex; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 ink = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = ink.rgb;
            o.Smoothness = _Glossiness;
            o.Alpha = ink.a;
        }
        ENDCG
    }
    Fallback "Transparent/Diffuse"
}
