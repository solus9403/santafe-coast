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
 Transform santa,tucson,santaHinge,tucsonHinge,cluster;
 Dictionary<string,Transform> santaParts,tucsonParts=new();
 int santaPaint=6,tucsonPaint=0;
 bool isTucson=>car==tucson;
 Transform Other=>isTucson?santa:tucson;
 const float BayX=-4.8f;
 float axle=>isTucson?1.3925f:1.426f;
 Transform Node(string id,Transform parent,Vector3 p){
  var obj=new GameObject(id).transform;obj.SetParent(parent,false);obj.localPosition=p;return obj;
 }
 void BuildTucson(){
  santa=car;santaParts=groups;santaHinge=hinge;
  tucson=Node("TUCSON",null,Vector3.zero);
  tucsonHinge=Node("Driver hinge",tucson,V(-.907f,0,.88f));
  var door=Node("Door",tucsonHinge,-tucsonHinge.localPosition);
  var steer=tucsonParts["steer"]=Node("Double D",tucson,V(-.41f,1.024f,.31f));
  foreach(var kv in santaParts)if(kv.Key.StartsWith("wheel")){
   var w=tucsonParts[kv.Key]=Instantiate(kv.Value,tucson,false);
   w.localPosition=V(Mathf.Sign(w.localPosition.x)*.82f,.367f,kv.Key.EndsWith("F")?1.3925f:-1.3925f);
   w.localScale=V(.92f,.966f,.966f);
  }
  M("tc","b3633d",.81f).SetFloat("_Metallic",.4f);
  M("ivory","b6ac98",.29f);Grain(M("ivory"),"hideN",3,.46f);
  mats["tg"]=new Material(Resources.Load<Shader>("TucsonGlass"));
  foreach(var k in new[]{"drl","projector","tail","reverse","media","tcstop"})mats[k]=new Material(Resources.Load<Shader>("Lamp"));
  mats["media"].EnableKeyword("CITY_MAP");
  var sets=new Dictionary<(Transform,string),Panels>();
  Transform root=tucson;
  Panels P(string k){var key=(root,k);if(!sets.TryGetValue(key,out var s))sets[key]=s=new Panels();return s;}
  void B(string k,Vector3 p,Vector3 d,float rx=0,float ry=0,float rz=0)=>P(k).Box(p,d,Quaternion.Euler(rx,ry,rz));
  void Rod(string k,Vector3 a,Vector3 b,float w,float h)=>P(k).Box((a+b)*.5f,V(w,h,(a-b).magnitude+.004f),Quaternion.LookRotation(b-a));
  float L(float a,float b,float u)=>Mathf.Lerp(a,b,u);
  float S(float a)=>Mathf.Sin(a);
  float Cc(float a)=>Mathf.Cos(a);
  float Width(float z)=>.912f-.11f*Mathf.Pow(Mathf.Abs(z)/2.35f,8);
  float Arch(float z){float dz=Mathf.Abs(Mathf.Abs(z)-1.3925f);return .33f+Mathf.Sqrt(Mathf.Max(0,.445f*.445f-dz*dz));}
  float Skin(float z,float y)=>Width(z)+.027f*S(Mathf.Clamp01((y-.32f)/.76f)*Mathf.PI)-.014f*Mathf.Abs(y-.74f);
  B("dark",V(0,.306f,0),V(1.47f,.13f,4.44f));
  B("leather",V(0,.43f,-.26f),V(1.68f,.064f,3.6f));
  for(int side=-1;side<=1;side+=2){
   int s=side;
   foreach(var span in new[]{(-2.31f,-1.29f),(-1.284f,-.196f),(-.19f,.88f),(.887f,2.31f)}){
    bool front=span.Item1==-.19f;
    root=front&&s<0?door:tucson;
    P("tc").Grid(52,14,(u,w)=>{
     float z=L(span.Item1,span.Item2,u),y=L(Arch(z),1.102f,w);
     return V(s*Skin(z,y),y,z);
    },s>0);
    P("trim").Grid(72,4,(u,w)=>{
     float z=L(span.Item1,span.Item2,u),y=Arch(z)+L(-.059f,.04f,w);
     return V(s*(Skin(z,y)+.012f),y,z);
    },s>0);
    if(front||span.Item1==-1.284f){
     float mid=(span.Item1+span.Item2)*.5f;
     B("dark",V(s*.878f,.902f,mid),V(.045f,.395f,1.066f));
     B("ivory",V(s*.848f,.838f,mid),V(.031f,.215f,1.018f));
     B("cyan",V(s*.829f,.96f,mid),V(.008f,.009f,.995f));
     B("trim",V(s*.814f,.8f,mid),V(.104f,.052f,.56f));
     B("silver",V(s*.94f,1.005f,span.Item1+.176f),V(.028f,.03f,.172f));
    }
   }
   root=tucson;
   B("trim",V(s*.879f,.28f,0),V(.1f,.109f,1.95f));
   for(int j=-1;j<=1;j+=2){
    P("dark").Grid(54,3,(u,w)=>V(s*L(.57f,.926f,w),.344f+.423f*S(u*Mathf.PI),j*1.3925f+.423f*Cc(u*Mathf.PI)),s>0);
   }
   Vector3 Window(float z,float f)=>V(s*L(.904f,.719f,f),L(1.102f,1.619f,f),z);
   foreach(var w in new[]{(-2.18f,-1.3f,-1.78f,-1.3f),(-1.3f,-.193f,-1.3f,-.193f),(-.193f,.88f,-.193f,.221f)}){
    bool front=w.Item2>.7f;root=front&&s<0?door:tucson;
    P("tg").Grid(12,5,(u,h)=>Window(L(L(w.Item1,w.Item3,h),L(w.Item2,w.Item4,h),u),h),s>0);
    Rod("dark",Window(w.Item1,0),Window(w.Item3,1),.066f,.081f);
    Rod("silver",Window(w.Item1,0),Window(w.Item2,0),.032f,.025f);
    if(front){
     Rod("trim",Window(.76f,0),V(s*1.024f,1.18f,.676f),.053f,.043f);
     B("tc",V(s*1.044f,1.196f,.696f),V(.191f,.095f,.115f),0,s*18);
     B("silver",V(s*1.044f,1.196f,.641f),V(.169f,.079f,.012f),0,s*18);
    }
   }
   root=tucson;
   Rod("tc",Window(.88f,0),Window(.221f,1),.09f,.092f);
   Rod("tc",Window(-2.216f,0),Window(-1.806f,1),.145f,.17f);
   Rod("silver",Window(-1.82f,1),Window(.25f,1),.061f,.051f);
   B("trim",V(s*.639f,1.68f,-.806f),V(.055f,.043f,1.89f));
  }
  foreach(int side in new[]{-1,1}){
   int s=side;
   P("tg").Grid(22,10,(u,w)=>V((u*2-1)*L(.905f,.72f,w),L(1.1f,1.619f,w),s>0?L(.88f,.221f,w)+.046f*S(u*3.14159f):L(-2.22f,-1.81f,w)-.056f*S(u*3.14159f)));
   P("tc").Grid(42,21,(u,w)=>{
    float x=2*u-1,z=s*(2.35f-.06f*x*x);
    return V(x*(.809f+.012f*S(w*3.14f)),L(.27f,1.106f,w),z);
   },s<0);
  }
  P("tc").Grid(46,26,(u,w)=>{
   float x=u*2-1,z=L(.878f+.047f*S(u*3.14159f),2.35f-.06f*x*x,w);
   return V(x*Width(z),1.102f+.052f*S(u*Mathf.PI)+.019f*S(w*Mathf.PI),z);
  },true);
  P("tc").Grid(22,22,(u,w)=>V((2*u-1)*.733f,1.622f+.058f*S(u*Mathf.PI),L(-1.91f,.269f,w)),true);
  // Return the bonnet and hatch edges into the cabin, including a dark windshield cowl.
  B("trim",V(0,1.08f,.847f),V(1.76f,.075f,.28f),-7);
  B("leather",V(0,1.077f,.741f),V(1.76f,.04f,.52f));
  B("dark",V(0,1.061f,-2.20f),V(1.704f,.08f,.23f));
  B("dark",V(0,.845f,-2.228f),V(1.666f,.448f,.057f));
  B("trim",V(0,1.615f,.248f),V(1.461f,.045f,.069f));
  for(int end=-1;end<=1;end+=2){
   int face=end;
   P("tc").Grid(44,6,(u,w)=>{
    float x=u*2-1;
    return V(x*L(.809f,.894f,w),1.106f+(face>0?.052f:.015f)*S(u*Mathf.PI)*(1-w),face*L(2.35f-.06f*x*x,face>0?2.28f:2.17f,w));
   },face<0);
   for(int sign=-1;sign<=1;sign+=2){
    int flank=sign;
    P("tc").Grid(8,9,(u,w)=>{
     float y=L(.295f,1.106f,w);
     return V(flank*L(.806f,Skin(2.268f,y),S(u*1.570796f)),y,face*(2.296f-.05f*u));
    },flank*face<0);
   }
  }
  B("dark",V(0,1.615f,-.8f),V(1.44f,.017f,2.1f));
  B("trim",V(0,1.61f,-1.966f),V(1.48f,.059f,.28f));
  B("tcstop",V(0,1.598f,-2.113f),V(.62f,.017f,.012f));
  for(int s=-1;s<=1;s+=2){
   B("trim",V(0,.358f,s*2.301f),V(1.63f,.215f,.126f));
   B("silver",V(0,.29f,s*2.371f),V(1.24f,.047f,.012f));
   B("trim",V(s*.68f,.837f,2.317f),V(.236f,.405f,.045f));
   B("drl",V(s*.755f,.892f,2.346f),V(.042f,.294f,.016f));
   for(int j=0;j<3;j++)B("projector",V(s*.637f,.756f+.069f*j,2.349f),V(.122f,.043f,.012f));
   B("tail",V(s*.764f,.91f,-2.337f),V(.066f,.33f,.027f));
   B("tail",V(s*.615f,1.055f,-2.35f),V(.297f,.035f,.023f));
   B("reverse",V(s*.624f,.512f,-2.345f),V(.245f,.032f,.025f));
  }
  B("trim",V(0,.76f,2.35f),V(1.133f,.509f,.022f));
  for(int j=0;j<8;j++)B("gunmetal",V(0,.555f+j*.057f,2.367f),V(1.106f,.019f,.018f));
  B("drl",V(0,1.033f,2.357f),V(1.51f,.022f,.017f));
  B("tail",V(0,1.056f,-2.362f),V(1.27f,.021f,.017f));
  // Recessed centre badge and lower intake.
  B("dark",V(0,.422f,2.369f),V(1.21f,.114f,.016f));
  for(int k=-14;k<=14;k++)B("gunmetal",V(k*.041f,.422f,2.38f),V(.01f,.086f,.009f));
  B("trim",V(0,.66f,2.383f),V(.488f,.111f,.017f));
  B("silver",V(0,.659f,2.394f),V(.445f,.084f,.006f));
  for(int s=-1;s<=1;s+=2){
   B("gunmetal",V(s*.403f,.385f,-2.373f),V(.067f,.079f,.009f));
   B("trim",V(s*.833f,.415f,s*.002f),V(.058f,.053f,1.86f));
  }
  B("silver",V(0,.612f,-2.362f),V(.47f,.103f,.012f));
  // Dashboard, floating centre screen, twin vents and door-to-door accent.
  B("leather",V(0,.91f,.761f),V(1.716f,.354f,.55f));
  B("ivory",V(0,.937f,.476f),V(1.67f,.145f,.051f));
  B("cyan",V(0,1.02f,.443f),V(1.68f,.009f,.011f));
  B("trim",V(-.41f,1.14f,.52f),V(.37f,.132f,.072f),12);
  B("dark",V(.022f,1.097f,.432f),V(.373f,.235f,.032f),11);
  B("media",V(.022f,1.10f,.411f),V(.352f,.214f,.005f),11);
  for(int j=0;j<8;j++)B("silver",V(-.116f+j*.04f,.937f,.422f),V(.03f,.014f,.02f));
  for(int j=0;j<5;j++)B("trim",V(.516f,.982f+j*.014f,.43f),V(.5f,.008f,.014f));
  B("leather",V(0,.63f,-.08f),V(.29f,.244f,1.05f));
  B("ivory",V(0,.76f,-.244f),V(.289f,.061f,.54f));
  B("dark",V(0,.766f,.194f),V(.248f,.032f,.307f));
  B("dark",V(0,1.485f,.345f),V(.254f,.067f,.036f));
  B("silver",V(0,1.485f,.325f),V(.235f,.055f,.005f));
  for(int r=0;r<2;r++)for(int s=-1;s<=1;s+=2){
   float x=s*.416f,z=-.294f-r*.961f;
   void Cushion(Vector3 pos,Vector3 scale,float lean){
    float Round(float u)=>Mathf.Sign(u)*Mathf.Pow(Mathf.Abs(u),.38f);
    P("ivory").Grid(28,18,(a,b)=>{
     float t=(b-.5f)*Mathf.PI;
     var pt=V(Round(Cc(a*tau)*Cc(t)),Round(S(t)),Round(S(a*tau)*Cc(t)));
     return pos+Quaternion.Euler(lean,0,0)*Vector3.Scale(scale,pt);
    },true);
   }
   Cushion(V(x,.589f,z),V(.297f,.097f,.314f),0);
   Cushion(V(x,.918f,z-.286f),V(.28f,.359f,.079f),-11);
   Cushion(V(x,1.344f,z-.371f),V(.168f,.112f,.071f),-9);
   for(int j=-1;j<=1;j+=2)Cushion(V(x+j*.244f,.932f,z-.219f),V(.054f,.307f,.069f),-11);
  }
  root=steer;
  P("leather").Grid(80,12,(u,w)=>{
   float r=.176f+.019f*Cc(w*tau);
   float h=Mathf.Clamp(S(u*tau),-.82f,.82f)*r;
   return V(r*Cc(u*tau),h,.019f*S(w*tau)+h*.31f);
  });
  B("trim",Vector3.zero,V(.162f,.102f,.097f),18);
  B("gunmetal",V(0,-.017f,0),V(.34f,.049f,.036f),18);
  for(int j=0;j<4;j++)B("silver",V(-.024f+j*.016f,.001f,-.054f),V(.008f,.008f,.008f));
  for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++)B("silver",V(s*(.097f+i*.019f),-.01f,-.033f),V(.013f,.01f,.013f));
  foreach(var item in sets)item.Value.Install(item.Key.Item1,M(item.Key.Item2));
  foreach(var r in tucson.GetComponentsInChildren<Renderer>()){
   if(r.sharedMaterial!=M("tc")&&r.sharedMaterial!=M("trim"))
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  tucson.position=V(BayX,0,0);
 }
}
