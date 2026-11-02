
Shader "Custom/StandardOcclusionFade"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5

        _Metallic ("Metallic", Range(0,1)) = 0
        _MetallicGlossMap ("Metallic Map", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5

        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1

        _OcclusionMap ("Occlusion Map", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0,1)) = 1

        _EmissionMap ("Emission Map", 2D) = "white" {}
        _EmissionColor ("Emission Color", Color) = (0,0,0,0)

        _OcclusionAlpha ("Fade Alpha", Range(0,1)) = 1
        _UseAlphaClip ("Use Alpha Clipping", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        LOD 300

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        CGPROGRAM

        #pragma surface surf Standard fullforwardshadows alpha:fade
        #pragma target 3.0

        #include "UnityStandardUtils.cginc"

        sampler2D _MainTex;
        sampler2D _MetallicGlossMap;
        sampler2D _BumpMap;
        sampler2D _OcclusionMap;
        sampler2D _EmissionMap;

        fixed4 _Color;
        fixed4 _EmissionColor;

        half _Metallic;
        half _Glossiness;
        half _BumpScale;
        half _OcclusionStrength;
        half _Cutoff;
        half _OcclusionAlpha;
        half _UseAlphaClip;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_MetallicGlossMap;
            float2 uv_BumpMap;
            float2 uv_OcclusionMap;
            float2 uv_EmissionMap;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            fixed4 color = tex * _Color;

            // Preserve transparent leaf areas.
            clip(lerp(1.0, tex.a - _Cutoff, _UseAlphaClip));

            o.Albedo = color.rgb;

            // Metallic and smoothness.
            fixed4 metallic = tex2D(
                _MetallicGlossMap,
                IN.uv_MetallicGlossMap
            );

            o.Metallic = metallic.r * _Metallic;
            o.Smoothness = metallic.a * _Glossiness;

            // Normal map.
            fixed4 normal = tex2D(_BumpMap, IN.uv_BumpMap);
            o.Normal = UnpackScaleNormal(normal, _BumpScale);

            // Ambient occlusion.
            fixed occlusion = tex2D(
                _OcclusionMap,
                IN.uv_OcclusionMap
            ).g;

            o.Occlusion = lerp(
                1.0,
                occlusion,
                _OcclusionStrength
            );

            // Emission.
            o.Emission = tex2D(
                _EmissionMap,
                IN.uv_EmissionMap
            ).rgb * _EmissionColor.rgb;

            // Fade.
            o.Alpha = color.a * _OcclusionAlpha;
        }

        ENDCG
    }

    FallBack "Transparent/Diffuse"
}
