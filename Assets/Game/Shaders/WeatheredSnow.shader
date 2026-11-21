Shader "Lumberjack/Weathered Snow"
{
    Properties
    {
        _MainTex ("Base texture", 2D) = "white" {}
        _Color ("Base tint", Color) = (1,1,1,1)
        _SnowColor ("Snow", Color) = (0.90,0.95,1,1)
        _Coverage ("Coverage", Range(0,1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color, _SnowColor;
        half _Coverage;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
        };

        void surf(Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz;
            half drift = sin(p.x * 3.6 + sin(p.y * 2.1)) * sin(p.y * 3.2);
            half flecks = sin(p.x * 13.1 + p.y * 8.2) * sin(p.y * 15.7);
            half upward = saturate(normalize(IN.worldNormal).y);
            half accumulation = upward * 0.72 + drift * 0.19 + flecks * 0.04;
            half threshold = lerp(0.92, 0.35, _Coverage);
            half snow = smoothstep(threshold - 0.04, threshold + 0.04, accumulation);
            fixed3 baseColor = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Albedo = lerp(baseColor, _SnowColor.rgb * (0.96 + flecks * 0.035), snow);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
