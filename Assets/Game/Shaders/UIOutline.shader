Shader "Custom/UIOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _OutlineColor ("Outline Color", Color) = (1, 0.8, 0, 1)
        _OutlineWidth ("Outline Width (px)", Range(0, 20)) = 3.0
        _OutlineIntensity ("Outline Intensity", Range(0, 1)) = 0.0
        _OutlineAlphaThreshold ("Alpha Threshold", Range(0, 1)) = 0.1

        _BlurStrength ("Blur Strength (px)", Range(0, 10)) = 2.0
        _BlurRings ("Blur Rings", Range(1, 6)) = 3

        _Padding ("Padding (px)", Range(0, 32)) = 4.0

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
            Name "UI_OUTLINE"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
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
                float4 worldPosition : TEXCOORD1;
                float4 mask     : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;

            fixed4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineIntensity;
            float _OutlineAlphaThreshold;

            float _BlurStrength;
            float _BlurRings;

            float _Padding;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float2 dir = sign(v.vertex.xy);

                dir = (abs(v.vertex.xy) < 0.001) ? float2(0,0) : dir;

                float4 pos = v.vertex;
                pos.xy += dir * _Padding;

                OUT.worldPosition = pos;
                OUT.vertex = UnityObjectToClipPos(pos);

                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;

                OUT.mask = float4(0, 0, 0, 0);

                return OUT;
            }

            half SampleBlurredAlpha(float2 uv, float2 texelSize, float radius, int rings)
            {
                half maxA = 0;

                maxA = max(maxA, tex2D(_MainTex, uv).a);

                [loop]
                for (int r = 1; r <= rings; r++)
                {
                    float t = (float)r / (float)rings;
                    float ringRadius = radius * t;
                    float falloff = 1.0 - t; 

                    float2 o = texelSize * ringRadius;
                    float2 d = o * 0.70710678;

                    half a = 0;
                    a = max(a, tex2D(_MainTex, uv + float2( o.x,  0)).a);
                    a = max(a, tex2D(_MainTex, uv + float2(-o.x,  0)).a);
                    a = max(a, tex2D(_MainTex, uv + float2( 0,   o.y)).a);
                    a = max(a, tex2D(_MainTex, uv + float2( 0,  -o.y)).a);
                    a = max(a, tex2D(_MainTex, uv + float2( d.x,  d.y)).a);
                    a = max(a, tex2D(_MainTex, uv + float2(-d.x,  d.y)).a);
                    a = max(a, tex2D(_MainTex, uv + float2( d.x, -d.y)).a);
                    a = max(a, tex2D(_MainTex, uv + float2(-d.x, -d.y)).a);

                    maxA = max(maxA, a * falloff);
                }

                return maxA;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                if (_OutlineIntensity > 0.001 && _OutlineWidth > 0.001)
                {
                    float radius = _OutlineWidth + _BlurStrength;
                    int rings = (int)clamp(_BlurRings, 1, 8);

                    half outlineAlpha = SampleBlurredAlpha(
                        IN.texcoord,
                        _MainTex_TexelSize.xy,
                        radius,
                        rings
                    );

                    half edge = saturate(outlineAlpha - color.a);

                    edge = step(_OutlineAlphaThreshold, edge);

                    half blend = edge * _OutlineIntensity;

                    color.rgb = lerp(color.rgb, _OutlineColor.rgb, blend);
                    color.a = max(color.a, blend * _OutlineColor.a);
                }

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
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