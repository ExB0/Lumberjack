Shader "LumberJack/Blue Crystal Facet"
{
    Properties
    {
        _Color ("Facet Color", Color) = (0.1, 0.4, 1, 1)
        [HideInInspector] _SparkleTime ("Sparkle Time", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        fixed4 _Color;
        float _SparkleTime;
        struct Input { float3 worldPos; };
        void surf(Input input, inout SurfaceOutputStandard output)
        {
            fixed3 sapphire = _Color.rgb * fixed3(0.60, 0.68, 1.0);
            output.Albedo = sapphire;
            output.Metallic = 0.05;
            output.Smoothness = 0.82;
            float phase = _SparkleTime * 2.2 + dot(input.worldPos, float3(3.2, 5.2, 2.4));
            float glint = pow(saturate(0.5 + 0.5 * sin(phase)), 24);
            output.Emission = sapphire * 0.22 + fixed3(0.17, 0.45, 1.0) * glint * 0.27;
        }
        ENDCG
    }
    Fallback "Standard"
}
