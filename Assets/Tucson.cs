using UnityEngine;
using System.Collections.Generic;
using System;
public partial class Drive {
 // Lofted panels, glazing, steering rim and upholstery. Each material is batched
 // within a moving part so the door and wheel pivots stay independent.
 class Panels {
  public List<Vector3> v=new(); public List<Vector2> uv=new();public List<int> idx=new();
  public void Grid(int m,int n,Func<float,float,Vector3> fn,bool flip=false){
   int k=v.Count;
   for(int j=0;j<=n;j++)for(int i=0;i<=m;i++){
    float u=(float)i/m,w=(float)j/n;
    v.Add(fn(u,w));uv.Add(new Vector2(u,w));
    if(i==m||j==n)continue;
    int a=k+j*(m+1)+i,b=a+m+1;
    if(flip)idx.AddRange(new[]{a,b,a+1,a+1,b,b+1});
    else idx.AddRange(new[]{a,a+1,b,a+1,b+1,b});
   }
  }
  public void Box(Vector3 p,Vector3 size,Quaternion q){
   for(int axis=0;axis<3;axis++)for(int s=-1;s<=1;s+=2){
    Grid(1,1,(u,w)=>{
     var d=Vector3.zero;d[axis]=s*.5f;d[(axis+1)%3]=u-.5f;d[(axis+2)%3]=w-.5f;
     return p+q*Vector3.Scale(d,size);
    },s<0);
   }
  }
  public void Install(Transform root,Material mat,int layer=8){
   var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
   var g=new GameObject(mat.name);g.layer=layer;g.transform.SetParent(root,false);
   g.AddComponent<MeshFilter>().sharedMesh=mesh;var rd=g.AddComponent<MeshRenderer>();rd.sharedMaterial=mat;
   if(layer==14||layer==12)rd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   mesh.UploadMeshData(true);
  }
 }
 Transform Node(string id,Transform parent,Vector3 p){
  var obj=new GameObject(id).transform;obj.SetParent(parent,false);obj.localPosition=p;return obj;
 }
 // Each car has a shell, an articulated door with matching glass, an original
 // alloy face, and a separate Meshy cockpit. Only one copy of each wheel mesh
 // is resident. Units in the resource header are metres, +Z is forward.
 static Mesh ReadPart(System.IO.BinaryReader r,int expected,Vector3 pivot){
  if(r.ReadInt32()!=expected)throw new System.IO.InvalidDataException("Unexpected vehicle part");
  int count=r.ReadInt32(),faces=r.ReadInt32();
  var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];var t=new int[faces*3];
  for(int i=0;i<count;i++){
   v[i]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())*.0001f-pivot;
   n[i]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())/32767f;
   uv[i]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
  }
  for(int i=0;i<t.Length;i++)t[i]=r.ReadInt32();
  if(expected==0||expected==1)RelaxSkin(v,t);
  var mesh=new Mesh{indexFormat=count>65534?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
  mesh.vertices=v;mesh.normals=n;mesh.uv=uv;mesh.triangles=t;
  if(expected!=2&&expected!=3)mesh.RecalculateTangents();
  mesh.UploadMeshData(true);return mesh;
 }
 // Weld only the filter samples across UV splits. Never move a boundary,
 // including the shared moving door cut or the outline around the windows.
 static void RelaxSkin(Vector3[] vertices,int[] faces){
  var ids=new int[vertices.Length];
  var weld=new Dictionary<Vector3,int>(vertices.Length);
  for(int j=0;j<ids.Length;j++){
   if(!weld.TryGetValue(vertices[j],out int id))weld[vertices[j]]=id=j;
   ids[j]=id;
  }
  var sum=new Vector3[ids.Length];var weight=new float[ids.Length];
  var boundary=new int[ids.Length];
  for(int i=0;i<faces.Length;i+=3){
   for(int j=0;j<3;j++){
    int a=ids[faces[i+j]],b=ids[faces[i+(j+1)%3]],c=ids[faces[i+(j+2)%3]];
    boundary[a]^=b^c;
    void Sample(int index){
     var diff=vertices[index]-vertices[a];
     float w=1/(.00042f+diff.sqrMagnitude);
     sum[a]+=diff*w;weight[a]+=w;
    }
    Sample(b);Sample(c);
   }
  }
  for(int j=0;j<ids.Length;j++){
   int k=ids[j];var p=vertices[j];
   if(boundary[k]!=0||weight[k]<=0||p.y<.48f)continue;
   var d=sum[k]/weight[k];
   float side=Mathf.InverseLerp(.765f,.875f,Mathf.Abs(p.x))*Mathf.InverseLerp(1.21f,1.06f,p.y)*Mathf.InverseLerp(2.21f,1.64f,Mathf.Abs(p.z));
   float hood=Mathf.InverseLerp(.96f,1.17f,p.y)*Mathf.InverseLerp(.97f,1.32f,p.z);
   vertices[j]+=Vector3.ClampMagnitude(new Vector3(d.x*side,d.y*hood,0)*.68f,.0045f);
  }
 }
 void Attach(Transform parent,string label,Mesh mesh,Material m,bool cast=false){
  var part=Node(label,parent,Vector3.zero).gameObject;
  part.layer=8;part.AddComponent<MeshFilter>().sharedMesh=mesh;
  var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterial=m;
  if(!cast)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 }
 Material Pbr(string prefix,string surface){
  var m=new Material(Resources.Load<Shader>(surface)){name=prefix};
  var tex=Resources.Load<Texture2D>(prefix+"Color");
  tex.filterMode=FilterMode.Trilinear;tex.mipMapBias=-.29f;tex.anisoLevel=web?4:8;
  if(prefix=="Electra"||prefix=="Tucson"){
   tex.anisoLevel=8;tex.mipMapBias=-.43f;
   foreach(var suffix in new[]{"MR","N"}){
    var detail=Resources.Load<Texture2D>(prefix+suffix);
    detail.filterMode=FilterMode.Trilinear;detail.anisoLevel=4;
   }
  }
  m.mainTexture=tex;m.SetTexture("_MR",Resources.Load<Texture2D>(prefix+"MR"));
  m.SetTexture("_Normal",Resources.Load<Texture2D>(prefix+"N"));
  return m;
 }
 System.Collections.IEnumerator BuildFleet(){
  var glass=new Material(Resources.Load<Shader>("TucsonGlass"));
  string[] shells={"","Tucson","Genesis","Electra"},cabins={"","DashT","DashG","DashE"};
  for(int i=1;i<FleetSize;i++){
   var root=cars[i]=Node(model[i],null,Vector3.zero);
   var rig=rigs[i]=new Dictionary<string,Transform>();
   var body=paints[i]=Pbr(shells[i],"FleetPaint");
   body.SetTexture("_Sky",Resources.Load<Texture2D>("sky"));body.SetFloat("_Model",i);
   var alloy=new Material(body);alloy.SetFloat("_Rim",1);
   var src=Resources.Load<TextAsset>(shells[i]);
   using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(src.bytes))){
    float front=r.ReadSingle(),rear=r.ReadSingle(),radius=r.ReadSingle(),section=r.ReadSingle(),track=r.ReadSingle();
    float nose=r.ReadSingle(),post=r.ReadSingle(),belt=r.ReadSingle(),roof=r.ReadSingle(),width=r.ReadSingle();
    var joint=hinges[i]=Node("Front left hinge",root,V(.061f-width*.5f,0,nose));
    var door=rig["door"]=Node("Driver door",joint,-joint.localPosition);
    var shell=rig["shell"]=Node("Body",root,Vector3.zero);
    Attach(shell,"Body panels",ReadPart(r,0,Vector3.zero),body,true);
    yield return null;
    Attach(door,"Door skin",ReadPart(r,1,Vector3.zero),body,true);
    Attach(shell,"Glazing",ReadPart(r,2,Vector3.zero),glass);
    Attach(door,"Window",ReadPart(r,3,Vector3.zero),glass);
    FleetWheels(root,rig,ReadPart(r,4,Vector3.zero),alloy,front,rear,radius,section,track);
    TrimCabin(i,root,door,nose,post,belt,roof,width);
   }
   Resources.UnloadAsset(src);yield return null;
   var mat=Pbr(cabins[i],"Cockpit");var hub=V(-.41f,1.024f,.295f);
   var cabin=rig["cabin"]=Node("Fascia and console",root,Vector3.zero);
   var steer=rig["steer"]=Node("Steering",root,hub);
   steer.localScale=Vector3.one*.925f;
   src=Resources.Load<TextAsset>(cabins[i]);
   using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(src.bytes))){
    Attach(cabin,"Dashboard",ReadPart(r,5,Vector3.zero),mat);
    Attach(steer,"Handwheel",ReadPart(r,6,hub),mat);
   }
   Resources.UnloadAsset(src);yield return null;
  }
 }
 void FleetWheels(Transform root,Dictionary<string,Transform> rig,Mesh face,Material alloy,float front,float rear,float radius,float section,float track){
  // Revolve a cross section around the true axle. The bead overlaps the edge
  // of the scanned rim. All tyre vertices share the same circular envelope.
  var profile=new (float x,float r)[]{(-.45f,0),(-.45f,.76f),(-.50f,.86f),(-.47f,.94f),(-.4f,.985f),(-.32f,1),
   (-.216f,1),(-.21f,.986f),(-.185f,.986f),(-.18f,1),(-.024f,1),(-.02f,.986f),(.02f,.986f),(.024f,1),
   (.18f,1),(.185f,.986f),(.21f,.986f),(.216f,1),(.32f,1),(.4f,.985f),(.47f,.94f),(.50f,.86f),(.477f,.805f),(.38f,.786f),(.08f,.78f),(.08f,0)};
  var tyre=new Panels();
  tyre.Grid(72,profile.Length-1,(u,v)=>{
   var q=profile[Mathf.RoundToInt(v*(profile.Length-1))];float a=u*Mathf.PI*2;
   return V(q.x*section,q.r*radius*Mathf.Cos(a),q.r*radius*Mathf.Sin(a));
  });
  var recess=new Panels();Transform template=null;
  foreach(float z in new[]{front,rear})foreach(int sign in new[]{-1,1}){
   var id="wheel"+(sign<0?"-":"+")+(z==front?"F":"R");
   var hub=rig[id]=Node(id,root,V(track*.5f*sign,radius,z));
   var disk=template==null?Node("Rim",hub,Vector3.zero):Instantiate(template,hub,false);
   if(template==null){
    template=disk;Attach(disk,"Original alloy",face,alloy);
    tyre.Install(disk,M("tyrewall"));
    foreach(var rd in disk.GetComponentsInChildren<Renderer>())rd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   disk.localScale=V(sign,1,1);
   recess.Grid(40,1,(u,v)=>{
    float a=(u*1.45f-.225f)*Mathf.PI;
    return V(sign*Mathf.Lerp(.495f,track*.5f+section*.39f,v),radius+(radius+.039f)*Mathf.Sin(a),z+(radius+.042f)*Mathf.Cos(a));
   },sign>0);
   recess.Box(V(.505f*sign,radius,z),V(.036f,radius*1.85f,radius*2.2f),Quaternion.identity);
  }
  recess.Install(root,M("dark"));
 }
 // Complete the areas outside the multiview dashboard capture.
 void TrimCabin(int id,Transform root,Transform door,float nose,float post,float belt,float roof,float width){
  var cloth=M("upholstery"+id,id==1?"595559":id==2?"223432":"b9ac94",.29f);
  Grain(cloth,"hideN",3,.34f);
  var trim=new Panels();var seats=new Panels();var inside=new Panels();var lining=new Panels();
  trim.Box(V(0,.377f,-.32f),V(1.51f,.069f,3.17f),Quaternion.identity);
  // Continuous lower dash behind each captured centre stack.
  trim.Box(V(0,.823f,.658f),V(1.49f,.389f,.248f),Quaternion.Euler(-7,0,0));
  if(id==3){
   trim.Box(V(-.661f,1.023f,.541f),V(.334f,.151f,.219f),Quaternion.Euler(-5,0,0));
   seats.Box(V(-.694f,.884f,.488f),V(.246f,.15f,.16f),Quaternion.identity);
  }
  // Taper the instrument support below the A-pillars. A full-width box
  // reaches beyond the scanned front wings, particularly on the Tucson.
  trim.Box(V(0,1.032f,.839f),V(id==1?1.404f:1.5f,.123f,.503f),Quaternion.identity);
  trim.Box(V(0,roof+.044f,-.79f),V(1.29f,.028f,1.964f),Quaternion.identity);
  trim.Box(V(0,.761f,-1.99f),V(1.47f,.725f,.077f),Quaternion.identity);
  // Rounded cushion, bolsters and head restraints.
  float Arc(float x)=>Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.46f);
  void Pad(Vector3 o,Vector3 r,float slope){
   seats.Grid(28,12,(u,v)=>{
    float az=2*Mathf.PI*u,el=(v-.5f)*Mathf.PI,y=Arc(Mathf.Sin(el)),s=Arc(Mathf.Cos(el));
    return o+V(r.x*s*Arc(Mathf.Cos(az)),r.y*y,r.z*s*Arc(Mathf.Sin(az))+y*slope);
   },true);
  }
  foreach(int side in new[]{-1,1}){
   float x=(width*.5f-.171f)*side;
   foreach(bool front in new[]{true,false}){
    float z=front?(post+nose)*.5f:(post-1.28f)*.5f,len=front?nose-post:post+1.28f;
    var pan=front&&side<0?inside:trim;var pad=front&&side<0?lining:seats;
    pan.Box(V(x,.737f,z),V(.039f,belt-.493f,len-.024f),Quaternion.identity);
    pad.Box(V(x-.045f*side,.86f,z),V(.039f,.221f,len-.062f),Quaternion.identity);
    pan.Box(V(x-.071f*side,.781f,z),V(.086f,.053f,len*.7f),Quaternion.identity);
    float sx=.424f*side,sz=front?-.26f:-1.29f;
    Pad(V(sx,.593f,sz),V(.278f,.093f,.275f),0);
    Pad(V(sx,.926f,sz-.232f),V(.254f,.338f,.086f),-.062f);
    Pad(V(sx,1.339f,sz-.312f),V(.142f,.105f,.061f),-.012f);
    for(int edge=-1;edge<=1;edge+=2)Pad(V(sx+.224f*edge,.89f,sz-.174f),V(.053f,.238f,.073f),-.051f);
   }
  }
  Pad(V(0,.585f,-1.295f),V(.266f,.084f,.25f),0);
  Pad(V(0,.907f,-1.527f),V(.222f,.318f,.075f),-.058f);
  trim.Install(root,M("trim"));seats.Install(root,cloth);inside.Install(door,M("trim"));lining.Install(door,cloth);
  foreach(var rd in root.GetComponentsInChildren<Renderer>())if(rd.sharedMaterial==cloth||rd.sharedMaterial==M("trim")||rd.sharedMaterial==M("dark"))rd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 }
}
