Shader "LowPoly/EdgeHighlight"
{
    Properties
    {
        _BaseColor      ("Base Color", Color) = (0.54, 0.95, 0.99, 0.5)
        _EdgeColor      ("Edge Color", Color) = (1, 1, 1, 1)
        _EdgeWidth      ("Edge Width", Range(0.001, 0.2)) = 0.02
        _EdgePower      ("Edge Power", Range(0.5, 8)) = 2
        _EdgeIntensity  ("Edge Intensity", Range(0, 5)) = 1.5

        _SpecTint       ("Specular Color", Color) = (1,1,1,1)
        _Shininess      ("Shininess", Float) = 10
        _SpecularStrength ("Specular Strength", Range(0,2)) = 0.5

        _AmbientStrength  ("Ambient Strength", Range(0,1)) = 0.35
        _DiffuseStrength  ("Diffuse Strength", Range(0,2)) = 0.65
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 300
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"

            struct appdata
            {
                float4 vertex      : POSITION;
                float3 normal      : NORMAL;
                float3 barycentric : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos         : SV_POSITION;
                float3 normalDir   : TEXCOORD0;
                float3 posWorld    : TEXCOORD1;
                float3 barycentric : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            fixed4 _BaseColor;
            fixed4 _EdgeColor;
            float  _EdgeWidth;
            float  _EdgePower;
            float  _EdgeIntensity;

            fixed4 _SpecTint;     
            float  _Shininess;
            float  _SpecularStrength;
            float  _AmbientStrength;
            float  _DiffuseStrength;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.posWorld = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normalDir = UnityObjectToWorldNormal(v.normal);
                o.barycentric = v.barycentric;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.normalDir);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 V = normalize(_WorldSpaceCameraPos - i.posWorld);
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(N, L));
                float spec = pow(saturate(dot(N, H)), _Shininess) * _SpecularStrength;

                float3 ambient  = _AmbientStrength  * _BaseColor.rgb;
                float3 diffuse  = _DiffuseStrength  * NdotL * _BaseColor.rgb;
                float3 specular = spec * _SpecTint.rgb;

                float3 baseColor = ambient + diffuse + specular;

                // --- Рёбра low-poly ---
                float3 bary = i.barycentric;
                float3 d = fwidth(bary);
                float3 smoothed = smoothstep(0.0, d * _EdgeWidth * 100.0, bary);
                float edgeFactor = 1.0 - min(min(smoothed.x, smoothed.y), smoothed.z);
                edgeFactor = pow(edgeFactor, _EdgePower) * _EdgeIntensity;

                float3 finalColor = baseColor + _EdgeColor.rgb * edgeFactor;
                float  finalAlpha = saturate(_BaseColor.a + edgeFactor * _EdgeColor.a);

                fixed4 col = fixed4(finalColor, finalAlpha);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Transparent/Diffuse"
}