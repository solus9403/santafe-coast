#ifndef COAST_LIGHT
#define COAST_LIGHT
float3 _CoastSun;
half3 _CoastTint;
half _Day,_Dusk,_Darkness,_HighBeam,_Braking,_Reverse;
float3 _StreetPos;
half3 CoastGrade(half3 c){
 // Keep the contrast curve monotone at solar and water glints.
 c=clamp(c,0,1.18);
 half l=dot(c,half3(.2126,.7152,.0722));
 c=lerp(l.xxx,c,1.045);
 return saturate(c+c*(1-c)*(.14*(c-.45)+lerp(half3(-.032,.008,.058),half3(.07,.025,-.039),saturate(l))));
}
// Integrate the exponential height profile up to the visible surface.
// The sky terminates at the far end of the scattering layer.
// Three solar columns through a drifting broken marine cloud layer.
float CoastBeam(float2 p){
 return smoothstep(-.62,.68,sin(p.x)+.78*sin(p.y)+.44*sin(p.x*2.7+p.y));
}
half3 CoastScatter(float3 delta){
 if(_Day<=0)return half3(0,0,0);
 float d=max(.01,length(delta)); float3 ray=delta/d;
 d=min(220,d);
 float dy=max(-1.5,ray.y*d*.052);
 float density=exp(-max(0,_WorldSpaceCameraPos.y)*.052);
 float column=density*d*(abs(dy)<.003?1-.5*dy:(1-exp(-dy))/dy);
 float phase=rsqrt(max(.11,1.49-1.4*dot(ray,_CoastSun)));
 float2 slope=_CoastSun.xz/max(.2,_CoastSun.y);
 float2 origin=(_WorldSpaceCameraPos.xz-_WorldSpaceCameraPos.y*slope)*.078+_Time.y*float2(.015,.008);
 float2 stepUV=(ray.xz-ray.y*slope)*d*.026;
 float beam=.48*CoastBeam(origin+.5*stepUV)+.33*CoastBeam(origin+1.5*stepUV)+.19*CoastBeam(origin+2.5*stepUV);
 return _Day*_CoastTint*half3(1,.88,.69)*(1-exp(-.00122*column))*(.56+.87*beam)*(.18+.145*phase*phase*phase);
}
#endif
