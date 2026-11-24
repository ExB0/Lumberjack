Shader "Lumberjack/Illustrated Island Ground"
{
    Properties
    {
        _GrassColor ("Meadow green", Color) = (0.43,0.64,0.14,1)
        _GrassLight ("Sunlit grass", Color) = (0.55,0.71,0.20,1)
        _SandColor ("Warm sand", Color) = (0.91,0.78,0.52,1)
        _SandLight ("Light sand", Color) = (0.98,0.85,0.62,1)
        _PathColor ("Earth path", Color) = (0.77,0.58,0.30,1)
        _PathLight ("Light earth", Color) = (0.87,0.69,0.37,1)
        _WaterLevel ("Water level", Float) = 7.14
        _GrassHeight ("Grass height above water", Float) = 2.35
        _PathWidth ("Path half width", Float) = 1.12
        [Toggle] _BridgePathEnabled ("Branch from central clearing to bridge", Float) = 0
        [Toggle] _LeftPathEnabled ("Branch from central clearing to left shore", Float) = 0
        [Toggle] _WestBridgePathEnabled ("Branch from main path to west bridge", Float) = 0
        [Toggle] _TraderPathsEnabled ("Branches to meadow traders", Float) = 0
        [ToggleUI] _WoodTraderPathEnabled ("Branch to the wood trader", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows
        #pragma target 3.0
        struct Input { float3 worldPos; };
        fixed4 _GrassColor, _GrassLight, _SandColor, _SandLight, _PathColor, _PathLight;
        float _WaterLevel, _GrassHeight, _PathWidth, _BridgePathEnabled, _LeftPathEnabled, _WestBridgePathEnabled;
        float _TraderPathsEnabled, _WoodTraderPathEnabled;

        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }
        float noise21(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(hash21(i), hash21(i + float2(1,0)), f.x),
                        lerp(hash21(i + float2(0,1)), hash21(i + 1), f.x), f.y);
        }
        float segmentDistance(float2 p, float2 a, float2 b)
        {
            float2 ab = b-a;
            float2 delta=p-a-ab*saturate(dot(p-a,ab)/dot(ab,ab));
            return dot(delta,delta);
        }
        float pathDistance(float2 p, out float shorePath)
        {
            shorePath = 1e4;
            float d=segmentDistance(p,float2(35.0000,24.0000),float2(36.4609,26.0234));
            d=min(d,segmentDistance(p,float2(36.4609,26.0234),float2(38.5625,28.9375)));
            d=min(d,segmentDistance(p,float2(38.5625,28.9375),float2(40.8828,32.1328)));
            d=min(d,segmentDistance(p,float2(40.8828,32.1328),float2(43.0000,35.0000)));
            d=min(d,segmentDistance(p,float2(43.0000,35.0000),float2(45.0781,37.3438)));
            d=min(d,segmentDistance(p,float2(45.0781,37.3438),float2(47.2500,39.5000)));
            d=min(d,segmentDistance(p,float2(47.2500,39.5000),float2(49.0469,41.6562)));
            d=min(d,segmentDistance(p,float2(49.0469,41.6562),float2(50.0000,44.0000)));
            d=min(d,segmentDistance(p,float2(50.0000,44.0000),float2(49.7266,46.6797)));
            d=min(d,segmentDistance(p,float2(49.7266,46.6797),float2(48.5625,49.5625)));
            d=min(d,segmentDistance(p,float2(48.5625,49.5625),float2(47.1172,52.4141)));
            d=min(d,segmentDistance(p,float2(47.1172,52.4141),float2(46.0000,55.0000)));
            d=min(d,segmentDistance(p,float2(46.0000,55.0000),float2(45.1719,57.1641)));
            d=min(d,segmentDistance(p,float2(45.1719,57.1641),float2(44.3750,59.0625)));
            d=min(d,segmentDistance(p,float2(44.3750,59.0625),float2(43.8906,60.9297)));
            d=min(d,segmentDistance(p,float2(43.8906,60.9297),float2(44.0000,63.0000)));
            d=min(d,segmentDistance(p,float2(44.0000,63.0000),float2(45.0781,65.5938)));
            d=min(d,segmentDistance(p,float2(45.0781,65.5938),float2(46.8750,68.5000)));
            d=min(d,segmentDistance(p,float2(46.8750,68.5000),float2(48.7344,71.1562)));
            d=min(d,segmentDistance(p,float2(48.7344,71.1562),float2(50.0000,73.0000)));
            d=sqrt(d);
            d=min(d,length((p-float2(50,44))*float2(.78,1.0))-.95);
            d=min(d,length((p-float2(44,62))*float2(1.0,.8))-.65);
            if (_BridgePathEnabled > .5)
            {
                float bridgeDistance=segmentDistance(p,float2(50,44),float2(55.5,45));
                bridgeDistance=min(bridgeDistance,segmentDistance(p,float2(55.5,45),float2(61,47.4)));
                bridgeDistance=min(bridgeDistance,segmentDistance(p,float2(61,47.4),float2(67,50.5)));
                bridgeDistance=min(bridgeDistance,segmentDistance(p,float2(67,50.5),float2(73.5,53.5)));
                bridgeDistance=min(bridgeDistance,segmentDistance(p,float2(73.5,53.5),float2(80.5,55.5)));
                if (_WestBridgePathEnabled > .5)
                {
                    bridgeDistance=min(bridgeDistance,segmentDistance(p,float2(80.5,55.5),float2(85.5,55.86)));
                    bridgeDistance=min(bridgeDistance,segmentDistance(p,float2(85.5,55.86),float2(93.3,55.86)));
                    shorePath=sqrt(bridgeDistance);
                }
                else
                {
                    bridgeDistance=min(bridgeDistance,segmentDistance(p,float2(80.5,55.5),float2(88.16,56.52)));
                }
                d=min(d,sqrt(bridgeDistance));
            }
            if (_LeftPathEnabled > .5)
            {
                float leftDistance=segmentDistance(p,float2(50,44),float2(44.5,46));
                leftDistance=min(leftDistance,segmentDistance(p,float2(44.5,46),float2(39,49.5)));
                leftDistance=min(leftDistance,segmentDistance(p,float2(39,49.5),float2(33.5,54)));
                leftDistance=min(leftDistance,segmentDistance(p,float2(33.5,54),float2(28.5,59)));
                leftDistance=min(leftDistance,segmentDistance(p,float2(28.5,59),float2(26,62)));
                d=min(d,sqrt(leftDistance));
            }
            if (_WestBridgePathEnabled > .5)
            {
                float westDistance = segmentDistance(p, float2(46,55), float2(41,54.6));
                westDistance = min(westDistance, segmentDistance(p, float2(41,54.6), float2(36,54.72)));
                westDistance = min(westDistance, segmentDistance(p, float2(36,54.72), float2(31,55.25)));
                westDistance = min(westDistance, segmentDistance(p, float2(31,55.25), float2(26,55.51)));
                westDistance = min(westDistance, segmentDistance(p, float2(26,55.51), float2(10.45,55.51)));
                float westPath = sqrt(westDistance) + .24 * smoothstep(17, 23, p.x);
                shorePath = min(shorePath, westPath);
                d = min(d, westPath);
            }
            if (_TraderPathsEnabled > .5)
            {
                float traderDistance = segmentDistance(p, float2(44,62), float2(40,61.7));
                traderDistance = min(traderDistance, segmentDistance(p, float2(40,61.7), float2(35.8,62.4)));
                traderDistance = min(traderDistance, segmentDistance(p, float2(35.8,62.4), float2(31.55,64.14)));
                traderDistance = min(traderDistance, segmentDistance(p, float2(46.875,68.5), float2(48.43,70.95)));
                d = min(d, sqrt(traderDistance));
            }
            if (_WoodTraderPathEnabled > .5)
            {
                float woodTraderDistance = segmentDistance(p, float2(50,44), float2(51.75,46.5));
                woodTraderDistance = min(woodTraderDistance, segmentDistance(p, float2(51.75,46.5), float2(52.45,49.5)));
                woodTraderDistance = min(woodTraderDistance, segmentDistance(p, float2(52.45,49.5), float2(52.8,52.8)));
                woodTraderDistance = min(woodTraderDistance, segmentDistance(p, float2(52.8,52.8), float2(54.05,56.4)));
                woodTraderDistance = min(woodTraderDistance, segmentDistance(p, float2(54.05,56.4), float2(55.85,59.8)));
                woodTraderDistance = min(woodTraderDistance, segmentDistance(p, float2(55.85,59.8), float2(58.1,63.0)));
                woodTraderDistance = min(woodTraderDistance, segmentDistance(p, float2(58.1,63.0), float2(60.69,65.96)));
                d = min(d, sqrt(woodTraderDistance));
            }
            return d;
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            float2 p=IN.worldPos.xz;
            float macro=noise21(p*.18+13);
            float patches=noise21(p*1.25+32);
            float small=noise21(p*5.1+7);
            // Narrow, irregular material boundaries stay crisp at gameplay distances.
            float coast=IN.worldPos.y-_WaterLevel-_GrassHeight + (noise21(p*1.7)-.5)*.32 + (small-.5)*.11;
            float edgeAA=max(fwidth(coast)*.8,.012);
            float grassMask=smoothstep(-edgeAA,edgeAA,coast);
            float shorePath;
            float edgeNoise=(noise21(p*.55+71)-.5)*1.10 + (noise21(p*2.1+19)-.5)*.28 + (small-.5)*.18;
            float pathField=pathDistance(p,shorePath)-_PathWidth+edgeNoise;
            float pathAA=max(fwidth(pathField)*.7,.018);
            float pathMask=1-smoothstep(-pathAA,pathAA,pathField);
            float greenPatch=smoothstep(.44,.49,noise21(p*.70+17));
            float grassTone=saturate(.22+macro*.34+greenPatch*.09+patches*.12);
            float3 grass=lerp(_GrassColor.rgb,_GrassLight.rgb,grassTone);
            // Small painted flecks break up the fill without an obvious repeating picture.
            float fleck=smoothstep(.74,.79,small)*smoothstep(.42,.52,patches);
            grass=lerp(grass,_GrassLight.rgb,fleck*.22);
            float rim=(1-smoothstep(.025,.15,coast))*grassMask;
            rim=max(rim,(1-smoothstep(.025,.14,pathField))*(1-pathMask));
            grass*=1-rim*.13;
            float sandTone=saturate(.32+macro*.38+patches*.14);
            float3 sand=lerp(_SandColor.rgb,_SandLight.rgb,sandTone);
            float dirtTone=saturate(.28+noise21(p*.65+41)*.42+patches*.17);
            float3 dirt=lerp(_PathColor.rgb,_PathLight.rgb,dirtTone);
            dirt*=1-smoothstep(.80,.86,small)*.055;
            float3 meadow=lerp(grass,dirt,pathMask);
            float shoreTrail = 1-smoothstep(-.12,.22,shorePath-_PathWidth+edgeNoise);
            sand = lerp(sand, lerp(sand,dirt,.55), shoreTrail);
            o.Albedo=lerp(sand,meadow,grassMask);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
