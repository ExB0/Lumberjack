Shader "UI/LowPolyFacets"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Fill)]
        _FillAmount ("Fill Amount", Range(0,1)) = 0.5
        _FillDirection ("Direction (0=H, 1=V)", Float) = 0
        _FillEdgeSoftness ("Edge Softness", Range(0, 0.1)) = 0.01

        [Header(Facets)]
        _CellColor ("Cell Color", Color) = (1, 1, 1, 0.25)
        _LineColor ("Line Color", Color) = (1, 1, 1, 1)
        _FacetScale ("Facet Scale", Range(1, 50)) = 6
        _LineWidth ("Line Width", Range(0.001, 0.3)) = 0.06
        _LineIntensity ("Line Intensity", Range(0, 5)) = 1.5

        [Header(Shimmer)]
        _ShimmerSpeed ("Shimmer Speed", Range(0, 5)) = 0.4
        _ShimmerStrength ("Shimmer Strength", Range(0, 2)) = 0.4
        _DriftSpeed ("Drift Speed (UV shift)", Range(0, 1)) = 0.05

        // Стандартные UI-свойства
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "UI_LOWPOLYFACETS"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
                float4 color  : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float2 uv       : TEXCOORD0;
                float4 color    : COLOR;
                float4 worldPos : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;

            float _FillAmount;
            float _FillDirection;
            float _FillEdgeSoftness;

            fixed4 _CellColor;
            fixed4 _LineColor;
            float _FacetScale;
            float _LineWidth;
            float _LineIntensity;

            float _ShimmerSpeed;
            float _ShimmerStrength;
            float _DriftSpeed;

            float4 _ClipRect;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.worldPos = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            // --- Одна линия сетки ---
            // Возвращает 1 у линии, 0 между линиями
            float gridLine(float2 uv, float width)
            {
                float2 g = abs(frac(uv) - 0.5);
                float d = min(g.x, g.y);
                return 1.0 - smoothstep(0.0, width, d);
            }

            // --- Треугольная сетка ---
            // Комбинирует две повёрнутые сетки → даёт ромбы/треугольники
            float triangularGrid(float2 uv, float width)
            {
                // Угол между слоями сетки
                const float angle = 0.5236; // 30 градусов в радианах
                float s = sin(angle);
                float c = cos(angle);

                // Слой 1: обычная сетка
                float g1 = gridLine(uv, width);

                // Слой 2: та же сетка, повёрнутая на 30°
                float2 ruv = float2(uv.x * c - uv.y * s,
                                    uv.x * s + uv.y * c);
                float g2 = gridLine(ruv, width);

                // Объединяем — где есть линия хоть в одном слое
                return max(g1, g2);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // --- Базовый цвет спрайта ---
                fixed4 tex = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                fixed4 color = tex * i.color;

                // --- Заливка ---
                float fillCoord = lerp(i.uv.x, i.uv.y, _FillDirection);
                float fillMask = smoothstep(_FillAmount + _FillEdgeSoftness,
                                            _FillAmount - _FillEdgeSoftness,
                                            fillCoord);
                color.a *= fillMask;

                // --- Треугольные грани ---
                // Анимированный сдвиг UV — «шевеление» граней
                float2 facetUV = i.uv * _FacetScale;
                facetUV.x += _Time.y * _DriftSpeed;
                facetUV.y += _Time.y * _DriftSpeed * 0.5;

                // Ширина линии нормируется на масштаб, чтобы
                // толщина была одинаковой при разном FacetScale
                float width = _LineWidth * 0.5;

                // Считаем сетку
                float lineMask = triangularGrid(facetUV, width);

                // Применяем только в области заливки
                lineMask *= fillMask;

                // --- Мерцание ---
                // Дёшево: используем sin по координате + времени
                float shimmer = 1.0 + _ShimmerStrength *
                    sin(_Time.y * _ShimmerSpeed * 3.0 + facetUV.x * 1.7 + facetUV.y * 2.3);
                lineMask *= shimmer * _LineIntensity;

                // Внутренность ячейки (там где нет линии)
                float cellMask = (1.0 - lineMask) * fillMask;

                // --- Смешивание ---
                // Внутренность — CellColor
                color.rgb = lerp(color.rgb, _CellColor.rgb, cellMask * _CellColor.a);

                // Линии — LineColor
                color.rgb += _LineColor.rgb * lineMask * _LineColor.a;
                color.a = saturate(color.a + lineMask * _LineColor.a);

                // --- UI-клиппинг ---
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPos.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }

    Fallback "UI/Default"
}