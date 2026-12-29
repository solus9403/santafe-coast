Shader "Coast/Lamp" {
 Properties{_EmissionColor("Light",Color)=(1,0,0,1)}
 SubShader{Tags{"RenderType"="Opaque"} Cull Off
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _EmissionColor;
 struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;}; O vert(float4 p:POSITION,float2 uv:TEXCOORD0){O o;o.pos=UnityObjectToClipPos(p);o.uv=uv;return o;}
 float4 frag(O i):SV_Target{return float4((_EmissionColor.rgb+float3(.08,.002,.005))*(.76+.24*sin(3.14159*i.uv.x)),1);}
 ENDCG
 }}
}
