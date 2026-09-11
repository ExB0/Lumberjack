Shader "Custom/DashedRotatingOutline"
{
    Properties
    {
        _Thickness ("Thickness", Range(0, 0.5)) = 0.05
        _DashCount ("Dash Count", Float) = 16
        _DashRatio ("Dash Ratio", Range(0,1)) = 0.5
        _Speed ("Rotation Speed", Float) = 1.0
        _Softness ("Softness / Blur", Range(0.0001, 0.2)) = 0.005
        _Blur ("Dash Blur", Range(0.0001, 0.5)) = 0.02
        _Color ("Outline Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float2 uv : TEXCOORD0; float4 vertex : SV_POSITION; };

            float _Thickness;
            float _DashCount;
            float _DashRatio;
            float _Speed;
            float _Softness;
            float _Blur;
            fixed4 _Color;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv - 0.5;

                float angle = atan2(p.y, p.x) + _Time.y * _Speed;

                float2 uv = i.uv;
                float dEdge = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));

                float alphaBorder = 1.0 - smoothstep(
                    _Thickness - _Softness,
                    _Thickness + _Softness,
                    dEdge
                );

                float dashPhase = frac(angle / (UNITY_TWO_PI) * _DashCount);

                float alphaDash = 1.0 - smoothstep(
                    _DashRatio - _Blur,
                    _DashRatio + _Blur,
                    dashPhase
                );

                float alpha = alphaBorder * alphaDash * _Color.a;
                return fixed4(_Color.rgb, alpha);
            }
            ENDCG
        }
    }
}