Shader "Lumberjack/Lightweight Biome Particles"
{
    Properties { _Leaf ("Leaf silhouette (otherwise soft dust)", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            float _Leaf;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.color=v.color; o.uv=v.uv; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p=i.uv*2-1;
                float alpha;
                float shade=1;
                if (_Leaf > 0.5)
                {
                    float edge=abs(p.x)*1.65 + p.y*p.y;
                    alpha=1-smoothstep(0.88,1,edge);
                    shade=lerp(0.73,1.12,step(0,p.x));
                    shade+=0.12*(1-smoothstep(0.015,0.065,abs(p.x)));
                }
                else { float d=dot(p,p); alpha=saturate(1-d); alpha*=alpha; }
                return fixed4(i.color.rgb*shade, i.color.a*alpha);
            }
            ENDCG
        }
    }
}
