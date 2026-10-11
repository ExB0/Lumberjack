Shader "Custom/CrystalOreSparkle_BuiltIn"
{
    Properties
    {
        _MainColor ("Crystal Color", Color) = (0.35, 0.75, 1.0, 1)
        _InnerColor ("Inner Color", Color) = (0.2, 0.55, 1.0, 1)
        _InnerStrength ("Inner Color Strength", Range(0, 1)) = 0.2
        _RimColor ("Rim Color", Color) = (0.45, 0.85, 1.0, 1)
        _RimIntensity ("Rim Intensity", Range(0, 3)) = 0.6
        _Alpha ("Transparency", Range(0, 1)) = 0.35
        _SparkleColor ("Sparkle Color", Color) = (0.35, 0.9, 1, 1)
        _SparkleIntensity ("Sparkle Intensity", Range(0, 2)) = 0.65
        _SparkleSpeed ("Sparkle Speed", Range(0, 5)) = 2.2
        [HideInInspector] _SparkleTime ("Sparkle Time", Float) = 0

        _RefractionStrength ("Refraction Strength", Range(0, 0.15)) = 0.035
        _RefractionPower ("Refraction Power", Range(0.1, 4)) = 1.5
        _ChromaticAberration ("Chromatic Aberration", Range(0, 0.05)) = 0.008

        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.35

        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 4
        _FresnelStrength ("Fresnel Strength", Range(0, 2)) = 0.8
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        GrabPass { "_CrystalGrabTexture" }

        Pass
        {
            Name "CrystalBall"
            Tags { "LightMode" = "ForwardBase" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            fixed4 _MainColor;
            fixed4 _InnerColor;
            fixed4 _RimColor;
            fixed4 _SparkleColor;

            float _InnerStrength;
            float _RimIntensity;
            float _Alpha;
            float _SparkleIntensity;
            float _SparkleSpeed;
            float _SparkleTime;

            float _RefractionStrength;
            float _RefractionPower;
            float _ChromaticAberration;

            float _ReflectionStrength;

            float _FresnelPower;
            float _FresnelStrength;

            sampler2D _CrystalGrabTexture;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 grabPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;

                o.pos = UnityObjectToClipPos(v.vertex);
                o.grabPos = ComputeGrabScreenPos(o.pos);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 normalWS = normalize(i.worldNormal);
                float3 viewDirWS = normalize(UnityWorldSpaceViewDir(i.worldPos));

                float NdotV = saturate(dot(normalWS, viewDirWS));
                float oneMinusNdotV = 1.0 - NdotV;

                float fresnel = pow(oneMinusNdotV, _FresnelPower);
                fresnel = saturate(fresnel * _FresnelStrength);

                float2 screenUV = i.grabPos.xy / i.grabPos.w;
                float2 distortion = normalWS.xy * _RefractionStrength;
                distortion *= pow(oneMinusNdotV, _RefractionPower);

                float2 baseUV = screenUV + distortion;
                float2 chromaticOffset = distortion * _ChromaticAberration;

                float2 uvR = baseUV + chromaticOffset;
                float2 uvB = baseUV - chromaticOffset;

                fixed3 refractedColor;
                refractedColor.r = tex2D(_CrystalGrabTexture, uvR).r;
                refractedColor.g = tex2D(_CrystalGrabTexture, baseUV).g;
                refractedColor.b = tex2D(_CrystalGrabTexture, uvB).b;

                float3 reflectionDir = reflect(-viewDirWS, normalWS);
                half4 reflectionData = UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, reflectionDir);
                half3 reflectionColor = DecodeHDR(reflectionData, unity_SpecCube0_HDR);

                fixed3 innerTint = refractedColor * _InnerColor.rgb;
                fixed3 crystalColor = lerp(refractedColor, innerTint, _InnerStrength);
                crystalColor = lerp(crystalColor, _MainColor.rgb, fresnel * 0.25);
                crystalColor = lerp(crystalColor, reflectionColor, fresnel * _ReflectionStrength);

                crystalColor += _RimColor.rgb * fresnel * _RimIntensity;

                float sparklePhase = _SparkleTime * _SparkleSpeed + dot(i.worldPos, float3(0.8, 1.3, 0.6)) * 4.0;
                float sparkle = pow(saturate(sin(sparklePhase) * 0.5 + 0.5), 14.0);
                sparkle *= saturate(fresnel * 1.4 + 0.25);
                crystalColor = saturate(crystalColor + _SparkleColor.rgb * sparkle * _SparkleIntensity);

                float alpha = saturate(_Alpha + fresnel * 0.35 + sparkle * 0.08);

                return fixed4(saturate(crystalColor), alpha);
            }
            ENDCG
        }
    }
}