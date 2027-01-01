Shader "Coast/Bough" {
SubShader { Tags { "RenderType"="Opaque" } Cull Off
CGPROGRAM
#pragma surface surf Leaf vertex:TreeVertex addshadow noforwardadd finalcolor:finishCoast
#pragma target 3.0
#include "CoastNoise.cginc"
struct Input{float4 color:COLOR;float3 worldPos;float facing:VFACE;float3 treeLocal;};
void TreeVertex(inout appdata_full v,out Input o){
 UNITY_INITIALIZE_OUTPUT(Input,o);
 o.treeLocal=v.vertex.xyz;
}
// Thin foliage: wrapped diffuse and a forward scattering lobe on the back face.
half4 LightingLeaf(SurfaceOutput s,half3 L,half3 V,half atten){
 half nl=dot(s.Normal,L);
 half wrap=saturate((nl+.32)/1.32);
 half forward=pow(saturate(dot(-L,V)),4);
 half trans=s.Gloss*saturate(-nl+.15)*(.26+.86*forward);
 return half4(s.Albedo*_LightColor0.rgb*atten*(wrap+half3(.89,1.22,.54)*trans),1);
}
#include "CoastLight.cginc"
void finishCoast(Input i, SurfaceOutput o,inout fixed4 col){
 col.rgb=CoastGrade(col.rgb+CoastScatter(i.worldPos-_WorldSpaceCameraPos));
}
void surf(Input i,inout SurfaceOutput o){
 float leaf=smoothstep(.005,.054,i.color.g-i.color.r);
 float variation=.9+.2*coastNoise(i.worldPos.xz*.8+i.worldPos.y*.22);
 float2 grain=float2(i.treeLocal.x+i.treeLocal.z*.57,i.treeLocal.y);
 float bark=coastNoise(grain*float2(19,2.1));
 float needles=.5*coastNoise((grain+i.treeLocal.zy*.46)*9)+.5*coastNoise((i.treeLocal.zy-i.treeLocal.xx*.43)*12);
 float detail=lerp(.57+.85*bark,.61+.77*needles,leaf);
 float clump=coastNoise((i.treeLocal.xz+i.treeLocal.y*float2(.54,.27))*3.8);
 float blade=smoothstep(.31,.68,needles*.66+clump*.34);
 half3 shade=lerp(half3(.61,.78,.59),half3(1.24,1.12,.85),blade);
 o.Albedo=i.color.rgb*variation*detail*lerp(half3(1,1,1),shade,leaf);
 o.Albedo*=lerp(half3(.73,.8,.66),half3(1.17,1.07,.84),variation*4-3.5);
 o.Normal=float3(0,0,i.facing<0?-1:1);
 o.Gloss=leaf;
 o.Emission=i.color.rgb*.065*_CoastTint;
}
ENDCG
}
}
