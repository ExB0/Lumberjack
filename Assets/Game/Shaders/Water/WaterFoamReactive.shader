Shader "Custom/ToonWaterFoam"
{
    Properties
    {
        _BaseColor ("Base Water Color", Color) = (0.2, 0.6, 1.0, 1)
        _FoamColor ("Foam Color", Color) = (1, 1, 1, 1)
        _FoamMap ("Foam Map (R)", 2D) = "black" {}
        
        // Настройки сужения (Squeeze)
        _FoamThreshold ("Foam Threshold", Range(0, 1)) = 0.5
        _FoamWidth ("Foam Width (Squeeze)", Range(0.01, 0.5)) = 0.1
        
        // Настройки мультяшности
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineThickness ("Outline Thickness", Range(0, 0.1)) = 0.02
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="ForwardBase" }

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
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
            };

            fixed4 _BaseColor;
            fixed4 _FoamColor;
            sampler2D _FoamMap;
            float4 _FoamMap_ST;
            float _FoamThreshold;
            float _FoamWidth;
            fixed4 _OutlineColor;
            float _OutlineThickness;

            // Глобальные переменные из FoamBaker
            float4 _FoamMapMin;
            float4 _FoamMapSize;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. Получаем координаты для карты пены
                float2 foamUV = (i.worldPos.xz - _FoamMapMin.xy) / _FoamMapSize.xy;
                
                // 2. Сэмплируем карту пены (из FoamBaker)
                float foamMask = tex2D(_FoamMap, foamUV).r;

                // 3. Эффект "Сужения" (Squeeze) - делаем четкую границу
                // Чем ближе к берегу (foamMask -> 1), тем больше пены.
                // _FoamThreshold сдвигает границу, _FoamWidth задает ширину полосы пены.
                float foamEdge = smoothstep(_FoamThreshold - _FoamWidth, _FoamThreshold + _FoamWidth, foamMask);

                // 4. Мультяшный стиль: используем step для создания резкой границы
                // Если foamEdge > 0.5, то это пена (1), иначе вода (0).
                // Но для плавности оставим smoothstep, просто сделаем переход очень узким.
                float toonFoam = step(0.5, foamEdge);

                // 5. Добавляем обводку (Outline) по краям пены для мультяшности
                // Если мы на границе пены, рисуем черный контур.
                float outline = 1.0 - smoothstep(0.0, _OutlineThickness, abs(foamEdge - 0.5));
                
                // 6. Смешиваем цвета
                fixed3 waterColor = _BaseColor.rgb;
                fixed3 foamColor = _FoamColor.rgb;
                
                // Основной цвет: вода или пена
                fixed3 finalColor = lerp(waterColor, foamColor, toonFoam);
                
                // Добавляем обводку (черный контур)
                finalColor = lerp(finalColor, _OutlineColor.rgb, outline * 0.5);

                // 7. Простое освещение (Toon Lighting)
                // Используем нормаль для создания плоского освещения
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float NdotL = dot(i.worldNormal, lightDir);
                // Квантуем освещение (мультяшный эффект)
                float toonLight = step(0.5, NdotL) * 0.5 + 0.5;
                
                finalColor *= toonLight;

                // 8. Прозрачность
                float alpha = _BaseColor.a;
                // Пена делает воду непрозрачной
                alpha = lerp(alpha, 1.0, toonFoam);

                return fixed4(finalColor, alpha);
            }
            ENDCG
        }
    }
}