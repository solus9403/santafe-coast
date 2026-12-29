Shader "Coast/Swell" {
SubShader {Tags {"RenderType"="Opaque"} 
CGPROGRAM
#pragma surface surf Standard vertex:vert
#pragma target 3.0
float wave(float2 p){
float t=_Time.y;
return .075*sin(p.x*1.6+p.y*.42+t)+.04*cos(p.y*2.7+t*1.3+p.x)+.021*sin(p.x*5.9-p.y*2.8+t*2.2)+.013*sin(p.x*9.1+p.y*6.2-t*1.7);}
void vert(inout appdata_full v){v.vertex.y+=wave(v.vertex.xz);}
struct Input{float3 worldPos;float3 viewDir;};
void surf(Input IN,inout SurfaceOutputStandard o){
float2 p=IN.worldPos.xz;float h=wave(p);
float2 s=float2(h-wave(p+float2(.03,0)),h-wave(p+float2(0,.03)))*9;
o.Normal=normalize(float3(s,1));float dist=length(p-float2(106,0));
float foam=saturate((123-dist)*.18+3*h)*.37;
o.Albedo=lerp(float3(.107,.285,.354),float3(.57,.72,.68),foam);
o.Metallic=.19;o.Smoothness=.83;
}
ENDCG
}
}
