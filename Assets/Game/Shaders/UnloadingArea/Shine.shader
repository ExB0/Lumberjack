Shader "UI/Shine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Shine)]
        _ShineColor ("Shine Color", Color) = (1,1,1,1)
        _ShineWidth ("Shine Width", Range(0.001, 0.5)) = 0.08
        _ShineAngle ("Shine Angle (deg)", Range(0, 360)) = 45
        _ShineSpeed ("Shine Speed", Range(0, 5)) = 1
        _ShineInterval ("Interval (pause between sweeps)", Range(0, 10)) = 2
        _ShineIntensity ("Shine Intensity", Range(0, 5)) = 1.5

        [Header(Edge Highlight)]
        _EdgeColor ("Edge Color", Color) = (1,1,1,0.6)
        _EdgeWidth ("Edge Width", Range(0.001, 0.3)) = 0.05

        // Обязательные свойства для UI-шейдеров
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
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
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
            Name "UI_SHINE"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPos : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;

            // Shine
            fixed4 _ShineColor;
            float _ShineWidth;
            float _ShineAngle;
            float _ShineSpeed;
            float _ShineInterval;
            float _ShineIntensity;

            // Edge
            fixed4 _EdgeColor;
            float _EdgeWidth;

            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.worldPos = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            // Псевдослучайное число для шума
            float rand(float2 co)
            {
                return frac(sin(dot(co, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;

                // --- Блик (shine sweep) ---
                // Поворачиваем UV на заданный угол
                float rad = radians(_ShineAngle);
                float s = sin(rad);
                float c = cos(rad);
                float2 uv = i.texcoord - 0.5;
                float2 rotated = float2(uv.x * c - uv.y * s, uv.x * s + uv.y * c);

                // Время цикла: sweep → пауза → sweep
                float cycle = _ShineSpeed > 0.0001 ? (1.0 / _ShineSpeed) : 1000.0;
                float period = cycle + _ShineInterval;
                float t = fmod(_Time.y, period) / cycle;

                // Позиция блика вдоль оси X (от -0.5 до 0.5)
                float shinePos = lerp(-0.7, 0.7, saturate(t));

                // Расстояние до центра блика
                float dist = abs(rotated.x - shinePos);
                float shineMask = smoothstep(_ShineWidth, 0.0, dist);

                // Умножаем на альфу спрайта, чтобы блик не вылезал за границы
                float alphaMask = color.a;
                fixed4 shine = _ShineColor * shineMask * _ShineIntensity * alphaMask;

                // --- Подсветка краёв (edge highlight) ---
                // Берём разницу между альфой спрайта в центре и по краям
                float2 texelSize = float2(1.0 / 256.0, 1.0 / 256.0); // примерный размер тексела
                float aUp    = tex2D(_MainTex, i.texcoord + float2(0,  texelSize.y)).a;
                float aDown  = tex2D(_MainTex, i.texcoord + float2(0, -texelSize.y)).a;
                float aLeft  = tex2D(_MainTex, i.texcoord + float2(-texelSize.x, 0)).a;
                float aRight = tex2D(_MainTex, i.texcoord + float2( texelSize.x, 0)).a;

                // Градиент альфы: где альфа падает — там край
                float edge = 1.0 - min(min(aUp, aDown), min(aLeft, aRight));
                edge = smoothstep(0.0, _EdgeWidth, edge) * color.a;

                fixed4 edgeColor = _EdgeColor * edge;

                // --- Итоговый цвет ---
                color.rgb += shine.rgb + edgeColor.rgb;
                color.a    = saturate(color.a + shine.a + edgeColor.a * 0.5);

                // UI-клиппинг (маска RectMask2D)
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
}