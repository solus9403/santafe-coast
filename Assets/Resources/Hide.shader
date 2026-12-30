Shader "Coast/Hide" {
Properties {
_Color("Leather",Color)=(1,1,1,1)
_MainTex("Scale",2D)="white"{}
_BumpMap("Grain",2D)="bump"{}
_Perforated("Ventilation",Float)=0
}
SubShader {
Tags {"RenderType"="Opaque"}
CGPROGRAM
#pragma surface surf Standard fullforwardshadows vertex:vert finalcolor:finishCoast noforwardadd
#pragma target 3.0
sampler2D _BumpMap;
float4 _Color;float _Perforated;
struct Input {float2 uv_MainTex;float3 local;float visibility;float3 viewDir;};
void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.local=v.vertex.xyz;o.visibility=v.color.a;}
#include "CoastLight.cginc"
void finishCoast(Input i, SurfaceOutputStandard o,inout fixed4 col){
 col.rgb=CoastGrade(col.rgb);
}
void surf(Input i,inout SurfaceOutputStandard o){
 float2 u=i.uv_MainTex;
 float3 n=UnpackNormal(tex2D(_BumpMap,u));
 float3 fine=UnpackNormal(tex2D(_BumpMap,float2(u.y,-u.x)*2.37));
 n.xy+=fine.xy*.19;
 float2 t=u*61;
 t.x+=.25*cos(3.14159265*t.y);
 float vis=1-smoothstep(.38,1,length(fwidth(t)));
 float hole=(1-smoothstep(.07,.195,length(frac(t)-.5)))*vis*_Perforated;
 float ao=.63+.37*smoothstep(.48,1.14,i.local.y);
 float edge=pow(1-saturate(abs(normalize(i.viewDir).z)),4);
 o.Albedo=_Color.rgb*(1-.42*hole)*(.976+.048*n.x+.022*fine.y)*ao;
 o.Normal=normalize(float3(n.xy*.51,1));
 o.Occlusion=ao*lerp(.51,1,i.visibility)*(1-.35*hole);
 o.Smoothness=.285+.08*edge+.038*n.y+.017*fine.x-.16*hole;
}
ENDCG
}
Fallback "Standard"
}
