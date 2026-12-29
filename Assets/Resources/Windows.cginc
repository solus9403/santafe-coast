float fillet(float a,float b){
 float k=.047;
 float h=max(k-abs(a-b),0)/k;
 return min(a,b)-h*h*k*.25;
}
float Pane(float3 p){
 float x=abs(p.x),y=p.y,z=p.z,t=y-1.22;
 float side=fillet(min(t+.017*z,.395-t),min(z+2.26-.38*t,.847-1.38*t-z));
 side=fillet(side,min(abs(z+.251+.07*t)-.064,abs(z+1.42-.1*t)-.092));
 side=min(side,min(x-.696+.15*t,.935-x));
 float front=fillet(min(t+.012,.398-t),.736-.317*t-x);
 front=min(front,z-.872+1.39*t);
 float rear=fillet(min(t-.022,.36-t),.675-.26*t-x);
 rear=min(rear,-2.31+.28*t-z);
 return max(side,max(front,rear));
}
