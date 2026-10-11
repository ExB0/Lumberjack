Shader "Lumberjack/Magic Crystal Ground"
{
    Properties
    {
        _MainTex ("Grass Texture", 2D) = "white" {}
        _GrassTint ("Grass Tint", Color) = (0.82, 0.9, 0.78, 1)
        _GrassTiling ("Grass Tiling", Range(1, 100)) = 50
        _GroundColor ("Deep Moss", Color) = (0.12, 0.19, 0.16, 1)
        _FacetColor ("Stone Facets", Color) = (0.29, 0.39, 0.33, 1)
        _CrystalColor ("Crystal Veins", Color) = (0.08, 0.86, 0.88, 1)
        _VioletColor ("Violet Accents", Color) = (0.48, 0.20, 0.88, 1)
        _CellScale ("Facet Size", Range(0.08, 1.5)) = 0.32
        _VeinWidth ("Vein Width", Range(0.005, 0.12)) = 0.038
        _VeinSoftness ("Vein Softness", Range(0.005, 0.15)) = 0.045
        _EmissionStrength ("Crystal Glow", Range(0, 4)) = 1.45
        _PulseSpeed ("Pulse Speed", Range(0, 5)) = 1.15
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows
        #pragma target 3.0

        #include "UnityCG.cginc"

        sampler2D _MainTex;
        fixed4 _GrassTint;
        float _GrassTiling;
        fixed4 _GroundColor;
        fixed4 _FacetColor;
        fixed4 _CrystalColor;
        fixed4 _VioletColor;
        float _CellScale;
        float _VeinWidth;
        float _VeinSoftness;
        float _EmissionStrength;
        float _PulseSpeed;

        struct Input
        {
            float3 worldPos;
            float2 uv_MainTex;
        };

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            // World-space cells keep the pattern consistent across this large island.
            // `point` is a reserved HLSL keyword on Unity's Metal backend.
            float2 cellPosition = IN.worldPos.xz * _CellScale;
            float2 baseCell = floor(cellPosition);
            float2 local = frac(cellPosition);

            float nearest = 10.0;
            float nextNearest = 10.0;
            float2 nearestCell = 0.0;

            // A small Voronoi neighborhood creates broad, irregular low-poly plates.
            [unroll]
            for (int y = -1; y <= 1; y++)
            {
                [unroll]
                for (int x = -1; x <= 1; x++)
                {
                    float2 offset = float2(x, y);
                    float2 cell = baseCell + offset;
                    float2 jitter = 0.18 + 0.64 * float2(Hash21(cell), Hash21(cell + 17.17));
                    float distanceToCell = length(offset + jitter - local);

                    if (distanceToCell < nearest)
                    {
                        nextNearest = nearest;
                        nearest = distanceToCell;
                        nearestCell = cell;
                    }
                    else if (distanceToCell < nextNearest)
                    {
                        nextNearest = distanceToCell;
                    }
                }
            }

            float cellShade = Hash21(nearestCell + 6.73);
            fixed3 grass = tex2D(_MainTex, IN.uv_MainTex * _GrassTiling).rgb * _GrassTint.rgb;
            fixed3 ground = grass * lerp(0.86, 1.12, cellShade);

            // Voronoi borders become broken, glowing mineral seams rather than a uniform grid.
            float edgeDistance = nextNearest - nearest;
            float vein = 1.0 - smoothstep(_VeinWidth, _VeinWidth + _VeinSoftness, edgeDistance);
            float seamVariation = Hash21(floor(cellPosition * 2.1) + nearestCell * 0.31);
            vein *= smoothstep(0.18, 0.88, seamVariation);

            float violet = step(0.84, Hash21(nearestCell + 91.7));
            fixed3 crystal = lerp(_CrystalColor.rgb, _VioletColor.rgb, violet);
            float travelingPulse = 0.76 + 0.24 * sin(_Time.y * _PulseSpeed + dot(IN.worldPos.xz, float2(0.37, 0.23)) + cellShade * 6.28318);

            o.Albedo = lerp(ground, _GroundColor.rgb, vein * 0.22);
            o.Emission = crystal * vein * travelingPulse * _EmissionStrength;
            o.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
