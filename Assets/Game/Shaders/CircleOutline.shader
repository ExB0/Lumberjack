Shader "Custom/CircleOutline"
{
    Properties
    {
        _Radius ("Radius", Range(0, 1)) = 0.4
        _Thickness ("Thickness", Range(0.001, 0.5)) = 0.05
        _Softness ("Softness (Blur)", Range(0.0001, 0.3)) = 0.01
        _Color ("Color", Color) = (1,1,1,1)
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
            float _Softness;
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

                float d = length(p);

                float ring = abs(d - _Radius);

                float halfT = _Thickness * 0.5;
                float alpha = 1.0 - smoothstep(halfT - _Softness,
                                               halfT + _Softness,
                                               ring);

                return fixed4(_Color.rgb, alpha * _Color.a);
            }
            ENDCG
        }
    }
}