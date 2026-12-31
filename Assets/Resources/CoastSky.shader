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
    if(_Day<=0){
     half3 dark=lerp(half3(.178,.232,.344),half3(.035,.059,.124),smoothstep(0,.58,d.y));
     return half4(CoastGrade(dark),1);
    }
    float2 uv=float2(.5-atan2(d.z,d.x)*.15915494,1-acos(clamp(d.y,-1,1))*.31830989);
    // Use the short angular distance across the longitude seam for mip selection.
    float2 dx=ddx(uv),dy=ddy(uv);
    dx.x-=round(dx.x);
    dy.x-=round(dy.x);
    half4 raw=tex2Dgrad(_MainTex,uv,dx,dy);
    // Mask panorama ground and compress the original baked solar highlight.
    half3 hdr=max(0,DecodeHDR(raw,_MainTex_HDR)*_Exposure);
    half3 sky=hdr/(1+.43*max(hdr.r,max(hdr.g,hdr.b)));
    sky=lerp(half3(.75,.82,.87),sky*1.18,smoothstep(.005,.155,d.y));
    float sun=saturate(dot(d,_CoastSun));
    half3 day=sky*_CoastTint+half3(1,.38,.12)*_Dusk*pow(sun,10)*.53;
    day+=half3(1,.84,.58)*_Day*(.27*pow(sun,188)+smoothstep(.99991,.99998,sun));
    half3 night=lerp(half3(.14,.19,.30),half3(.017,.031,.085),smoothstep(0,.58,d.y));
    night+=sky*.055;
    return half4(CoastGrade(lerp(night,day,_Day)+CoastScatter(d*220)),1);
   }
   ENDCG
  }
 }
}
