Shader "Custom/ToonWater"
{
    Properties
    {
        [Header(Colors)]
        _WaterColor ("Water Color", Color) = (0.2, 0.7, 1, 1)
        _FoamColor  ("Foam Color", Color) = (1, 1, 1, 1)

        [Header(Foam Map)]
        _FoamIntensity ("Foam Intensity", Range(0, 2)) = 1
        _FoamSoftness  ("Foam Softness", Range(0.001, 1)) = 0.15
        _FoamThickness ("Foam Search Radius (m)", Range(0.1, 10)) = 2.0

        [Header(Wave Animation)]
        _WaveSpeed   ("Wave Speed", Range(0.05, 3)) = 0.5
        _WaveWidth   ("Wave Width", Range(0.05, 1)) = 0.35
        _WaveSoftness("Wave Softness", Range(0.01, 1)) = 0.4
        _WaveGrow    ("Wave Grow (starts thin)", Range(0, 1)) = 0.7

        [Header(Voronoi Cells)]
        _CellScale    ("Cell Scale", Range(0.05, 20)) = 2.0
        _CellEdgeWidth("Cell Edge Width", Range(0.001, 0.2)) = 0.04
        _CellSoftness ("Cell Edge Softness", Range(0.001, 0.3)) = 0.02
        _CellSpeed    ("Cell Anim Speed", Range(0, 2)) = 0.2
        _CellIntensity("Cell Intensity", Range(0, 1)) = 0.7
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "IgnoreProjector"="True"
        }

        Pass
        {
            Tags { "LightMode"="Always" }

            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _FoamMap;
            float4 _FoamMapMin;
            float4 _FoamMapSize;

            fixed4 _WaterColor;
            fixed4 _FoamColor;

            float _FoamIntensity;
            float _FoamSoftness;
            float _FoamThickness;

            float _WaveSpeed;
            float _WaveWidth;
            float _WaveSoftness;
            float _WaveGrow;

            float _CellScale;
            float _CellEdgeWidth;
            float _CellSoftness;
            float _CellSpeed;
            float _CellIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            // === ХЕШ ===
            float2 Hash2(float2 p)
            {
                p = float2(
                    dot(p, float2(127.1, 311.7)),
                    dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // === ВОРОНОЙ (F2 - F1) ===
            float VoronoiEdge(float2 p)
            {
                float2 n = floor(p);
                float2 f = frac(p);

                float f1 = 8.0;
                float f2 = 8.0;

                for (int j = -1; j <= 1; j++)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2(i, j);
                        float2 o = Hash2(n + g);
                        float2 r = g - f + o;

                        float d = dot(r, r);
                        if (d < f1)
                        {
                            f2 = f1;
                            f1 = d;
                        }
                        else if (d < f2)
                        {
                            f2 = d;
                        }
                    }
                }

                return sqrt(f2) - sqrt(f1);
            }

            // === Сэмпл карты с blur ===
            float SampleFoamBlur(float2 uv)
            {
                float2 texel = 1.0 / 512.0;
                float sum = 0;
                for (int by = -1; by <= 1; by++)
                {
                    for (int bx = -1; bx <= 1; bx++)
                    {
                        sum += tex2D(_FoamMap, uv + float2(bx, by) * texel).r;
                    }
                }
                return sum / 9.0;
            }

            // === Расстояние до берега ===
            float FindShoreDistance(float2 worldPos)
            {
                float2 baseUV = (worldPos - _FoamMapMin.xy) / _FoamMapSize.xy;

                if (baseUV.x <= 0 || baseUV.x >= 1 || baseUV.y <= 0 || baseUV.y >= 1)
                    return _FoamThickness + 1;

                float centerHit = SampleFoamBlur(baseUV);
                if (centerHit > 0.4) return 0;

                float bestDistance = _FoamThickness + 1;
                const int DIRECTIONS = 16;
                const int STEPS = 16;

                for (int d = 0; d < DIRECTIONS; d++)
                {
                    float angle = (float)d / (float)DIRECTIONS * 6.2831853;
                    float2 dir = float2(cos(angle), sin(angle));

                    for (int s = 1; s <= STEPS; s++)
                    {
                        float dist = (float)s / (float)STEPS * _FoamThickness;
                        float2 pos = worldPos + dir * dist;
                        float2 uv = (pos - _FoamMapMin.xy) / _FoamMapSize.xy;

                        if (uv.x <= 0 || uv.x >= 1 || uv.y <= 0 || uv.y >= 1)
                            continue;

                        float hit = SampleFoamBlur(uv);
                        if (hit > 0.4)
                        {
                            bestDistance = min(bestDistance, dist);
                            break;
                        }
                    }
                }

                return bestDistance;
            }

            // === Соты Вороного ===
            float VoronoiCells(float2 worldPos, float time)
            {
                float2 uv = worldPos * _CellScale;
                uv += time * _CellSpeed;

                float edge = VoronoiEdge(uv);

                // Инвертируем: 1 на рёбрах, 0 внутри ячеек
                float cellEdge = 1.0 - smoothstep(
                    _CellEdgeWidth,
                    _CellEdgeWidth + _CellSoftness,
                    edge);

                return cellEdge;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 foamUV = (i.worldPos.xz - _FoamMapMin.xy) / _FoamMapSize.xy;

                float foam = 0;

                if (all(foamUV > 0) && all(foamUV < 1))
                {
                    float distToShore = FindShoreDistance(i.worldPos.xz);

                    if (distToShore < _FoamThickness)
                    {
                        float normalizedDist = saturate(distToShore / _FoamThickness);

                        // Направление: - = от центра к краям
                        float phase = _Time.y * _WaveSpeed - normalizedDist;

                        float wave = frac(phase);

                        float fadeIn  = smoothstep(0.0, _WaveSoftness, wave);
                        float fadeOut = 1.0 - smoothstep(1.0 - _WaveSoftness, 1.0, wave);

                        float growFactor = lerp(1.0, wave, _WaveGrow);
                        float dynamicWidth = _WaveWidth * growFactor;

                        float waveMask = smoothstep(0.0, dynamicWidth, fadeIn * fadeOut);

                        // === НАКЛАДЫВАЕМ ВОРОНОЙ ПОВЕРХ ===
                        float cells = VoronoiCells(i.worldPos.xz, _Time.y);
                        cells *= _CellIntensity;

                        // Смешиваем: волна + соты
                        foam = saturate(waveMask + cells * waveMask);
                    }
                }

                foam *= _FoamIntensity;

                fixed3 waterColor = _WaterColor.rgb;
                waterColor = lerp(waterColor, _FoamColor.rgb, foam * _FoamColor.a);

                float alpha = _WaterColor.a;
                alpha = max(alpha, foam);

                fixed4 col = fixed4(waterColor, alpha);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }

            ENDCG
        }
    }

    FallBack Off
}