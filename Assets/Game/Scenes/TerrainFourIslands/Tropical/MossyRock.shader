Shader "Lumberjack/Tropical Mossy Rock" {
Properties {_Color("Rock",Color)=(.38,.43,.31,1) _Moss("Moss",Color)=(.28,.57,.08,1)}
SubShader {Tags {"RenderType"="Opaque"}
CGPROGRAM
#pragma surface surf Lambert
struct Input {float3 worldNormal;float3 worldPos;};fixed4 _Color,_Moss;
void surf(Input IN,inout SurfaceOutput o){float n=sin(IN.worldPos.x*3.7)*sin(IN.worldPos.z*2.9);float moss=smoothstep(.45,.8,IN.worldNormal.y+n*.1);o.Albedo=lerp(_Color.rgb,_Moss.rgb,moss);o.Alpha=1;}
ENDCG
} FallBack "Diffuse" }
