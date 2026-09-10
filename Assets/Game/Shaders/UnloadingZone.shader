Shader "Custom/lUnloadingZone"
{
    Properties
    {
        _Color1       ("Color 1", Color)              = (1.0, 0.85, 0.2, 1)
        _Color2       ("Color 2", Color)              = (1.0, 0.45, 0.7, 1)
        _Color3       ("Color 3", Color)              = (0.5, 0.9, 1.0, 1)

        _Roundness    ("Corner Roundness", Range(0,0.5)) = 0.18
        _Softness     ("Edge Softness",    Range(0.001,0.3)) = 0.06

        _BorderWidth  ("Border Width", Range(0.01,0.3)) = 0.06
        _BorderSpeed  ("Border Flow Speed", Float)      = 1.0
        _Dashes       ("Dashes Around", Float)          = 14

        _PulseSpeed   ("Pulse Speed", Float)            = 2.5
        _PulseAmp     ("Pulse Amount", Range(0,1))      = 0.15

        _Alpha        ("Alpha", Range(0,1))             = 0.9
        _HueShift     ("Hue Shift Speed", Float)        = 0.2

        _FillAmount   ("Fill 0..1", Range(0,1))         = 0.0
        _FillColor    ("Fill Color", Color)             = (0.3, 1.0, 0.4, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue"           = "Transparent"
            "RenderType"      = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType"     = "Plane"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            fixed4 _Color1, _Color2, _Color3, _FillColor;

            float _Roundness;
            float _Softness;
            float _BorderWidth;
            float _BorderSpeed;
            float _Dashes;
            float _PulseSpeed;
            float _PulseAmp;
            float _Alpha;
            float _HueShift;
            float _FillAmount;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = v.uv;
                return o;
            }

            float RoundedBoxSDF(float2 p, float2 b, float r)
            {
                r = min(r, min(b.x, b.y));
                float2 q = abs(p) - b + r;
                return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
            }

            float3 Hsv2Rgb(float3 c)
            {
                float3 rgb = clamp(abs(fmod(c.x * 6.0 + float3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
                rgb = rgb * rgb * (3.0 - 2.0 * rgb);
                return c.z * lerp(float3(1,1,1), rgb, c.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;

                float2 p = i.uv * 2.0 - 1.0;

                float pulse = 1.0 + _PulseAmp * sin(t * _PulseSpeed);

                float2 halfSize = float2(0.9, 0.9) * pulse;
                float  r        = _Roundness * pulse;

                float d = RoundedBoxSDF(p, halfSize, r);

                float body = 1.0 - smoothstep(-_Softness, _Softness, d);

                float halo = exp(-pow(max(d, 0.0) / (_Softness * 3.0), 2.0)) * 0.55;
                halo *= (0.75 + 0.25 * sin(t * _PulseSpeed * 1.4));

                float borderMask = 1.0 - smoothstep(_BorderWidth * 0.4, _BorderWidth, abs(d + _BorderWidth * 0.5));

                float ang = atan2(p.y, p.x);
                float dashPhase = ang * _Dashes + t * _BorderSpeed * 3.14159;
                float dash = smoothstep(0.15, 0.55, abs(sin(dashPhase)));

                float border = borderMask * dash;

                float3 baseCol = lerp(_Color1.rgb, _Color2.rgb, 0.5 + 0.5 * sin(ang + t * _HueShift * 6.2831));
                baseCol = lerp(baseCol, _Color3.rgb,0.5 + 0.5 * sin(ang * 2.0 - t * _HueShift * 3.1415));

                float2 uvC = abs(p) / max(halfSize, 0.0001);
                float innerGrad = saturate(1.0 - max(uvC.x, uvC.y));
                float3 bodyCol = baseCol * (0.7 + 0.5 * innerGrad);

                float3 borderCol = lerp(baseCol, float3(1,1,1), 0.6);

                float fillLine = -halfSize.y + 2.0 * halfSize.y * _FillAmount;
                float fillMask = smoothstep(fillLine + _Softness, fillLine - _Softness, p.y);
                fillMask *= body;  

                float3 col = bodyCol * body;
                col += borderCol * border * 1.25;
                col += baseCol  * halo;
                col = lerp(col, _FillColor.rgb, fillMask * 0.75);

                float a = body * 0.85 + border * 0.95 + halo * 0.6 + fillMask * 0.35;
                a = saturate(a) * _Alpha;

                return fixed4(col, a);
            }
            ENDCG
        }
    }

    Fallback "Unlit/Transparent"
}