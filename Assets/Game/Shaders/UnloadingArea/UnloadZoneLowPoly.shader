Shader "Custom/UnloadZoneLowPoly"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _FillAmount ("Fill Amount (0 to 1)", Range(0, 1)) = 0.0
        
        _EmptyColor ("Empty Zone Color", Color) = (0.8, 0.2, 0.2, 1) // Красный
        _FilledColor ("Filled Zone Color", Color) = (0.2, 0.8, 0.2, 1) // Зеленый
        _BorderColor ("Border Color", Color) = (0.1, 0.1, 0.1, 1) // Темный для швов
        
        _GridSize ("Grid Size (X, Y)", Vector) = (10, 10, 0, 0) // Количество плиток
        _BorderWidth ("Border Width", Range(0, 0.5)) = 0.05
        _Randomness ("Randomness", Range(0, 1)) = 0.5 // Насколько хаотично заполняется
        _FacetStrength ("Facet Strength", Range(0, 1)) = 0.5 // Сила эффекта граней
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
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _FillAmount;
            fixed4 _EmptyColor;
            fixed4 _FilledColor;
            fixed4 _BorderColor;
            float4 _GridSize;
            float _BorderWidth;
            float _Randomness;
            float _FacetStrength;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Простая функция шума для рандомизации плиток
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. Разбиваем UV на сетку
                float2 gridUV = i.uv * _GridSize.xy;
                float2 cellID = floor(gridUV); // ID текущей ячейки
                float2 cellUV = frac(gridUV);  // Локальные координаты внутри ячейки (0..1)

                // 2. Генерируем случайное значение для каждой ячейки
                float randomVal = hash21(cellID);
                
                // 3. Определяем, заполнена ли ячейка
                // Используем _Randomness, чтобы смешать случайность и порядок (снизу вверх)
                // Если _Randomness = 0, заполняется снизу вверх. Если 1 — полностью случайно.
                float threshold = lerp(i.uv.y, randomVal, _Randomness);
                
                // Плитка "включается", если порог меньше текущего заполнения
                // Используем step для резкого переключения (Low Poly стиль)
                float isFilled = step(threshold, _FillAmount);

                // 4. Создаем эффект граней (Low Poly) внутри ячейки
                // Используем локальные UV и нормали, чтобы сделать псевдо-объем
                float2 facetDir = cellUV - 0.5;
                float facetLight = dot(normalize(float3(facetDir, 1.0)), normalize(float3(0.5, 0.5, 1.0)));
                
                // Квантуем свет (делаем грани резкими)
                facetLight = floor(facetLight * 3.0) / 3.0; 
                
                // Смешиваем с мировой нормалью, чтобы зона реагировала на свет сцены
                float lightFromNormal = dot(i.worldNormal, float3(0, 1, 0)) * 0.5 + 0.5;
                
                // Итоговое освещение грани
                float finalFacet = lerp(lightFromNormal, facetLight, _FacetStrength);

                // 5. Смешиваем цвета
                // Базовый цвет: пустой или заполненный
                fixed4 baseColor = lerp(_EmptyColor, _FilledColor, isFilled);
                
                // Применяем эффект граней к цвету (затемняем или осветляем)
                baseColor.rgb *= (0.7 + finalFacet * 0.3);

                // 6. Рисуем границы (швы) между плитками
                // Находим расстояние до края ячейки
                float2 borderDist = min(cellUV, 1.0 - cellUV);
                float border = min(borderDist.x, borderDist.y);
                
                // Если мы близко к краю, рисуем цвет границы
                float borderMask = step(border, _BorderWidth);
                
                // Смешиваем с цветом границы
                fixed4 finalColor = lerp(baseColor, _BorderColor, borderMask);

                // Дополнительно: можно добавить свечение для заполненных плиток
                // finalColor.rgb += _FilledColor.rgb * isFilled * 0.2;

                return finalColor;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}