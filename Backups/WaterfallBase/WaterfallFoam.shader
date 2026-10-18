Shader "Lumberjack/Waterfall Foam" {
SubShader {Tags {"Queue"="Transparent+10" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
Pass {CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
fixed4 frag(v2f i):SV_Target {float2 q=i.uv*2-1;float r=length(q);float a=atan2(q.y,q.x);float ripple=pow(saturate(sin(r*26-_Time.y*4+sin(a*7)*.6)),6);float foam=(1-smoothstep(.1,.55,r))*.65+ripple*.5;return fixed4(.8,.98,1,foam*(1-smoothstep(.7,1,r)));}
ENDCG}
}}
