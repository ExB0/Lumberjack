Shader "Lumberjack/Mineral Island Ground"
{
 Properties {
  _Earth ("Ochre ground", Color) = (0.71,0.49,0.27,1)
  _EarthLight ("Sunlit earth", Color) = (0.85,0.65,0.38,1)
  _Sand ("Beach sand", Color) = (0.97,0.83,0.57,1)
  _WaterLevel ("Water level", Float) = 7.14
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Lambert fullforwardshadows
  #pragma target 3.0
  struct Input { float3 worldPos; };
  fixed4 _Earth, _EarthLight, _Sand;
  float _WaterLevel;
  float hash(float2 p) { p=frac(p*float2(123.34,456.21)); p+=dot(p,p+45.32); return frac(p.x*p.y); }
  float noise(float2 p) { float2 a=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y); }
  void surf(Input IN, inout SurfaceOutput o) {
   float2 p=IN.worldPos.xz;
   float n=noise(p*.28)*.65+noise(p*.83)*.35;
   float edge=IN.worldPos.y-_WaterLevel-2.12+(noise(p*1.2)-.5)*.23;
   float earth=smoothstep(-.035,.035,edge);
   float3 sand=_Sand.rgb*(.94+.06*noise(p*.67));
   float3 dirt=lerp(_Earth.rgb,_EarthLight.rgb,.35+n*.55);
   float flecks=smoothstep(.85,.93,noise(p*8))* .055;
   o.Albedo=lerp(sand,dirt+flecks,earth); o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
