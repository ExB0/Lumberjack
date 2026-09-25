Shader "Custom/ToonWater"
{
    Properties
    {
        _BaseColor ("Основной цвет воды", Color) = (0.25, 0.65, 0.85, 1)
        _DeepColor ("Цвет глубины", Color) = (0.05, 0.25, 0.5, 1)

        _NoiseTex ("Текстура шума (тайл)", 2D) = "white" {}
        _WaveSpeed ("Скорость волн", Vector) = (0.05, 0.08, 0, 0)
        _WaveScale ("Масштаб волн", Range(0.1, 10)) = 1

        _BandCount ("Количество полос", Range(1, 8)) = 3
        _BandSoftness ("Мягкость полос", Range(0.001, 0.5)) = 0.05

        _FoamColor ("Цвет пены", Color) = (1, 1, 1, 1)
        _FoamThreshold ("Порог пены", Range(0, 1)) = 0.7
        _FoamSpeed ("Скорость пены", Vector) = (-0.03, 0.05, 0, 0)

        _EdgeFade ("Затухание по краям", Range(0, 5)) = 1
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

            sampler2D _NoiseTex;
            float4 _NoiseTex_ST;

            fixed4 _BaseColor;
            fixed4 _DeepColor;
            float4 _WaveSpeed;
            float _WaveScale;

            float _BandCount;
            float _BandSoftness;

            fixed4 _FoamColor;
            float _FoamThreshold;
            float4 _FoamSpeed;

            float _EdgeFade;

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
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _NoiseTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Мультяшная постеризация: значение превращается в дискретные полосы
            float toonBand(float value, float bands, float softness)
            {
                float stepped = floor(value * bands) / bands;
                float f = frac(value * bands);
                float smoothF = smoothstep(0.5 - softness, 0.5 + softness, f);
                return saturate(stepped + smoothF / bands);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Две текстуры шума, движущиеся в разных направлениях
                float2 uv1 = i.uv * _WaveScale + _Time.y * _WaveSpeed.xy;
                float2 uv2 = i.uv * _WaveScale * 0.7 - _Time.y * _WaveSpeed.xy * 0.6;

                float noise1 = tex2D(_NoiseTex, uv1).r;
                float noise2 = tex2D(_NoiseTex, uv2).r;
                float wave = (noise1 + noise2) * 0.5;

                // Мультяшная постеризация волн — дискретные полосы
                float banded = toonBand(wave, _BandCount, _BandSoftness);

                // Смешиваем основной цвет и цвет глубины по полосам
                fixed3 waterColor = lerp(_DeepColor.rgb, _BaseColor.rgb, banded);

                // Пена: тонкие яркие полосы поверх воды
                float2 foamUV = i.uv * _WaveScale * 1.5 + _Time.y * _FoamSpeed.xy;
                float foamNoise = tex2D(_NoiseTex, foamUV).r;
                float foam = smoothstep(_FoamThreshold, _FoamThreshold + 0.05, foamNoise);
                waterColor = lerp(waterColor, _FoamColor.rgb, foam * _FoamColor.a);

                // Лёгкое затухание по краям через мировой Y (без камеры)
                float edge = saturate(abs(i.worldNormal.y) * _EdgeFade);
                waterColor *= lerp(0.8, 1.0, edge);

                // Прозрачность постоянная, без зависимости от камеры
                return fixed4(waterColor, _BaseColor.a);
            }
            ENDCG
        }
    }
    FallBack "Transparent/Diffuse"
}