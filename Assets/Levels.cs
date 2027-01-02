using UnityEngine;
using System.Collections.Generic;
public partial class Drive {
 // Smoothed Copernicus relative relief on a 40 m local lattice.
 static readonly float[] levels=new float[81*121];
 static void LoadLevels(){
  var data=System.Convert.FromBase64String(Resources.Load<TextAsset>("Relief").text);
  for(int i=0;i<levels.Length;i++)levels[i]=System.BitConverter.ToInt16(data,2*i)*.001f;
 }
 static float Elevation(Vector3 p){
  float x=Mathf.Clamp(p.x*.025f+40,0,79.999f),z=Mathf.Clamp(p.z*.025f+75,0,119.999f);
  int i=(int)x+81*(int)z;
  x-=(int)x;z-=(int)z;
  float hill=0;
  if(p.x>185&&p.x<350&&p.z>380&&p.z<1040){
   float Rise(float cx,float cz,float rx,float rz){
    float u=(p.x-cx)/rx,v=(p.z-cz)/rz;
    float m=Mathf.Max(0,1-u*u-v*v);return m*m;
   }
   hill=.85f*Rise(299,445,44,60)+1.24f*Rise(243,608,55,81)+1.45f*Rise(255,926,60,95);
  }
  return hill+Mathf.Lerp(Mathf.Lerp(levels[i],levels[i+1],x),Mathf.Lerp(levels[i+81],levels[i+82],x),z);
 }
 struct PavingStrip {
  public Vector3 start,along,across;
  public float length,width,h0,h1;
  public float Rise(Vector3 p,float pad){
   var d=p-start;float u=Vector3.Dot(d,along),v=Mathf.Abs(Vector3.Dot(d,across));
   if(u<-.001f||u>length+.001f||v>width+pad)return 0;
   return Mathf.Lerp(h0,h1,u/length)*(pad==0?1:Mathf.InverseLerp(width+pad,width-pad,v));
  }
 }
 readonly Dictionary<Vector2Int,List<PavingStrip>> pavingIndex=new();
 float Surface(Vector3 p,float pad=.19f){
  if(Ramp(p,out var x,out var start))return Grade(x,start,p.z);
  if(inGarage&&Interior(p))return Deck;
  float rise=0;
  if(pavingIndex.TryGetValue(Cell(p),out var nearby))
   foreach(var strip in nearby)rise=Mathf.Max(rise,strip.Rise(p,pad));
  return Elevation(p)+.025f+rise;
 }
 readonly List<Vector3> lowered=new();
 readonly List<Bounds> decks=new();
 float Kerb(Vector3 p){
  float d=36;
  foreach(var q in lowered)d=Mathf.Min(d,(q-p).sqrMagnitude);
  return Mathf.Lerp(.009f,.17f,Mathf.InverseLerp(2.9f,6,Mathf.Sqrt(d)));
 }
 void Crossing(Vector3[] pts,float width,int code,DistrictMesh mesh){
  var p=(pts[0]+pts[1])*.5f;
  var f=(pts[1]-pts[0]).normalized;var r=Vector3.Cross(Vector3.up,f);
  if(f.sqrMagnitude<.5f)return;
  float radius=width*.5f;
  for(int i=-1;i<=1;i+=2)lowered.Add(p+r*i*(radius+1.45f));
  p.y=.063f;
  int n=Mathf.Max(3,Mathf.RoundToInt(width));
  for(int i=0;i<n;i++)mesh.Quad(p+r*((i+.5f)*width/n-radius),r*.47f,f*3.8f,Vector3.up,9,0);
  bool divided=code%4==1;
  for(int i=1;i>=(divided?1:-1);i-=2)
   mesh.Quad(p-f*i*4.4f+r*(divided?0:i*radius*.5f),r*((divided?width:radius)-.4f),f*.32f,Vector3.up,9,0);
 }
 void Bridge(Vector3[] pts,float width,int kind,DistrictMesh mesh){
  bool motor=kind==1;
  float length=0,done=0;
  for(int i=1;i<pts.Length;i++)length+=Vector3.Distance(pts[i-1],pts[i]);
  var up=Vector3.up;
  float Height(float u){
   float s=Mathf.Sin(Mathf.PI*u/length);
   return kind==2?5.6f:.036f+s*s*Mathf.Min(length*.029f,kind==0?1.52f:.96f);
  }
  for(int i=1;i<pts.Length;i++){
   var delta=pts[i]-pts[i-1];var f=delta.normalized;var r=Vector3.Cross(up,f);
   int n=Mathf.CeilToInt(delta.magnitude/1.85f);
   for(int k=0;k<n;k++){
    float step=delta.magnitude/n;
    var a=pts[i-1]+f*(step*k);var b=a+f*step;
    float ha=Height(done),hb=Height(done+step);done+=step;
    var box=new Bounds(a,Vector3.zero);box.Encapsulate(b);box.Expand(width+1);
    decks.Add(box);
    if(kind!=2)IndexArea(pavingIndex,new PavingStrip{start=a,along=f,across=r,width=width*.5f,length=step,h0=ha,h1=hb},box);
    var p=(a+b)*.5f+up*(.025f+(ha+hb)*.5f);var run=b-a+up*(hb-ha);
    mesh.Quad(p,r*width,run,up,motor?2:15,0);
    mesh.Quad(p-up*.38f,-r*width,run,-up,1,0);
    if(motor&&k%2==0)mesh.Quad(p+up*.009f,r*.15f,run,up,9,0);
    for(int j=-1;j<=1;j+=2){
     var edge=p+r*j*(width*.5f-.07f);
     mesh.Quad(edge-up*.16f,-j*run,up*.45f,r*j,1,0);
     mesh.Box(edge-run*.5f+up*.55f,V(.11f,1.13f,.11f),2);
     for(int l=0;l<4;l++){
      var c=edge+up*(.245f+.28f*l);
      mesh.Quad(c,run,up*.068f,-r,l==3?3:12,0);
      mesh.Quad(c,-run,up*.068f,r,l==3?3:12,0);
      mesh.Quad(c+up*.035f,r*.094f,run,up,12,0);
     }
     if(k%9==4)mesh.Box(edge-r*j*.38f-up*((ha+1)*.5f),V(.66f,ha+1,.66f),1);
    }
   }
  }
 }
 void Pavement(StreetSegment road,DistrictMesh mesh,int side){
  var f=road.forward;var outDir=Vector3.Cross(Vector3.up,f)*side;var up=Vector3.up;
  float width=road.code>=32?3.6f:2.4f;
  float inset=0;
  float len=road.length-2*inset;
  if(len<.15f)return;
  var origin=road.a+f*inset+outDir*(road.radius+width*.5f);
  int count=Mathf.CeilToInt(len/3f);float step=len/count;
  bool Clear(int i){
   if(i<0||i>=count)return false;
   var p=origin+f*((i+.5f)*step);
   return !Driveable(p,-.18f)&&!BuildingAt(p,.22f)&&!Driveable(p+outDir*(width*.38f),0);
  }
  // Join short OSM segments at their shared node, including bends.
  bool Joined(Vector3 node,Vector3 tangent,bool stitch){
   if(!streets.TryGetValue(Cell(node),out var list))return false;
   foreach(var other in list){
    if(other.code==0)continue;
    bool first=(other.a-node).sqrMagnitude<.01f;
    if(!first&&(other.a+other.forward*other.length-node).sqrMagnitude>.01f)continue;
    var next=first?other.forward:-other.forward;
    if(Vector3.Dot(next,tangent)<.77f)continue;
    if(!stitch)return true;
    var outer=Vector3.Cross(up,next)*(Vector3.Dot(tangent,f)>0?side:-side);
    float w=other.code>=32?3.6f:2.4f;
    var a=node+outDir*road.radius;var b=node+outer*other.radius;
    var c=b+outer*w;var d=a+outDir*width;
    if((a-b).sqrMagnitude>.00001f){
     var shift=up*(.025f+Mathf.Min(Kerb((a+d)*.5f),Kerb((b+c)*.5f)));
     mesh.Panel(a+shift,b+shift,c+shift,d+shift,0);
     mesh.Panel(d+shift,c+shift,b+shift,a+shift,0);
     mesh.Panel(a-up*.16f,b-up*.16f,b+shift,a+shift,1);
     mesh.Panel(b-up*.16f,a-up*.16f,a+shift,b+shift,1);
    }
    return true;
   }
   return false;
  }
  bool prev=Joined(road.a,-f,true),here=Clear(0);
  for(int i=0;i<count;i++){
   bool next=i==count-1?Joined(road.a+f*len,f,false):Clear(i+1);
   if(here){
    var a=origin+f*(step*i);var b=a+f*step;
    float ha=prev?Kerb(a):.009f,hb=next?Kerb(b):.009f;
    var strip=new PavingStrip{start=a,along=f,across=outDir,width=width*.5f,length=step,h0=ha,h1=hb};
    var bounds=new Bounds(a,Vector3.zero);bounds.Encapsulate(b);bounds.Expand(width+1);
    IndexArea(pavingIndex,strip,bounds);
    var centre=(a+b)*.5f+up*(.025f+(ha+hb)*.5f);
    var run=f*(step+.018f)+up*(hb-ha);
    mesh.Quad(centre,Vector3.Cross(up,f)*width,run,up,0,0);
    mesh.Quad(centre-outDir*(width*.5f-.12f)+up*.005f,Vector3.Cross(up,f)*.24f,run,up,1,0);
    var gutter=centre-outDir*(width*.5f+.16f)-up*((ha+hb)*.5f-.011f);
    mesh.Quad(gutter,Vector3.Cross(up,f)*.32f,f*step,up,2,0);
    mesh.Quad(gutter-outDir*.24f+up*.004f,Vector3.Cross(up,f)*.115f,f*step,up,9,0);
    if(i%6==3)mesh.Quad(gutter+up*.008f,Vector3.Cross(up,f)*.29f,f*.8f,up,4,0);
    if(road.code>=32){
     mesh.Quad(centre+up*.007f-outDir*.52f,Vector3.Cross(up,f)*.315f,run,up,6,0);
    }
    if(!prev||!next)mesh.Quad(centre+up*.008f,Vector3.Cross(up,f)*(width-.55f),run*.21f,up,10,0);
    for(int j=-1;j<=1;j+=2){
     var left=a+outDir*(j*width*.5f);var right=b+outDir*(j*width*.5f);
     var ad=left-up*.17f;var bd=right-up*.17f;
     left+=up*(.025f+ha);right+=up*(.025f+hb);
     if(side*j>0)mesh.Panel(bd,ad,left,right,1);else mesh.Panel(ad,bd,right,left,1);
    }
   }
   prev=here;here=next;
  }
 }
 void FollowGrade(ref Vector3 p,ref Quaternion rot){
  var right=rot*Vector3.right;var front=rot*Vector3.forward;
  float w=Mathf.Max(.65f,halfWidth[activeCar]-.14f);
  var nose=p+front*(wheelbase-rearOffset);var tail=p-front*rearOffset;
  float a=Surface(nose-right*w),b=Surface(nose+right*w),c=Surface(tail-right*w),d=Surface(tail+right*w);
  var slope=front*wheelbase+Vector3.up*((a+b-c-d)*.5f);
  var cross=right*(2*w)+Vector3.up*((b+d-a-c)*.5f);
  p.y=Mathf.Lerp((c+d)*.5f,(a+b)*.5f,rearOffset/wheelbase);
  rot=Quaternion.LookRotation(slope,Vector3.Cross(slope,cross));
 }
}
