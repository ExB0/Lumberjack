Shader "Lumberjack/Winter Island Ground"
{
    Properties
    {
        _Snow ("Fresh snow", Color) = (0.94,0.97,1,1)
        _SnowShadow ("Snow blue shade", Color) = (0.76,0.85,0.95,1)
        _Ice ("Lake ice", Color) = (0.18,0.65,0.87,1)
        _IceLight ("Light ice", Color) = (0.42,0.82,0.96,1)
        _Lake ("Lake center XZ and radii", Vector) = (-45,49,10.5,8.2)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        struct Input { float3 worldPos; };
        fixed4 _Snow, _SnowShadow, _Ice, _IceLight;
        float4 _Lake;
        float hash21(float2 p) { p=frac(p*float2(123.34,456.21));p+=dot(p,p+45.32);return frac(p.x*p.y); }
        float noise21(float2 p) {
            float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
            return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
        }
        float2 cells(float2 p) {
            float2 cell=floor(p),f=frac(p);float a=8,b=8,id=0;
            [unroll] for(int y=-1;y<=1;y++) [unroll] for(int x=-1;x<=1;x++) {
                float2 n=float2(x,y);float h=hash21(cell+n);
                float2 r=n+.2+.6*float2(h,hash21(cell+n+37.2))-f;float d=dot(r,r);
                if(d<a){b=a;a=d;id=h;} else b=min(b,d);
            }
            return float2(sqrt(b)-sqrt(a),id);
        }
        void surf(Input IN,inout SurfaceOutputStandard o) {
            float2 p=IN.worldPos.xz;
            float broad=noise21(p*.18),fine=noise21(p*1.6);
            float3 snow=lerp(_SnowShadow.rgb,_Snow.rgb,.52+.30*broad);
            snow*=.98+.025*fine;
            // A crisp irregular snow bank; the collision mesh follows this shallow basin.
            float2 q=(p-_Lake.xy)/_Lake.zw;
            float a=atan2(q.y,q.x);
            float radius=1+.045*sin(a*3+.3)+.025*sin(a*7);
            float edge=length(q)/radius;
            float aa=max(fwidth(edge),.0015);
            float lake=1-smoothstep(.985-aa,.985+aa,edge);
            float2 c=cells(p*.49);
            float crack=1-smoothstep(.012,.038,c.x);
            float3 ice=lerp(_Ice.rgb,_IceLight.rgb,c.y*.55+fine*.1);
            ice=lerp(ice,_IceLight.rgb,crack*.70);
            float frost=smoothstep(.94,.985,edge)*(.5+.5*fine);
            ice=lerp(ice,_Snow.rgb,frost*.8);
            o.Albedo=lerp(snow,ice,lake);
            o.Metallic=0;o.Smoothness=lerp(.06,.40,lake);
            o.Emission=ice*lake*.045;o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
