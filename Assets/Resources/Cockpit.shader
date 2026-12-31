Shader "Coast/Cockpit" {
Properties {
 _MainTex("Cockpit",2D)="white"{}
 _MR("Metallic roughness",2D)="white"{}
 _Normal("Surface",2D)="bump"{}
}
SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Back
 CGPROGRAM
 #pragma surface surf Standard noforwardadd finalcolor:finishCoast
 #pragma target 3.0
 sampler2D _MainTex,_MR,_Normal;
 struct Input {float2 uv_MainTex;float4 color:COLOR;float3 worldPos;};
 #include "CoastLight.cginc"
void finishCoast(Input i, SurfaceOutputStandard o,inout fixed4 col){
 col.rgb=CoastGrade(col.rgb);
}
void surf(Input i,inout SurfaceOutputStandard o){
  float2 uv=i.uv_MainTex;
  half3 a=tex2D(_MainTex,uv).rgb;
  half3 mr=tex2D(_MR,uv).rgb;
  half3 low=tex2Dbias(_MainTex,float4(uv,0,1.25)).rgb;
  o.Albedo=saturate(a+clamp((a-low)*.32,-.035,.035));
  o.Normal=UnpackNormal(tex2D(_Normal,uv));
  o.Smoothness=clamp(.92-mr.g*mr.g*.83,.21,.84);
  o.Metallic=mr.b;
  o.Occlusion=lerp(.55,1,i.color.a);
  float3 p=mul(unity_WorldToObject,float4(i.worldPos,1)).xyz;
  float band=abs(p.y-(1.018+.022*p.x));
  float dash=smoothstep(.35,.46,p.z)*(1-smoothstep(.72,.84,p.z));
  float trim=(1-smoothstep(.002,.006,band))+.26*exp2(-band*42);
  float foot=exp2(-abs(p.y-.48)*6)*smoothstep(.22,.46,p.z);
  o.Emission=a*(.10+.56*smoothstep(.49,.87,max(a.b,a.g)));
  o.Emission+=_Darkness*(trim*dash*half3(.024,.46,.63)+foot*half3(.027,.055,.12));
 }
 ENDCG
}
Fallback "Standard"
}
