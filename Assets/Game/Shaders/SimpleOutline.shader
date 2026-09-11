Shader "Custom/SimpleOutline"
{
    Properties
    {
        _Thickness ("Thickness", Range(0, 0.5)) = 0.05
        _Softness ("Softness", Range(0.001, 0.5)) = 0.01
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
            float _Softness;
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
                float2 uv = i.uv;
                float dEdge = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));

                float alpha = 1.0 - smoothstep(_Thickness - _Softness,
                                               _Thickness + _Softness,
                                               dEdge);
                return fixed4(_Color.rgb, alpha * _Color.a);
            }
            ENDCG
        }
    }
}