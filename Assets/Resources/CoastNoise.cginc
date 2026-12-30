#ifndef COAST_NOISE
#define COAST_NOISE
float coastHash(float2 p){
 float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
 a+=dot(a,a.yzx+33.33);
 return frac((a.x+a.y)*a.z);
}
float coastNoise(float2 p){
 float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(coastHash(a),coastHash(a+float2(1,0)),f.x),
             lerp(coastHash(a+float2(0,1)),coastHash(a+1),f.x),f.y);
}
#endif
