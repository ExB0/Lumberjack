Shader "Lumberjack/Snow Covered Rock"
{
    Properties
    {
        _Rock ("Cold stone", Color) = (0.42,0.49,0.58,1)
        _Snow ("Snow cap", Color) = (0.92,0.96,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows
        #pragma target 3.0
        struct Input { float3 worldPos; float3 worldNormal; };
        fixed4 _Rock,_Snow;
        void surf(Input IN,inout SurfaceOutput o) {
            float detail=sin(IN.worldPos.x*2.7+sin(IN.worldPos.z*3.1))*.045;
            float snow=step(.54+detail,normalize(IN.worldNormal).y);
            o.Albedo=lerp(_Rock.rgb,_Snow.rgb,snow);o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
