Shader "Lumberjack/Amber Cove Ground"
{
    Properties
    {
        _GrassColor ("Autumn grass", Color) = (0.52,0.54,0.19,1)
        _GrassLight ("Sunlit grass", Color) = (0.73,0.65,0.27,1)
        _SandColor ("Warm sand", Color) = (0.88,0.74,0.49,1)
        _SandLight ("Light sand", Color) = (0.98,0.84,0.60,1)
        _PathColor ("Packed earth", Color) = (0.69,0.48,0.26,1)
        _PathLight ("Light earth", Color) = (0.84,0.65,0.37,1)
        _GrassHeight ("Grass line", Float) = 9.55
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows vertex:vert
        #pragma target 3.0

        struct Input
        {
            float3 groundPosition;
        };

        fixed4 _GrassColor, _GrassLight, _SandColor, _SandLight, _PathColor, _PathLight;
        float _GrassHeight;

        void vert(inout appdata_full vertex, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.groundPosition = vertex.vertex.xyz;
        }

        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float noise21(float2 p)
        {
            float2 cell = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(hash21(cell), hash21(cell + float2(1, 0)), f.x),
                        lerp(hash21(cell + float2(0, 1)), hash21(cell + 1), f.x), f.y);
        }

        float squaredSegmentDistance(float2 position, float2 start, float2 end)
        {
            float2 direction = end - start;
            float2 delta = position - start;
            delta -= direction * saturate(dot(delta, direction) / dot(direction, direction));
            return dot(delta, delta);
        }

        float pathDistance(float2 p)
        {
            // The existing cove trail, in coordinates local to the ground mesh.
            float d = squaredSegmentDistance(p, float2(49, 60), float2(48.5, 74));
            d = min(d, squaredSegmentDistance(p, float2(48.5, 74), float2(45.5, 83)));
            d = min(d, squaredSegmentDistance(p, float2(45.5, 83), float2(42.8, 91)));
            d = min(d, squaredSegmentDistance(p, float2(42.8, 91), float2(42, 99)));
            d = min(d, squaredSegmentDistance(p, float2(42, 99), float2(42.5, 104)));
            d = min(d, squaredSegmentDistance(p, float2(42.5, 104), float2(46, 111)));
            d = min(d, squaredSegmentDistance(p, float2(46, 111), float2(50.5, 116)));
            d = min(d, squaredSegmentDistance(p, float2(50.5, 116), float2(57, 121)));
            d = min(d, squaredSegmentDistance(p, float2(57, 121), float2(66, 123)));
            return sqrt(d);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.groundPosition.xz;
            float macro = noise21(p * .16 + 13);
            float patches = noise21(p * 1.25 + 32);
            float detail = noise21(p * 5.1 + 7);
            float grassLine = IN.groundPosition.y - _GrassHeight
                + (noise21(p * 1.1) - .5) * .32 + (detail - .5) * .12;
            float coastAA = max(fwidth(grassLine) * .8, .025);
            float grassMask = smoothstep(-coastAA, coastAA, grassLine);

            float path = pathDistance(p) - 1.85
                + (noise21(p * .55 + 71) - .5) * 1.25
                + (patches - .5) * .45 + (detail - .5) * .18;
            float pathAA = max(fwidth(path) * .8, .035);
            float pathMask = 1 - smoothstep(-pathAA, pathAA, path);

            float flecks = smoothstep(.71, .81, detail) * smoothstep(.34, .55, patches);
            float3 grass = lerp(_GrassColor.rgb, _GrassLight.rgb,
                saturate(.18 + macro * .45 + patches * .20 + flecks * .15));
            float3 sand = lerp(_SandColor.rgb, _SandLight.rgb, .26 + macro * .33 + patches * .17);
            float3 dirt = lerp(_PathColor.rgb, _PathLight.rgb, .30 + macro * .33 + patches * .19);
            dirt *= 1 - flecks * .09;
            o.Albedo = lerp(sand, lerp(grass, dirt, pathMask), grassMask);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
