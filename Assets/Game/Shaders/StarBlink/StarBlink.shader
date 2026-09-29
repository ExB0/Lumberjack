Shader "Custom/StarBlink"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Speed ("Animation Speed", Range(0.1, 5)) = 1.0
        _Density ("Density (Grid Size)", Range(1, 20)) = 6.0
        _Size ("Star Size", Range(0.01, 0.5)) = 0.15
        _Sharpness ("Sharpness", Range(1, 10)) = 5.0
        _Color ("Star Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        // Настройки прозрачности
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100

        Blend SrcAlpha OneMinusSrcAlpha // Альфа-смешивание
        ZWrite Off
        Cull Off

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
            float _Speed;
            float _Density;
            float _Size;
            float _Sharpness;
            float4 _Color;

            // Функция хеширования для генерации случайных чисел
            float2 hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // Функция шума для плавности
            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash2(i).x;
                float b = hash2(i + float2(1.0, 0.0)).x;
                float c = hash2(i + float2(0.0, 1.0)).x;
                float d = hash2(i + float2(1.0, 1.0)).x;
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Форма звезды (4 луча)
            float starShape(float2 uv, float size, float sharpness)
            {
                // Центрируем
                uv = abs(uv) - size;
                // Делаем лучи острыми
                float d = length(pow(uv, float2(sharpness, sharpness)));
                return 1.0 - smoothstep(0.0, 0.5, d);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Масштабируем UV для создания сетки
                float2 gridUV = i.uv * _Density;
                
                // Получаем целую часть (ячейку) и дробную часть (позицию внутри ячейки)
                float2 id = floor(gridUV);
                float2 localUV = frac(gridUV) - 0.5; // Центрируем ячейку

                // Генерируем случайные данные для этой ячейки
                float2 rand = hash2(id);
                
                // Смещаем звезду внутри ячейки (чтобы не было сетки)
                localUV -= (rand - 0.5) * 0.8;

                // Генерация времени вспышки
                // rand.x используется для смещения фазы анимации
                float timeOffset = rand.x * 10.0;
                float t = _Time.y * _Speed + timeOffset;
                
                // Циклическая анимация: 0 -> 1 -> 0
                // Используем синус, возведенный в степень для более резкой вспышки
                float blink = sin(t);
                blink = saturate(blink); // Обрезаем отрицательные значения
                blink = pow(blink, 4.0); // Делаем вспышку короче и резче

                // Если звезда не активна (blink == 0), пропускаем вычисления
                if (blink <= 0.001) return fixed4(0,0,0,0);

                // Рисуем форму звезды
                // Масштабируем размер в зависимости от вспышки (звезда растет)
                float currentSize = _Size * blink;
                
                // Сама форма
                float star = starShape(localUV, currentSize, _Sharpness);

                // Добавляем свечение (Glow)
                float glow = exp(-length(localUV) * 20.0) * 0.5;

                float finalAlpha = (star + glow) * blink;

                // Возвращаем цвет с прозрачностью
                return fixed4(_Color.rgb, finalAlpha * _Color.a);
            }
            ENDCG
        }
    }
}