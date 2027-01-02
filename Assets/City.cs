using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public partial class Drive {
 bool city;
 Vector3 signalEye;float signalLook;
 // Shared scene, navigation and collision data. One Unity unit is one metre.
 // Source and transform are documented in songdo.py. Colour masks for the
 // dashboard and streetlights are drawn from the same road segments as the tyres.
 struct StreetSegment {
  public Vector3 a,forward;
  public float length,radius;
  public int code;
  public bool Contains(Vector3 position,float pad){
   var p=position-a;
   float u=p.x*forward.x+p.z*forward.z;
   float r=radius-pad;
   return u>=-r&&u<=length+r&&Mathf.Abs(p.x*forward.z-p.z*forward.x)<=r;
  }
 }
 readonly Dictionary<Vector2Int,List<StreetSegment>> streets=new();
 readonly List<Vector3> streetLights=new();
 readonly Dictionary<Vector2Int,List<Vector3[]>> footprintIndex=new();
 static Vector2Int Cell(Vector3 p,float size=48)=>new Vector2Int(Mathf.FloorToInt(p.x/size),Mathf.FloorToInt(p.z/size));
 static void IndexArea<T>(Dictionary<Vector2Int,List<T>> index,T value,Bounds bounds){
  var min=Cell(bounds.min);var max=Cell(bounds.max);
  for(int i=min.x;i<=max.x;i++)for(int j=min.y;j<=max.y;j++){
   var key=new Vector2Int(i,j);
   if(!index.TryGetValue(key,out var values))index[key]=values=new List<T>();
   values.Add(value);
  }
 }
 static bool Inside(Vector3[] polygon,Vector3 p,float pad){
  bool inside=false;
  Vector3 prev=polygon[polygon.Length-1];
  foreach(var next in polygon){
   var delta=next-prev;
   if((next.z>p.z)!=(prev.z>p.z)&&p.x<delta.x*(p.z-prev.z)/delta.z+prev.x)inside=!inside;
   if(pad>0){
    var q=p-prev;
    q.y=0;
    float u=Mathf.Clamp01(Vector3.Dot(q,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
    if((q-u*delta).sqrMagnitude<pad*pad)return true;
   }
   prev=next;
  }
  return inside;
 }
 bool BuildingAt(Vector3 p,float pad){
  if(footprintIndex.TryGetValue(Cell(p),out var shapes))
   foreach(var outline in shapes)if(Inside(outline,p,pad))return true;
  return false;
 }
 // Outdoor Convensia car park. Keep the four display bays and full drive aisle
 // clear. Two paved aprons meet the west/east access road along their far edge.
 bool Lot(Vector3 p)=>InApron(p,0);
 bool InApron(Vector3 p,float pad){
  return p.z>=-22+pad&&p.z<=39.6f-pad&&
   ((p.x>=-43+pad&&p.x<=45-pad)||(p.x>=55+pad&&p.x<=107-pad));
 }
 bool Driveable(Vector3 p,float pad){
  if(InApron(p,pad))return true;
  if(streets.TryGetValue(Cell(p),out var spans))
   foreach(var span in spans)if(span.Contains(p,pad))return !BuildingAt(p,pad);
  return false;
 }
 Vector3 NearestLamp(Vector3 p){
  float best=float.MaxValue;
  Vector3 result=V(0,7.33f,0);
  foreach(var lamp in streetLights){
   float d=(lamp-p).sqrMagnitude;
   if(d<best){result=lamp;best=d;}
  }
  return result;
 }
 // One mesh per block per range. ZW carry a surface family and a stable lot
 // number, so neighbouring faces agree on their finish without material swaps.
 sealed class DistrictMesh {
  readonly List<Vector3> positions=new(), normals=new();
  readonly List<Vector4> coords=new();
  readonly List<int> indices=new();
  public void Quad(Vector3 c,Vector3 right,Vector3 up,Vector3 normal,int style,float seed){
   if((style==9||style==10||style==1)&&normal.y>.9f&&up.sqrMagnitude>225){
    int count=Mathf.CeilToInt(up.magnitude/14);
    for(int j=0;j<count;j++)Quad(c+up*((j+.5f)/count-.5f),right,up/count,normal,style,seed);
    return;
   }
   int k=positions.Count;
   right*=.5f;up*=.5f;
   positions.Add(c-right-up);positions.Add(c+right-up);
   positions.Add(c+right+up);positions.Add(c-right+up);
   for(int v=0;v<4;v++)normals.Add(normal);
   coords.Add(new Vector4(0,0,style,seed));coords.Add(new Vector4(1,0,style,seed));
   coords.Add(new Vector4(1,1,style,seed));coords.Add(new Vector4(0,1,style,seed));
   indices.Add(k);indices.Add(k+2);indices.Add(k+1);
   indices.Add(k);indices.Add(k+3);indices.Add(k+2);
  }
  public void Box(Vector3 c,Vector3 size,int style,float seed=0){
   Vector3 x=Vector3.right*size.x,y=Vector3.up*size.y,z=Vector3.forward*size.z;
   Quad(c+.5f*x,z,y,Vector3.right,style,seed);
   Quad(c-.5f*x,-z,y,Vector3.left,style,seed);
   Quad(c+.5f*z,-x,y,Vector3.forward,style,seed);
   Quad(c-.5f*z,x,y,Vector3.back,style,seed);
   Quad(c+.5f*y,x,z,Vector3.up,style,seed);
   if(c.y>size.y*.5f+.15f)Quad(c-.5f*y,-x,z,Vector3.down,style,seed);
  }
  public void Sign(Vector3 centre,Vector3 normal,float width,float height,int row){
   Quad(centre,Vector3.Cross(normal,Vector3.up)*width,Vector3.up*height,normal,8,row);
  }
  // CCW in projected XZ is downward in Unity. Reverse only the roof indices.
  public void Lid(Vector3[] ring,int[] triangles,float y,int style,float seed){
   if(style==5||style==11){
    void Triangle(Vector3 a,Vector3 b,Vector3 c,int depth){
     float ab=(b-a).sqrMagnitude,bc=(c-b).sqrMagnitude,ca=(a-c).sqrMagnitude;
     if(depth<12&&Mathf.Max(ab,Mathf.Max(bc,ca))>(a.x>145&&a.x<370&&a.z>350&&a.z<1090?36:900)){
      if(bc>ab&&bc>=ca){var q=a;a=b;b=c;c=q;}
      else if(ca>ab&&ca>bc){var q=c;c=b;b=a;a=q;}
      var m=(a+b)*.5f;Triangle(a,m,c,depth+1);Triangle(m,b,c,depth+1);return;
     }
     void Add(Vector3 pt){
      indices.Add(positions.Count);positions.Add(pt+Vector3.up*y);normals.Add(Vector3.up);
      coords.Add(new Vector4(0,0,style,seed));
     }
     Add(c);Add(b);Add(a);
    }
    for(int i=0;i<triangles.Length;i+=3)Triangle(ring[triangles[i]],ring[triangles[i+1]],ring[triangles[i+2]],0);
    return;
   }
   int start=positions.Count;
   foreach(var v in ring){
    positions.Add(v+Vector3.up*y);normals.Add(Vector3.up);coords.Add(new Vector4(0,0,style,seed));
   }
   for(int j=triangles.Length-1;j>=0;j--)indices.Add(start+triangles[j]);
  }
  public void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int style,float seed=0){
   int first=positions.Count;
   var normal=Vector3.Cross(d-a,b-a).normalized;
   Quad(Vector3.zero,Vector3.zero,Vector3.zero,normal,style,seed);
   positions[first]=a;positions[first+1]=b;positions[first+2]=c;positions[first+3]=d;
  }
  public void Road(Vector3 c,Vector3 across,Vector3 along){
   if(along.sqrMagnitude>144){
    int pieces=Mathf.CeilToInt(along.magnitude/11);
    for(int j=0;j<pieces;j++)Road(c+along*((j+.5f)/pieces-.5f),across,along/pieces);
    return;
   }
   Quad(c+Vector3.up*.025f,across,along,Vector3.up,0,0);
   for(int i=positions.Count-4;i<positions.Count;i++){
    var p=positions[i];coords[i]=new Vector4(p.x*.235f,p.z*.235f,0,0);
   }
  }
  public void Install(Transform parent,Material mat,int layer,bool road=false){
   if(indices.Count==0)return;
   var mesh=new Mesh{name=mat.name};
   if(positions.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   for(int i=0;i<positions.Count;i++){
    var p=positions[i];var uv=coords[i];
    if(mat.name=="Songdo skyline"){uv.x=p.y;coords[i]=uv;}
    positions[i]=p+Vector3.up*Elevation(p);
   }
   mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetUVs(0,coords);
   if(road){var t=new Vector4[positions.Count];for(int j=0;j<t.Length;j++)t[j]=new Vector4(1,0,0,-1);mesh.tangents=t;}
   mesh.SetTriangles(indices,0);
   var obj=new GameObject(mat.name);obj.layer=layer;obj.transform.SetParent(parent,false);
   obj.AddComponent<MeshFilter>().sharedMesh=mesh;
   var rend=obj.AddComponent<MeshRenderer>();rend.sharedMaterial=mat;
   rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   mesh.UploadMeshData(true);
  }
 }
 Texture2D SignSheet(){
  var signs=new Texture2D(2,2,TextureFormat.RGBA32,true){name="Songdo bilingual signs",filterMode=FilterMode.Trilinear,anisoLevel=4,wrapMode=TextureWrapMode.Clamp};
  signs.LoadImage(System.Convert.FromBase64String(Resources.Load<TextAsset>("StreetSigns").text),true);
  return signs;
 }
 Mesh StreetTree(int style){
  var points=new List<Vector3>();var col=new List<Color32>();var tri=new List<int>();
  Color trunk=C("4e4033"),baseLeaf=C(style==0?"51743c":"77864b");
  void SurfacePart(int around,int rows,Vector3 p,Vector3 scale,bool bark){
   int start=points.Count;
   for(int j=0;j<=rows;j++){
    float b=j/(float)rows,lat=Mathf.PI*(b-.5f);
    for(int k=0;k<around;k++){
     float a=tau*k/around;
     float radius=bark?1-.53f*b:Mathf.Cos(lat)*Random.Range(.86f,1.16f);
     var pt=V(radius*Mathf.Cos(a),bark?b:Mathf.Sin(lat),radius*Mathf.Sin(a));
     points.Add(p+Vector3.Scale(scale,pt));
     col.Add(bark?trunk:baseLeaf*Random.Range(.76f,1.14f)*(.63f+.54f*b));
     if(j==rows)continue;
     int l=start+j*around+k,m=start+j*around+(k+1)%around;
     tri.AddRange(new[]{l,l+around,m,m,l+around,m+around});
    }
   }
  }
  SurfacePart(9,1,Vector3.zero,V(.154f,3.66f,.154f),true);
  for(int i=0;i<9;i++){
   float a=tau*i/9,r=i%2==0?1.7f:1.13f;
   var crown=V(Mathf.Cos(a)*r,4.18f+Random.value*1.33f,Mathf.Sin(a)*r);
   int start=points.Count;
   SurfacePart(5,1,Vector3.zero,V(.085f,1,.085f),true);
   for(int k=start;k<points.Count;k++){
    var q=points[k];points[k]=V(q.x,0,q.z)+Vector3.Lerp(V(0,1.94f,0),crown,q.y);
   }
   SurfacePart(8,4,crown,V(1.28f,style==0?.96f:1.41f,1.27f),false);
   SurfacePart(6,3,crown+V(.54f,.43f,-.39f),V(.92f,.83f,.86f),false);
  }
  // Break the silhouette with clusters of small elliptical leaves at branch tips.
  for(int i=0;i<9;i++){
   float a=tau*i/9;
   var outward=V(Mathf.Cos(a),0,Mathf.Sin(a));
   var across=Vector3.Cross(Vector3.up,outward);
   for(int j=0;j<18;j++){
    var root=outward*((i%2==0?2.66f:2.04f)+.24f*Mathf.Cos(j*2.31f))
     +across*Mathf.Sin(j*2.4f)*.55f+Vector3.up*(4.66f+Mathf.Cos(j*1.81f+i)*.69f);
    var tip=root+outward*.39f+Vector3.up*(.31f*Mathf.Sin(j+i));
    var edge=across*.11f+Vector3.up*(.13f*Mathf.Cos(j));
    int n=points.Count;
    points.Add(root);points.Add((root+tip)*.5f-edge);points.Add(tip);points.Add((root+tip)*.5f+edge);
    col.Add(baseLeaf*.62f);col.Add(baseLeaf*.84f);col.Add(baseLeaf*1.19f);col.Add(baseLeaf);
    tri.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
   }
  }
  SurfacePart(9,5,V(0,5.55f,0),V(1.84f,1.21f,1.84f),false);
  var mesh=new Mesh{name="Street canopy"};
  mesh.SetVertices(points);mesh.SetTriangles(tri,0);mesh.SetColors(col);mesh.RecalculateNormals();
  mesh.UploadMeshData(true);return mesh;
 }
 // Tiles separate large landmarks from the short-range kerbs, shop trim,
 // parking paint and street lights. Detail meshes have no per-frame scripts.
 sealed class CityTile {
  public readonly DistrictMesh facades=new(),land=new(),asphalt=new(),detail=new();
  public readonly Panels heads=new();
 }
 // Road mask, spill field and waterways use a shared 2.56 × 4.8 km mask.
 sealed class Wayfinder {
  const int size=1024,rows=1920;
  const float pixel=2560f/size;
  readonly Color32[] pixels=new Color32[size*rows];
  static int X(float p)=>Mathf.Clamp(Mathf.FloorToInt((p+1600)/pixel),0,size-1);
  static int Z(float p)=>Mathf.Clamp(Mathf.FloorToInt((p+3000)/pixel),0,rows-1);
  static Vector3 Pt(int x,int z)=>new Vector3((x+.5f)*pixel-1600,0,(z+.5f)*pixel-3000);
  public void Road(StreetSegment segment,Bounds box){
   for(int z=Z(box.min.z);z<=Z(box.max.z);z++)for(int x=X(box.min.x);x<=X(box.max.x);x++)
    if(segment.Contains(Pt(x,z),0))pixels[z*size+x].r=255;
  }
  public void Light(Vector3 p){
   p.y=0;
   for(int z=Z(p.z-17);z<=Z(p.z+17);z++)for(int x=X(p.x-17);x<=X(p.x+17);x++){
    float d=(Pt(x,z)-p).sqrMagnitude;
    int idx=z*size+x;
    pixels[idx].g=(byte)Mathf.Max(pixels[idx].g,255*Mathf.Exp(-.012f*d));
   }
  }
  public void Water(Vector3[] ring,Bounds box,bool grass=false){
   for(int z=Z(box.min.z);z<=Z(box.max.z);z++)for(int x=X(box.min.x);x<=X(box.max.x);x++)
    if(Inside(ring,Pt(x,z),0)){
     if(grass)pixels[z*size+x].a=255;else pixels[z*size+x].b=255;
    }
  }
  public void Install(){
   var texture=new Texture2D(size,rows,TextureFormat.RGBA32,true,true){
    name="Songdo roads, lamplight and canal",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
   texture.SetPixels32(pixels);texture.Apply(true,true);
   Shader.SetGlobalTexture("_SongdoMap",texture);
  }
 }
 // Site-specific geometry sits on real map outlines. Taper and cladding
 // details are visual approximations, not surveyed building sections.
 void Building(CityTile tile,Vector3[] pts,int[] tri,Bounds box,float h,int id){
  var blocks=tile.facades;var trim=tile.detail;var land=tile.land;
  Vector3 up=Vector3.up,centre=box.center;
  float seed=Random.value;
  int style=id!=0||h>80?0:h>32?2:Random.Range(0,4);
  // Mapped land use drives the exterior family. Stable variation within each block.
  int use=id>=9?id:0;
  if(use!=0){
   seed=.18f+.72f*Mathf.PerlinNoise(centre.x*.027f+41,centre.z*.029f+92);
   style=use==11?2:use==12?3:use==13?0:use==14?1:2;
   id=0;
  }
  bool market=(centre-V(7,0,272)).sqrMagnitude<1500&&h<30;
  bool hotel=(centre-V(-133,0,440)).sqrMagnitude<2500&&h>50;
  if(market){style=2;seed=.66f;}
  if(hotel){style=3;seed=.42f;}
  if(id==8)style=1;
  if(id==6)style=2;
  if(id==3)seed=.93f;
  if(id==1||id==2)seed=.31f;
  if(id==4){
   // A continuous lower surface across three flared supports. Use the same
   // subdivision on every shared edge so the soffit and perimeter meet.
   float Soffit(Vector3 p){
    float Radius(float x,float z,float width,float depth){
     float dx=(p.x-x)/width,dz=(p.z-z)/depth;
     return Mathf.Sqrt(dx*dx+dz*dz);
    }
    float Join(float a,float b){
     float w=Mathf.Max(.22f-Mathf.Abs(a-b),0);
     return Mathf.Min(a,b)-w*w/.88f;
    }
    float r=Join(Radius(61,1253,25,25),Join(Radius(64,1299,13,14),Radius(94,1297,14,15)));
    return Mathf.Lerp(-.24f,h-.71f,Mathf.Clamp01((Mathf.Pow(r,1.42f)-.083f)*1.08f));
   }
   Vector3 Lower(Vector3 p)=>p+up*Soffit(p);
   void Under(Vector3 a,Vector3 b,Vector3 c,int depth){
    if(depth==0){
     var x=Lower(a);var y=Lower(b);var z=Lower(c);
     if(Vector3.Cross(z-x,y-x).y<0)land.Panel(x,y,z,z,28);
     else land.Panel(x,z,y,y,28);
     return;
    }
    var ab=(a+b)*.5f;var bc=(b+c)*.5f;var ca=(c+a)*.5f;
    Under(a,ab,ca,depth-1);Under(ab,b,bc,depth-1);
    Under(ca,bc,c,depth-1);Under(ab,bc,ca,depth-1);
   }
   for(int i=0;i<tri.Length;i+=3)Under(pts[tri[i]],pts[tri[i+1]],pts[tri[i+2]],4);
   for(int i=0;i<pts.Length;i++){
    var a=pts[i];var b=pts[(i+1)%pts.Length];
    for(int j=0;j<16;j++){
     var l=Vector3.Lerp(a,b,j/16f);var r=Vector3.Lerp(a,b,(j+1)/16f);
     land.Panel(Lower(l),Lower(r),r+up*(h-.31f),l+up*(h-.31f),28);
     land.Panel(l+up*(h-.31f),r+up*(h-.31f),r+up*h,l+up*h,2);
    }
   }
   land.Lid(pts,tri,h,12,0);
   void Crossing(Vector3 a,Vector3 b){
    var dir=(b-a).normalized;var side=Vector3.Cross(up,dir);
    var middle=(a+b)*.5f;
    land.Quad(middle+up*.157f,side*3.08f,b-a,up,1,0);
    for(int d=-1;d<=1;d+=2){
     var rail=middle+side*(1.49f*d);
     for(int r=0;r<3;r++){
      var level=rail+up*(r==0?.09f:r==1?.67f:1.23f);
      land.Quad(level,(b-a)*d,up*(r==0?.18f:.063f),side*d,r==2?12:2,0);
      land.Quad(level,(a-b)*d,up*(r==0?.18f:.063f),-side*d,r==2?12:2,0);
     }
     int posts=Mathf.CeilToInt((b-a).magnitude/2.3f);
     for(int k=0;k<posts;k++)trim.Box(rail+dir*((b-a).magnitude*(k/(float)posts-.5f))+up*.68f,V(.07f,1.17f,.07f),12);
    }
   }
   Crossing(V(26,0,1242),V(74,0,1276));Crossing(V(74,0,1276),V(86,0,1259));
   return;
  }
  if(id==5&&pts.Length==4){
   // G Tower. Recess a corner of the floor plate for each atrium and
   // span the bevel with a separate mullioned glass wall.
   float storey=h/33;
   for(int floor=0;floor<33;floor++){
    int section=Mathf.Min(floor/7,3);
    int cut=(section+2)%4;
    float start=floor-section*7;
    float Depth(float u)=>section==3?Mathf.Clamp01((u-6)/6)*25:
     Mathf.Clamp01(1-u/6)*29;
    Vector3 End(int i,int other,float u)=>Vector3.MoveTowards(pts[i],pts[other],
     i==cut?Depth(u):0)+up*((floor+u-start)*storey);
    for(int i=0;i<4;i++){
     int j=(i+1)%4;
     void Face(float y0,float y1,int styleId){
      var a=End(i,j,start+y0);var b=End(j,i,start+y0);
      var c=End(j,i,start+y1);var d=End(i,j,start+y1);
      land.Panel(a,b,c,d,styleId,0);
     }
     Face(0,.23f,2);Face(.23f,.32f,12);Face(.32f,.92f,29);Face(.92f,1,12);
    }
    int left=(cut+3)%4,right=(cut+1)%4;
    var l=End(cut,left,start);var r=End(cut,right,start);
    var l2=End(cut,left,start+1);var r2=End(cut,right,start+1);
    if((r-l).sqrMagnitude+(r2-l2).sqrMagnitude>.01f){
     land.Panel(l,r,r2,l2,30);
     var lip=(pts[cut]-centre).normalized*.085f;
     land.Panel(l+lip,Vector3.Lerp(l,r,.06f)+lip,Vector3.Lerp(l2,r2,.06f)+lip,l2+lip,12);
     land.Panel(Vector3.Lerp(l,r,.94f)+lip,r+lip,r2+lip,Vector3.Lerp(l2,r2,.94f)+lip,12);
     if(start==0||floor==32){
      var corner=pts[cut]+up*storey*(floor==32?33:floor);
      if(floor==32)land.Panel(l2,r2,corner,corner,2);
      else land.Panel(r,l,corner,corner,12);
     }
    }
   }
   var roof=(Vector3[])pts.Clone();
   roof[1]=Vector3.MoveTowards(pts[1],pts[2],25);
   var roofCut=new[]{roof[1],roof[2],roof[3],roof[0],Vector3.MoveTowards(pts[1],pts[0],25)};
   land.Lid(roofCut,new[]{0,1,2,0,2,3,0,3,4},h,2,0);
   return;
  }
  if(id==3&&pts.Length==6){
   // Six surveyed base corners converge in pairs into the triangular crown.
   var northEast=V(163,0,300);var northWest=V(111,0,301);var south=V(134,0,252);
   var crown=new[]{northEast,northWest,northWest,south,south,northEast};
   for(int i=0;i<6;i++){
    int j=(i+1)%6;
    Vector3 Point(float u,float t)=>Vector3.Lerp(Vector3.Lerp(pts[i],pts[j],u),
      Vector3.Lerp(crown[i],crown[j],u),t)+up*(h*t);
    int bays=Mathf.CeilToInt(Mathf.Max(Vector3.Distance(pts[i],pts[j]),Vector3.Distance(crown[i],crown[j]))/4.5f);
    for(int band=0;band<12;band++){
     float a=band/12f,b=(band+1)/12f;
     for(int k=0;k<bays;k++){
      float s=k/(float)bays,e=(k+1f)/bays;
      var l=Point(s,a);var r=Point(e,a);var l2=Point(s,b);var r2=Point(e,b);
      blocks.Panel(l,r,r2,l2,0,.79f);
      var offset=Vector3.Cross(l2-l,r-l).normalized*.14f;
      land.Panel(l+offset,Vector3.Lerp(l,r,.055f)+offset,Vector3.Lerp(l2,r2,.055f)+offset,l2+offset,12);
     }
    }
    foreach(float level in new[]{.298f,.573f,.824f,.973f}){
     var l=Point(0,level);var r=Point(1,level);
     var offset=Vector3.Cross(up,r-l).normalized*.29f;
     land.Panel(l+offset,r+offset,Point(1,level+.012f)+offset,Point(0,level+.012f)+offset,2);
    }
   }
   land.Lid(new[]{northEast,northWest,south},new[]{0,1,2},h,12,0);
   return;
  }
  // Park museum's pale scroll facade and hanok roofs on mapped courtyard footprints.
  if(id==8||id==6||id==7){
   for(int j=0;j<pts.Length;j++){
    Vector3 left=pts[j],right=pts[(j+1)%pts.Length],run=right-left;
    Vector3 outDir=Vector3.Cross(up,run).normalized;
    if(id==8){
     for(float x=.3f;x<run.magnitude;x+=.62f){
      var basePt=left+run.normalized*x+outDir*.24f;
      trim.Quad(basePt+up*(h-.33f),run.normalized*.18f,up*.66f,outDir,3,0);
      trim.Quad(basePt+up*(h-.04f)+outDir*.45f,run.normalized*.132f,outDir*1.18f,-up,3,0);
     }
     var eave=outDir*1.25f+up*h;
     land.Panel(left+eave,right+eave,Vector3.Lerp(right,centre,.64f)+up*(h+2.53f),Vector3.Lerp(left,centre,.64f)+up*(h+2.53f),16);
     land.Panel(left+eave-up*.3f,right+eave-up*.3f,right+eave,left+eave,3);
     for(float x=0;x<run.magnitude;x+=2.75f)land.Box(left+run.normalized*x+up*h*.5f,V(.22f,h,.22f),3);
    }else if(id==6){
     land.Panel(left+up*3,right+up*3,right+up*h,left+up*h,12);
     land.Panel(left+outDir*.25f+up*(h-1),right+outDir*.25f+up*(h-1),right+outDir*.25f+up*(h+1),left+outDir*.25f+up*(h+1),12);
    }else land.Quad((left+right)*.5f+up*4+outDir*.5f,run,outDir*1.75f,up,3,0);
   }
   if(id==8){
    var inner=new Vector3[pts.Length];
    for(int j=0;j<pts.Length;j++)inner[j]=Vector3.Lerp(pts[j],centre,.64f);
    land.Lid(inner,tri,h+2.53f,16,0);
   }
  }
  var top=new Vector3[pts.Length];
  for(int i=0;i<pts.Length;i++){
   top[i]=pts[i];
  }
  for(int i=0;i<pts.Length;i++){
   int j=(i+1)%pts.Length;
   var a=pts[i];var b=pts[j];
   Vector3 delta=b-a,normal=Vector3.Cross(up,delta).normalized;
   float length=delta.magnitude;
   if(length<.01f)continue;
   if(use==9||use==10){
    bool mall=use==9;
    var basePoint=(a+b)*.5f;var tangent=delta/length;
    void Strip(float low,float high,int material,float inset){
     land.Quad(basePoint+up*((low+high)*.5f)+normal*inset,delta,up*(high-low),normal,material,seed);
    }
    if(mall){
     Strip(0,5.6f,29,0);Strip(5.6f,13.3f,31,0);Strip(13.3f,h,32,0);
     if(length>12){
      Strip(4.98f,5.33f,2,.13f);Strip(h-.34f,h,2,.12f);
      int bays=Mathf.CeilToInt(length/5.2f);
      for(int k=0;k<bays;k++){
       var p=Vector3.Lerp(a,b,(k+.5f)/bays);
       trim.Quad(p+normal*.28f+up*2.73f,tangent*.37f,up*5.46f,normal,12,0);
       if(k%5<3)trim.Quad(p+normal*.22f+up*17.09f,delta*.998f/bays,up*7.45f,normal,30,0);
      }
      if(normal.z>.9f&&basePoint.z> -1140&&length>60){
       land.Sign(basePoint+normal*.31f+up*9.34f,normal,39,5.48f,7);
       var entrance=basePoint+tangent*39;
       trim.Quad(entrance+normal*2+up*5.51f,tangent*16,normal*4.3f,up,12,0);
       for(int side=-1;side<=1;side+=2)trim.Box(entrance+tangent*side*7+normal*3.84f+up*2.7f,V(.36f,5.4f,.36f),2);
      }
     }
    }else{
     Strip(0,h,33,0);Strip(h*.67f,h*.85f,29,.035f);
     if(length>24){
      int bays=Mathf.CeilToInt(length/12);
      for(int k=0;k<bays;k++){
       var p=Vector3.Lerp(a,b,(k+.5f)/bays);
       land.Quad(p+up*h*.5f+normal*.12f,tangent*1.24f,up*h,normal,12,0);
      }
      Strip(h-.57f,h,12,.16f);
      if(length>50&&basePoint.z< -2620&&basePoint.x< -815&&basePoint.x> -1000&&normal.z< -.92f){
       land.Sign(basePoint+normal*.42f+up*h*.49f,normal,32,4.1f,15);
      }
     }
    }
    continue;
   }
   bool store=id==0&&h>5&&h<45&&use!=11&&use!=14;
   if(use==11&&length>12){
    var mid=(a+b)*.5f;
    for(int jx=0;jx<3;jx++){
     var strip=mid+delta*((jx-1)*.39f)+normal*.24f;
     land.Quad(strip+up*h*.5f,delta.normalized*(jx==1?2.45f:1.13f),up*h,normal,jx==1?32:31,seed);
    }
    land.Quad(mid+up*(h+.56f),delta,up*1.13f,normal,31,seed);
   }
   if(use==13&&length>12){
    for(int side=-1;side<=1;side+=2)
     land.Quad((a+b)*.5f+delta*(side*.46f)+normal*.3f+up*h*.5f,delta.normalized*1.12f,up*h,normal,32,seed);
   }
   float plinth=store?4:0;
   if(store)blocks.Quad((a+b)*.5f+up*2,delta,up*4,normal,4,seed);
   blocks.Panel(a+up*plinth,b+up*plinth,top[j]+up*h,top[i]+up*h,style,seed);
   if(market&&length>9){
    for(int floor=1;floor<=3;floor++){
     var belt=(a+b)*.5f+normal*.57f+up*(floor*3.52f+5.3f);
     land.Quad(belt,delta,up*1.63f,normal,12,0);
     land.Quad(belt-up*.88f,delta,up*.14f,normal,2,0);
    }
   }
   if(hotel&&length>9){
    for(int floor=2;floor*3.35f<h-2;floor++)
     land.Quad((a+b)*.5f+normal*.26f+up*(floor*3.35f),delta,up*.42f,normal,12,0);
   }
   // Deep curtain-wall fins and projecting floor bands break up the long elevations.
   if(length>8 && (h>42||id==1)){
    int bays=Mathf.Clamp(Mathf.RoundToInt(length/(id==0?6:3)),2,48);
    var finAxis=delta.normalized;
    for(int k=1;k<bays;k++){
     float f=(float)k/bays;
     var foot=Vector3.Lerp(a,b,f)+up*plinth;
     var cap=Vector3.Lerp(top[i],top[j],f)+up*h;
     var fin=normal*(id==0?.32f:.59f);
     (id==0?trim:land).Panel(foot,foot+fin,cap+fin,cap,2);
     (id==0?trim:land).Panel(foot+fin,foot+fin+finAxis*.15f,cap+fin+finAxis*.15f,cap+fin,12);
    }
    for(float level=7.35f;level<h-1;level+=id==0?13.4f:3.35f){
     var l=Vector3.Lerp(a,top[i],level/h)+up*level+normal*.17f;
     var r=Vector3.Lerp(b,top[j],level/h)+up*level+normal*.17f;
     (id==0?trim:land).Panel(l,r,r+up*.32f,l+up*.32f,2);
    }
   }
   if(h>65 && id==0 && length>7){
    // Alternating stone piers, set-back rooftop equipment and parapet slots.
    for(float offset=1;offset<length;offset+=7.4f){
     var col=a+delta.normalized*offset+normal*.39f;
     trim.Quad(col+up*(h*.5f),delta.normalized*.84f,up*h,normal,12,0);
    }
    trim.Quad((a+b)*.5f+up*(h+.8f),delta,up*1.6f,normal,12,0);
    var parapet=Vector3.Lerp((a+b)*.5f,centre,.35f)+up*(h+2.1f);
    trim.Quad(parapet,delta*.65f,up*4.2f,normal,2,0);
   }
   bool parkBlock=centre.x>375&&centre.x<470&&centre.z>370&&centre.z<661;
   if(parkBlock&&h>100&&length>15){
    int bays=Mathf.RoundToInt(length/7);
    for(int k=0;k<=bays;k++){
     var basePt=Vector3.Lerp(a,b,k/(float)bays)+normal*.19f;
     land.Quad(basePt+up*h*.5f,delta.normalized*(k%3==0?1.08f:.4f),up*h,normal,12,0);
    }
    for(float y=17;y<h;y+=10.05f)
     land.Quad((a+b)*.5f+up*y+normal*.13f,delta,up*.51f,normal,1,0);
   }
   if(!store||length<9)continue;
   if(parkBlock){
    var sillPt=(a+b)*.5f+normal*.92f;
    foreach(float y in new[]{4.28f,8.96f}){
     trim.Quad(sillPt+up*y,delta,up*.87f,normal,12,0);
     trim.Quad(sillPt+up*(y-.45f),delta,up*.095f,normal,2,0);
    }
    int spans=Mathf.CeilToInt(length/3.8f);
    for(int k=0;k<spans;k++){
     var bay=Vector3.Lerp(a,b,(k+.5f)/spans)+normal*.96f;
     trim.Quad(bay+up*5.31f,delta*.984f/spans,up*1.1f,normal,21,0);
     trim.Quad(bay+up*5.89f,delta/spans,up*.087f,normal,12,0);
     trim.Quad(bay+up*7.53f,delta*.95f/spans,up*.34f,normal,3,0);
     trim.Quad(bay+up*2,delta.normalized*.27f,up*4,normal,12,0);
    }
   }
   // Retail podiums around the plaza. The second storey alternates recessed
   // blue glazing and bronze vertical screens, behind a stone cornice.
   if((centre.sqrMagnitude<540000 || (centre.x>365&&centre.x<510&&centre.z>330&&centre.z<1050)) && h>8){
    var heading=delta.normalized;
    var sill=(a+b)*.5f+normal*.27f;
    trim.Quad(sill+up*7.91f,delta,up*.42f,normal,12,0);
    int bays=Mathf.Clamp(Mathf.RoundToInt(length/5.3f),2,20);
    for(int q=0;q<bays;q++){
     var foot=Vector3.Lerp(a,b,(q+.5f)/bays)+normal*.24f;
     if(q%3==1){
      trim.Quad(foot+up*5.98f,heading*(length/bays-.23f),up*3.49f,normal,18,seed);
     }else{
      trim.Quad(foot+up*5.98f,heading*.18f,up*3.49f,normal,12,0);
     }
     trim.Quad(foot+up*1.51f,heading*.14f,up*3.02f,normal,2,0);
     trim.Quad(foot+up*3.17f+normal*.28f,heading*(length/bays-.05f),up*.21f,normal,19,seed);
    }
   }
   var axis=delta.normalized;
   int count=Mathf.Clamp(Mathf.FloorToInt(length/12),1,4);
   for(int q=0;q<count;q++){
    var door=Vector3.Lerp(a,b,(q+.5f)/count)+normal*.035f;
    trim.Quad(door+up*1.4f,axis*2.6f,up*2.8f,normal,7,0);
    trim.Quad(door+up*1.4f+normal*.018f,axis*.085f,up*2.8f,normal,2,0);
    if(centre.x>365&&centre.x<510&&centre.z>330&&centre.z<1050){
     var canopy=door+normal*.91f+up*3.04f;
     trim.Quad(canopy,axis*5.4f,normal*1.79f,up,3,0);
     trim.Quad(canopy+normal*.89f,axis*5.4f,up*.22f,normal,12,0);
     trim.Quad(canopy+normal*.9f-up*.14f,axis*5.31f,up*.052f,normal,19,0);
    }
    if(centre.sqrMagnitude<540000){
     for(int mull=-1;mull<=1;mull+=2){
      var jamb=door+axis*(1.31f*mull)+normal*.085f;
      trim.Quad(jamb+up*1.45f,axis*.11f,up*2.9f,normal,2,0);
      trim.Quad(jamb-axis*(1.14f*mull)+up*1.2f,axis*.043f,up*.74f,normal,12,0);
     }
    }
    trim.Quad(door+up*4.05f+normal*.46f,-axis*(length/count),normal*.93f,up,1,0);
    trim.Quad(door+up*4+normal*.93f,axis*(length/count),up*.14f,normal,2,0);
   }
  }
  blocks.Lid(top,tri,h,5,seed);
  if(id==1||id==2)Convensia(land,pts,id,h);
 }
 // Conference wing behind the exhibition sheds. Follow each surveyed footprint edge.
 // Paired B1 access points on the north drive, locally recessed into the ground.
 static float RampGrade(float z)=>-Mathf.Min(2.92f,Mathf.Max(0,Mathf.Min(z-92,138-z)*.16f));
 void Garage(DistrictMesh m){
  var x=Vector3.right;var z=Vector3.forward;var up=Vector3.up;
  for(int i=92;i<138;i++){
   float a=RampGrade(i),b=RampGrade(i+1);
   var p=V(333,.025f+(a+b)*.5f,i+.5f);var run=V(0,b-a,1);
   m.Quad(p,x*8,run,up,2,0);
   m.Quad(p+up*.009f,x*.14f,run,up,10,0);
   for(int j=-1;j<=1;j+=2){
    var left=p+x*(j*4)-run*.5f;var right=left+run;
    var top=V(left.x,.78f,left.z);
    m.Panel(left,right,top+z,top,1);m.Panel(right,left,top,top+z,1);
    m.Quad(p+x*(j*3.67f)+up*.014f,x*.16f,run,up,9,0);
    if(i%2==0)m.Box(top+up*.22f,V(.085f,.44f,.085f),12);
   }
  }
  foreach(int j in new[]{-1,1}){
   m.Box(V(333+4*j,.83f,115),V(.3f,.18f,46),1);
   m.Box(V(333+4*j,1.09f,115),V(.103f,.094f,46),12);
   var end=V(333,0,115+10*j);
   m.Sign(end+up*2.29f+z*j*.24f,z*j,7.72f,1.41f,j<0?41:42);
   m.Box(end+up*2.26f,V(8.35f,1.59f,.4f),2);
   for(int l=-1;l<=1;l+=2){
    m.Box(end+x*l*3.85f-up*.13f,V(.32f,4.21f,.36f),12);
    m.Box(end+x*l*3.85f+up*.77f,V(.34f,.23f,.38f),10);
   }
  }
  m.Box(V(333,1.56f,115),V(8.2f,.17f,20),12);
  for(int i=106;i<126;i+=3)m.Box(V(333,1.44f,i),V(6.4f,.09f,.18f),19);
  // East service entrance set into the exhibition hall frontage.
  var portal=V(224,0,-49.7f);
  m.Box(portal+up*2.24f,V(10,4.5f,6),2);
  m.Box(portal+up*4.62f,V(10.7f,.42f,7),12);
  m.Sign(portal+up*4-z*3.17f,-z,8,1.18f,41);
  for(int j=-1;j<=1;j+=2){
   m.Box(portal+x*j*4.83f+up*2,V(.51f,4.2f,7),1);
   for(int i=0;i<5;i++)m.Box(portal+x*j*4.83f+up*(.35f+i*.46f)-z*3.54f,V(.53f,.2f,.12f),10);
  }
 }
 void SignalHead(DistrictMesh m,Vector3 p,Vector3 travel){
  var up=Vector3.up;var r=Vector3.Cross(up,travel);
  m.Quad(p,r*1.65f,up*.57f,-travel,14,Mathf.Abs(travel.x)>Mathf.Abs(travel.z)?1:0);
  m.Quad(p+travel*.22f,-r*1.65f,up*.57f,travel,2,0);
  for(int j=-1;j<=1;j+=2){
   m.Quad(p+r*j*.825f+travel*.11f,-j*travel*.22f,up*.57f,j*r,2,0);
   m.Quad(p+up*j*.285f+travel*.11f,r*1.65f,travel*j*.22f,up*j,2,0);
   m.Box(p+r*j*.59f+up*.34f,V(.07f,.19f,.07f),12);
  }
  for(int i=0;i<4;i++){
   var c=p+r*((i-1.5f)*.4125f);
   Vector3 Hood(int k){
    float theta=(k-4)*.46f;
    return c+(r*Mathf.Sin(theta)+up*Mathf.Cos(theta))*.184f;
   }
   for(int k=0;k<8;k++){
    var a=Hood(k);var b=Hood(k+1);var drop=travel*.238f;
    m.Panel(a,b,b-drop,a-drop,2);m.Panel(b,a,a-drop,b-drop,2);
   }
  }
 }
 void ConferenceWing(DistrictMesh m,Vector3[] pts,float h){
  var u=Vector3.up;
  for(int i=0;i<pts.Length;i++){
   var a=pts[i];var edge=pts[(i+1)%pts.Length]-a;var t=edge.normalized;
   var n=Vector3.Cross(u,t);var mid=a+edge*.5f;
   int count=Mathf.Max(1,Mathf.RoundToInt(edge.magnitude/2.08f));
   void Band(float y,float depth,float ht,int mat){
    m.Quad(mid+n*depth+u*y,edge,u*ht,n,mat,0);
   }
   Band(h*.5f,.24f,h,21);
   for(int k=0;k<count;k++){
    var p=a+edge*((k+.5f)/count);
    m.Quad(p+n*.33f+u*h*.5f,t*.105f,u*h,n,12,0);
    if(k%4==0)m.Box(p+n*.65f+u*3.4f,V(.56f,6.8f,.56f),1);
   }
   for(float y=3.4f;y<h;y+=3.4f)Band(y,.39f,.27f,2);
   for(int j=0;j<5;j++)Band(h-2.6f+j*.67f,.73f+.15f*j,.65f,20);
   m.Quad(mid+u*(h+.42f),-edge,n*2.8f,u,12,0);
   // Glazed west arch under the silver fascia.
   if(i==2){
    for(int k=0;k<36;k++){
     Vector3 Arch(int j){
      float t=j/18f-1;
      return mid+t*37*edge.normalized+n*1.6f+u*(19.7f-9*t*t);
     }
     var l=Arch(k);var r=Arch(k+1);var low=l-u*(l.y-6.8f);var other=r-u*(r.y-6.8f);
     m.Panel(low,other,r,l,21);
     m.Quad(l-u*((l.y-6.8f)*.5f)+n*.09f,t*(k%6==0?.43f:.085f),u*(l.y-6.8f),n,12,0);
     m.Panel(l,r,r+u*(h-r.y),l+u*(h-l.y),20);
     m.Quad((l+r)*.5f+n*.15f,r-l,u*.44f,n,12,0);
    }
    for(int l=0;l<10;l++){
     float y=7.5f+l*1.2f;
     m.Quad(mid+n*1.74f+u*y,t*(74*Mathf.Min(1,Mathf.Sqrt((19.7f-y)/9))),u*.13f,n,12,0);
    }
   }
   if(i==4){
    for(int l=0;l<21;l++){
     float y=7.4f+l*.47f;
     if(y>h-3)break;
     var p=mid+n*1.1f+u*y;
     m.Quad(p,edge,u*.3f,n,3,0);
     m.Quad(p-n*.35f-u*.15f,edge,n*.7f,-u,2,0);
    }
   }
   if(i==3||i==2||i==4){
    var canopy=mid+n*4+u*6.7f;
    for(int j=-1;j<=1;j+=2){
     var corner=canopy+edge*(.5f*j)-u*.325f;
     m.Quad(corner,n*(8*j),u*.65f,t*j,12,0);
    }
    m.Quad(canopy,-edge,n*8,u,12,0);
    m.Quad(canopy-u*.65f,edge,n*8,-u,1,0);
    Band(6.38f,8,.72f,12);
    m.Sign(mid+n*8.12f+u*6.44f,n,9,1.4f,i==2?33:32);
    if(i==3)m.Sign(mid+n*.69f+u*14,n,35,5,36);
    for(int k=-2;k<=2;k++){
     var p=mid+t*k*4.85f+n*.52f;
     m.Quad(p+u*2.21f,t*4.74f,u*4.42f,n,7,0);
     for(int d=-2;d<=2;d++)m.Quad(p+t*d*1.14f+u*2.2f+n*.08f,t*.085f,u*4.4f,n,12,0);
     m.Quad(p+u*4.52f+n*.12f,t*4.77f,u*.1f,n,19,0);
    }
   }
  }
  m.Box(V(30,h+.78f,165),V(101,1.55f,48),20);
  for(int j=0;j<50;j++)m.Box(V(-19+2*j,h+1.6f,165),V(.09f,.15f,48),12);
  for(int j=0;j<6;j++){
   var c=V(-10+j*15,h+2,165);
   m.Box(c,V(8,1.1f,29),22);m.Box(c+u*.6f,V(8.3f,.18f,29.3f),12);
  }
 }
 void Convensia(DistrictMesh halls,Vector3[] pts,int id,float h){
  if(id==2){ConferenceWing(halls,pts,h);return;}
  // Repeated vaulted exhibition halls, standing seams, recessed glazed entry,
  // cantilevered canopy and twin rows of columns under the eaves.
  const float pitchRoof=44.25f;
  for(int bayIndex=0;bayIndex<5;bayIndex++){
   var anchor=V(156,h,-49.375f+pitchRoof*bayIndex);
   var along=Vector3.right*156.6f;
   var span=Vector3.forward*pitchRoof;
   Vector3 Roof(int s){
    float t=s/16f;
    return anchor+t*span+Vector3.up*(.55f+13.85f*(1-Mathf.Abs(2*t-1)));
   }
   for(int s=0;s<16;s++){
    var a=Roof(s);var b=Roof(s+1);
    halls.Panel(b,a,a+along,b+along,12);
    var lift=Vector3.up*.067f;
    halls.Panel(b+lift,b+(a-b)*.05f+lift,b+(a-b)*.05f+lift+along,b+lift+along,2);
    var lowA=anchor+span*(s/16f)-Vector3.up*.6f;var lowB=anchor+span*((s+1)/16f)-Vector3.up*.6f;
    halls.Panel(lowB,lowA,a,b,12);
    halls.Panel(lowA+along,lowB+along,b+along,a+along,12);
   }
   foreach(int k in new[]{0,16})halls.Box(Roof(k)+along*.5f-Vector3.up*.57f,V(156.7f,1.2f,.32f),12);
  }
  // Five projecting glazed folds facing Central-ro. The outer skin
  // connects the recessed valley to the ridge of each exhibition bay.
  if(id==1){
   var up=Vector3.up;var east=Vector3.right;
   void Beam(Vector3 a,Vector3 b,float width,int style){
    var axis=b-a;
    var section=Vector3.Cross(east,axis).normalized*width;
    halls.Quad((a+b)*.5f,axis,-section,east,style,0);
    halls.Quad((a+b)*.5f,-axis,-section,-east,style,0);
   }
   for(int j=0;j<5;j++){
    var foot=V(322.25f-j*.64f,0,-27.25f+j*44.25f);
    var peak=foot+V(6.1f,h+13.25f,0);
    var middle=foot+V(.28f,8.3f,0);
    var forward=Vector3.forward;
    for(int sign=-1;sign<=1;sign+=2){

     var valley=V(314.75f-(j+.5f*sign)*.64f,1.12f,foot.z+sign*22.125f);
     var hip=V(312.6f,h+.55f,valley.z);
     var back=V(312.6f,h+14.4f,foot.z);
     void Skin(Vector3 a,Vector3 b,Vector3 c,int style){
      halls.Panel(a,b,c,c,style);halls.Panel(c,b,a,a,style);
     }
     Skin(peak,hip,back,20);
     if((j==0&&sign<0)||(j==4&&sign>0)){
      var bottom=V(312.6f,0,valley.z);
      Skin(hip,valley,bottom,12);Skin(bottom,valley,valley-up*valley.y,12);
     }
     Skin(peak,hip,valley,20);
     Skin(peak,valley,middle,21);
     for(int rib=1;rib<24;rib++){
      float t=rib/24f;
      var x=Vector3.Lerp(valley,hip,t)+east*.12f;
      var y=Vector3.Lerp(valley,peak,t)+east*.12f;
      Beam(x,y,.085f,20);
     }
     Beam(peak+east*.32f,valley+east*.32f,1.07f,20);
     Beam(middle+east*.16f,valley+east*.16f,.67f,20);
     Beam(peak+east*.07f,middle+east*.07f,.135f,2);
     // Horizontal transoms track the inclining sill, vertical fins taper at the eaves.
     for(int r=1;r<15;r++){
      float t=r/15f;
      Beam(Vector3.Lerp(peak,middle,t)+east*.12f,Vector3.Lerp(peak,valley,t)+east*.12f,.095f,12);
     }
     for(int post=1;post<11;post++){
      float t=post/11f;
      Beam(Vector3.Lerp(middle,valley,t)+east*.085f,Vector3.Lerp(peak,valley,t)+east*.085f,.065f,2);
     }
     for(int bay=0;bay<9;bay++){
      var a=Vector3.Lerp(middle,valley,bay/9f);
      var b=Vector3.Lerp(middle,valley,(bay+1)/9f);
      var low=a-up*a.y;var next=b-up*b.y;
      halls.Panel(low,next,b,a,22);halls.Panel(next,low,a,b,22);
      halls.Box(low+up*a.y*.5f+east*.07f,V(.19f,a.y,.125f),12);
      if(bay<5){
       Beam(a+east*.31f-up*.47f,b+east*.31f-up*.47f,.084f,19);
       halls.Box(low+east*.23f+up*1.25f,V(.083f,1.04f,.06f),12);
      }
     }
    }
    halls.Quad(foot+V(2.1f,.055f,0),east*3.9f,forward*43.95f,up,1,0);
   }
  }
  int first=id==1?1:4;
  Vector3 start=pts[first],end=pts[first+1];
  Vector3 axis=(end-start).normalized,outward=Vector3.Cross(Vector3.up,axis);
  var fascia=(start+end)*.5f+Vector3.up*8.5f+outward*7.2f;
  for(int bay=0;bay<14;bay++){
   var startBay=Vector3.Lerp(start,end,bay/14f)+outward*5.87f;
   var endBay=Vector3.Lerp(start,end,(bay+1)/14f)+outward*5.87f;
   var diagonal=endBay-startBay+Vector3.up*6.83f;
   halls.Quad(startBay+Vector3.up*.85f+diagonal*.5f,diagonal,Vector3.Cross(outward,diagonal).normalized*.24f,outward,12,0);
   var doorway=(startBay+endBay)*.5f-outward*5.66f;
   halls.Quad(doorway+Vector3.up*1.86f,axis*4.43f,Vector3.up*3.72f,outward,7,0);
   for(int j=-2;j<=2;j++)halls.Quad(doorway+axis*(j*1.08f)+Vector3.up*1.86f+outward*.04f,axis*.078f,Vector3.up*3.72f,outward,12,0);
  }
  halls.Quad(fascia,end-start,Vector3.up*1.36f,outward,12,0);
  halls.Quad(fascia+Vector3.up*.68f-outward*3.6f,start-end,outward*7.2f,Vector3.up,12,0);
  halls.Quad(fascia-Vector3.up*.68f-outward*3.6f,end-start,outward*7.2f,Vector3.down,1,0);
  halls.Sign((start+end)*.5f+outward*.35f+Vector3.up*15,outward,32,5,36);
  for(int k=0;k<4;k++)halls.Sign(Vector3.Lerp(start,end,(k+.5f)/4)+outward*7+Vector3.up*8.1f,outward,9,1.55f,37+k);
  for(int i=0;i<=14;i++){
   var p=Vector3.Lerp(start,end,i/14f);
   var pier=p+outward*6.55f;
   halls.Quad(pier+Vector3.up*6.26f,axis*.51f,Vector3.up*3.14f,outward,19,0);
   halls.Box(p+outward*5.9f+Vector3.up*4,V(.62f,8,.62f),1);
   halls.Box(p+outward*1.1f+Vector3.up*4,V(.35f,8,.35f),2);
   halls.Quad(p+Vector3.up*4+outward*.05f,axis*.32f,Vector3.up*8,outward,1,0);
  }
 }
 IEnumerator Downtown(){
  LoadLevels();Random.InitState(47);
  var facade=new Material(Resources.Load<Shader>("CityBlock")){name="Songdo skyline"};
  var paving=new Material(Resources.Load<Shader>("CityStreet")){name="Songdo waterfront"};
  facade.mainTexture=paving.mainTexture=Resources.Load<Texture2D>("pavement");
  paving.SetTexture("_Grass",Resources.Load<Texture2D>("grass"));
  paving.SetTexture("_Signs",SignSheet());
  Mesh[] trees={MakeTree(0),StreetTree(0),StreetTree(1)};
  var tiles=new Dictionary<Vector2Int,CityTile>();
  var atlas=new Wayfinder();
  var network=new List<StreetSegment>();
  var signals=new List<Vector3>();
  var busStops=new List<Vector3>();
  var lawns=new List<(Vector3[],Bounds)>();
  var water=new List<(Vector3[],Bounds)>();
  CityTile Tile(Vector3 p){
   var k=Cell(p,240);
   if(!tiles.TryGetValue(k,out var t))tiles[k]=t=new CityTile();
   return t;
  }
  Garage(Tile(V(333,0,115)).land);
  var ground=new DistrictMesh();
  for(int x=-2080;x<1600;x+=20)for(int z=-3400;z<2160;z+=20)
  {
   if(x==320&&z>=80&&z<140){
    for(int j=z;j<z+20;j++){
     if(j<92||j>=138)ground.Quad(V(330,-.155f,j+.5f),Vector3.right*20,Vector3.forward,Vector3.up,0,99);
     else{
      ground.Quad(V(324.5f,-.155f,j+.5f),Vector3.right*9,Vector3.forward,Vector3.up,0,99);
      ground.Quad(V(338.5f,-.155f,j+.5f),Vector3.right*3,Vector3.forward,Vector3.up,0,99);
     }
    }
    continue;
   }
   int step=x>=180&&x<360&&z>=380&&z<1040?5:20;
   for(int i=0;i<20;i+=step)for(int j=0;j<20;j+=step)
    ground.Quad(V(x+i+step*.5f,-.155f,z+j+step*.5f),Vector3.right*step,Vector3.forward*step,Vector3.up,0,99);
  }
  ground.Install(transform,new Material(paving){renderQueue=1900},0);
  // Songdo.txt is compact, little-endian local geometry after four licence lines.
  var text=Resources.Load<TextAsset>("Songdo").text;
  int offset=0;
  for(int i=0;i<4;i++)offset=text.IndexOf('\n',offset)+1;
  using(var stream=new MemoryStream(System.Convert.FromBase64String(text.Substring(offset))))
  using(var r=new BinaryReader(stream)){
   int records=0;
   while(stream.Position<stream.Length){
    char kind=(char)r.ReadByte();
    int n=r.ReadUInt16();float h=r.ReadUInt16()*.1f;int type=r.ReadByte();
    var pts=new Vector3[n];
    for(int i=0;i<n;i++)pts[i]=V(r.ReadInt16()*.1f,0,r.ReadInt16()*.1f);
    var box=new Bounds(pts[0],Vector3.zero);
    foreach(var pt in pts)box.Encapsulate(pt);
    var tile=Tile(box.center);
    if(kind=='r'||kind=='f'){
     for(int i=1;i<n;i++){
      Vector3 a=pts[i-1],b=pts[i],forward=(b-a).normalized,side=Vector3.Cross(Vector3.up,forward),p=(a+b)*.5f;
      float len=(b-a).magnitude;
      if(len<.05f)continue;
      if(kind=='f'){
       tile.land.Quad(p+Vector3.up*.005f,side*h,forward*(len+.66f),Vector3.up,1,0);
       continue;
      }
      var road=new StreetSegment{a=a,forward=forward,length=len,radius=h*.5f,code=type};
      var bounds=new Bounds(p,Vector3.zero);bounds.Encapsulate(a);bounds.Encapsulate(b);bounds.Expand(h*1.55f+2);
      IndexArea(streets,road,bounds);
      network.Add(road);atlas.Road(road,bounds);
      var roadStart=a-forward*h*.5f;var roadEnd=b+forward*h*.5f;
      if(type==0&&Mathf.Abs(p.x-333)<3&&Mathf.Abs(forward.z)>.95f){
       float limit=p.z<115?92:138;
       Vector3 Clip(Vector3 v){
        if((p.z<115?v.z>limit:v.z<limit))v+=forward*((limit-v.z)/forward.z);
        return v;
       }
       roadStart=Clip(roadStart);roadEnd=Clip(roadEnd);
      }
      Tile(p).asphalt.Road((roadStart+roadEnd)*.5f,side*h,roadEnd-roadStart);
     }
    }else{
     int[] tri=new int[r.ReadUInt16()];for(int j=0;j<tri.Length;j++)tri[j]=r.ReadUInt16();
     if(kind=='x')Crossing(pts,h,type,tile.land);
     else if(kind=='j')Bridge(pts,h,type,tile.land);
     else if(kind=='l')signals.AddRange(pts);
     else if(kind=='s')busStops.AddRange(pts);
     else if(kind=='b'){
      Building(tile,pts,tri,box,h,type);
      box.Expand(4);IndexArea(footprintIndex,pts,box);
     }else if(kind=='w'){
      tile.land.Lid(pts,tri,-.036f,11,0);
      atlas.Water(pts,box);water.Add((pts,box));
     }else{
      tile.land.Lid(pts,tri,-.088f,5,0);
      atlas.Water(pts,box,true);lawns.Add((pts,box));
     }
    }
    if(++records%220==0)yield return null;
   }
  }
  foliage.enableInstancing=true;
  void Plant(Vector3 p,bool wild){
   if(p.z>376&&p.z<1240&&p.x>0&&p.x<380&&(wild||p.x<346)){
    var m=Tile(p).detail;
    for(int j=0;j<5;j++){
     var root=p+V(.61f*Mathf.Cos(j*1.25f),.06f,(j-2)*.59f);
     if(Driveable(root,0)||water.Exists(w=>w.Item2.Contains(root)&&Inside(w.Item1,root,0)))continue;
     float high=.38f+.25f*Mathf.Abs(Mathf.Sin(j+p.z));
     for(int k=0;k<6;k++){
      Vector3 Rim(int l)=>V(Mathf.Cos(l*tau/6)*.58f,0,Mathf.Sin(l*tau/6)*.52f);
      var u=Rim(k);var vtx=Rim(k+1);
      var peak=root+V(0,high,0);
      int tint=(p.x>297&&j%4!=0)?27:23;
      m.Panel(root+vtx,root+u,peak+u*.68f,peak+vtx*.68f,tint);
      m.Panel(peak+vtx*.68f,peak+u*.68f,peak+V(0,.09f,0),peak+V(0,.09f,0),tint);
     }
    }
   }
   var g=Node("Songdo street tree",null,p+Vector3.up*Elevation(p));
   if(wild){
    var proxy=Tile(p).land;
    for(int n=0;n<4;n++){
     float a=n*Mathf.PI*.5f;
     var e=V(Mathf.Cos(a),0,Mathf.Sin(a))*2.65f;
     var u=Vector3.up;
     proxy.Quad(p+u*4.6f,e*2,u*6,Vector3.Cross(u,e).normalized,17,n);
    }
   }
   g.gameObject.layer=10;float scale=Random.Range(.84f,1.24f);
   float spread=wild?Random.Range(.84f,1.32f):p.z< -1000?.78f:1;
   g.localScale=V(spread,Random.Range(.94f,1.23f),spread)*scale;
   g.localRotation=Quaternion.Euler(0,Random.Range(0,360),0);
   g.gameObject.AddComponent<MeshFilter>().sharedMesh=trees[Random.Range(wild?0:1,3)];
   g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=foliage;
   if(wild)return;
   var mesh=Tile(p).detail;
   mesh.Box(p+Vector3.up*.02f,V(1.46f,.22f,1.46f),1);
   mesh.Box(p+Vector3.up*.13f,V(1.25f,.062f,1.25f),4);
  }
  void Pole(Vector3 p,Vector3 arm,int sign=0){
   var tile=Tile(p);
   var mesh=tile.detail;
   var up=Vector3.up;
   var lamp=p+arm+up*7.33f;
   var rot=Quaternion.LookRotation(arm);
   mesh.Box(p+up*3.62f,V(.15f,7.7f,.15f),2);
   mesh.Box(p+up*.4f,V(.315f,1.16f,.315f),2);
   Vector3 normal=Vector3.Cross(up,arm.normalized);
   for(int s=-1;s<=1;s+=2){
    var dir=normal*s;
    mesh.Quad(p+arm*.5f+up*7.48f+dir*.06f,arm*s,up*.147f,dir,2,0);
    if(sign>0)mesh.Sign(p+arm.normalized*1.81f+up*5.98f+dir*.082f,dir,3.86f,.965f,sign==15?1:sign==16?5:sign);
   }
   mesh.Box(lamp+up*.13f,V(.72f,.2f,.72f),2);
   tile.heads.Box(lamp,V(.68f,.07f,.68f),rot);
   atlas.Light(lamp);streetLights.Add(lamp);
  }
  // Railings across roads clipped by the finite play area.
  void Barrier(Vector3 p,Vector3 f,float radius){
   if(p.x>-1499.9f&&p.x<824.9f&&p.z>-2849.9f&&p.z<1524.9f)return;
   var right=Vector3.Cross(Vector3.up,f);var mesh=Tile(p).detail;
   var fence=p+f*(radius-.2f)+Vector3.up*.88f;
   for(int j=-1;j<=1;j+=2){
    mesh.Quad(fence,right*(radius*1.98f*j),Vector3.up*.73f,-f*j,13,0);
    mesh.Box(fence+right*(radius*.73f*j)-Vector3.up*.35f,V(.15f,1.38f,.15f),2);
   }
  }
  int index=0;
  foreach(var span in network){
   if(++index%200==0)yield return null;
   int roadClass=span.code%4;
   Barrier(span.a,-span.forward,span.radius);
   Barrier(span.a+span.forward*span.length,span.forward,span.radius);
   if(roadClass==0)continue;
   Vector3 f=span.forward,right=Vector3.Cross(Vector3.up,f),a=span.a;
   float rad=span.radius,len=span.length;
   var mesh=Tile(a+f*(len*.5f)).detail;
   if(span.code==37&&len>180&&Mathf.Abs((a+f*len*.5f).x-352)<4){
    for(float u=14;u<len-14;u+=8){
     var kerb=a+f*u+right*(rad-1.15f);
     mesh.Quad(kerb+Vector3.up*.054f,right*.105f,f*8.02f,Vector3.up,24,0);
    }
   }
   Pavement(span,mesh,1);if(roadClass!=1)Pavement(span,mesh,-1);
   void Stripe(float u,float v,float width,float length,int style=9){
    mesh.Quad(a+f*u+right*v+Vector3.up*.044f,right*width,f*length,Vector3.up,style,0);
   }
   // Use the lane count implied by width, reserving the double yellow line
   // for undivided two-way streets. Keep intersection approaches clear.
   bool divided=roadClass==1;
   int lanes=divided?Mathf.Max(2,Mathf.RoundToInt(rad*2/3.4f)):rad>5.9f?4:2;
   if(len>24){
    float offsetMark=len>67?13:7;
    if(len>55&&span.code>=32&&(a+f*len*.5f).sqrMagnitude<660000){
     for(int lane=0;lane<lanes;lane++){
      int dir=divided||lane>=lanes/2?1:-1;
      var centreLine=a+right*((lane+.5f)*2*rad/lanes-rad)+f*(dir>0?len-19:19)+Vector3.up*.052f;
      mesh.Quad(centreLine,right*.21f,f*3.8f,Vector3.up,9,0);
      foreach(int sign in new[]{-1,1}){
       var barb=f*dir*1.32f+right*sign*.56f;
       mesh.Quad(centreLine+f*dir*1.96f-barb*.5f,Vector3.Cross(Vector3.up,barb).normalized*.23f,barb,Vector3.up,9,0);
      }
     }
     for(int edge=-1;edge<=1;edge+=2){
      var path=a+right*edge*(rad+.22f)+f*len*.5f;
      for(float u=17;u<len-16;u+=14){
       var grate=path+f*(u-len*.5f)-right*edge*.45f+Vector3.up*.052f;
       mesh.Quad(grate,right*.29f,f*.83f,Vector3.up,2,0);
       for(int n=-3;n<=3;n++)mesh.Quad(grate+f*(n*.1f)+Vector3.up*.005f,right*.27f,f*.031f,Vector3.up,12,0);
      }
     }
    }
    for(int s=-1;s<=1;s+=2){
     Stripe(len*.5f,s*(rad-.31f),.133f,len-offsetMark*2,divided&&s<0?10:9);
     if(!divided)Stripe(len*.5f,s*.122f,.124f,len-offsetMark*2,10);
    }
    for(int j=1;j<lanes;j++){
     if(!divided&&j*2==lanes)continue;
     for(float u=offsetMark+1.8f;u<len-offsetMark;u+=8)
      Stripe(u,(j*2f/lanes-1)*rad,.135f,3.27f);
    }
   }
   for(float along=17;along<len-9;along+=34){
    float side=divided?1:((int)(along/34)%2==0?1:-1);
    Vector3 pole=a+f*along+right*(side*(rad+.94f));
    if(!Driveable(pole,-.33f)&&!BuildingAt(pole,.35f))Pole(pole,-right*side*3.4f,along<18?span.code>>2:0);
    var sapling=pole+right*(side*1.26f)+f*7.9f;
    if(!Driveable(sapling,-1.2f)&&!BuildingAt(sapling,1.52f))Plant(sapling,false);
    if(span.code>=32&&along+21<len-10){
     var second=sapling+f*16.7f;
     if(!Driveable(second,-1.3f)&&!BuildingAt(second,1.6f))Plant(second,false);
     var up=Vector3.up;
     var point=pole+f*3.3f;
     var meshAt=Tile(point).detail;
     if(Driveable(point,-.35f)||BuildingAt(point,.65f))continue;
     // Short pedestrian guard sections and reflective kerb markers.
     for(int k=0;k<3;k++){
      var foot=point+f*(k*1.8f);
      meshAt.Box(foot+up*.53f,V(.082f,1.04f,.082f),2);
      meshAt.Box(foot+up*.91f,V(.09f,.1f,.09f),6);
     }
     for(int r=0;r<2;r++){
      var bar=point+f*1.8f+up*(.45f+.57f*r);
      meshAt.Quad(bar,f*3.6f,up*.064f,right,12,0);
      meshAt.Quad(bar,-f*3.6f,up*.064f,-right,12,0);
     }
     if(span.code>=60){
      for(int k=0;k<6;k++){
       var bed=sapling+f*(k*2.1f)+right*side*2.8f;
       if(Driveable(bed,-.8f)||BuildingAt(bed,1))continue;
       float ht=.72f+Mathf.PerlinNoise(bed.x*.09f,bed.z*.09f)*.82f;
       Vector3 Rim(int index,float radius,float height){
        float az=tau*(index%8)/8;
        float offset=.095f*Mathf.Sin(az*3+bed.z);
        return bed+V(Mathf.Cos(az)*(radius+offset),.1f+ht*height+offset,Mathf.Sin(az)*(radius+offset));
       }
       for(int j=0;j<8;j++){
        var tip=bed+up*(ht+.19f);
        var l=Rim(j,.96f,.58f);var r=Rim(j+1,.96f,.58f);
        var tl=Rim(j,.58f,.92f);var tr=Rim(j+1,.58f,.92f);
        meshAt.Panel(Rim(j,.76f,0),Rim(j+1,.76f,0),r,l,23);
        meshAt.Panel(l,r,tr,tl,23);
        meshAt.Panel(tl,tr,tip,tip,23);
       }
       if(k==3&&bed.z< -2500&&!Driveable(bed+right*side*3,-2)&&!BuildingAt(bed+right*side*3,2))Plant(bed+right*side*3,true);
      }
     }
    }
   }
  }
  foreach(var stop in busStops){
   float nearest=36;
   Vector3 normal=Vector3.zero,back=Vector3.zero;
   foreach(var lane in network){
    if(lane.code%4==0)continue;
    float u=Mathf.Clamp(Vector3.Dot(stop-lane.a,lane.forward),0,lane.length);
    var centre=lane.a+lane.forward*u;
    float d=(stop-centre).magnitude;
    if(d>=nearest)continue;
    nearest=d;
    normal=Vector3.Cross(Vector3.up,lane.forward);
    if(Vector3.Dot(stop-centre,normal)>0)normal=-normal;
    back=centre-normal*(lane.radius+2.89f);
   }
   if(nearest>=36||BuildingAt(back,.88f)||Driveable(back,-2.5f))continue;
   var across=Vector3.Cross(normal,Vector3.up);var up=Vector3.up;
   var mesh=Tile(back).detail;
   mesh.Quad(back+up*1.39f,across*4.7f,up*2.57f,normal,7,0);
   mesh.Quad(back+up*1.39f,-across*4.7f,up*2.57f,-normal,7,0);
   mesh.Quad(back+up*2.73f+normal*.84f,across*5,-normal*2.16f,up,1,0);
   mesh.Quad(back+up*2.71f+normal*.84f,across*5,normal*2.16f,-up,2,0);
   mesh.Quad(back+up*2.68f+normal*1.92f,across*5,up*.18f,normal,2,0);
   mesh.Quad(back+up*.48f+normal*.48f,across*3.6f,-normal*.52f,up,3,0);
   mesh.Quad(back+up*.4f+normal*.74f,across*3.6f,up*.167f,normal,3,0);
   for(int j=-1;j<=1;j+=2){
    mesh.Box(back+across*(2.3f*j)+up*1.28f,V(.135f,2.9f,.135f),2);
    mesh.Box(back+across*(1.53f*j)+up*.19f+normal*.54f,V(.11f,.63f,.25f),2);
   }
   mesh.Sign(back+normal*.03f+up*2.13f,normal,2.15f,.54f,4);
  }
  // Signals are snapped to the local direction of the mapped approach.
  var heads=new List<Vector3>();
  foreach(var point in signals){
   if(!streets.TryGetValue(Cell(point),out var ways))continue;
   foreach(var approach in ways){
    if(approach.code%4==0||!approach.Contains(point,-1.8f))continue;
    var along=approach.forward;
    float u=Vector3.Dot(point-approach.a,along);
    if(u< -2||u>approach.length+2)continue;
    Vector3 centre=approach.a+along*u;
    for(int direction=-1;direction<=1;direction+=2){
     if(direction<0&&approach.code%4==1)continue;
     Vector3 travel=along*direction;
     if(direction>0?u<2:u>approach.length-2)continue;
     Vector3 side=Vector3.Cross(Vector3.up,travel);
     Vector3 foot=centre-travel*6+side*(approach.radius+.85f);
     if(BuildingAt(foot,.35f)||heads.Exists(p=>(p-foot).sqrMagnitude<45))continue;
     if(heads.Count==0){
      signalEye=centre-travel*23+side*(approach.radius*.5f);
      signalLook=Mathf.Atan2(travel.x,travel.z)*Mathf.Rad2Deg;
     }
     heads.Add(foot);
     var steel=Tile(foot).detail;
     Vector3 up=Vector3.up;
     steel.Box(foot+up*3.14f,V(.18f,6.28f,.18f),2);
     steel.Box(foot+up*.53f,V(.32f,1.06f,.32f),2);
     float reach=approach.radius*.67f+1.2f;
     var lamp=foot-side*reach+up*5.65f;
     steel.Quad(foot+up*6.03f-side*(reach*.5f),side*(reach+1.5f),up*.15f,-travel,2,0);
     if(approach.radius>5){
      var other=lamp-side*(approach.radius*.55f);
      SignalHead(steel,other,travel);
      steel.Quad((other+lamp)*.5f+up*.38f,side*(approach.radius*.55f+2),up*.15f,-travel,2,0);
     }
     SignalHead(steel,lamp,travel);
    }
   }
  }
  // Waterfront stone coping, timber promenades, stainless rails and benches.
  foreach(var lake in water){
   var ring=lake.Item1;
   for(int e=0;e<ring.Length;e++){
    var a=ring[e];var b=ring[(e+1)%ring.Length];
    var edge=b-a;float length=edge.magnitude;
    if(length<.32f||decks.Exists(d=>d.Intersects(new Bounds((a+b)*.5f,new Vector3(Mathf.Abs(edge.x),1,Mathf.Abs(edge.z)))))||Driveable((a+b)*.5f,0))continue;
    var dir=edge.normalized;
    var bank=Vector3.Cross(Vector3.up,dir);
    var up=Vector3.up;
    var mesh=Tile((a+b)*.5f).detail;
    mesh.Quad((a+b)*.5f+bank*1.49f+up*.013f,edge+dir*.41f,-bank*3,up,15,0);
    mesh.Quad((a+b)*.5f+bank*.14f+up*.105f,edge+dir*.11f,-bank*.38f,up,1,0);
    mesh.Quad((a+b)*.5f+up*.032f,edge,up*.19f,-bank,2,0);
    if(length<4)continue;
    for(int h=1;h<=3;h++)mesh.Quad((a+b)*.5f+up*(.31f*h+.16f),edge,up*(h==3?.072f:.026f),-bank,h==3?3:2,0);
    int posts=Mathf.CeilToInt(length/3);
    for(int k=0;k<posts;k++)mesh.Box(Vector3.Lerp(a,b,k/(float)posts)+up*.57f,V(.081f,1.14f,.081f),2);
    if(length<12)continue;
    var grove=(a+b)*.5f+bank*5.7f;
    if(!Driveable(grove,-2)&&!BuildingAt(grove,2)&&!water.Exists(w=>w.Item2.Contains(grove))){
     Plant(grove,true);
    }
    var seat=(a+b)*.5f+bank*2.47f;
    var bollard=seat+dir*3;
    mesh.Box(bollard+up*.38f,V(.18f,.76f,.18f),2);
    mesh.Box(bollard+up*.81f,V(.19f,.11f,.19f),19);
    mesh.Box(bollard+up*.89f,V(.21f,.05f,.21f),2);
    mesh.Quad(seat+up*.47f,dir*1.9f,-bank*.53f,up,3,0);
    mesh.Quad(seat+up*.75f+bank*.24f,dir*1.9f,up*.42f,-bank,3,0);
    for(int k=-1;k<=1;k+=2)mesh.Box(seat+dir*(k*.7f)+up*.23f,V(.14f,.46f,.14f),2);
   }
  }
  // Park plantings follow the polygons; leave the mapped waterways open.
  foreach(var item in lawns){
   Bounds box=item.Item2;
   int attempts=Mathf.Clamp((int)(box.size.x*box.size.z/260),4,770);
   for(int i=0;i<attempts;i++){
    Vector3 p=V(Random.Range(box.min.x,box.max.x),0,Random.Range(box.min.z,box.max.z));
    if(!Inside(item.Item1,p,0)||Driveable(p,-1)||BuildingAt(p,1))continue;
    bool wet=false;
    foreach(var lake in water)if(lake.Item2.Contains(p)&&Inside(lake.Item1,p,0)){wet=true;break;}
    if(wet)continue;
    Plant(p,true);
    // Group tree canopies along the canal while retaining broad open lawns.
    if(Mathf.PerlinNoise(p.x*.021f+14,p.z*.021f+9)<.53f)continue;
    var q=p+V(3.45f,0,-3.16f);
    if(Inside(item.Item1,q,0)&&!Driveable(q,-1)&&!BuildingAt(q,1)&&!water.Exists(w=>w.Item2.Contains(q)&&Inside(w.Item1,q,0)))Plant(q,false);
   }
  }
  yield return null;
  var lot=Tile(Vector3.zero);
  lot.asphalt.Road(V(1,0,8.8f),Vector3.right*88,Vector3.forward*61.6f);
  lot.asphalt.Road(V(81,0,8.8f),Vector3.right*52,Vector3.forward*61.6f);
  var plaza=lot.detail;
  void ParkingRow(float x,float z,int count,float width){
   for(int i=0;i<=count;i++){
    var p=V(x+width*i,.041f,z);
    plaza.Quad(p,Vector3.right*.111f,Vector3.forward*6.22f,Vector3.up,9,0);
    for(int j=-1;j<=1;j+=2)plaza.Quad(p+Vector3.forward*3.11f*j,Vector3.right*.69f,Vector3.forward*.105f,Vector3.up,9,0);
   }
  }
  ParkingRow(-12,0,4,4.8f);
  // Stalls face the perimeter aisles. Leave the display exit and cross aisles clear.
  foreach(float x in new[]{-38,-29,-23,-10,11,25,31,41,57,69,75,87,93,103}){
   int facing=x==-38||x==-23||x==11||x==31||x==57||x==75||x==93?1:-1;
   for(int k=0;k<17;k++){
    float z=-19.5f+k*2.65f;
    if(Mathf.Abs(x)<16&&z>-6)continue;
    bool ev=x==-38&&k<6;
    var c=V(x,.049f,z);
    if(ev){
     plaza.Quad(c,Vector3.right*5.23f,Vector3.forward*2.61f,Vector3.up,5,0);
     var plug=c+V(-2.5f,.69f,0);
     plaza.Box(plug,V(.39f,1.42f,.55f),12);
     plaza.Box(plug+V(.21f,.24f,0),V(.045f,.39f,.39f),7);
     plaza.Box(plug+V(.21f,.49f,0),V(.046f,.052f,.41f),19);
     if(k==2)plaza.Sign(plug+Vector3.up*1.1f,Vector3.right,2,.55f,35);
    }
    for(int j=-1;j<=1;j+=2){
     if(j==1||k==0)plaza.Quad(c+V(0,.006f,j*1.325f),Vector3.right*5.25f,Vector3.forward*.103f,Vector3.up,9,0);
     var block=c+V(-1.86f*facing,.034f,.75f*j);
     plaza.Box(block,V(.17f,.14f,.57f),2);
     plaza.Box(block+V(0,.072f,0),V(.18f,.012f,.33f),10);
    }
   }
  }
  for(int j=0;j<8;j++){
   var c=V(9+10*j,.018f,77);
   plaza.Quad(c,Vector3.right*10,Vector3.forward*52,Vector3.up,0,0);
   plaza.Quad(c+V(0,.009f,0),Vector3.right*.36f,Vector3.forward*52,Vector3.up,1,0);
  }
  // Parking signage and illuminated planted islands flank both exits.
  foreach(float x in new[]{-44.9f,49.5f,109.2f}){
   for(int i=0;i<4;i++){
    Vector3 p=V(x,0,-17+13*i);
    if(i%2==0)Plant(p,false);else Pole(p,Vector3.right*(x<0?3.3f:-3.3f));
   }
  }
  // Planted beds and short bollards along the exhibition hall forecourt.
  // The public driveway across the northern edge remains clear.
  for(int j=-4;j<=7;j++){
   float x=j*12+4;
   if(Mathf.Abs(x)<8)continue;
   var at=V(x,0,47.8f);
   if(Driveable(at,-3)||BuildingAt(at,3))continue;
   plaza.Box(at+Vector3.up*.07f,V(10.4f,.39f,3.48f),1);
   plaza.Box(at+Vector3.up*.286f,V(10.18f,.11f,3.25f),5);
   Plant(at+V(-2.52f,.32f,0),false);
   Plant(at+V(2.4f,.32f,.51f),false);
   if(j%3==0)Pole(at+Vector3.back*2.66f,Vector3.back*3.45f);
   for(int m=-2;m<=2;m++){
    var post=at+V(m*2.47f,.315f,-5.22f);
    plaza.Box(post,V(.17f,.93f,.17f),2);
    plaza.Box(post+Vector3.up*.346f,V(.177f,.071f,.177f),10);
   }
  }
  // Planted forecourt, granite planters and timber seats along the entrance.
  for(int j=0;j<12;j++){
   var centre=V(-16+12*j,0,108- .54f*j);
   if(Driveable(centre,-3)||BuildingAt(centre,2))continue;
   var bed=Tile(centre).detail;
   bed.Box(centre+Vector3.up*.21f,V(7.4f,.65f,2.9f),1);
   bed.Box(centre+Vector3.up*.56f,V(7.16f,.12f,2.64f),5);
   bed.Box(centre+V(0,.55f,-1.49f),V(6.92f,.14f,.46f),3);
   Plant(centre+V(-2,.49f,0),false);
   Plant(centre+V(2,.49f,0),false);
  }
  for(int j=0;j<5;j++){
   var row=V(332,0,-27.4f+j*44.6f);
   var podium=Tile(row).detail;
   for(int n=-1;n<=1;n+=2){
    var bed=row+Vector3.forward*(n*17);
    if((bed.z>75&&bed.z<160)||Driveable(bed,-2))continue;
    podium.Box(bed+Vector3.up*.135f,V(3.33f,.41f,6.94f),1);
    podium.Box(bed+Vector3.up*.38f,V(3.12f,.18f,6.74f),5);
    Plant(bed+Vector3.up*.41f,false);
    podium.Box(bed+V(-1.82f,.45f,0),V(.41f,.19f,6.2f),3);
   }
  }
  for(int i=0;i<21;i++){
   var verge=V(342,0,-42+i*11.4f);
   if(Driveable(verge,-1)||BuildingAt(verge,2))continue;
   var edge=Tile(verge).detail;
   edge.Box(verge,V(3.42f,.46f,9.73f),1);
   edge.Box(verge+Vector3.up*.26f,V(3.25f,.08f,9.56f),5);
   Plant(verge+Vector3.up*.28f,false);
  }
  // Turn arrows point to the through aisle. No selection trigger is required.
  foreach(float x in new[]{-25f,24f,84f}){
   var p=V(x,.044f,30);
   plaza.Quad(p+Vector3.back*1.5f,Vector3.right*.24f,Vector3.forward*3,Vector3.up,9,0);
   plaza.Quad(p,Vector3.right*4,Vector3.forward*.24f,Vector3.up,9,0);
   for(int dir=-1;dir<=1;dir+=2)for(int arm=-1;arm<=1;arm+=2){
    var along=V(.86f*dir,0,.72f*arm);
    plaza.Quad(p+V(2*dir,0,0)-along*.5f,Vector3.Cross(Vector3.up,along)*.22f,along,Vector3.up,9,0);
   }
  }
  foreach(int x in new[]{-36,-21,16,31}){
   Plant(V(x,0,-24.1f),false);
   Pole(V(x+5,0,-24.1f),Vector3.forward*4.2f);
  }
  foreach(var line in Resources.Load<TextAsset>("Frontages").text.Split('\n')){
   if(line.Length<5)continue;
   var v=System.Array.ConvertAll(line.Split(' '),s=>float.Parse(s,System.Globalization.CultureInfo.InvariantCulture));
   var n=V(v[2],0,v[3]);var pt=V(v[0],v[5],v[1]);float width=v[4];
   var post=Tile(pt).detail;
   var axis=Vector3.Cross(n,Vector3.up);
   post.Quad(pt+n*1.01f,axis*(width+.18f),Vector3.up*(width*.224f+.16f),n,2,0);
   post.Sign(pt+n*1.04f,n,width,width*.224f,(int)v[6]);
   post.Quad(pt+n*1.05f+Vector3.up*(width*.112f+.04f),axis*width,Vector3.up*.055f,n,19,0);
  }
  // Convensia-daero: east-facing two-level retail units and recessed Gate A.
  {
   var m=Tile(V(455,0,545)).detail;
   var outDir=V(.998f,0,-.061f);
   var along=V(.061f,0,.998f);
   var gate=V(457,0,569);
   for(int side=-1;side<=1;side+=2){
    var foot=gate+along*side*5.55f;
    m.Box(foot+V(0,4.88f,0),V(1.42f,9.76f,1.5f),2);
    m.Box(foot+V(0,3.4f,0),V(1.49f,6.8f,1.56f),3);
   }
   m.Quad(gate+outDir*.8f+V(0,8.7f,0),along*12.6f,Vector3.up*2.3f,outDir,3,0);
   m.Sign(gate+outDir*.83f+V(0,8.7f,0),outDir,9.3f,2.21f,3);
   m.Sign(gate+along*5.56f+outDir*.86f+V(0,6.3f,0),outDir,2.16f,.8f,2);
   m.Sign(V(459.65f,8.38f,590),outDir,19.4f,2.15f,0);
  }
  // Park entrance facing the hotel. Stone terraces, benches and flowering borders.
  for(int i=0;i<9;i++){
   var at=V(318+i*1.16f,0,396+i*10);
   if(BuildingAt(at,2)||Driveable(at,-.3f))continue;
   var m=Tile(at).detail;
   if(i==4||i==5){
    for(int j=0;j<7;j++)m.Box(at+V(-.36f*j,.081f*j,0),V(.38f,.162f*j+.07f,9.95f),1);
   }else{
    m.Box(at+V(-2.48f,.52f,0),V(.58f,1.14f,9.97f),1);
    m.Box(at+V(-2.48f,1.14f,0),V(.74f,.13f,10),12);
    m.Box(at+V(.74f,.35f,0),V(.57f,.16f,2.65f),3);
    for(int d=-1;d<=1;d+=2)m.Box(at+V(.74f,.17f,d),V(.43f,.34f,.24f),2);
   }
  }
  // Raised verge and parallel planting beds, leaving breaks at the driveways.
  for(int k=0;k<29;k++){
   float z=-37+k*7;
   if((z> -8&&z<36)||Mathf.Abs(z-98)<8)continue;
   var at=V(340.1f-.0068f*z,0,z);var hedge=Tile(at).detail;
   for(int row=0;row<2;row++){
    var basePt=at-Vector3.right*(row*2.08f);
    if(Driveable(basePt,-.56f))continue;
    hedge.Box(basePt+Vector3.up*.09f,V(1.49f,.25f,6.94f),1);
    for(int m=0;m<5;m++){
     float height=.56f+.105f*Mathf.Sin(k*3.2f+m);
     var centre=basePt+V(0,.19f+height*.5f,m*1.36f-2.72f);
     hedge.Box(centre,V(1.14f,height,1.38f),23);
     hedge.Box(centre+Vector3.up*height*.51f,V(.92f,.15f,1.24f),23);
    }
   }
   if(k%2==0&&!Driveable(at,-.8f))Plant(at-Vector3.right,false);
  }
  // Central-ro, between the two individually mapped carriageways.
  for(int j=0;j<49;j++){
   float z=-58+8*j;
   if(Mathf.Abs(z-170)<13||Mathf.Abs(z-211)<12||Mathf.Abs(z-241)<12)continue;
   var p=V(359.4f-z*.0068f,0,z);
   var verge=Tile(p).detail;
   verge.Box(p+V(0,.087f,0),V(1.62f,.20f,7.98f),1);
   for(int k=0;k<4;k++){
    float h=.54f+.2f*Mathf.PerlinNoise(j*.46f,k*.68f);
    var root=p+V(0,.16f,k*2-3);
    verge.Box(root+V(0,h*.5f,0),V(1.42f,h,1.995f),23);
    verge.Box(root+V(0,h,0),V(1.1f,.12f,1.86f),23);
   }
  }
  // Exhibition plaza planters and tapered flag standards beside the hotel approach.
  for(int j=0;j<5;j++){
   for(int k=-2;k<=2;k++){
    if(k==0)continue;
    var p=V(326,0,-27+j*44+k*6);
    var m=Tile(p).detail;
    m.Box(p+V(0,.32f,0),V(1.12f,.64f,1.12f),3);
    m.Box(p+V(0,.62f,0),V(1.23f,.12f,1.23f),12);
    m.Box(p+V(0,.83f,0),V(1.04f,.38f,1.04f),23);
   }
  }
  for(int k=0;k<5;k++){
   var p=V(318-k*5,0,219);
   if(BuildingAt(p,.4f))continue;
   var m=Tile(p).detail;
   m.Box(p+V(0,5,0),V(.113f,10,.113f),12);
   m.Box(p+V(0,.24f,0),V(.55f,.48f,.55f),1);
   for(int j=0;j<6;j++){
    Vector3 FlagPt(int t)=>p+V(.42f*t,9.96f-t*.042f,.21f*Mathf.Sin(t*1.34f+k));
    var l=FlagPt(j);var r=FlagPt(j+1);var drop=V(0,1.46f,0);
    m.Panel(l,r,r-drop,l-drop,k%2==0?26:12);
    m.Panel(r,l,l-drop,r-drop,k%2==0?26:12);
   }
   m.Quad(p+V(0,.063f,6),V(.13f,0,-.075f),V(3,0,5),Vector3.up,6,0);
   m.Quad(p+V(-2.5f,.063f,6),V(.13f,0,-.075f),V(3,0,5),Vector3.up,6,0);
  }
  // Red-roofed water taxi, white tapered hull, dark wraparound glazing.
  {
   var p=V(193,0,426);var boat=Tile(p).land;
   boat.Box(p+V(0,.32f,0),V(3.1f,.78f,8),12);
   boat.Box(p+V(0,1.42f,-.43f),V(2.82f,1.43f,6.82f),22);
   boat.Box(p+V(0,2.19f,-.43f),V(3.13f,.22f,7.18f),25);
   for(int j=0;j<6;j++){
    boat.Box(p+V(0,.33f,4.13f+j*.26f),V(3.08f-j*.48f,.78f,.26f),12);
    boat.Box(p+V(0,1.42f,-3.8f+j*1.35f),V(2.92f,1.47f,.107f),25);
   }
  }
  atlas.Install();
  int installed=0;
  foreach(var t in tiles.Values){
   t.facades.Install(transform,facade,13);
   t.land.Install(transform,paving,13);
   t.detail.Install(transform,paving,14);
   t.asphalt.Install(transform,M("464851"),13,true);
   for(int j=0;j<t.heads.v.Count;j++)t.heads.v[j]+=Vector3.up*Elevation(t.heads.v[j]);
   if(t.heads.v.Count>0)t.heads.Install(transform,M("street"),14);
   if(++installed%18==0)yield return null;
  }
 }
}
