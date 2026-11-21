Shader "Lumberjack/Desert Ground With Sand Trail"
{
 Properties {
  _Earth ("Ochre ground", Color) = (0.71,0.49,0.27,1)
  _EarthLight ("Sunlit earth", Color) = (0.85,0.65,0.38,1)
  _Sand ("Beach sand", Color) = (0.97,0.83,0.57,1)
  _WaterLevel ("Water level", Float) = 7.14
  _TrailColor ("Compacted desert sand", Color) = (0.89,0.69,0.43,1)
  _TrailLight ("Wind swept sand", Color) = (0.99,0.86,0.62,1)
  _TrailWidth ("Trail half width", Float) = 1.7
  _TrailP0 ("Bridge exit", Vector) = (106.8,55.1,0,0)
  _TrailP1 ("Trail bend 1", Vector) = (116,55,0,0)
  _TrailP2 ("Trail bend 2", Vector) = (125,56,0,0)
  _TrailP3 ("Trail bend 3", Vector) = (134,59,0,0)
  _TrailP4 ("Trail bend 4", Vector) = (140,64,0,0)
  _TrailP5 ("Trader entrance", Vector) = (142,70,0,0)
  [Toggle] _TraderBranchEnabled ("Branch to second trader", Float) = 0
  _BranchP0 ("Branch junction", Vector) = (125,57,0,0)
  _BranchP1 ("Branch bend 1", Vector) = (137,55.7,0,0)
  _BranchP2 ("Branch bend 2", Vector) = (144,56,0,0)
  _BranchP3 ("Second trader entrance", Vector) = (150,59,0,0)
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Lambert fullforwardshadows
  #pragma target 3.0
  struct Input { float3 worldPos; };
  fixed4 _Earth, _EarthLight, _Sand, _TrailColor, _TrailLight;
  float _WaterLevel, _TrailWidth;
  float4 _TrailP0, _TrailP1, _TrailP2, _TrailP3, _TrailP4, _TrailP5;
  float _TraderBranchEnabled;
  float4 _BranchP0, _BranchP1, _BranchP2, _BranchP3;
  float hash(float2 p) { p=frac(p*float2(123.34,456.21)); p+=dot(p,p+45.32); return frac(p.x*p.y); }
  float noise(float2 p) { float2 a=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y); }
  float segmentDistance(float2 p, float2 a, float2 b) {
   float2 ab=b-a;
   return length(p-a-ab*saturate(dot(p-a,ab)/max(dot(ab,ab),0.001)));
  }
  void surf(Input IN, inout SurfaceOutput o) {
   float2 p=IN.worldPos.xz;
   float n=noise(p*.28)*.65+noise(p*.83)*.35;
   float edge=IN.worldPos.y-_WaterLevel-2.12+(noise(p*1.2)-.5)*.23;
   float earth=smoothstep(-.035,.035,edge);
   float3 sand=_Sand.rgb*(.94+.06*noise(p*.67));
   float3 dirt=lerp(_Earth.rgb,_EarthLight.rgb,.35+n*.55);
   float flecks=smoothstep(.85,.93,noise(p*8))*.055;
   float3 ground=lerp(sand,dirt+flecks,earth);
   float d=segmentDistance(p,_TrailP0.xy,_TrailP1.xy);
   d=min(d,segmentDistance(p,_TrailP1.xy,_TrailP2.xy));
   d=min(d,segmentDistance(p,_TrailP2.xy,_TrailP3.xy));
   d=min(d,segmentDistance(p,_TrailP3.xy,_TrailP4.xy));
   d=min(d,segmentDistance(p,_TrailP4.xy,_TrailP5.xy));
   if (_TraderBranchEnabled > .5) {
    d=min(d,segmentDistance(p,_BranchP0.xy,_BranchP1.xy));
    d=min(d,segmentDistance(p,_BranchP1.xy,_BranchP2.xy));
    d=min(d,segmentDistance(p,_BranchP2.xy,_BranchP3.xy));
   }
   float ragged=d+(noise(p*1.8)-.5)*.3+(noise(p*.55)-.5)*.25;
   float trail=1-smoothstep(_TrailWidth-.25,_TrailWidth+.3,ragged);
   float shoulder=1-smoothstep(_TrailWidth+.05,_TrailWidth+.75,ragged);
   float ripples=(noise(p*4)-.5)*.008;
   float3 compacted=lerp(_TrailColor.rgb,_TrailLight.rgb,.28+n*.26)+ripples;
   ground=lerp(ground,_TrailLight.rgb,shoulder*.16);
   ground=lerp(ground,compacted,trail*.92);
   // Sparse mineral flecks sit along the soft shoulders, leaving the center clear.
   float2 cell=floor(p*2.4), local=frac(p*2.4)-.5;
   float pebble=(1-smoothstep(.055,.13,length(local)))*step(.965,hash(cell));
   float rim=smoothstep(_TrailWidth-.25,_TrailWidth+.15,d)*(1-smoothstep(_TrailWidth+.3,_TrailWidth+.85,d));
   ground=lerp(ground,float3(.57,.46,.33),pebble*rim*.55);
   o.Albedo=ground; o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
