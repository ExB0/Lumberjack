Shader "Custom/ShatteredGlass"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        
        // Цвета осколков
        _Color1 ("Light Color", Color) = (0.9, 0.9, 1.0, 1)
        _Color2 ("Dark Color", Color) = (0.3, 0.4, 0.6, 1)
        _HighlightColor ("Highlight Color", Color) = (1.0, 1.0, 1.0, 1)
        
        // Параметры разбиения
        _Scale ("Shatter Scale", Range(1, 30)) = 10.0
        _RandomSeed ("Random Seed", Float) = 0.0
        
        // Параметры движения (шевеления)
        _WobbleSpeed ("Wobble Speed", Range(0, 5)) = 1.0
        _WobbleAmount ("Wobble Amount", Range(0, 0.5)) = 0.1
        
        // Параметры бликов
        _ShineSpeed ("Shine Speed", Range(0, 10)) = 3.0
        _ShineWidth ("Shine Width", Range(0.01, 0.5)) = 0.1
        _ShineIntensity ("Shine Intensity", Range(0, 2)) = 1.0
        
        // Параметры "поломки"
        _BreakAmount ("Break Amount (0=whole, 1=broken)", Range(0, 1)) = 0.0
        _BreakForce ("Break Force", Range(0, 2)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        Blend SrcAlpha OneMinusSrcAlpha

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
                float3 worldPos : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            
            fixed4 _Color1;
            fixed4 _Color2;
            fixed4 _HighlightColor;
            
            float _Scale;
            float _RandomSeed;
            float _WobbleSpeed;
            float _WobbleAmount;
            float _ShineSpeed;
            float _ShineWidth;
            float _ShineIntensity;
            float _BreakAmount;
            float _BreakForce;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Функция шума
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Функция 2D шума для "шевеления"
            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Функция определения осколка (треугольника)
            // Возвращает ID осколка и локальные координаты внутри него
            void getShatterData(float2 uv, out float2 shardID, out float2 localUV, out float isUpper)
            {
                float2 gridUV = uv * _Scale;
                float2 cellID = floor(gridUV);
                float2 cellUV = frac(gridUV);
                
                // Определяем, в каком треугольнике мы находимся
                isUpper = step(1.0, cellUV.x + cellUV.y);
                
                // Уникальный ID для каждого треугольника
                shardID = cellID;
                shardID.x += isUpper * 0.5;
                
                // Локальные координаты внутри треугольника
                // Для верхнего треугольника: (1-x, 1-y), для нижнего: (x, y)
                localUV = lerp(cellUV, 1.0 - cellUV, isUpper);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. Получаем данные об осколке
                float2 shardID;
                float2 localUV;
                float isUpper;
                getShatterData(i.uv, shardID, localUV, isUpper);
                
                // 2. Генерируем случайные параметры для каждого осколка
                float randomVal = hash21(shardID + _RandomSeed);
                float randomVal2 = hash21(shardID + _RandomSeed + 0.5);
                float randomVal3 = hash21(shardID + _RandomSeed + 1.5);
                
                // 3. "Шевеление" (Wobble) - осколки слегка смещаются
                float time = _Time.y * _WobbleSpeed;
                
                // Смещение осколка
                float2 wobbleOffset = float2(
                    noise2D(shardID * 5.0 + time) - 0.5,
                    noise2D(shardID * 5.0 + time + 100.0) - 0.5
                ) * _WobbleAmount;
                
                // Вращение осколка
                float wobbleRotation = (noise2D(shardID * 3.0 + time * 0.5) - 0.5) * _WobbleAmount * 2.0;
                
                // Применяем смещение к локальным координатам
                float2 wobbledUV = localUV + wobbleOffset;
                
                // Применяем вращение
                float s = sin(wobbleRotation);
                float c = cos(wobbleRotation);
                float2 rotatedUV = float2(
                    wobbledUV.x * c - wobbledUV.y * s,
                    wobbledUV.x * s + wobbledUV.y * c
                );
                
                // 4. "Поломка" (Break) - осколки разлетаются
                float breakOffset = _BreakAmount * _BreakForce;
                float2 breakDir = normalize(shardID - _Scale * 0.5) * breakOffset;
                float2 finalUV = rotatedUV + breakDir;
                
                // 5. Определяем цвет осколка
                fixed4 shardColor = lerp(_Color1, _Color2, randomVal);
                
                // 6. Блики (Shine) - движущийся блик по поверхности осколка
                // Блик движется по направлению от центра осколка
                float2 shineDir = normalize(localUV - 0.5);
                float shinePos = dot(localUV, shineDir);
                
                // Движение блика во времени
                float shineTime = _Time.y * _ShineSpeed + randomVal * 10.0;
                float shinePhase = frac(shineTime);
                
                // Блик - это узкая полоса, которая проходит через осколок
                float shine = 1.0 - smoothstep(0.0, _ShineWidth, abs(shinePos - (shinePhase * 2.0 - 1.0)));
                shine *= _ShineIntensity;
                
                // Добавляем блик к цвету
                shardColor.rgb += _HighlightColor.rgb * shine * (0.5 + randomVal2 * 0.5);
                
                // 7. Эффект граней (Low Poly) внутри осколка
                float2 facetDir = localUV - 0.5;
                float facetLight = dot(normalize(float3(facetDir, 1.0)), normalize(float3(0.5, 0.5, 1.0)));
                facetLight = floor(facetLight * 3.0) / 3.0;
                shardColor.rgb *= (0.8 + facetLight * 0.2);
                
                // 8. Прозрачность (альфа) - осколки становятся прозрачнее при поломке
                float alpha = 1.0 - _BreakAmount * 0.5;
                
                // 9. Края осколков (для четкости)
                float edgeDist = min(localUV.x, localUV.y);
                float edge = smoothstep(0.0, 0.05, edgeDist);
                shardColor.rgb *= lerp(0.5, 1.0, edge);
                
                return fixed4(shardColor.rgb, alpha);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}