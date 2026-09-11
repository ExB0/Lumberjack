Shader "Custom/CornerOutline"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Thickness ("Thickness", Range(0, 0.5)) = 0.1
        _CornerLength ("Corner Length", Range(0, 0.5)) = 0.2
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

            sampler2D _MainTex;
            float _Thickness;
            float _CornerLength;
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
                float t = _Thickness;
                float cl = _CornerLength;

                float dLeft   = uv.x;
                float dRight  = 1.0 - uv.x;
                float dBottom = uv.y;
                float dTop    = 1.0 - uv.y;

                float dEdge = min(min(dLeft, dRight), min(dBottom, dTop));

                float border = step(dEdge, t);

                float nearLeft   = step(uv.x, cl);
                float nearRight  = step(1.0 - uv.x, cl);
                float nearBottom = step(uv.y, cl);
                float nearTop    = step(1.0 - uv.y, cl);

                float corners =
                    nearLeft * nearBottom +
                    nearLeft * nearTop +
                    nearRight * nearBottom +
                    nearRight * nearTop;

                float alpha = border * saturate(corners) * _Color.a;
                return fixed4(_Color.rgb, alpha);
            }
            ENDCG
        }
    }
}