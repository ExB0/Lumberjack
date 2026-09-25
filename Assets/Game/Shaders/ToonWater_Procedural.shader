Shader "Custom/ToonWater"
{
    Properties
    {
        _WaterColor ("Цвет воды", Color) = (0.25, 0.65, 0.85, 0.7)
        _DeepColor ("Цвет глубины", Color) = (0.05, 0.25, 0.5, 1)
        _FoamColor ("Цвет пены", Color) = (1, 1, 1, 1)

        // Текстура
        _MainTex ("Текстура воды (тайл)", 2D) = "white" {}
        _TexScale ("Масштаб текстуры", Range(0.1, 20)) = 4
        _TexSpeed ("Скорость текстуры", Vector) = (0.05, 0.08, 0, 0)
        _TexInfluence ("Влияние текстуры", Range(0, 1)) = 0.5

        _BandCount ("Полос мультяшности", Range(1, 6)) = 3
        _BandSoftness ("Мягкость полос", Range(0.001, 0.5)) = 0.05
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            fixed4 _WaterColor;
            fixed4 _DeepColor;
            fixed4 _FoamColor;

            float _TexScale;
            float4 _TexSpeed;
            float _TexInfluence;

            float _BandCount;
            float _BandSoftness;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            // Мультяшная постеризация
            float toonBand(float value, float bands, float softness)
            {
                float stepped = floor(value * bands) / bands;
                float f = frac(value * bands);
                float smoothF = smoothstep(0.5 - softness, 0.5 + softness, f);
                return saturate(stepped + smoothF / bands);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Два слоя текстуры, движутся в разных направлениях
                float2 uv1 = i.uv * _TexScale + _Time.y * _TexSpeed.xy;
                float2 uv2 = i.uv * _TexScale * 0.7 - _Time.y * _TexSpeed.xy * 0.6;
                float texValue = (tex2D(_MainTex, uv1).r + tex2D(_MainTex, uv2).r) * 0.5;

                // Мультяшная постеризация текстуры
                float bandedTex = toonBand(texValue, _BandCount, _BandSoftness);

                // Основной цвет воды
                fixed3 waterColor = lerp(_DeepColor.rgb, _WaterColor.rgb, 0.5);

                // Влияние текстуры на цвет (яркость)
                waterColor = lerp(waterColor, waterColor * (0.7 + 0.6 * bandedTex), _TexInfluence);

                // Пена: белые пятна там, где текстура яркая
                float foam = smoothstep(0.75, 0.95, bandedTex);
                waterColor = lerp(waterColor, _FoamColor.rgb, foam * _FoamColor.a);

                return fixed4(waterColor, _WaterColor.a);
            }
            ENDCG
        }
    }
    FallBack "Transparent/Diffuse"
}