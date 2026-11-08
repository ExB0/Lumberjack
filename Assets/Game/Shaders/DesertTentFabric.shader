Shader "Lumberjack/Desert Tent Fabric"
{
 Properties {
  _MainTex ("Original atlas", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  _Glossiness ("Smoothness", Range(0,1)) = 0.1
  _Metallic ("Metallic", Range(0,1)) = 0
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  sampler2D _MainTex;
  fixed4 _Color;
  half _Glossiness, _Metallic;
  struct Input { float2 uv_MainTex; };
  void surf(Input IN, inout SurfaceOutputStandard o) {
   fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;
   float blue=smoothstep(.015,.08,min(c.g,c.b)-c.r);
   float light=saturate(dot(c.rgb,float3(.2126,.7152,.0722)));
   float3 terracotta=float3(.70,.34,.18)*(.65+light*.8);
   float pale=smoothstep(.62,.88,min(c.r,min(c.g,c.b)));
   float3 beige=float3(.94,.81,.59)*(.75+light*.25);
   c.rgb=lerp(c.rgb,terracotta,blue);
   c.rgb=lerp(c.rgb,beige,pale);
   o.Albedo=c.rgb; o.Alpha=c.a; o.Smoothness=_Glossiness; o.Metallic=_Metallic;
  }
  ENDCG
 }
 FallBack "Standard"
}
