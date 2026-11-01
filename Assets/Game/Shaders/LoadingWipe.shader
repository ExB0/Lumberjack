Shader "Custom/UI/LoadingWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        
        _PatternColor ("Цвет узора (белый)", Color) = (1,1,1,1)
        _BgColor ("Цвет фона (черный)", Color) = (0,0,0,1)
        
        [Header(Loading Settings)]
        _Progress ("Прогресс загрузки (0-1)", Range(0, 1)) = 0
        _EdgeSoftness ("Мягкость края загрузки", Range(0.01, 0.5)) = 0.1
        
        _AlphaThreshold ("Порог четкости", Range(0.01, 0.99)) = 0.5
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

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _PatternColor;
            fixed4 _BgColor;
            float _Progress;
            float _EdgeSoftness;
            float _AlphaThreshold;
            fixed4 _TextureSampleAdd;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // 1. Читаем текстуру
                fixed4 texColor = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd);
                
                // 2. Определяем, где узор (черные линии картинки), а где фон
                float luminance = dot(texColor.rgb, float3(0.299, 0.587, 0.114));
                float isPattern = 1.0 - step(0.5, luminance); 
                
                if (texColor.a < 0.99) {
                    isPattern = step(_AlphaThreshold, texColor.a);
                }

                // 3. ЭФФЕКТ ЗАГРУЗКИ (Круговой вайп)
                float2 centerUV = IN.texcoord - 0.5;
                float angle = atan2(centerUV.y, centerUV.x);
                float normalizedAngle = (angle / (2 * 3.14159265)) + 0.5; 
                normalizedAngle = frac(normalizedAngle + 0.25); 

                float diff = normalizedAngle - _Progress;
                
                // Создаем плавную маску
                float loadingMask = 1.0 - smoothstep(-_EdgeSoftness, 0.0, diff);
                loadingMask *= smoothstep(0.0, 0.05, _Progress); 

                // 4. СМЕШИВАНИЕ (Фон виден сразу, узор зависит от маски)
                float finalPatternVisibility = isPattern * loadingMask;
                fixed4 finalColor = lerp(_BgColor, _PatternColor, finalPatternVisibility);
                
                // Применяем альфу текстуры (для сглаживания краев круга)
                finalColor.a *= texColor.a;
                
                // Умножаем на цвет компонента UI
                finalColor *= IN.color; 
                
                return finalColor;
            }
            ENDCG
        }
    }
}