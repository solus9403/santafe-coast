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
  return Mathf.Lerp(Mathf.Lerp(levels[i],levels[i+1],x),Mathf.Lerp(levels[i+81],levels[i+82],x),z);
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
  float rise=0;
  if(pavingIndex.TryGetValue(Cell(p),out var nearby))
   foreach(var strip in nearby)rise=Mathf.Max(rise,strip.Rise(p,pad));
  return Elevation(p)+.025f+rise;
 }
 void Pavement(StreetSegment road,DistrictMesh mesh,int side){
  var f=road.forward;var outDir=Vector3.Cross(Vector3.up,f)*side;var up=Vector3.up;
  float width=road.code>=32?3.6f:2.4f;
  float inset=road.length>55?11:4;
  float len=road.length-2*inset;
  if(len<6)return;
  var origin=road.a+f*inset+outDir*(road.radius+width*.5f);
  int count=Mathf.CeilToInt(len/3f);float step=len/count;
  bool Clear(int i){
   if(i<0||i>=count)return false;
   var p=origin+f*((i+.5f)*step);
   return !Driveable(p,-.18f)&&!BuildingAt(p,.22f)&&!Driveable(p+outDir*(width*.38f),0);
  }
  bool prev=false,here=Clear(0);
  for(int i=0;i<count;i++){
   bool next=Clear(i+1);
   if(here){
    var a=origin+f*(step*i);var b=a+f*step;
    float ha=prev?.15f:.009f,hb=next?.15f:.009f;
    var strip=new PavingStrip{start=a,along=f,across=outDir,width=width*.5f,length=step,h0=ha,h1=hb};
    var bounds=new Bounds(a,Vector3.zero);bounds.Encapsulate(b);bounds.Expand(width+1);
    IndexArea(pavingIndex,strip,bounds);
    var centre=(a+b)*.5f+up*(.025f+(ha+hb)*.5f);
    var run=f*step+up*(hb-ha);
    mesh.Quad(centre,Vector3.Cross(up,f)*width,run,up,0,0);
    mesh.Quad(centre-outDir*(width*.5f-.12f)+up*.005f,Vector3.Cross(up,f)*.24f,run,up,1,0);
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
