Shader "Coast/Terrain" {
 Properties {
 _MainTex("Grass",2D)="white"{}
 _Soil("Mineral",2D)="gray"{}
 _BumpMap("Stone",2D)="bump"{}
 _BumpScale("Detail",Float)=.44
 _Stone("Stone",Float)=0
 }
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+20"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows noforwardadd finalcolor:grade
 #pragma target 3.0
 #include "CoastLight.cginc"
 sampler2D _MainTex,_BumpMap,_Soil;
 half _BumpScale,_Stone;
 struct Input {float2 uv_MainTex;float3 worldPos;float3 worldNormal;INTERNAL_DATA};
 void grade(Input i,SurfaceOutputStandard o,inout fixed4 c){
  c.rgb=CoastGrade(c.rgb+CoastScatter(i.worldPos-_WorldSpaceCameraPos));
 }
 void surf(Input i,inout SurfaceOutputStandard o){
  float3 p=i.worldPos;
  float2 uv=i.uv_MainTex;
  half3 n=abs(WorldNormalVector(i,float3(0,0,1)));
  half3 w=n*n*n*n;w/=max(.001,w.x+w.y+w.z);
  float3 q=p*.56;
  half3 mineral=tex2D(_Soil,q.zy).rgb*w.x+tex2D(_Soil,q.xz).rgb*w.y+tex2D(_Soil,q.xy).rgb*w.z;
  half3 grass=tex2D(_MainTex,uv).rgb;
  half3 fine=tex2D(_MainTex,uv.yx*4.2).rgb;
  half patch=tex2D(_MainTex,p.xz*.024).g;
  half exposed=max(_Stone,smoothstep(.42,.76,1-n.y+patch*.78+.18*fine.r));
  half wet=1-smoothstep(-1.04,-.54,p.y+mineral.g*.14);
  half3 rock=mineral*lerp(half3(.82,.79,.76),half3(1.28,1.04,.78),patch);
  half3 soil=lerp(grass*half3(.78,.94,.67),mineral*half3(.91,.72,.5),smoothstep(.43,.72,patch));
  o.Albedo=lerp(soil*(.68+.72*fine.g),rock,exposed)*(1-.42*wet);
  half2 bump=UnpackNormal(tex2D(_BumpMap,uv*2.7)).xy;
  o.Normal=normalize(half3(bump*_BumpScale,1));
  o.Metallic=0;
  o.Occlusion=.73+.27*saturate(mineral.g*1.7);
  o.Smoothness=.13+.14*exposed+.42*wet;
 }
 ENDCG
 }
 Fallback "Diffuse"
}
