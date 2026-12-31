using UnityEngine;
using System.Collections;
using System.Collections.Generic;
public partial class Drive {
 bool city;
 float Street(float x)=>96*Mathf.Round(x/96);
 bool Lot(Vector3 p)=>Mathf.Abs(p.x+2.4f)<14&&Mathf.Abs(p.z)<13;
 bool Driveable(Vector3 p,float pad){
  if(Mathf.Abs(p.x)>296-pad||Mathf.Abs(p.z-40)>296-pad)return false;
  float dx=Mathf.Abs(p.x-Street(p.x)),dz=Mathf.Abs(p.z-40-Street(p.z-40));
  return Mathf.Min(dx,dz)<9.8f-pad||(Mathf.Abs(p.x+2.4f)<16-pad&&Mathf.Abs(p.z)<15-pad);
 }
 bool Fits(){
  if(!city)return true;
  for(int i=-1;i<=1;i++){
   var p=car.position+car.forward*(1.56f*i);
   var d=Other.InverseTransformPoint(p);
   if(!Driveable(p,1.03f)||Mathf.Abs(d.x)<1.96f&&Mathf.Abs(d.z)<3.34f)return false;
  }
  return true;
 }
 Vector3 NearestLamp(Vector3 p){
  float x=Street(p.x),z=40+Street(p.z-40);
  var a=V(x-6,7.326f,56+32*Mathf.Round((p.z-56)/32));
  var b=V(16+32*Mathf.Round((p.x-16)/32),7.326f,z+6);
  return (p-a).sqrMagnitude<(p-b).sqrMagnitude?a:b;
 }
 IEnumerator Downtown(){
  city=true;
  Shader.SetGlobalFloat("_City",1);
  var asphalt=M("464851");
  Surface("Shoreline",1,1,(i,j)=>V(-340+680*j,.025f,380-680*i),asphalt,.235f);
  var facade=new Material(Resources.Load<Shader>("CityBlock"));
  facade.mainTexture=Resources.Load<Texture2D>("pavement");
  Mesh[] trees={MakeTree(0),MakeTree(1),MakeTree(2)};
  var treeMat=foliage;
  Random.InitState(47);
  for(int a=-4;a<4;a++){
   for(int b=-4;b<4;b++){
    Vector3 mid=V(96*a+48,0,96*b+88);
    bool plaza=(a==-1||a==0)&&b==-1;
    var blocks=new Panels();var street=new Panels();var heads=new Panels();
    void Box(Panels g,Vector3 p,Vector3 d)=>g.Box(p,d,Quaternion.identity);
    float shift=plaza?(a<0?-5:3):0;
    Vector3 centre=mid+Vector3.right*shift;
    Box(street,centre,V(76-2*Mathf.Abs(shift),.29f,76));
    bool park=!plaza&&(a*7+b*3+60)%6==0;
    if(!park)for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
     float w=Random.Range(22,31)-Mathf.Abs(shift),d=Random.Range(23,31);
     float h=Random.Range(4,16)*3.35f+4;
     var pos=centre+V(i*(17-Mathf.Abs(shift)*.5f),0,j*17);
     Box(blocks,pos+Vector3.up*h*.5f,V(w,h,d));
     Box(blocks,pos+Vector3.up*(h+1.6f),V(w*.74f,3.2f,d*.71f));
     Box(street,pos+Vector3.up*(h+3.89f),V(w*.35f,1.39f,d*.21f));
     Box(street,pos+Vector3.up*4.23f,V(w+1.32f,.22f,d+1.32f));
     Box(street,pos+Vector3.up*h,V(w+.64f,.46f,d+.64f));
    }
    if(park){
     var lawn=new Panels();Box(lawn,mid+Vector3.up*.14f,V(68,.09f,68));
     var m=M("899565");lawn.Install(transform,m,9);
    }
    for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
     var g=Node("Street tree",null,centre+V(i*(34.5f-Mathf.Abs(shift)),.13f,j*21));
     g.gameObject.layer=10;g.localScale=Vector3.one*Random.Range(.55f,.99f);
     g.gameObject.AddComponent<MeshFilter>().sharedMesh=trees[Random.Range(0,3)];
     g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=treeMat;
    }
    void Pole(Vector3 p,Vector3 arm){
     Box(street,p+Vector3.up*3.72f,V(.14f,7.45f,.14f));
     Box(street,p+Vector3.up*.5f,V(.3f,1,.3f));
     Box(street,p+arm*.5f+Vector3.up*7.47f,V(Mathf.Abs(arm.x)+.15f,.14f,Mathf.Abs(arm.z)+.15f));
     var size=V(.43f+Mathf.Abs(arm.x)*.21f,.14f,.43f+Mathf.Abs(arm.z)*.21f);
     Box(street,p+arm+Vector3.up*7.42f,size);
     Box(heads,p+arm+Vector3.up*7.33f,new Vector3(size.x,.047f,size.z));
    }
    for(int j=0;j<3;j++){
     var p=mid+V(37.7f,0,-32+j*32);
     if(plaza)p.x-=10;
     Pole(p,Vector3.right*4.3f);
     Pole(mid+V(-32+j*32,0,-37.7f),Vector3.back*4.3f);
    }
    if(!park)blocks.Install(transform,facade,13);
    street.Install(transform,M("808586"),14);
    heads.Install(transform,M("street"),14);
   }
   yield return null;
  }
  var lines=new Panels();
  for(int i=-3;i<=3;i++){
   float x=4.8f*i-2.4f;
   lines.Box(V(x,.032f,0),V(.112f,.009f,6.8f),Quaternion.identity);
   for(int j=-1;j<=1;j+=2)lines.Box(V(x,.032f,3.4f*j),V(.79f,.009f,.11f),Quaternion.identity);
  }
  lines.Install(transform,M("f5f2dd"),12);
  walker=V(-2.4f,0,7.3f);look=180;pitch=9;
 }
 void SelectCar(bool useTucson,bool approach){
  if(moving||mode!=3)return;
  if(isTucson!=useTucson){
   if(isTucson)tucsonPaint=paint;else santaPaint=paint;
   foreach(var p in groups)if(p.Key.StartsWith("wheel"))p.Value.gameObject.SetActive(true);
   car=useTucson?tucson:santa;groups=useTucson?tucsonParts:santaParts;
   hinge=useTucson?tucsonHinge:santaHinge;paint=useTucson?tucsonPaint:santaPaint;
   car.gameObject.SetActive(true);
   cluster.SetParent(car,false);cluster.localPosition=V(-.41f,useTucson?1.149f:1.196f,.476f);lastDisplay=-1;lastHUD=-1;
   yaw=car.eulerAngles.y;v=turn=0;System.Array.Clear(spin,0,4);
  }
  if(approach){walker=car.TransformPoint(V(-1.85f,0,-.2f));look=yaw+90;pitch=14;}
 }
}
