#ifndef COAST_LIGHT
#define COAST_LIGHT
float3 _CoastSun;
half3 CoastGrade(half3 c){
 half l=dot(c,half3(.2126,.7152,.0722));
 c=lerp(l.xxx,c,1.045);
 return saturate(c+c*(1-c)*(.14*(c-.45)+lerp(half3(-.032,.008,.058),half3(.07,.025,-.039),saturate(l))));
}
// Integrate the exponential height profile up to the visible surface.
// The sky terminates at the far end of the scattering layer.
half3 CoastScatter(float3 delta){
 float d=max(.01,length(delta)); float3 ray=delta/d;
 d=min(220,d);
 float dy=max(-1.5,ray.y*d*.052);
 float density=exp(-max(0,_WorldSpaceCameraPos.y)*.052);
 float column=density*d*(abs(dy)<.003?1-.5*dy:(1-exp(-dy))/dy);
 float phase=rsqrt(max(.065,1.49-1.4*dot(ray,_CoastSun)));
 return half3(1,.86,.64)*(1-exp(-.00115*column))*(.18+.22*phase*phase*phase);
}
#endif
