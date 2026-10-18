Shader "Lumberjack/Tropical Ground" {
Properties { _Grass("Grass",Color)=(0.26,0.63,0.15,1) _Sand("Sand",Color)=(0.95,0.78,0.46,1) }
SubShader { Tags { "RenderType"="Opaque" } LOD 150
CGPROGRAM
#pragma surface surf Lambert
#pragma target 3.0
struct Input {float3 worldPos;}; fixed4 _Grass,_Sand;
float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
void surf(Input IN,inout SurfaceOutput o){float2 p=IN.worldPos.xz;float n=noise(p*.7);float grass=smoothstep(10.85,11.15,IN.worldPos.y+(n-.5)*.32);float3 c=lerp(_Sand.rgb,_Grass.rgb,grass);c*=.94+.1*noise(p*.24)+.025*noise(p*3);o.Albedo=c;o.Alpha=1;}
ENDCG
} FallBack "Diffuse" }
