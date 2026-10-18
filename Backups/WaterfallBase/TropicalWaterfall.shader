Shader "Lumberjack/Tropical Waterfall" {
Properties { _Color("Water",Color)=(0.08,0.65,0.8,1) }
SubShader { Tags {"RenderType"="Opaque"} Cull Off
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "UnityCG.cginc"
struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_FOG_COORDS(1)};
v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;UNITY_TRANSFER_FOG(o,o.pos);return o;}
fixed4 _Color;
fixed4 frag(v2f i):SV_Target {float x=i.uv.x,y=i.uv.y;float streak=pow(saturate(sin(x*53+sin(y*9+_Time.y*4)*.5)),7);float flow=pow(saturate(sin(y*32+_Time.y*8+x*8)),14);float edge=pow(abs(x*2-1),7);float foam=saturate(streak*.35+flow*.18+edge*.65+pow(1-y,8)*.6);fixed4 c=fixed4(lerp(_Color.rgb,float3(.83,.98,1),foam),1);UNITY_APPLY_FOG(i.fogCoord,c);return c;}
ENDCG }
} }
