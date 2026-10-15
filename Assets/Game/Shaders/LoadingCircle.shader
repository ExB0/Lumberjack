Shader "Custom/LoadingCircle"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _ProgressColor ("Progress Color", Color) = (1, 1, 1, 1)
        _BackgroundColor ("Background Color", Color) = (1, 1, 1, 0.2)
        _Progress ("Progress", Range(0, 1)) = 0.25
        _Radius ("Radius", Range(0.01, 0.5)) = 0.4
        _Thickness ("Thickness", Range(0.001, 0.5)) = 0.08
        _Softness ("Edge Softness", Range(0.0001, 0.1)) = 0.005
        _ProgressSoftness ("Progress Edge Softness", Range(0.0001, 0.03)) = 0.002
        _Aspect ("Aspect (W/H)", Float) = 1
        _StartAngle ("Start Angle", Range(0, 360)) = 0
        [Toggle] _Clockwise ("Clockwise", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "IgnoreProjector"="True"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv    : TEXCOORD0;
                fixed4 color : COLOR;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            fixed4 _Color;

            fixed4 _ProgressColor;
            fixed4 _BackgroundColor;
            float _Progress;
            float _Radius;
            float _Thickness;
            float _Softness;
            float _ProgressSoftness;
            float _Aspect;
            float _StartAngle;
            float _Clockwise;

            v2f vert(appdata input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                const float TwoPi = 6.28318530718;
                const float HalfPi = 1.57079632679;

                float2 uv = input.uv;

                float2 positionFromCenter = (uv - 0.5) * float2(_Aspect, 1.0);
                float radius = length(positionFromCenter);

                float ringDistance = abs(radius - _Radius);
                float halfThickness = _Thickness * 0.5;
                float ringMask = 1.0 - smoothstep(
                    halfThickness - _Softness,
                    halfThickness + _Softness,
                    ringDistance);

                float angle = atan2(positionFromCenter.y, positionFromCenter.x);
                float angle01 = (angle - HalfPi) / TwoPi;
                angle01 = frac(1.0 - angle01);

                float startOffset = _StartAngle / 360.0;
                if (_Clockwise > 0.5)
                    angle01 = frac(angle01 - startOffset);
                else
                    angle01 = frac(1.0 - angle01 - startOffset);

                float progressMask;
                if (_Progress <= 0.0)
                    progressMask = 0.0;
                else if (_Progress >= 1.0)
                    progressMask = 1.0;
                else
                    progressMask = 1.0 - smoothstep(
                        _Progress - _ProgressSoftness,
                        _Progress + _ProgressSoftness,
                        angle01);

                fixed4 color = lerp(_BackgroundColor, _ProgressColor, progressMask);
                color.a *= ringMask;
                color *= input.color;

                color *= tex2D(_MainTex, uv);

                return color;
            }
            ENDCG
        }
    }
}