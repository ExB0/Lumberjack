Shader "Lumberjack/Waterfall Foam" {
SubShader {Tags {"Queue"="Transparent+10" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
Pass {CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
fixed4 frag(v2f i):SV_Target {
float2 q=i.uv*2-1;float a=atan2(q.y,q.x);
float noise=sin(q.x*19+_Time.y*2)*sin(q.y*23-_Time.y*2.7);
float r=length(q)*(1+.075*sin(a*7+_Time.y)+.045*sin(a*13-_Time.y*1.4));
float core=1-smoothstep(.28,.63,r+noise*.055);
float bubbles=pow(saturate(sin(q.x*37+sin(q.y*21)+_Time.y*3)*sin(q.y*31-_Time.y*2)),3);
float ripple=pow(saturate(sin(r*30-_Time.y*3+sin(a*9)*.35)),9);
float alpha=saturate(core*.95+ripple*.27)*(1-smoothstep(.76,1,r));
return fixed4(lerp(float3(.57,.9,.89),float3(.94,1,1),saturate(core*.8+bubbles*.25)),alpha);
}
ENDCG}
}}
