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
            output.Albedo = _Color.rgb;
            output.Metallic = 0.05;
            output.Smoothness = 0.68;
            float phase = _SparkleTime * 2.2 + dot(input.worldPos, float3(3.2, 5.2, 2.4));
            float glint = pow(saturate(0.5 + 0.5 * sin(phase)), 24);
            output.Emission = _Color.rgb * (0.29 + glint * 0.14);
        }
        ENDCG
    }
    Fallback "Standard"
}
