using UnityEngine;
using System.Collections;
using System.Collections.Generic;
public partial class Drive {
 // Local coordinates follow the two arms of the published B1 plan.
 // https://songdoconvensia.com/resources/images/parking/img-parking11-1.png
 const float Deck=-5.6f;
 const int GarageLayer=15,PortalLayer=16;
 readonly Dictionary<Vector2Int,List<Bounds>> garageBlocks=new();
 bool inGarage;
 static bool PortalClearance(Vector3 p)=>
  (Mathf.Abs(p.x-224)<7&&p.z>=-70&&p.z<=-38)||
  (Mathf.Abs(p.x-333)<6&&p.z>=85&&p.z<=133);
 static bool Ramp(Vector3 p,out float centre,out float start){
  bool north=p.x>300;
  centre=north?333:224;start=north?92:-62;
  return Mathf.Abs(p.x-centre)<=4.5f&&p.z>=start&&p.z<=start+30;
 }
 static float Grade(float x,float start,float z){
  float u=Mathf.Clamp(z-start,0,30);
  float s=u<3?u*u/6:u>27?27-(30-u)*(30-u)/6:u-1.5f;
  return Mathf.Lerp(Elevation(new Vector3(x,0,start))+.025f,Deck,s/27);
 }
 static bool Interior(Vector3 p,float pad=0){
  return (p.x>=160+pad&&p.x<=320-pad&&p.z>=-32+pad&&p.z<=190-pad)
   ||(p.x>=-22+pad&&p.x<=320-pad&&p.z>=128+pad&&p.z<=190-pad)
   ||(p.x>=315&&p.x<=337.5f-pad&&p.z>=122+pad&&p.z<=135-pad)
   ||(p.x>=328.5f+pad&&p.x<=337.5f-pad&&p.z>=118&&p.z<130)
   ||(p.x>=219.5f+pad&&p.x<=228.5f-pad&&p.z>=-36&&p.z<0);
 }
 bool GarageClear(Vector3 p,float pad){
  if(Ramp(p,out float x,out float start)){
   if(!inGarage&&p.z>start+5)return false;
   return Mathf.Abs(p.x-x)<=4.5f-pad;
  }
  if(!inGarage)return !BuildingAt(p,pad);
  if((Mathf.Abs(p.x-333)<4.5f&&p.z<=92&&p.z>86)||(Mathf.Abs(p.x-224)<4.5f&&p.z<=-62&&p.z> -68))return true;
  if(!Interior(p,pad))return false;
  if(garageBlocks.TryGetValue(Cell(p,12),out var blocks))
   foreach(var b in blocks)
    if(Mathf.Abs(b.center.x-p.x)<b.extents.x+pad&&Mathf.Abs(b.center.z-p.z)<b.extents.z+pad)return false;
  return true;
 }
 void UpdateDeck(Vector3 before,Vector3 next){
  if(Ramp(next,out _,out float start))inGarage=next.z>start+.01f;
  else if(Ramp(before,out _,out float entry)&&next.z<=entry)inGarage=false;
 }
 // Trace using the normal wheelbase, grade and swept vehicle collision checks.
 IEnumerator GarageTest(){
  bool north=Application.absoluteURL.Contains("north");
  float x=north?333:224,start=north?92:-62,aisle=north?128:37,bayX=north?307.7f:205.1f;
  var origin=V(x,0,start-5);
  var rotation=Quaternion.identity;
  yaw=v=turn=0;inGarage=false;
  FollowGrade(ref origin,ref rotation);car.SetPositionAndRotation(origin,rotation);
  float[] lengths={aisle-6-origin.z+rearOffset,3*Mathf.PI,x-bayX-12,3*Mathf.PI,(north?25:4)-rearOffset};
  float[] turns={0,-1f/6,0,north?-1f/6:1f/6,0};
  int first=Time.frameCount;
  for(int pass=0;pass<2;pass++){
   for(int i=0;i<5;i++){
    int k=pass==0?i:4-i;
    float left=lengths[k];
    while(left>.001f){
     float ds=Mathf.Min(.55f,left)*(pass==0?1:-1);
     float moved=MoveCar(ds,turns[k]);
     if(Mathf.Abs(moved-ds)>.002f){CoastStage("blocked B1 "+pass+" "+k+" "+car.position);yield break;}
     Roll(moved,turns[k]);left-=Mathf.Abs(ds);
     yield return null;
    }
   }
   if(pass==0){
    if(!inGarage||Vector3.Distance(car.position,V(bayX,Deck,north?97:47))>.22f){CoastStage("missed B1 "+car.position);yield break;}
    yield return new WaitForSeconds(.45f);
   }
  }
  if(inGarage||Vector3.Distance(car.position,origin)>.2f){CoastStage("exit failed "+car.position);yield break;}
  CoastStage("drive B1 "+(north?"north":"east")+" parked "+(Time.frameCount-first));
  CoastStage("stopped 0");
 }
 void GarageCamera(){
  var p=mode==3?walker:car.position;
  bool onRamp=Ramp(p,out _,out float start);
  bool below=inGarage&&(!onRamp||p.z-start>9);
  bool reveal=below||Mathf.Abs(p.x-224)<40&&Mathf.Abs(p.z+62)<50||
    Mathf.Abs(p.x-333)<40&&Mathf.Abs(p.z-92)<50;
  int mask=below?(1<<GarageLayer)|(1<<PortalLayer)|(1<<8)|1:reveal?-1:~(1<<GarageLayer);
  if(cam.cullingMask!=mask){
   cam.cullingMask=mask;
   cam.farClipPlane=below?410:1200;
   if(web)QualitySettings.shadowDistance=below?0:23;
  }
  if(inGarage&&mode!=2&&mode!=3){
   var eye=cam.transform.position;
   eye.y=Mathf.Clamp(eye.y,p.y+.68f,p.y+2.65f);
   if(!GarageClear(eye,.16f)||onRamp)eye=Vector3.Lerp(p+Vector3.up*2.3f,eye,.45f);
   cam.transform.position=eye;cam.transform.LookAt(p+Vector3.up*.9f);
  }
 }
 void Basement(Material paving){
  var mesh=new DistrictMesh();var up=Vector3.up;var right=Vector3.right;var f=Vector3.forward;
  Vector3 P(float x,float y,float z)=>V(x,Deck+y,z);
  void Block(Vector3 p,Vector3 size,int mat){
   mesh.Box(p,size,mat);
   var bounds=new Bounds(p,size);var lo=Cell(bounds.min-Vector3.one*2,12);var hi=Cell(bounds.max+Vector3.one*2,12);
   for(int x=lo.x;x<=hi.x;x++)for(int z=lo.y;z<=hi.y;z++){
    var key=new Vector2Int(x,z);
    if(!garageBlocks.TryGetValue(key,out var list))garageBlocks[key]=list=new List<Bounds>();
    list.Add(bounds);
   }
  }
  void Room(int x0,int x1,int z0,int z1){
   var size=V(x1-x0,0,z1-z0);var c=P((x0+x1)*.5f,0,(z0+z1)*.5f);
   mesh.Quad(c,right*size.x,f*size.z,up,40,0);
   mesh.Quad(c+up*3.8f,-right*size.x,f*size.z,-up,41,0);
   for(int x=x0+4;x<x1;x+=9){
    mesh.Box(P(x,3.63f,c.z),V(.38f,.34f,size.z),41);
    mesh.Quad(P(x,3.46f,c.z),-right*.38f,f*size.z,-up,41,0);
    for(int z=z0+4;z<z1-2;z+=9){
     mesh.Quad(P(x+1,3.29f,z),-right*.22f,f*4,-up,42,0);
     mesh.Box(P(x+1,3.36f,z),V(.26f,.13f,4),41);
    }
   }
   for(int z=z0+3;z<z1;z+=10){
    for(int k=0;k<3;k++){
     var p=P(c.x,3.2f,z+.24f*k);
     mesh.Box(p,V(size.x,.14f,.14f),k==0?48:41);
     mesh.Quad(p-up*.07f,-right*size.x,f*.14f,-up,k==0?48:41,0);
    }
   }
  }
  Room(160,320,-32,128);Room(-22,320,128,190);Room(320,338,122,135);
  void Wall(float x,float z,float dx,float dz){
   var c=P(x,1.9f,z);mesh.Box(c,V(dx,3.8f,dz),43);
   mesh.Box(c-up*.52f,V(dx+.02f,.39f,dz+.02f),44);
  }
  Wall(149,190,342,.2f);Wall(-22,159,.2f,62);Wall(69,128,182,.2f);
  Wall(160,48,.2f,160);Wall(189.75f,-32,59.5f,.2f);Wall(274.25f,-32,91.5f,.2f);
  Wall(320,45,.2f,154);Wall(320,162.5f,.2f,55);
  Wall(324.25f,122,8.5f,.2f);Wall(328.75f,135,17.5f,.2f);Wall(337.5f,128.5f,.2f,13);
  // Lift lobbies 1-13 around the perimeter in plan order.
  var cores=new[]{P(-18,0,184),P(-18,0,155),P(45,0,131),P(95,0,186),P(168,0,186),P(230,0,186),P(313,0,180),P(316,0,149),P(316,0,97),P(316,0,51),P(316,0,7),P(316,0,-23),P(282,0,-29)};
  for(int i=0;i<cores.Length;i++){
   var c=cores[i];var n=i<2?right:i==2||i==12?f:i<7?-f:-right;
   var t=Vector3.Cross(n,up);
   Block(c+up*1.9f,V(6,3.8f,5),43);
   c+=n*(n.x==0?2.52f:3.02f);
   mesh.Quad(c+up*1.7f,t*5,up*3.4f,n,i<4?44:i<8?45:i<10?46:47,0);
   mesh.Quad(c+n*.02f+up*1.16f,t*1.92f,up*2.32f,n,41,0);
   mesh.Quad(c+n*.03f+up*1.16f,t*.038f,up*2.32f,n,48,0);
   mesh.Sign(c+n*.04f+up*2.85f,n,3.5f,.84f,43+i);
  }
  int count=0;
  void Row(float x,float z,int bays,int face,int zone){
   for(int k=0;k<bays;k++){
    var c=P(x+k*2.7f,.015f,z);
    bool ev=(z==8||z==87||z==151)&&k<3&&x>0&&x<278;
    bool accessible=(z==141||z==173||z==97)&&k>=bays-3||(z==97&&k==bays-4);
    bool compact=z==47&&k<7;
    if(ev||accessible||compact){
     mesh.Quad(c,right*2.61f,f*5,up,ev?47:accessible?46:49,0);
     mesh.Quad(c+up*.03f,right*(2*face),f*(1.1f*face),up,8,ev?61:accessible?62:63);

    }
    for(int j=-1;j<=1;j+=2){
     if(j<0||k==bays-1)mesh.Quad(c+right*(j*1.35f)+up*.008f,right*.092f,f*5.2f,up,50,0);
     mesh.Box(c+V(.73f*j,.06f,-face*1.95f),V(.54f,.125f,.18f),48);
    }
    if(k%4==0){
     var post=c+V(-1.35f,0,-face*2.32f);
     Block(post+up*1.86f,V(.48f,3.76f,.48f),43);
     mesh.Box(post+up*1.62f,V(.505f,.91f,.505f),zone);
     mesh.Box(post+up*.28f,V(.54f,.56f,.54f),48);
     for(int j=-1;j<=1;j+=2)mesh.Sign(post+up*1.66f+f*j*.26f,f*j,.47f,.21f,57+zone-44);
     if(ev)mesh.Box(post+up*.96f+f*face*.39f,V(.42f,1.03f,.31f),46);
    }
    count++;
   }
  }
  // Keep continuous cross aisles on x=224 and z=37,128.
  int[] rows={-21,-11,-2,8,18,28,47,57,67,77,87,97};
  for(int i=0;i<rows.Length;i++){
   int zone=i<6?47:46;int d=i%2==0?-1:1;
   Row(170,rows[i],16,d,zone);Row(235,rows[i],12,d,zone);Row(278,rows[i],12,d,zone);
  }
  foreach(int z in new[]{141,151,163,173}){
   int d=z==141||z==163?-1:1;
   Row(-7,z,20,d,44);Row(61,z,20,d,44);
   Row(134,z,20,d,45);Row(234,z,z==173?21:20,d,45);
  }
  Debug.Assert(count==801);
  foreach(int z in new[]{37,128}){
   mesh.Quad(P(238,.012f,z),right*140,f*6,up,51,0);
   for(int x=172;x<313;x+=9)mesh.Quad(P(x,.025f,z),right*4,f*.11f,up,49,0);
   for(int x=190;x<310;x+=50)foreach(int j in new[]{-1,1})
    mesh.Sign(P(x,2.85f,z)+right*j*.06f,right*j,4.4f,.77f,56);
  }
  mesh.Install(transform,paving,GarageLayer);
 }
}
