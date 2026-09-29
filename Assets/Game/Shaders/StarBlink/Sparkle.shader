Shader "Custom/Sparkle"
{
    Properties
    {
        _MainTex ("Sparkle Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Glow ("Glow Intensity", Range(0,5)) = 2.0
        _Alpha ("Alpha", Range(0,1)) = 1.0
        _Size ("Size", Float) = 1.0
    }

    SubShader
    {
        Tags 
        { 
            "Queue"="Transparent" 
            "RenderType"="Transparent" 
            "IgnoreProjector"="True"
        }

        Blend SrcAlpha One        // аддитивное свечение (можно One One)
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Glow;
            float _Alpha;
            float _Size;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Берём текстуру блика (наша звёздочка)
                fixed4 tex = tex2D(_MainTex, i.uv);

                // Свечение: усиливаем яркость
                fixed3 rgb = tex.rgb * _Color.rgb * _Glow;

                // Альфа = альфа текстуры * множители
                fixed a = tex.a * _Color.a * _Alpha * i.color.a;

                return fixed4(rgb, a);
            }
            ENDCG
        }
    }
}