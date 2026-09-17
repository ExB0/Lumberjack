Shader "Custom/UIOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        // Параметры обводки
        _OutlineColor ("Outline Color", Color) = (1, 0.8, 0, 1) // Золотой по умолчанию
        _OutlineWidth ("Outline Width", Range(0, 10)) = 2.0
        _OutlineAlphaThreshold ("Alpha Threshold", Range(0, 1)) = 0.1
        
        // Управляющий параметр (0 = выкл, 1 = вкл)
        _OutlineIntensity ("Outline Intensity", Range(0, 1)) = 0.0
        
        // Стандартные параметры UI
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
            Name "OUTLINE"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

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
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize; // Размер текселя для выборки соседних пикселей
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            
            fixed4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineAlphaThreshold;
            float _OutlineIntensity;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // 1. Получаем оригинальный цвет спрайта
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                // 2. Логика обводки (работает только если _OutlineIntensity > 0)
                if (_OutlineIntensity > 0.001)
                {
                    // Вычисляем смещение в UV-координатах на основе ширины обводки
                    float2 offset = _MainTex_TexelSize.xy * _OutlineWidth;

                    // Сэмплируем 4 соседних пикселя (сверху, снизу, слева, справа)
                    half4 up    = tex2D(_MainTex, IN.texcoord + float2(0, offset.y));
                    half4 down  = tex2D(_MainTex, IN.texcoord - float2(0, offset.y));
                    half4 left  = tex2D(_MainTex, IN.texcoord - float2(offset.x, 0));
                    half4 right = tex2D(_MainTex, IN.texcoord + float2(offset.x, 0));

                    // Находим максимальную альфу среди соседей
                    half maxAlpha = max(max(up.a, down.a), max(left.a, right.a));

                    // Если соседний пиксель непрозрачный, а текущий — прозрачный, значит это край
                    if (maxAlpha > _OutlineAlphaThreshold && color.a < 0.5)
                    {
                        color.rgb = lerp(color.rgb, _OutlineColor.rgb, _OutlineIntensity);
                        color.a = max(color.a, _OutlineColor.a * _OutlineIntensity);
                    }
                }

                // 3. Стандартная обрезка UI (маска)
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                return color;
            }
            ENDCG
        }
    }
}