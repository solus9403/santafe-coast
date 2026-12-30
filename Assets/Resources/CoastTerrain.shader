Shader "Coast/Terrain" {
 Properties { _MainTex("Grass",2D)="white"{} _BumpMap("Stone",2D)="bump"{} _BumpScale("Detail",Float)=.44 }
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+20"}
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "CoastLight.cginc"
 sampler2D _MainTex,_BumpMap;
 float _BumpScale;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 light:TEXCOORD1;half4 mist:TEXCOORD2;};
 V vert(appdata_base v){
  V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;
  float3 p=mul(unity_ObjectToWorld,v.vertex).xyz-_WorldSpaceCameraPos;
  o.light=half3(.46,.49,.52)+half3(.72,.68,.54)*saturate(dot(UnityObjectToWorldNormal(v.normal),_CoastSun));
  o.mist=half4(CoastScatter(p),saturate(1-exp(-.003*length(p))));
  return o;
 }
 half4 frag(V i):SV_Target{
  half3 grain=UnpackNormal(tex2D(_BumpMap,i.uv));
  half3 c=tex2D(_MainTex,i.uv).rgb*i.light*(1+grain.x*_BumpScale*.35);
  half3 strata=tex2D(_MainTex,i.uv.yx*.173+.43).rgb;
  half3 detail=tex2D(_MainTex,i.uv*4.7).rgb;
  c*=lerp(half3(.76,.84,.71),half3(1.28,1.14,.92),smoothstep(.19,.68,strata.r))*(.82+.41*detail.g);
  return half4(CoastGrade(lerp(c,half3(.76,.83,.87),i.mist.w)+i.mist.rgb),1);
 }
 ENDCG
 }
 }
}
