Shader "Coast/Bough" {
SubShader { Tags { "RenderType"="Opaque" } Cull Off
CGPROGRAM
#pragma surface surf Lambert addshadow
#pragma target 3.0
struct Input { float4 color : COLOR; };
void surf(Input IN,inout SurfaceOutput o){
 o.Albedo=IN.color.rgb*.78;
 o.Emission=IN.color.rgb*.285;
}
ENDCG
}
}
