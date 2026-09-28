Shader "Custom/UnloadZonePit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _FillAmount ("Fill Amount (0 to 1)", Range(0, 1)) = 0.0
        
        _PitColor ("Pit Color (Empty)", Color) = (0.15, 0.12, 0.1, 1) // Темно-коричневый (дно ямы)
        _EdgeColor ("Pit Edge Color", Color) = (0.4, 0.3, 0.2, 1) // Светло-коричневый (края ямы)
        _ResourceColor ("Resource Color (Filled)", Color) = (0.5, 0.45, 0.35, 1) // Цвет камней/ресурсов
        _ResourceHighlight ("Resource Highlight", Color) = (0.7, 0.65, 0.5, 1) // Блик на камнях
        
        _GridSize ("Grid Size (X, Y)", Vector) = (8, 8, 0, 0) // Количество "камней"
        _PitDepth ("Pit Depth", Range(0, 1)) = 0.6 // Глубина ямы (насколько темный центр)
        _Randomness ("Randomness", Range(0, 1)) = 0.7 // Хаос заполнения
        _ResourceScale ("Resource Scale", Range(0.1, 1)) = 0.8 // Размер камней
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

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _FillAmount;
            fixed4 _PitColor;
            fixed4 _EdgeColor;
            fixed4 _ResourceColor;
            fixed4 _ResourceHighlight;
            float4 _GridSize;
            float _PitDepth;
            float _Randomness;
            float _ResourceScale;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            // Шум для рандомизации
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Функция для рисования Low Poly "камня" (треугольника) внутри ячейки
            float drawRock(float2 cellUV, float seed)
            {
                // Смещаем центр камня случайно
                float2 offset = float2(hash21(float2(seed, 0.0)), hash21(float2(0.0, seed))) - 0.5;
                offset *= 0.3; // Не слишком сильно смещаем
                
                float2 p = cellUV - 0.5 - offset;
                
                // Вращаем камень случайно
                float angle = hash21(float2(seed, 1.0)) * 6.2831;
                float s = sin(angle);
                float c = cos(angle);
                p = float2(p.x * c - p.y * s, p.x * s + p.y * c);
                
                // Рисуем треугольник (Low Poly камень)
                // Используем расстояние до центра и простую форму
                float d = length(p);
                
                // Делаем треугольную форму через поворот на 3 стороны
                float tri = 0.0;
                for (int i = 0; i < 3; i++)
                {
                    float a = (float)i * 2.0944; // 120 градусов
                    float2 dir = float2(cos(a), sin(a));
                    float proj = dot(p, dir);
                    tri = max(tri, proj);
                }
                
                // Размер камня
                float rockSize = _ResourceScale * 0.5;
                
                // Маска камня (1 внутри, 0 снаружи)
                float rockMask = 1.0 - smoothstep(rockSize - 0.05, rockSize + 0.05, tri);
                
                return rockMask;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. Базовый цвет ямы (градиент от края к центру)
                float2 centeredUV = i.uv - 0.5;
                float distFromCenter = length(centeredUV) * 2.0; // 0 в центре, 1 на краях
                
                // Чем ближе к центру, тем темнее (глубже)
                float pitDepthFactor = lerp(1.0 - _PitDepth, 1.0, distFromCenter);
                
                // Смешиваем цвет дна и краев
                fixed4 pitColor = lerp(_PitColor, _EdgeColor, distFromCenter);
                pitColor.rgb *= pitDepthFactor;

                // 2. Разбиваем на сетку для "камней"
                float2 gridUV = i.uv * _GridSize.xy;
                float2 cellID = floor(gridUV);
                float2 cellUV = frac(gridUV);

                // 3. Определяем, должен ли появиться камень в этой ячейке
                float randomVal = hash21(cellID);
                
                // Порог заполнения: смесь случайности и расстояния от центра
                // Чем ближе к центру, тем раньше появляется камень
                float distanceThreshold = distFromCenter; // 0 в центре, 1 на краях
                float threshold = lerp(distanceThreshold, randomVal, _Randomness);
                
                // Камень появляется, если порог меньше текущего заполнения
                float isFilled = step(threshold, _FillAmount);

                // 4. Рисуем сам камень (Low Poly треугольник)
                float rockMask = drawRock(cellUV, randomVal);
                
                // Комбинируем: камень виден только если ячейка заполнена
                float finalRockMask = rockMask * isFilled;

                // 5. Добавляем блик на камень (для объема)
                // Используем локальные UV для создания градиента внутри камня
                float2 rockGradient = cellUV - 0.5;
                float highlight = dot(normalize(float3(rockGradient, 1.0)), normalize(float3(0.5, 0.5, 1.0)));
                highlight = floor(highlight * 3.0) / 3.0; // Квантуем для Low Poly
                
                fixed4 rockColor = lerp(_ResourceColor, _ResourceHighlight, highlight);

                // 6. Смешиваем всё вместе
                fixed4 finalColor = lerp(pitColor, rockColor, finalRockMask);

                // 7. Затемняем швы между ячейками (для четкости сетки)
                float2 borderDist = min(cellUV, 1.0 - cellUV);
                float border = min(borderDist.x, borderDist.y);
                float borderMask = smoothstep(0.0, 0.02, border); // Резкая граница
                
                // Если это не камень, затемняем края ячейки (эффект земли)
                finalColor.rgb *= lerp(0.8, 1.0, borderMask);

                return finalColor;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}