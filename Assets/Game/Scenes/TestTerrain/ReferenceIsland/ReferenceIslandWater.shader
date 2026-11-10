Shader "Lumberjack/Reference Island Water"
{
    Properties
    {
        _DeepColor ("Deep ocean", Color) = (0.025, 0.24, 0.43, 1)
        _ShallowColor ("Shallow water", Color) = (0.1, 0.64, 0.66, 1)
        _IslandHeightMap ("Island seabed height", 2D) = "black" {}
        _HeightScale ("Terrain height scale", Float) = 40
        _TerrainY ("Terrain base height", Float) = 0
        _IslandBounds ("Island XZ origin and size", Vector) = (0,0,100,100)
        [Toggle(_VORONOI_WATER)] _VoronoiWater ("Voronoi surface", Float) = 0
        _WaterTex ("Voronoi pattern", 2D) = "white" {}
        _VoronoiStrength ("Voronoi strength", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _VORONOI_WATER
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _IslandHeightMap;
            float _HeightScale, _TerrainY;
            float4 _IslandBounds;
            float4 _DeepColor, _ShallowColor;
            #if defined(_VORONOI_WATER)
            sampler2D _WaterTex;
            float4 _WaterTex_ST;
            float _VoronoiStrength;
            #endif
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 world : TEXCOORD1;
                float eye : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.eye = -UnityObjectToViewPos(v.vertex).z;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos.xyz - i.world);
                float2 uv = (i.world.xz - _IslandBounds.xy) / _IslandBounds.zw;
                float inside = step(0,uv.x) * step(uv.x,1) * step(0,uv.y) * step(uv.y,1);
                float seabed = tex2D(_IslandHeightMap, saturate(uv)).r * _HeightScale + _TerrainY;
                float depth = lerp(20, max(0, i.world.y - seabed), inside);
                float t = _Time.y;
                float2 p = i.world.xz;
                float w1 = sin(p.x * 1.3 + p.y * .9 + t * .65);
                float w2 = sin(p.x * -.8 + p.y * 1.7 - t * .8);
                float w3 = sin(p.x * .35 + p.y * .24 + t * .24);
                float3 normal = normalize(float3(w1 * .07 + w3 * .04, 1, w2 * .07));
                float3 light = normalize(_WorldSpaceLightPos0.xyz);
                float3 halfVector = normalize(view + light);
                float spec = pow(saturate(dot(normal, halfVector)), 120) * .38;
                float deepWater = smoothstep(.3, 5.5, depth);
                float3 colour = lerp(_ShallowColor.rgb, _DeepColor.rgb, deepWater);
                #if defined(_VORONOI_WATER)
                float2 patternUV = p * _WaterTex_ST.xy + _WaterTex_ST.zw;
                patternUV += float2(w1, w2) * .015;
                float pattern = 1 - tex2D(_WaterTex, patternUV).r;
                colour = lerp(colour, float3(.66, .66, .66), pattern * _VoronoiStrength * deepWater);
                #endif
                colour += w3 * .003;
                colour += spec * _LightColor0.rgb;
                float foam = (1 - smoothstep(.08, .43 + w1 * .07, depth)) * smoothstep(0, .09, depth);
                colour = lerp(colour, float3(.78,.93,.88), foam * .78);
                fixed4 result = fixed4(colour, 1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
    FallBack "Transparent/Diffuse"
}
