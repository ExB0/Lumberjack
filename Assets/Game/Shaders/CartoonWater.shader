Shader "Lumberjack/Cartoon Water"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.035, 0.16, 0.26, 1)
        _ShallowColor ("Shallow Color", Color) = (0.08, 0.32, 0.47, 1)
        _WaveColor ("Wave Color", Color) = (0.45, 0.78, 0.85, 1)
        _WaveScale ("Wave Scale", Range(0.02, 1)) = 0.28
        _WaveWidth ("Wave Width", Range(0.01, 0.5)) = 0.12
        _WaveSpeed ("Wave Speed", Range(-3, 3)) = 0.6
        _SecondaryScale ("Secondary Scale", Range(0.02, 1)) = 0.18
        _SecondarySpeed ("Secondary Speed", Range(-3, 3)) = 0.35
        _WaveStrength ("Wave Strength", Range(0, 1)) = 0.65
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Back
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _WaveColor;
            float _WaveScale;
            float _WaveWidth;
            float _WaveSpeed;
            float _SecondaryScale;
            float _SecondarySpeed;
            float _WaveStrength;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.worldPosition = mul(unity_ObjectToWorld, input.vertex).xyz;
                UNITY_TRANSFER_FOG(output, output.position);
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 position = input.worldPosition.xz;
                float time = _Time.y;

                float broadPattern = sin(position.x * 0.055 + position.y * 0.04 + time * 0.18);
                float baseBlend = broadPattern * 0.175 + 0.35;
                fixed3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, baseBlend);

                float primaryPhase = position.y * _WaveScale
                    + sin(position.x * _WaveScale * 0.55 + time * _WaveSpeed * 0.45) * 1.7
                    + time * _WaveSpeed;
                float primaryDistance = abs(sin(primaryPhase));
                float primaryAA = max(fwidth(primaryDistance), 0.001);
                float primaryWave = 1.0 - smoothstep(
                    _WaveWidth,
                    _WaveWidth + primaryAA * 1.5,
                    primaryDistance);

                float secondaryPhase = position.x * _SecondaryScale
                    + sin(position.y * _SecondaryScale * 0.7 - time * _SecondarySpeed * 0.35) * 1.2
                    - time * _SecondarySpeed;
                float secondaryDistance = abs(sin(secondaryPhase));
                float secondaryAA = max(fwidth(secondaryDistance), 0.001);
                float secondaryWave = 1.0 - smoothstep(
                    _WaveWidth * 0.7,
                    _WaveWidth * 0.7 + secondaryAA * 1.5,
                    secondaryDistance);

                float waveMask = saturate(primaryWave + secondaryWave * 0.35) * _WaveStrength;
                color = lerp(color, _WaveColor.rgb, waveMask);

                fixed4 result = fixed4(color, 1.0);
                UNITY_APPLY_FOG(input.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }

    FallBack "Unlit/Color"
}
