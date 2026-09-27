Shader "Hidden/FoamBakerRender"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }

        Pass
        {
            ZTest LEqual
            ZWrite On
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float depth : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // Записываем глубину, чтобы отделить высокий берег от низкого
                o.depth = o.pos.z / o.pos.w;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Всё, что попало в камеру — белое (берег)
                return fixed4(1, 1, 1, 1);
            }
            ENDCG
        }
    }
}