Shader "Lumberjack/Fossil Amber" {
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        struct Input {
            float4 color : COLOR;
            float3 localPos;
            float3 localNormal;
            float3 viewDir;
        };
        void vert(inout appdata_full v, out Input o) {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.color = v.color;
            o.localPos = v.vertex.xyz;
            o.localNormal = v.normal;
        }
        // A slightly curved rachis and paired tapering leaflets sit beneath the resin surface.
        float fern(float2 p) {
            float t = saturate(p.y);
            float x = p.x - (0.38*t*t + 0.1*t - 0.22);
            float mask = (1-smoothstep(0.009,0.021,abs(x))) * step(0,p.y)*step(p.y,1);
            [unroll] for(int i=0;i<8;i++) {
                float y = 0.10 + 0.101*i;
                float length = 0.055 + 0.24*sin(3.14159*pow(y,0.72));
                float u = saturate(abs(x)/length);
                float axis = y + 0.13*u + 0.036*u*u + (x>0 ? 0.026 : 0);
                float width = 0.033*sin(3.14159*u);
                mask=max(mask, (1-smoothstep(width,width+0.009,abs(p.y-axis)))*step(abs(x),length));
            }
            return mask;
        }
        void surf(Input i, inout SurfaceOutputStandard o) {
            half resin = step(0.4,i.color.a);
            half3 tint = GammaToLinearSpace(i.color.rgb);
            #ifdef UNITY_COLORSPACE_GAMMA
            tint=i.color.rgb;
            #endif
            float2 leafPos=float2((i.localPos.x-0.07)/0.63,(i.localPos.y-0.37)/0.50);
            half inclusion=fern(leafPos)*step(0.90,i.color.a)*smoothstep(0.20,0.68,abs(i.localNormal.z));
            half innerLight=saturate(0.45+0.35*sin(8*i.localPos.y-4*i.localPos.x+2*i.localPos.z));
            half3 body=tint*(1-0.66*inclusion);
            o.Albedo=body;
            o.Emission=resin*body*(0.20+0.25*innerLight);
            o.Metallic=0;
            o.Smoothness=lerp(0.10,0.63,resin);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
