Shader "Custom/DashedRotatingCircleOutline"
{
    Properties
    {
        _Radius ("Radius", Range(0, 0.5)) = 0.4
        _Thickness ("Thickness", Range(0, 0.5)) = 0.05
        _DashCount ("Dash Count", Float) = 16
        _DashRatio ("Dash Ratio", Range(0, 1)) = 0.5
        _Speed ("Rotation Speed", Float) = 1.0
        _Softness ("Softness / Blur", Range(0.0001, 0.2)) = 0.005
        _Blur ("Dash Blur", Range(0.0001, 0.5)) = 0.02
        _Color ("Outline Color", Color) = (1,1,1,1)
        _Aspect ("Aspect (W/H)", Float) = 1.0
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

            float _Radius;
            float _Thickness;
            float _DashCount;
            float _DashRatio;
            float _Speed;
            float _Softness;
            float _Blur;
            fixed4 _Color;
            float _Aspect;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(_Aspect, 1.0);
                float distanceFromCenter = length(p);
                float ringDistance = abs(distanceFromCenter - _Radius);
                float halfThickness = _Thickness * 0.5;

                float alphaRing = 1.0 - smoothstep(
                    halfThickness - _Softness,
                    halfThickness + _Softness,
                    ringDistance
                );

                float angle = atan2(p.y, p.x) + _Time.y * _Speed;
                float dashPhase = frac(angle / UNITY_TWO_PI * _DashCount);

                float alphaDash = 1.0 - smoothstep(
                    _DashRatio - _Blur,
                    _DashRatio + _Blur,
                    dashPhase
                );

                float alpha = alphaRing * alphaDash * _Color.a;
                return fixed4(_Color.rgb, alpha);
            }
            ENDCG
        }
    }
}
