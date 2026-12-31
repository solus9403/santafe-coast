Shader "City/Facade" {
 Properties{_MainTex("Grain",2D)="white"{}}
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+35"}
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "CoastLight.cginc"
 #include "CoastNoise.cginc"
 sampler2D _MainTex;
 struct O {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 norm:TEXCOORD1;};
 O vert(appdata_base v){
 O o;o.pos=UnityObjectToClipPos(v.vertex);o.norm=UnityObjectToWorldNormal(v.normal);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
 half4 frag(O i):SV_Target{
 float3 p=i.world,n=i.norm;
 float2 uv=float2(dot(p.xz,abs(n.zx)),p.y);
 float seed=coastHash(floor(p.xz*abs(n.xz)*2));
 float2 grid=uv/float2(1.65+seed,3.35);grid.y-=.25;
 float2 f=frac(grid),border=min(f,1-f);
 float aa=min(.12,max(fwidth(grid.x),fwidth(grid.y))*.46);
 float lit=coastHash(floor(grid)+seed*14);
 float shop=1-step(4.2,p.y);
 float margin=min(border.x-.046,border.y-lerp(.133,.057,shop));
 float pane=smoothstep(-aa-.002,aa+.002,margin)*(1-abs(n.y));
 half3 wall=lerp(half3(.37,.42,.49),half3(.82,.78,.69),seed);
 wall*=.73+.45*tex2D(_MainTex,uv*.15).r;
 wall*=.62+.38*saturate(dot(n,_CoastSun));
 float3 view=normalize(_WorldSpaceCameraPos-p);
 float sky=smoothstep(-.12,.68,-view.y+.12*lit);
 half3 glass=lerp(half3(.085,.145,.19),half3(.54,.69,.78),sky)*(.76+.25*lit);
 float blind=smoothstep(.58,.61,lit)*(1-step(.72,f.y));
 half3 warm=lerp(half3(1,.68,.35),half3(.59,.85,1),seed);
 float signBand=shop*smoothstep(3.18,3.22,p.y)*(1-step(3.91,p.y));
 half3 c=lerp(wall,glass,pane)*_CoastTint;
 c+=warm*pane*(.09+_Darkness*.75)*max(shop*.77,blind);
 c=lerp(c,lerp(half3(.07,.32,.31),half3(.76,.28,.13),seed)*(.45+.5*step(.21,frac(uv.x*2.2))),signBand);
 float fog=1-exp(-length(_WorldSpaceCameraPos-p)*.0041);
 return half4(CoastGrade(lerp(c,unity_FogColor.rgb,fog)),1);
 }
 ENDCG
 }
 }
}
