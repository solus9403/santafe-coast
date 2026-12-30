Shader "Coast/Cockpit" {
Properties {
 _MainTex("Cockpit",2D)="white"{}
 _MR("Metallic roughness",2D)="white"{}
 _Normal("Surface",2D)="bump"{}
}
SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_MR,_Normal;
 struct Input {float2 uv_MainTex;float4 color:COLOR;};
 void surf(Input i,inout SurfaceOutputStandard o){
  float2 uv=i.uv_MainTex;
  half3 a=tex2D(_MainTex,uv).rgb;
  half3 mr=tex2D(_MR,uv).rgb;
  o.Albedo=a;
  o.Normal=UnpackNormal(tex2D(_Normal,uv));
  o.Smoothness=clamp(1-mr.g,.18,.83);
  o.Metallic=mr.b;
  o.Occlusion=lerp(.55,1,i.color.a);
  o.Emission=a*(.12+.42*smoothstep(.49,.87,max(a.b,a.g)));
 }
 ENDCG
}
Fallback "Standard"
}
