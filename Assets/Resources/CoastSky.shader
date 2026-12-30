Shader "Coast/Panorama" {
 Properties {
  [NoScaleOffset] _MainTex ("Panorama", 2D) = "gray" {}
  _Exposure ("Exposure", Float) = 1
 }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
#include "CoastLight.cginc"
   sampler2D _MainTex;
   half4 _MainTex_HDR;
   half _Exposure;
   struct SkyVertex { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
   SkyVertex vert(float4 vertex:POSITION) {
    SkyVertex o;
    o.pos=UnityObjectToClipPos(vertex);
    o.dir=vertex.xyz;
    return o;
   }
   half4 frag(SkyVertex i):SV_Target {
    float3 d=normalize(i.dir);
    float2 uv=float2(.5-atan2(d.z,d.x)*.15915494,1-acos(clamp(d.y,-1,1))*.31830989);
    // Use the short angular distance across the longitude seam for mip selection.
    float2 dx=ddx(uv),dy=ddy(uv);
    dx.x-=round(dx.x);
    dy.x-=round(dy.x);
    half4 raw=tex2Dgrad(_MainTex,uv,dx,dy);
    return half4(CoastGrade(DecodeHDR(raw,_MainTex_HDR)*_Exposure+CoastScatter(d*220)),1);
   }
   ENDCG
  }
 }
}
