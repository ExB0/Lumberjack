Shader "Custom/GeometricTrianglePattern"
{
    Properties
    {
        _Color1 ("Light Color", Color) = (0.95, 0.95, 0.95, 1) 
        _Color2 ("Dark Color", Color) = (0.4, 0.45, 0.5, 1)    
        _Scale ("Triangle Scale", Range(1, 50)) = 10.0          
        _Contrast ("Contrast", Range(0, 1)) = 0.8              
        _RandomSeed ("Random Seed", Float) = 0.0       
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            fixed4 _Color1;
            fixed4 _Color2;
            float _Scale;
            float _Contrast;
            float _RandomSeed;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv * _Scale;
             
                float2 grid = floor(uv);
                float2 localUV = frac(uv);

                float isUpperTriangle = step(1.0, localUV.x + localUV.y);
                
                float2 triangleID = grid;
                
                triangleID.x += isUpperTriangle * 0.5;

                float randomVal = hash21(triangleID + _RandomSeed);

                randomVal = lerp(0.5, randomVal, _Contrast);

                fixed4 finalColor = lerp(_Color1, _Color2, randomVal);

                float2 facetDir = localUV - 0.5;
                float facetLight = dot(normalize(float3(facetDir, 1.0)), normalize(float3(0.5, 0.5, 1.0)));
                facetLight = floor(facetLight * 3.0) / 3.0;

                finalColor.rgb *= (0.9 + facetLight * 0.1);

                return finalColor;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}