using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Collections;
public partial class Drive:MonoBehaviour{
 public Shader shader,sky;
 Renderer dashFull,dashGlass;
 Camera cam;Transform car;Dictionary<string,Transform> groups=new();Dictionary<string,Material> mats=new();
 const int FleetSize=4;
 readonly Transform[] cars=new Transform[FleetSize],hinges=new Transform[FleetSize];
 readonly Dictionary<string,Transform>[] rigs=new Dictionary<string,Transform>[FleetSize];
 readonly Material[] paints=new Material[FleetSize];
 readonly double[,] wheelSpin=new double[FleetSize,4];
 readonly Transform[,] wheels=new Transform[FleetSize,4];
 readonly int[] paintIndex={6,6,0,0};
 readonly float[] bay={0,-4.8f,-9.6f,4.8f};
 readonly string[] model={"SANTA FE","TUCSON","GV80","ELECTRA E7"};
 readonly string[] koreanModel={"싼타페","투싼","GV80","일렉트라 E7"};
 // Exterior half extents in metres. Wheelbase, track and rolling radius come from each rig.
 readonly float[] halfWidth={.95f,.9525f,.9875f,.955f};
 readonly float[] halfLength={2.415f,2.35f,2.47f,2.425f};
 int activeCar;
 Transform cluster;
 Vector3 driverEye,doorStep;
 float wheelbase,rearOffset;
 int paint=>paintIndex[activeCar];
 Vector3 walker;float look=180,pitch=9,head=0,nod=10,steps;
 int mode=3;float v,yaw,turn,angle=138,height=12,zoom=6.6f;
 Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 Color C(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
 Material M(string k,string h=null,float gloss=.16f){
 if(mats.ContainsKey(k))return mats[k];
 var m=new Material(shader);m.color=C(h??k);m.SetFloat("_Glossiness",gloss);m.enableInstancing=true;return mats[k]=m;}
 GameObject Shape(Vector3 p,Vector3 scale,string k,float rot=0,PrimitiveType type=PrimitiveType.Cube){
 var g=GameObject.CreatePrimitive(type);Destroy(g.GetComponent<Collider>());g.transform.position=p;g.transform.localScale=scale;g.transform.rotation=Quaternion.Euler(0,rot,0);g.GetComponent<Renderer>().sharedMaterial=M(k);return g;}
 void Label(string txt,Vector3 p,float size,bool front){
 var t=new GameObject(txt).AddComponent<TextMesh>();t.transform.SetParent(car,false);t.transform.localPosition=p;t.transform.localRotation=Quaternion.Euler(0,front?180:0,0);t.anchor=TextAnchor.MiddleCenter;t.text=txt;t.fontSize=60;t.characterSize=size;t.color=Color.black;t.gameObject.name="badge";}
 void Grain(Material mat,string map,float scale,float bump){
 mat.SetTexture("_BumpMap",Resources.Load<Texture2D>(map));mat.SetFloat("_BumpScale",bump);mat.EnableKeyword("_NORMALMAP");mat.mainTextureScale=new Vector2(scale,scale);
 }
 ReflectionProbe probe;
 int capture=-1;
 void Landscape(){
 var road=M("464851","bdbcbc");road.shader=Resources.Load<Shader>("Asphalt");road.mainTexture=Resources.Load<Texture2D>("pavement");road.SetTexture("_BumpMap",Resources.Load<Texture2D>("pavementN"));
 foreach(string k in new[]{"moss","leather"}){
 var m=M(k);var tint=m.color;m.shader=Resources.Load<Shader>("Hide");m.color=tint;m.SetFloat("_Perforated",k=="moss"?1:0);}
 
 foreach(string k in new[]{"moss","leather","tire"})Grain(M(k),"hideN",3,k=="tire"?.24f:.62f);
 Grain(M("paint"),"hideN",7,.022f);
 M("rotor","48494d",.38f);
 M("glass").SetFloat("_Glossiness",.87f);M("glass").SetFloat("_Metallic",.33f);
 M("tire").color=C("0e1013");M("trim").color=C("1a1b1e");M("silver").SetFloat("_Metallic",.72f);
 M("899565","afbd93").mainTexture=Resources.Load<Texture2D>("grass");M("899565").mainTextureScale=new Vector2(44,44);
 if(city)return;
 for(int layer=0;layer<1;layer++){
 int N=2160,W=layer==0?1:16;
 var vs=new Vector3[(W+1)*(N+1)];var uv=new Vector2[vs.Length];var tris=new List<int>();
 for(int i=0;i<=N;i++){
 float t=i*2*Mathf.PI/N;float x=Mathf.Cos(t),z=Mathf.Sin(t);
 for(int j=0;j<=W;j++){
 float r=j/(float)W;float radius=layer==0?101.5f+13*r:265+layer*91+r*124;
 float h=layer==0?.025f:-8+Mathf.Sin(r*Mathf.PI)*(2+layer*5+29*Mathf.PerlinNoise(x*4+layer*8,z*4+r)+8*Mathf.PerlinNoise(x*28+r,z*28)+6*Mathf.Sin(17*t));
 int n=i*(W+1)+j;vs[n]=Polar(t,radius,h);uv[n]=new Vector2(r*3,i*520f/N);
 if(i<N&&j<W)tris.AddRange(new[]{n,n+1,n+W+1,n+1,n+W+2,n+W+1});}}
 var g=new GameObject("Shoreline");var mesh=new Mesh();mesh.vertices=vs;mesh.uv=uv;mesh.triangles=tris.ToArray();mesh.RecalculateNormals();mesh.RecalculateTangents();g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=layer==0?road:M(layer==1?"354d52":"546774");
 }
 }
 Mesh Surface(string name,int w,int h,System.Func<int,int,Vector3> point,Material mat,float scale=1,bool flip=false){
 var vv=new Vector3[(w+1)*(h+1)];var uv=new Vector2[vv.Length];var tt=new int[6*w*h];int k=0;
 for(int i=0;i<=h;i++)for(int j=0;j<=w;j++){
 int n=i*(w+1)+j;var p=vv[n]=point(i,j);uv[n]=new Vector2(p.x+.27f*p.y,p.z+.54f*p.y)*scale;
 if(i<h&&j<w){tt[k++]=n;tt[k++]=n+1;tt[k++]=n+w+1;tt[k++]=n+1;tt[k++]=n+w+2;tt[k++]=n+w+1;}}
 if(flip)System.Array.Reverse(tt);
 var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=vv;mesh.uv=uv;mesh.triangles=tt;mesh.RecalculateNormals();mesh.RecalculateTangents();
 var g=new GameObject(name);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;if(name=="Water"){g.layer=11;g.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}if(name=="Shore stone")g.SetActive(false);return mesh;
 }
 static float Offset(float a)=>204+24*(1-Mathf.Cos(3*a))+12*(1-Mathf.Cos(5*a));
 Vector3 Polar(float a,float r,float y){
 r+=Offset(a)*Mathf.Clamp01(r/90);
 return V(310-r*Mathf.Cos(a),y,r*Mathf.Sin(a));
 }
 const float tau=6.28318531f;
 float Fbm(float x,float y){
 float res=0,w=.55f;for(int i=0;i<6;i++){res+=w*Mathf.PerlinNoise(123+x,31+y);float tmp=x;x=1.71f*x+1.29f*y;y=-1.29f*tmp+1.71f*y;w*=.495f;}return res;}
 float Hill(float a,float r){
 float d=Mathf.Max(0,102-r);return -.06f+Mathf.SmoothStep(0,1,d/18)*(.45f*d+4)*(Fbm(r*Mathf.Cos(a)*.063f,r*Mathf.Sin(a)*.063f)+.14f);}
 void Coast(){
 var grass=M("cliffgrass","d1cda0");grass.shader=Resources.Load<Shader>("CoastTerrain");grass.SetTexture("_Soil",Resources.Load<Texture2D>("pavement"));grass.mainTexture=Resources.Load<Texture2D>("grass");Grain(grass,"pavementN",1,.44f);
 var stone=M("rock","a49a86");stone.shader=Resources.Load<Shader>("CoastTerrain");stone.SetFloat("_Stone",1);stone.SetTexture("_Soil",Resources.Load<Texture2D>("pavement"));stone.mainTexture=Resources.Load<Texture2D>("pavement");Grain(stone,"pavementN",1,.83f);
 for(int l=0;l<3;l++){
 int layer=l;var mountain=new Material(Resources.Load<Shader>("Ridge"));mountain.mainTexture=Resources.Load<Texture2D>("grass");
 int rings=web?14:70,stepsAround=web?240:1440;Surface("Ridge",rings,stepsAround,(i,j)=>{
 float a=tau*i/stepsAround,r=(float)j/rings,x=Mathf.Cos(a),z=Mathf.Sin(a),rad=220+layer*117+138*r+28*Mathf.Sin(a*5+layer);
 float h=Fbm(2.35f*x+r*.78f+layer*8,2.35f*z+layer*9+r*1.08f);
 float envelope=Mathf.Pow(Mathf.Clamp01(Mathf.Sin(r*Mathf.PI)),.82f);
 return Polar(a,rad,-9+envelope*(-6+layer*12+Mathf.Pow(h,1.65f)*54+Mathf.Sin(a*5+layer)*9));},mountain,.023f);}
 for(int sector=0;sector<16;sector++){
 int s=sector;
 int radial=web?32:56,around=web?52:80;
 Surface("Bluff",radial,around,(i,j)=>{float a=tau*(s+(float)i/around)/16,r=1+101*Mathf.Sqrt((float)j/radial);return Polar(a,r,Hill(a,r));},grass,.12f);
 Surface("Breakwater",16,96,(i,j)=>{float a=tau*(s+i/96f)/16,r=114.28f+j*.72f;return Polar(a,r,-.085f-j*.16f+.73f*Mathf.Sin(j*.18f)*Fbm(92*Mathf.Cos(a)+j*.2f,92*Mathf.Sin(a)));},stone,.39f);
 Surface("Folded steel",10,64,(i,j)=>{float a=tau*(s+i/64f)/16;return Polar(a,114+.052f*Mathf.Cos(j*1.257f),.415f+j*.031f);},M("91989d"),1,false);
 }
 Mesh[] rocks=new Mesh[6];
 for(int n=0;n<6;n++){
 int seed=n;
 rocks[n]=Surface("Shore stone",14,24,(i,j)=>{float a=tau*i/24,t=Mathf.PI*(j/14f-.5f),x=Mathf.Cos(a)*Mathf.Cos(t),z=Mathf.Sin(a)*Mathf.Cos(t),y=Mathf.Sin(t);
 float sc=.67f+Fbm(x*1.8f+seed*3,y+z*1.23f)*.7f;return V(x*1.25f+.14f*y,Mathf.Clamp(y*.94f,-.71f,.68f),z)*sc;},stone,.54f,false);}
 for(int i=0;i<(web?490:920);i++){
 float a=Random.value*tau,r=Random.Range(115.2f,125.4f);if(i%4==0)r=Random.Range(92f,100.1f);
 var g=new GameObject("Granite");g.transform.position=Polar(a,r,r>114?-1.37f:Hill(a,r)-.23f);g.transform.rotation=Random.rotation;g.transform.localScale=Vector3.one*Random.Range(.42f,r>114?1.91f:1.08f);g.AddComponent<MeshFilter>().sharedMesh=rocks[i%6];g.AddComponent<MeshRenderer>().sharedMaterial=stone;}
 var trees=new Mesh[5];
 for(int i=0;i<trees.Length;i++)trees[i]=MakeTree(i);
 for(int i=0;i<(web?620:770);i++){
 float a=Random.value*tau,r=Random.Range(75f,98.5f);float h=Hill(a,r);if(a<.23f||a>tau-.23f)r-=10;var g=new GameObject("Coastal pine");h=Hill(a,r);g.transform.position=Polar(a,r,h-.32f);g.transform.rotation=Quaternion.Euler(Random.Range(-5,6),Random.value*360,Random.Range(-6,6));g.transform.localScale=Vector3.one*Random.Range(.48f,1.21f);
 g.AddComponent<MeshFilter>().sharedMesh=trees[i%5];g.AddComponent<MeshRenderer>().sharedMaterial=foliage;}
 }
 Material foliage;
 Mesh MakeTree(int variant){
 foliage=foliage??new Material(Resources.Load<Shader>("Bough"));
 var v=new List<Vector3>();var t=new List<int>();var col=new List<Color32>();
 void Segment(Vector3 a,Vector3 b,float start,float end,Color tint,int n){
 int k=v.Count;Vector3 axis=(b-a).normalized,u=Vector3.Cross(axis,Vector3.forward).normalized,z=Vector3.Cross(axis,u);
 for(int j=0;j<n;j++){
 Vector3 d=u*Mathf.Cos(j*tau/n)+z*Mathf.Sin(j*tau/n);
 v.Add(a+start*d);v.Add(b+end*d);col.Add(tint);col.Add(tint);int l=k+2*j,m=k+2*((j+1)%n);t.AddRange(new[]{l,m,l+1,l+1,m,m+1});}}
 Color wood=C("4b382c");Segment(Vector3.zero,V(.12f,10,0),.213f,.035f,wood,11);
 for(int j=0;j<(web?34:76);j++){
 float f=j/(web?34f:76f),ang=j*2.4f,l=(2.58f-2.19f*f)*Random.Range(.72f,1.16f);
 Vector3 p=V(.12f*f,1.9f+7.98f*f,0),u=V(Mathf.Cos(ang),0,Mathf.Sin(ang)),q=Vector3.Cross(u,Vector3.up);
 Vector3 tip=p+u*l+Vector3.up*Random.Range(-.49f,.55f);Segment(p,tip,.051f,.012f,wood,4);
 for(int i=0;i<(web?9:14);i++){
 float a=.15f+.84f*i/(web?9f:14f),side=i%2==0?1:-1;
 Vector3 c=Vector3.Lerp(p,tip,a),b=c+(u*.33f+q*side*(1-a)*.63f+Vector3.up*Random.Range(-.22f,.35f))*l;
 float w=(web?.125f:.081f)*l;Color color=Color.Lerp(C("1c372f"),C(variant%2==0?"638044":"558361"),Random.Range(.1f,.81f)+f*.16f);
 int k=v.Count;v.Add(c-q*w);v.Add(c+q*w);v.Add(b+u*w);v.Add(c+Vector3.up*w*1.4f);v.Add(b-Vector3.up*w*.51f);
 col.Add(color*.65f);col.Add(color*.77f);col.Add(color);col.Add(color*1.14f);col.Add(color*.62f);
 t.AddRange(new[]{k,k+1,k+2,k,k+3,k+2,k+1,k+3,k+4,k+2,k+3,k+4});
 }}
 var mesh=new Mesh();mesh.SetVertices(v);mesh.SetColors(col);mesh.SetTriangles(t,0);mesh.RecalculateNormals();return mesh;
 }
 void CombineVehicle(){
 foreach(Transform parent in groups.Values){
 var batches=new Dictionary<Material,List<CombineInstance>>();
 foreach(var mf in parent.GetComponentsInChildren<MeshFilter>()){
 var mat=mf.GetComponent<MeshRenderer>().sharedMaterial;if(!batches.ContainsKey(mat))batches[mat]=new List<CombineInstance>();
 batches[mat].Add(new CombineInstance{mesh=mf.sharedMesh,transform=Matrix4x4.identity});mf.gameObject.SetActive(false);Destroy(mf.gameObject);}
 foreach(var kv in batches){var g=new GameObject(kv.Key.name);g.transform.SetParent(parent,false);var m=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.CombineMeshes(kv.Value.ToArray(),true,false);g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=kv.Key;
 foreach(var ci in kv.Value)Destroy(ci.mesh);}
 }}
 // Batch by material within short arcs so the camera can still cull distant road furniture.
 void BatchRoad(List<GameObject> pieces){
 var batches=new Dictionary<Material,List<CombineInstance>>();
 foreach(var g in pieces){
 var material=g.GetComponent<MeshRenderer>().sharedMaterial;
 if(!batches.TryGetValue(material,out var batch))batches[material]=batch=new List<CombineInstance>();
 batch.Add(new CombineInstance{mesh=g.GetComponent<MeshFilter>().sharedMesh,transform=g.transform.localToWorldMatrix});
 g.SetActive(false);Destroy(g);
 }
 foreach(var batch in batches){
 var g=new GameObject("Road markings");g.layer=12;
 var mesh=new Mesh();mesh.CombineMeshes(batch.Value.ToArray(),true,true);
 mesh.UploadMeshData(true);g.AddComponent<MeshFilter>().sharedMesh=mesh;
 g.AddComponent<MeshRenderer>().sharedMaterial=batch.Key;
 }
 pieces.Clear();
 }
 bool ready,freeLook=true;
 float chaseYaw,chasePitch;
 float sensitivity=1;
 void SetCapture(bool capture){
 freeLook=capture;
 Cursor.lockState=capture?CursorLockMode.Locked:CursorLockMode.None;
 Cursor.visible=!capture;
 }
 #if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")]static extern float CoastHour();
 [System.Runtime.InteropServices.DllImport("__Internal")]static extern float CoastLook(int axis);
 [System.Runtime.InteropServices.DllImport("__Internal")]static extern void CoastStage(string p);
 #else
 static void CoastStage(string p){}
 #endif
 bool web=>Application.platform==RuntimePlatform.WebGLPlayer;
 IEnumerator Start(){
 Application.runInBackground=false;Application.targetFrameRate=web?-1:60;
 #if UNITY_WEBGL && !UNITY_EDITOR
 WebGLInput.captureAllKeyboardInput=false;
 #else
 sensitivity=PlayerPrefs.GetFloat("lookSensitivity",1);SetCapture(true);
 #endif
 CoastStage("lighting");yield return null;
 cam=new GameObject("Lens").AddComponent<Camera>();cam.nearClipPlane=.075f;cam.farClipPlane=1200;
 RenderSettings.skybox=new Material(Resources.Load<Shader>("CoastSky")??sky);RenderSettings.skybox.SetTexture("_MainTex",Resources.Load<Texture2D>("sky"));RenderSettings.skybox.SetFloat("_Exposure",.92f);
 var sun=new GameObject().AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(39,198,0);sun.shadows=LightShadows.Soft;sun.intensity=1.04f;RenderSettings.sun=sun;
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=C("b0bfd3");RenderSettings.ambientEquatorColor=C("939ba4");RenderSettings.ambientGroundColor=C("66625e");
 RenderSettings.fog=true;RenderSettings.fogColor=C("c3d5df");RenderSettings.fogDensity=.00425f;
 QualitySettings.shadowDistance=52;QualitySettings.shadowCascades=4;QualitySettings.shadowResolution=ShadowResolution.High;
 QualitySettings.anisotropicFiltering=web?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;QualitySettings.antiAliasing=Application.platform==RuntimePlatform.WebGLPlayer?2:4;
 if(web){QualitySettings.pixelLightCount=1;sun.shadows=LightShadows.Soft;QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowDistance=23;QualitySettings.shadowCascades=0;QualitySettings.shadowResolution=ShadowResolution.Medium;QualitySettings.antiAliasing=0;cam.allowHDR=false;cam.allowMSAA=false;cam.enabled=false;}
 sun.shadowNormalBias=.21f;sun.shadowBias=.075f;sun.shadowStrength=.62f;
 foreach(string k in new[]{"ShadowColor","ShadowN","CockpitColor","CockpitN","hideN","pavement","pavementN"}){var tex=Resources.Load<Texture2D>(k);tex.anisoLevel=web?(k.EndsWith("Color")?4:2):8;if(k.EndsWith("Color"))tex.mipMapBias=-.32f;tex.filterMode=FilterMode.Trilinear;}
 car=new GameObject("MX5 FL").transform;
 var keys="paint trim dark silver light red glass tire leather moss cyan screen".Split(' ');var colors="777f70 242629 101115 bfc4c8 efffff ff2535 253343 18191b 353237 c2c2ac 53eee0 151b29".Split(' ');
 for(int i=0;i<keys.Length;i++){var m=M(keys[i],colors[i],i==6?.94f:i==3?.82f:.29f);if(i==3||i==6)m.SetFloat("_Metallic",.52f);if(i==4||i==5||i==10){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",m.color);}}
 city=!(Application.absoluteURL.Contains("coast=1")||Application.absoluteURL.Contains("test=sea"));
 if(city){cam.farClipPlane=2900;RenderSettings.fogDensity=.00065f;}
 Shader.SetGlobalFloat("_City",city?1:0);
 Landscape();foreach(string k in new[]{"led","marker","lens","stop","brake","street","instruments"})mats[k]=new Material(Resources.Load<Shader>("Lamp"));
 M("tyrewall","222329",.19f);
 M("tyreline","191a1c",.24f);
 M("gunmetal","252931",.55f).SetFloat("_Metallic",.56f);
 M("alloy","c5c9cb",.67f).SetFloat("_Metallic",.71f);
 M("rotor").SetFloat("_Metallic",.36f);
 foreach(string key in new[]{"shadow","rubber"}){
 var m=mats[key]=new Material(Resources.Load<Shader>("Shadowline"));
 m.SetTexture("_Sky",Resources.Load<Texture2D>("sky"));m.SetFloat("_Wheel",key=="rubber"?1:0);m.mainTexture=Resources.Load<Texture2D>("ShadowColor");m.SetTexture("_MR",Resources.Load<Texture2D>("ShadowMR"));m.SetTexture("_Normal",Resources.Load<Texture2D>("ShadowN"));}
 var solid=mats["solid"]=new Material(M("shadow"));
 solid.EnableKeyword("COAST_SOLID");
 solid.renderQueue=1990;
 // Body skins are single-sided except along windows and at exposed door seams.
 solid.SetFloat("_FaceCull",(float)UnityEngine.Rendering.CullMode.Back);
 var dash=mats["cockpit"]=new Material(Resources.Load<Shader>("Cockpit"));
 dash.mainTexture=Resources.Load<Texture2D>("CockpitColor");
 dash.SetTexture("_MR",Resources.Load<Texture2D>("CockpitMR"));
 dash.SetTexture("_Normal",Resources.Load<Texture2D>("CockpitN"));
 CoastStage("vehicle");yield return null;
 var data=Resources.Load<TextAsset>("Car").bytes;
 using(var r=new BinaryReader(new MemoryStream(data))){
 bool baked=r.ReadUInt32()==0x31304f41;
 if(!baked)r.BaseStream.Position=0;
 int loaded=0;while(r.BaseStream.Position<data.Length){
 if(web&&loaded++%90==0)yield return null;
 string key="";char c;while((c=r.ReadChar())!=10)key+=c;
 var parts=key.Split('_');string id=parts[0];
 if(!groups.ContainsKey(id)){var a=groups[id]=new GameObject(id).transform;a.SetParent(car,false);if(id.StartsWith("wheel"))a.localPosition=V(id.Contains("-")?-.799f:.799f,.38f,id.EndsWith("F")?1.426f:-1.426f);if(id=="steer")a.localPosition=V(-.41f,1.052f,.298f);}
 var g=new GameObject(key);g.transform.SetParent(groups[id],false);
 var vs=new Vector3[r.ReadInt32()];var ts=new int[3*r.ReadInt32()];
 var ns=new Vector3[vs.Length];var uv=new Vector2[vs.Length];
 for(int i=0;i<vs.Length;i++){vs[i]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle())-groups[id].localPosition;ns[i]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}
 for(int i=0;i<ts.Length;i++)ts[i]=r.ReadInt32();
 // Remove stationary scan fragments inside the rolling envelope, before splitting the glass.
 if(key=="shell_shadow"){
 var clean=new List<int>(ts.Length);
 for(int j=0;j<ts.Length;j+=3){
 var p=(vs[ts[j]]+vs[ts[j+1]]+vs[ts[j+2]])/3;
 float dz=Mathf.Abs(p.z)-1.426f,dy=p.y-.38f;
 if(Mathf.Abs(p.x)>.586f && dy*dy+dz*dz<.407f*.407f)continue;
 clean.Add(ts[j]);clean.Add(ts[j+1]);clean.Add(ts[j+2]);
 }
 ts=clean.ToArray();
 }
 var visibility=new Color32[vs.Length];
 for(int i=0;i<vs.Length;i++)visibility[i]=new Color32(255,255,255,baked?r.ReadByte():(byte)255);
 // Keep the moving trim behind the tapered steel skin even at the sill.
 if(id=="door"&&parts[1]!="shadow")
 for(int j=0;j<vs.Length;j++)vs[j].x+=.052f;
 if(id=="cabin"&&parts[1]!="cockpit")for(int j=0;j<vs.Length;j++){
 if(vs[j].z>.64f)vs[j].z=.64f+(vs[j].z-.64f)*.57f;
 // Keep the fixed dash, pillars and sill inside the skin on both sides.
 if(vs[j].z>-2.28f && vs[j].y<1.3f){
 float limit=Mathf.Lerp(.835f,.802f,Mathf.InverseLerp(1.06f,1.25f,vs[j].y));
 float x=Mathf.Abs(vs[j].x);
 if(x>.77f)vs[j].x=Mathf.Sign(vs[j].x)*(.77f+(limit-.77f)*(x-.77f)/(.158f));
 }
 }
 var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=vs;mesh.triangles=ts;mesh.normals=ns;mesh.colors32=visibility;mesh.uv=uv;mesh.RecalculateTangents();g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=M(parts[1]);}}
 CoastStage("materials");yield return null;CombineVehicle();
 hinge=new GameObject("Driver hinge").transform;hinge.SetParent(car,false);hinge.localPosition=V(-.882f,0,.874f);
 groups["door"].SetParent(hinge,true);
 foreach(string panel in new[]{"door","shell"})
 foreach(var mf in groups[panel].GetComponentsInChildren<MeshFilter>()){
 if(mf.GetComponent<Renderer>().sharedMaterial!=M("shadow"))continue;
 var panes=new GameObject("Laminated glass");panes.transform.SetParent(groups[panel],false);
 var paneMesh=mf.sharedMesh;
 if(web){
 var verts=paneMesh.vertices;var indices=paneMesh.triangles;var keep=new List<int>();var metal=new List<int>();
 for(int k=0;k<indices.Length;k+=3){
 float a=verts[indices[k]].y,b=verts[indices[k+1]].y,c=verts[indices[k+2]].y;
 if(a<1.18f&&b<1.18f&&c<1.18f){metal.Add(indices[k]);metal.Add(indices[k+1]);metal.Add(indices[k+2]);continue;}
 keep.Add(indices[k]);keep.Add(indices[k+1]);keep.Add(indices[k+2]);}
 paneMesh.subMeshCount=2;paneMesh.SetTriangles(metal,0);paneMesh.SetTriangles(keep,1);
 mf.GetComponent<Renderer>().sharedMaterials=new[]{solid,M("shadow")};
 paneMesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};paneMesh.vertices=verts;
 var glazing=new List<int>(keep.Count);
 for(int i=0;i<keep.Count;i+=3){
 int a=keep[i],b=keep[i+1],c=keep[i+2];
 if(verts[a].y>1.65f&&verts[b].y>1.65f&&verts[c].y>1.65f)continue;
 glazing.Add(a);glazing.Add(b);glazing.Add(c);
 }
 paneMesh.SetTriangles(glazing,0);}
 panes.AddComponent<MeshFilter>().sharedMesh=paneMesh;
 var glass=panes.AddComponent<MeshRenderer>();glass.sharedMaterial=new Material(Resources.Load<Shader>("Windows"));glass.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 }
 cam.nearClipPlane=.035f;
 cars[0]=car;rigs[0]=groups;hinges[0]=hinge;paints[0]=M("shadow");
 yield return BuildFleet();
 BuildCluster();
 for(int i=0;i<FleetSize;i++){
  foreach(var part in rigs[i])if(part.Key.StartsWith("wheel")){
   int index=(part.Key.EndsWith("F")?0:2)+(part.Value.localPosition.x>0?1:0);
   wheels[i,index]=part.Value;
  }
  Refinish(i,paintIndex[i]);
 }
 SetHour(14);
 if(groups.TryGetValue("glimpse",out var glimpse)){
 dashGlass=glimpse.GetComponentInChildren<Renderer>();
 foreach(var rd in groups["cabin"].GetComponentsInChildren<Renderer>())
 if(rd.sharedMaterial==dash)dashFull=rd;
 dashGlass.enabled=false;
 }
 var lining=Shape(Vector3.zero,V(1.24f,.029f,2.29f),"leather");lining.transform.SetParent(car,false);lining.transform.localPosition=V(0,1.667f,-.963f);
 CoastStage("terrain");yield return null;Random.InitState(8);if(city){yield return Downtown();}else{Coast();
 var water=new Material(Resources.Load<Shader>("Swell"));
 water.SetTexture("_Ripple",Resources.Load<Texture2D>("pavementN"));
 gameObject.AddComponent<CoastMirror>().Initialize(cam,water,web);
 int seaGrid=web?128:400;float stride=1800f/seaGrid;Surface("Water",seaGrid,seaGrid,(i,j)=>V(310-900+j*stride,-1.02f,900-i*stride),water,.08f);
 var pieces=new List<GameObject>();
 void Piece(Vector3 p,Vector3 scale,string color,float angle){
 var part=Shape(p,scale,color,angle);if(web)pieces.Add(part);
 }
 CoastStage("road");yield return null;for(int i=0;i<780;i++){
 float arc=2*Mathf.PI/780,t=i*arc,a=t*Mathf.Rad2Deg;
 Vector3 p=V(310,0,0),u=Quaternion.Euler(0,a,0)*Vector3.left;
 p+=u*Offset(t);
 
 foreach(float j in new[]{103,108,113})if(j!=108||i%3!=0){
 var start=Polar(t-arc*.5f,j,.029f);var end=Polar(t+arc*.5f,j,.029f);
 Piece((start+end)*.5f,V(.13f,.007f,(end-start).magnitude+.015f),j==108?"ffbf30":"f5f2dd",Quaternion.LookRotation(end-start).eulerAngles.y);
 }
 Piece(p+u*114.1f+Vector3.up*.34f,V(.12f,.76f,.105f),"808586",a);
 if(i%4==0){Piece(p+u*114.08f+Vector3.up*.819f,V(.07f,.227f,.075f),"b7b9b4",a);Piece(p+u*114.08f+Vector3.up*.912f,V(.083f,.067f,.085f),"e39e36",a);}
 // Ten road sections per streetlight, aligned with the repeating road light profile.
 if(i%10==5){
 Vector3 foot=p+u*114.45f;
 Piece(foot+Vector3.up*3.65f,V(.115f,7.65f,.115f),"808586",a);
 Piece(foot+Vector3.up*.48f,V(.23f,1.13f,.23f),"808586",a);
 Piece(foot-u*1.54f+Vector3.up*7.46f,V(3.16f,.095f,.095f),"808586",a);
 Piece(foot-u*3.18f+Vector3.up*7.41f,V(1.14f,.145f,.45f),"808586",a);
 Piece(foot-u*3.18f+Vector3.up*7.326f,V(.99f,.038f,.396f),"street",a);
 }
 if(web&&i%10==9)BatchRoad(pieces);
 }

 }
 foreach(var tr in car.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=8;
 if(web){
 // Only the outer shell and moving door need to cast detailed vehicle shadows.
 foreach(var part in groups)if(part.Key!="shell"&&part.Key!="door")
 foreach(var renderer in part.Value.GetComponentsInChildren<Renderer>(true))
 renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 var distances=new float[32];distances[13]=city?1600:680;distances[14]=city?235:144;distances[12]=95;distances[9]=76;distances[10]=city?150:112;
 foreach(var obj in gameObject.scene.GetRootGameObjects()){
 if(obj.name=="Granite")obj.layer=9;
 if(obj.name=="Shoreline"||obj.name=="Bluff"||obj.name=="Breakwater")
 obj.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 if(obj.name=="Coastal pine")obj.layer=10;
 }
 cam.layerCullDistances=distances;cam.layerCullSpherical=true;
 }
 if(!web){probe=new GameObject().AddComponent<ReflectionProbe>();probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;probe.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;probe.size=Vector3.one*600;probe.cullingMask=~(1<<8);probe.resolution=256;probe.transform.position=V(0,1.3f,0);
 probe.timeSlicingMode=UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
 capture=probe.RenderProbe();}
 ResetParking();
 var url=Application.absoluteURL;
 int testCar=url.Contains("tucson=1")||url.Contains("car=tucson")?1:
             url.Contains("gv80=1")||url.Contains("car=gv80")?2:
             url.Contains("e7=1")||url.Contains("car=e7")?3:0;
 if(url.Contains("test=paint")||url.Contains("test=close"))SelectCar(testCar);
 ready=true;cam.enabled=true;CoastStage("render");yield return null;yield return null;CoastStage("ready");
 if(web&&Application.absoluteURL.Contains("test=sea")){
 walker=V(-4.5f,0,0);look=-65;pitch=7;
 }
 if(web&&Application.absoluteURL.Contains("test=paint")){
 if(Application.absoluteURL.Contains("test=paint-open"))hinge.localRotation=Quaternion.Euler(0,48,0);
 walker=car.position+V(-3.45f,0,.25f);look=90;pitch=13;Refinish(activeCar,1);freeLook=false;
 if(url.Contains("frontview")){walker=car.position+V(-1.38f,0,5.12f);look=161;pitch=12;}
 if(url.Contains("hallview")){walker=V(395,48,-42);look=308;pitch=18;}
 if(url.Contains("deckview")){inGarage=true;walker=V(224,Deck,37);look=38;pitch=3;}
 if(url.Contains("eastb1")){walker=V(224,0,-69);look=0;pitch=5;}
 if(url.Contains("garageview")){walker=V(333,0,80);look=0;pitch=4;}
 if(url.Contains("westview")){walker=V(32,0,267);look=180;pitch=-7;}
 if(url.Contains("lotview")){walker=V(-72,44,6);look=63;pitch=17;}
 if(url.Contains("southview")){walker=V(-76,1,172);look=92;pitch=-10;}
 if(url.Contains("bridgeview")){walker=V(93,0,590);look=72;pitch=-5;}
 if(url.Contains("rearview")){walker=car.position+V(0,0,-5.9f);look=0;pitch=11;}
 if(url.Contains("eastfront")){walker=V(354,0,67);look=264;pitch=-13;}
 if(url.Contains("shopsview")){walker=V(-136,0,-60);look=0;pitch=-8;}
 if(url.Contains("martview")){walker=V(12,0,360);look=188;pitch=-9;}
 if(url.Contains("signalview")){walker=signalEye;look=signalLook;pitch=-6;}
 if(url.Contains("outletview")){walker=V(193,1,-1082);look=150;pitch=-11;}
 if(url.Contains("bioview")){walker=V(-1001,1,-2708);look=36;pitch=-6;}
 if(url.Contains("bowlview")){walker=V(-12,1,1211);look=41;pitch=-10;}
 if(url.Contains("gview")){walker=V(56,4,1364);look=62;pitch=-26;}
 if(url.Contains("poscoview")){walker=V(50,3,562);look=163;pitch=-25;}
 if(url.Contains("gateview")){walker=V(479,1,573);look=284;pitch=-8;}
 if(url.Contains("canalview")){walker=V(132,6,961);look=197;pitch=9;}
 if(url.Contains("parkview")){walker=V(173,116,1396);look=182;pitch=14;}
 }

 if(web&&Application.absoluteURL.Contains("test=close"))StartCoroutine(CloseCheck());
 if(web&&(url.Contains("test=drive")||url.Contains("test=enter")))StartCoroutine(RoadCheck(testCar,url.Contains("test=drive")));
 if(System.Environment.GetEnvironmentVariable("COAST_TEST")=="1"){
 long env=0,vehicle=0;foreach(var obj in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
 if(!obj.sharedMesh||!obj.gameObject.activeInHierarchy)continue;
 long count=(long)obj.sharedMesh.GetIndexCount(0)/3;
 if(obj.transform.IsChildOf(car))vehicle+=count;else env+=count;}
 Debug.Log("Mesh counts vehicle="+vehicle+" environment="+env);StartCoroutine(Test());}
 }
 bool auto;
 bool demoStop;
 Transform hinge;
 bool moving;
 float shade;
 // One palette drives native paint, WebGL swatches and body materials.
 readonly struct Finish {
  public readonly string hex,name,ko;
  public readonly bool matte,original,solid;
  public Finish(string rgb,string name,string ko,bool solid=false){
   hex=rgb;this.name=name;this.ko=ko;this.solid=solid;
   matte=name.EndsWith(" Matte");original=name=="Meshy Original";
  }
 }
 readonly Finish[][] palettes={
  new Finish[]{
   new("c2ac88","Baja Sand","바하 샌드"),
   new("f9f8f4","Creamy White Pearl","크리미 화이트 펄"),
   new("b8bec4","Quantum Silver Pearl","퀀텀 실버 펄"),
   new("53575d","Ecotronic Gray Pearl","에코트로닉 그레이 펄"),
   new("17191c","Abyss Black Pearl","어비스 블랙 펄"),
   new("776c62","Mudstone Gray Metallic","머드스톤 그레이 메탈릭"),
   new("777f70","Agave Green Metallic","아가베 그린 메탈릭"),
   new("e8e6df","Creamy White Matte","크리미 화이트 매트"),
   new("494c52","Ecotronic Gray Matte","에코트로닉 그레이 매트"),
   new("514f4b","Meshy Original","Meshy 원본")
  },
  new Finish[]{
   new("e6e5e9","Serenity White Pearl","세레니티 화이트 펄"),
   new("abadac","Shimmering Silver Metallic","쉬머링 실버 메탈릭"),
   new("8e867e","Goyo Copper Pearl","고요 카퍼 펄"),
   new("53534c","Driftwood Gray Metallic","드리프트우드 그레이 메탈릭"),
   new("464847","Ecotronic Gray Pearl","에코트로닉 그레이 펄"),
   new("18191a","Phantom Black Pearl","팬텀 블랙 펄"),
   new("562617","Red Rock Orange Matte","레드록 오렌지 매트"),
   new("4e4e46","Driftwood Gray Matte","드리프트우드 그레이 매트")
  },
  new Finish[]{
   new("f4f4f4","Uyuni White","우유니 화이트"),
   new("aeaa9e","Seychelles Beige","세이셸 베이지"),
   new("777777","Savile Silver","세빌 실버"),
   new("272c32","Makalu Gray","마칼루 그레이"),
   new("141414","Vik Black","비크 블랙"),
   new("2f3b48","Ceres Blue","세레스 블루"),
   new("0b3a4a","Tromso Green","트롬소 그린"),
   new("1d2823","Cardiff Green","카디프 그린"),
   new("5e676c","Bering Blue","베링 블루"),
   new("f2f2f2","Matterhorn White Matte","마테호른 화이트 매트"),
   new("2d323a","Makalu Gray Matte","마칼루 그레이 매트"),
   new("333f4e","Ceres Blue Matte","세레스 블루 매트"),
   new("283f3e","Brunswick Green Matte","브런즈윅 그린 매트")
  },
  new Finish[]{
   new("bbc1ad","Zhijing Green","지징 그린"),
   new("efdfef","Danmu Pink","덴무 핑크",true),
   new("989f86","Gilded Green","골드 그린"),
   new("1e1e1e","Pine Ink","송연 블랙"),
   new("d9dad4","Satin Silver","새틴 실버"),
   new("e8e8de","Golden Sand Beige","골드 베이지"),
   new("485967","Distant Mountain Blue","위안산 블루")
  }
 };
 void Refinish(int id,int index){
  if(index<0||index>=palettes[id].Length)return;
  paintIndex[id]=index;
  var finish=palettes[id][index];
  var tint=C(finish.hex);
  void Tint(Material m){
   m.SetColor("_Tint",tint);
   m.SetFloat("_Apply",finish.original?0:1);
   m.SetFloat("_Matte",finish.matte?1:0);
   if(id!=0)m.SetFloat("_Metallic",finish.solid?0:1);
  }
  Tint(paints[id]);
  if(id!=0)return;
  Tint(M("solid"));
  var trim=M("paint");trim.color=tint;
  trim.SetFloat("_Glossiness",finish.matte?.29f:.85f);
  trim.SetFloat("_Metallic",finish.matte?.14f:.32f);
 }
 // Compare in each parked car's own frame, including after a turn.
 float DoorDistance(int id){
  var q=cars[id].InverseTransformPoint(walker);
  float side=-q.x-halfWidth[id],door=q.z-(hinges[id].localPosition.z-.67f);
  if(side<0||side>1.56f||Mathf.Abs(door)>.93f)return float.PositiveInfinity;
  return side*side+door*door;
 }
 bool Near()=>mode==3&&DoorDistance(activeCar)<float.PositiveInfinity;
 void FocusDoor(){
  if(mode!=3||moving)return;
  int closest=activeCar;
  float best=float.PositiveInfinity;
  for(int id=0;id<FleetSize;id++){
   float d=DoorDistance(id);
   if(d<best){closest=id;best=d;}
  }
  if(closest!=activeCar)SelectCar(closest);
 }
 void SelectCar(int id){
  if(moving||mode!=3)return;
  activeCar=id;
  car=cars[id];groups=rigs[id];hinge=hinges[id];
  car.gameObject.SetActive(true);
  yaw=car.eulerAngles.y;v=turn=0;highBeam=false;
  rearOffset=-wheels[id,2].localPosition.z;
  wheelbase=wheels[id,0].localPosition.z+rearOffset;
  var steering=groups["steer"].localPosition;
  driverEye=steering+V(0,.363f,-.59f);
  doorStep=V(-halfWidth[id]-.73f,0,hinge.localPosition.z-1.564f);
  cluster.SetParent(car,false);
  // The E7 binnacle is below the top of the rim. Other readouts sit above it.
  bool compact=id==3;
  cluster.localScale=compact?V(.218f,.071f,1):V(.304f,.088f,1);
  cluster.localPosition=steering+(compact?V(0,.055f,.091f):V(0,.222f,.175f));
  lastDisplay=lightState=lastHUD=-1;
  // Only parked poses are static. Refresh their scaled footprint matrices on swaps and reset.
  int parked=0;
  for(int i=0;i<FleetSize;i++){
   if(i!=0)paints[i].SetFloat("_Active",i==id?1:0);
   if(i==id)continue;
   var scale=Matrix4x4.Scale(V(.95f/halfWidth[i],1,2.415f/halfLength[i]));
   string key=parked==0?"_Parked":parked==1?"_ParkedB":"_ParkedC";
   Shader.SetGlobalMatrix(key,scale*cars[i].worldToLocalMatrix);
   parked++;
  }
 }
 // Project both oriented body rectangles on each car's two axes.
 bool Separated(int a,int b){
  var local=cars[a].InverseTransformPoint(cars[b].position);
  var f=cars[a].InverseTransformDirection(cars[b].forward);
  float side=Mathf.Abs(f.x),along=Mathf.Abs(f.z);
  return Mathf.Abs(local.x)>halfWidth[a]+halfWidth[b]*along+halfLength[b]*side+.05f||
         Mathf.Abs(local.z)>halfLength[a]+halfLength[b]*along+halfWidth[b]*side+.05f;
 }
 bool Fits(){
  if(city){
   float pad=halfWidth[activeCar]+.08f;
   var extent=car.forward*(halfLength[activeCar]-pad+.12f);
   // Street masks only control decoration. Sample the swept body against buildings.
   if(!GarageClear(car.position,pad)||!GarageClear(car.position-extent,pad)||!GarageClear(car.position+extent,pad))return false;
  }
  for(int i=0;i<FleetSize;i++){
   if(i==activeCar||(cars[i].position-car.position).sqrMagnitude>36)continue;
   if(!Separated(activeCar,i)&&!Separated(i,activeCar))return false;
  }
  return true;
 }
 bool Safe(Vector3 p){if(city)return GarageClear(p,.18f);var dir=p-V(310,0,0);float r=dir.magnitude-Offset(Mathf.Atan2(dir.z,-dir.x));return r>101.85f&&r<113.72f;}
 void EnterExit(){
 FocusDoor();
 if(moving||Mathf.Abs(v)>.1f||(mode==3&&!Near()))return;
 if(!ClearStep(car.TransformPoint(doorStep)))return;
 StartCoroutine(Transfer(mode==3));
 }
 float Ease(float t,float a,float b){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));}
 Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t){
 float h=1-t;return a*h*h*h+3*h*h*t*b+3*h*t*t*c+d*t*t*t;}
 IEnumerator Transfer(bool enter){
 moving=true;v=0;
 if(web)foreach(var pair in groups)if(pair.Key.StartsWith("wheel"))pair.Value.gameObject.SetActive(true);
 var eye=driverEye;
 if(!enter&&mode!=2){
 for(float u=0;u<1;u+=Time.deltaTime*4){shade=Ease(u,0,1);yield return null;}
 mode=2;cam.transform.SetPositionAndRotation(car.TransformPoint(eye),car.rotation*Quaternion.Euler(nod,head+4,0));cam.fieldOfView=75;
 for(float u=0;u<1;u+=Time.deltaTime*4){shade=1-Ease(u,0,1);yield return null;}shade=0;}
 var outside=doorStep+Vector3.up*1.61f;
 var foot=car.TransformPoint(V(outside.x,0,outside.z));
 var origin=enter?car.InverseTransformPoint(cam.transform.position):outside;
 var start=enter?Quaternion.Inverse(car.rotation)*cam.transform.rotation:Quaternion.Euler(18,58,0);
 var end=enter?Quaternion.Euler(10,4,0):Quaternion.Inverse(car.rotation)*cam.transform.rotation;
 float prep=enter?Mathf.Max(.56f,(origin-outside).magnitude/1.85f):.52f;
 float duration=prep+3.18f;
 for(float elapsed=0;elapsed<duration;elapsed+=Mathf.Min(.05f,Time.deltaTime)){
 float t=(enter?elapsed:duration-elapsed)-prep;
 float align=Ease(t,-prep,.04f),u=Ease(t,.59f,2.32f);
 float open=Ease(t,-.05f,.77f)*(1-Ease(t,2.19f,2.94f));
 hinge.localRotation=Quaternion.Euler(0,open*68,0);
 var pos=Vector3.Lerp(origin,outside,align);
 if(t>.59f){
 pos=Curve(outside,outside+V(.37f,-.03f,.78f),eye+V(-.115f,-.245f,.337f),eye,u);
 pos.y-=.064f*Mathf.Sin(u*Mathf.PI);}
 var rot=Quaternion.Slerp(start,Quaternion.Euler(21,55,0),align);
 rot=Quaternion.Slerp(rot,Quaternion.Euler(25,68,-6),Ease(t,.58f,1.43f));
 rot=Quaternion.Slerp(rot,Quaternion.Euler(14,-61,2),Ease(t,1.44f,2.37f));
 rot=Quaternion.Slerp(rot,end,Ease(t,2.45f,3.18f));
 cam.fieldOfView=Mathf.Lerp(68,75,u);
 cam.transform.SetPositionAndRotation(car.TransformPoint(pos),car.rotation*rot);
 yield return null;
 }
 hinge.localRotation=Quaternion.identity;
 if(enter){mode=2;head=0;nod=10;}else{mode=3;walker=foot;steps=0;look=yaw+58;pitch=18;}
 moving=false;
 }
 bool InsideVehicle(int id,Vector3 p){
  var q=cars[id].InverseTransformPoint(p);
  return Mathf.Abs(q.x)<halfWidth[id]+.27f&&Mathf.Abs(q.z)<halfLength[id]+.24f;
 }
 bool ClearStep(Vector3 p){
  if(!Safe(p))return false;
  for(int i=0;i<FleetSize;i++)if(InsideVehicle(i,p))return false;
  return true;
 }
 Vector3 SlidePast(int id,Vector3 p){
  if(!InsideVehicle(id,p))return p;
  var vehicle=cars[id];
  var q=vehicle.InverseTransformPoint(p);
  var old=vehicle.InverseTransformPoint(walker);
  if(Mathf.Abs(old.x)>=halfWidth[id]+.27f)q.x=Mathf.Sign(old.x)*(halfWidth[id]+.28f);
  else q.z=Mathf.Sign(old.z)*(halfLength[id]+.25f);
  return vehicle.TransformPoint(q);
 }
 void Walk(Vector3 d){
  if(d.sqrMagnitude<1e-10f)return;
  var next=walker+d;
  for(int i=0;i<FleetSize;i++)next=SlidePast(i,next);
  if(!ClearStep(next))return;
  steps+=Vector3.Distance(next,walker)*6;
  if(city)UpdateDeck(walker,next);
  walker=next;
  FocusDoor();
 }
 void ResetParking(){
  inGarage=false;mode=3;v=turn=yaw=steps=0;highBeam=false;
  for(int id=0;id<FleetSize;id++){
   var spot=city?V(-10,0,-19.5f+(5+2*id)*2.65f):V(bay[id%2],0,id<2?0:-9);
   if(city)spot.y=Surface(spot);
   cars[id].SetPositionAndRotation(spot,city?Quaternion.Euler(0,90,0):Quaternion.identity);
   cars[id].gameObject.SetActive(true);
   hinges[id].localRotation=Quaternion.identity;
   rigs[id]["steer"].localRotation=Quaternion.identity;
   for(int j=0;j<4;j++){
    wheelSpin[id,j]=0;
    wheels[id,j].localRotation=Quaternion.identity;
    wheels[id,j].gameObject.SetActive(true);
   }
  }
  SelectCar(0);
  walker=city?V(-3.8f,0,.375f):V(-2.4f,0,7.3f);look=city?270:180;pitch=city?5:9;
 }
 IEnumerator Movie(){
 yield return new WaitForSeconds(1);
 Time.captureFramerate=24;walker=V(-1.81f,0,.12f);look=90;pitch=13;
 for(int frame=0;frame<220;frame++){
 if(frame==14||frame==120)EnterExit();
 ScreenCapture.CaptureScreenshot(Path.GetFullPath(Application.dataPath+"/../../../work/take9/"+frame.ToString("D4")+".png"));
 yield return null;
 }
 Time.captureFramerate=0;yield return new WaitForSeconds(.7f);Application.Quit();
 }
 IEnumerator Rolling(){
 yield return new WaitForSeconds(1);
 Time.captureFramerate=60;mode=0;angle=270;height=2;zoom=4.28f;v=3.2f;
 for(int frame=0;frame<240;frame++){
 v=3.2f+2.5f*Ease(frame,70,180);
 if(frame>125)angle=270+34*Ease(frame,125,239);
 ScreenCapture.CaptureScreenshot(Path.GetFullPath(Application.dataPath+"/../../../work/take10/"+frame.ToString("D4")+".png"));
 yield return null;
 }
 Time.captureFramerate=0;yield return new WaitForSeconds(.8f);Application.Quit();
 }
 IEnumerator Test(){
 if(System.Environment.GetEnvironmentVariable("ROLL_TEST")=="1"){yield return Rolling();yield break;}
 if(System.Environment.GetEnvironmentVariable("DOOR_MOVIE")=="1"){yield return Movie();yield break;}

 yield return new WaitForSeconds(1);Shot("Walk");yield return new WaitForSeconds(.6f);
 EnterExit();Debug.Assert(mode==3);
 ApproachForTest();
 look=90;pitch=12;yield return new WaitForSeconds(1);Shot("Door");
 yield return new WaitForSeconds(.6f);EnterExit();yield return new WaitForSeconds(1.42f);Shot("Open");Debug.Assert(moving&&Quaternion.Angle(hinge.localRotation,Quaternion.identity)>55);
 yield return new WaitForSeconds(.64f);Shot("Step");yield return new WaitUntil(()=>!moving);Debug.Assert(mode==2);auto=true;
 yield return new WaitForSeconds(1.5f);Shot("Driver");Debug.Assert(mode==2&&v>0);EnterExit();Debug.Assert(mode==2);
 yield return new WaitForSeconds(.7f);mode=0;yield return new WaitForSeconds(.9f);Shot("Orbit");Debug.Assert(mode==0);
 yield return new WaitForSeconds(.7f);angle=280;yield return new WaitForSeconds(.7f);Shot("Side");yield return new WaitForSeconds(.8f);
 auto=false;v=0;mode=2;yield return new WaitForSeconds(.4f);EnterExit();yield return new WaitForSeconds(1.18f);Shot("Exit");yield return new WaitUntil(()=>!moving);yield return new WaitForSeconds(.5f);Shot("Out");yield return new WaitForSeconds(.6f);Debug.Assert(mode==3&&Near());Debug.Log("Walk test finished "+car.position);Application.Quit();}
 void Shot(string n)=>ScreenCapture.CaptureScreenshot(Path.GetFullPath(Application.dataPath+"/../../../"+n+"10.png"));
 // Measure real Unity frames over the same stationary and walking views.
 IEnumerator CloseCheck(){
 walker=car.position+V(-3.45f,0,.25f);look=90;pitch=13;
 yield return new WaitForSecondsRealtime(3);
 string report="";
 for(int pass=0;pass<2;pass++){
 double start=Time.realtimeSinceStartupAsDouble;
 int first=Time.frameCount;
 while(Time.realtimeSinceStartupAsDouble-start<5){
 float t=(float)(Time.realtimeSinceStartupAsDouble-start);
 if(pass==1){
 float phase=2*Mathf.PI*t/5;
 walker=car.position+V(-3.45f+1.3f*Mathf.Pow(Mathf.Sin(phase),2),0,.25f+2.5f*Mathf.Sin(phase));
 look=90+Mathf.Atan2(walker.z-.25f,car.position.x-walker.x)*Mathf.Rad2Deg;
 }
 yield return null;
 }
 var fps=(Time.frameCount-first)/(Time.realtimeSinceStartupAsDouble-start);
 report+=(pass==0?"still ":" / moving ")+fps.ToString("F1");
 CoastStage("close "+report+" FPS "+Screen.width+"x"+Screen.height);
 }
 }
 void ApproachForTest(int id=0){
 if(city){
  var door=cars[id].TransformPoint(V(-1.325f,0,hinges[id].localPosition.z-.75f));
  var dz=V(0,0,door.z-walker.z)/100;
  for(int i=0;i<100;i++)Walk(dz);
  var dx=V(door.x-walker.x,0,0)/100;
  for(int i=0;i<100;i++)Walk(dx);
  return;
 }
 // Use the same two walking legs as a player starting at the parking entrance.
 var target=cars[id].TransformPoint(V(-1.82f,0,hinges[id].localPosition.z-.75f));
 var across=V(target.x-walker.x,0,0)/80;
 for(int i=0;i<80;i++)Walk(across);
 var forward=V(0,0,target.z-walker.z)/132;
 for(int i=0;i<132;i++)Walk(forward);
 }
 IEnumerator RoadCheck(int id,bool drive){
 yield return new WaitForSeconds(.7f);
 ApproachForTest(id);
 if(activeCar!=id||!Near()){CoastStage("approach-failed "+model[id]);yield break;}
 look=90;pitch=12;yield return new WaitForSeconds(.6f);
 EnterExit();yield return new WaitUntil(()=>!moving);
 if(mode!=2){CoastStage("entry-failed");yield break;}
 CoastStage("seated");
 if(!drive)yield break;
 if(city&&Application.absoluteURL.Contains("route=b1")){yield return GarageTest();yield break;}
 if(city&&Application.absoluteURL.Contains("route=central")){yield return CheckBoulevard();yield break;}
 if(city&&Application.absoluteURL.Contains("route=east")){
  yield return CheckEastExit();
  yield break;
 }
 if(city&&Application.absoluteURL.Contains("route=south")){
  bool bio=Application.absoluteURL.Contains("bio");
  var p=bio?V(-1080,0,-2710):V(150,0,-1096);
  yaw=90;var rot=Quaternion.Euler(0,yaw,0);FollowGrade(ref p,ref rot);car.SetPositionAndRotation(p,rot);
  auto=true;int count=Time.frameCount;yield return new WaitForSeconds(7);auto=false;
  CoastStage("drive "+mode+" "+Vector3.Distance(p,car.position)+" "+v+" "+(Time.frameCount-count));
  demoStop=true;yield return new WaitForSeconds(3);demoStop=false;CoastStage("stopped "+v);yield break;
 }
 var origin=car.position;auto=true;int first=Time.frameCount;
 yield return new WaitForSeconds(3);auto=false;
 float distance=Vector3.Distance(origin,car.position);
 CoastStage("drive "+mode+" "+distance+" "+v+" "+(Time.frameCount-first));
 demoStop=true;yield return new WaitForSeconds(2);demoStop=false;CoastStage("stopped "+v);
 }
 // Optional browser regression route. Follow the mapped eastern driveway
 // through the same tyre, steering and collision code as manual input.
 List<Vector3> route;
 int waypoint;
 float routeTurn;
 // Ten minute Central-ro endurance run using normal tyre physics.
 IEnumerator CheckBoulevard(){
  route=new List<Vector3>();
  for(int i=0;i<720;i++)route.Add(V(367-i*.009f,0,i-57));
  for(int j=0;j<30;j++){
   float a=j*Mathf.PI/30;
   route.Add(V(351.5f+9*Mathf.Cos(a),0,663+9*Mathf.Sin(a)));
  }
  for(int i=0;i<720;i++)route.Add(V(342.5f+i*.014f,0,663-i));
  for(int j=0;j<24;j++){
   float a=j*Mathf.PI/24;
   route.Add(V(360-7*Mathf.Cos(a),0,-57-7*Mathf.Sin(a)));
  }
  var startPos=route[100];var rot=Quaternion.identity;
  FollowGrade(ref startPos,ref rot);car.SetPositionAndRotation(startPos,rot);
  yaw=turn=v=0;waypoint=100;auto=true;
  var last=car.position;
  double start=Time.realtimeSinceStartupAsDouble,tick=start,prev=start;
  float metres=0,low=1000,high=0,maxMs=0;
  int frames=0,bucket=0,slow=0,fast=0;
  while(mode==2){
   var rear=car.position-car.forward*rearOffset;
   for(int i=0;i<12;i++){
    var diff=route[waypoint]-rear;
    if(diff.x*diff.x+diff.z*diff.z>21)break;
    waypoint=(waypoint+1)%route.Count;
   }
   var aim=car.InverseTransformDirection(route[waypoint]-rear);
   float angle=Mathf.Atan2(2*wheelbase*aim.x,aim.x*aim.x+aim.z*aim.z)*Mathf.Rad2Deg;
   routeTurn=Mathf.Clamp(angle*(1+.009f*v*v)/34,-1,1);
   yield return null;
   double now=Time.realtimeSinceStartupAsDouble;
   float ms=(float)((now-prev)*1000);prev=now;
   frames++;bucket++;maxMs=Mathf.Max(ms,maxMs);
   if(ms>33.34f)slow++;
   metres+=Vector3.Distance(last,car.position);last=car.position;
   if(now-tick>=1){
    float hz=(float)(bucket/(now-tick));
    low=Mathf.Min(low,hz);high=Mathf.Max(high,hz);if(hz>=119)fast++;
    tick=now;bucket=0;
   }
   if(now-start>=600||frames%300==0){
    string label=now-start>=600?"finished":"running";
    CoastStage($"endurance {label} {Screen.width}x{Screen.height} {now-start:F1}s {metres:F0}m avg {frames/(now-start):F1} FPS sec {low:F1}-{high:F1} 119+ {fast} slow {slow} max {maxMs:F1}ms");
   }
   if(now-start>=600)break;
  }
  auto=false;route=null;demoStop=true;yield return new WaitForSeconds(2);demoStop=false;
 }
 IEnumerator CheckEastExit(){
  float x=car.position.x;
  route=new List<Vector3>();
  for(int j=0;j<27;j++)route.Add(V(x,0,j));
  for(int j=0;j<19;j++){
   float a=Mathf.PI*j/36;
   route.Add(V(x+11-11*Mathf.Cos(a),0,26+11*Mathf.Sin(a)));
  }
  for(float j=x+12;j<55;j++)route.Add(V(j,0,37));
  for(int j=0;j<19;j++){
   float a=Mathf.PI*j/36;
   route.Add(V(55+8*Mathf.Sin(a),0,29+8*Mathf.Cos(a)));
  }
  for(int j=28;j>=-59;j--)route.Add(V(63,0,j));
  waypoint=0;int first=Time.frameCount;float start=Time.time;
  auto=true;
  while(mode==2&&Time.time-start<36&&car.position.z> -49){
   var rear=car.position-car.forward*rearOffset;
   while(waypoint<route.Count-1&&(route[waypoint]-rear).sqrMagnitude<24)waypoint++;
   var aim=car.InverseTransformDirection(route[waypoint]-rear);
   float angle=Mathf.Atan2(2*wheelbase*aim.x,aim.sqrMagnitude)*Mathf.Rad2Deg;
   routeTurn=Mathf.Clamp(angle*(1+.009f*v*v)/34,-1,1);
   yield return null;
  }
  auto=false;route=null;
  CoastStage((car.position.z< -48?"exit-ok ":"exit-failed ")+car.position+" "+(Time.frameCount-first)+" frames");
  demoStop=true;yield return new WaitForSeconds(1);demoStop=false;
 }
 bool highBeam;
 float darkness;
 int lastDisplay=-1,lightState=-1;
 Texture2D display;
 Color32[] pixels=new Color32[256*76];
 // A physical screen behind the wheel. Redraw only on a speed, gear or lamp change.
 void BuildCluster(){
 var panel=GameObject.CreatePrimitive(PrimitiveType.Quad);
 Destroy(panel.GetComponent<Collider>());panel.name="Instrument cluster";cluster=panel.transform;
 panel.transform.SetParent(car,false);
 panel.transform.localPosition=V(-.41f,1.196f,.476f);
 panel.transform.localScale=V(.315f,.0935f,1);
 panel.transform.localRotation=Quaternion.Euler(12,0,0);
 var rd=panel.GetComponent<MeshRenderer>();rd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 display=new Texture2D(256,76,TextureFormat.RGBA32,false);
 display.wrapMode=TextureWrapMode.Clamp;
 rd.sharedMaterial=M("instruments");rd.sharedMaterial.mainTexture=display;
 rd.sharedMaterial.SetColor("_EmissionColor",Color.white);
 }
 static readonly Dictionary<char,string> font=new(){
 ['0']="111101101101111",['1']="010110010010111",['2']="111001111100111",['3']="111001111001111",
 ['4']="101101111001001",['5']="111100111001111",['6']="111100111101111",['7']="111001010010010",
 ['8']="111101111101111",['9']="111101111001111",['D']="110101101101110",['R']="110101110101101",
 ['P']="111101111100100",['K']="101101110101101",['M']="101111111101101",['H']="101101111101101",
 ['/']="001001010100100"};
 void Cluster(bool brake){
 int speed=Mathf.RoundToInt(Mathf.Abs(v)*3.6f);
 bool reverse=v<-.05f,lit=darkness>.15f;
 int state=speed+(reverse?200:0)+(brake?400:0)+(lit?800:0)+(highBeam?1600:0)+(mode==3?3200:0);
 if(lastDisplay==state)return;
 lastDisplay=state;
 Color32 ink=C("ecfaff"),teal=C("58dfda"),red=C("ff5441"),blue=C("498fff");
 System.Array.Fill(pixels,(Color32)C("081424"));
 void Block(int x,int y,int w,int h,Color32 c){
 for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)pixels[j*256+i]=c;
 }
 void Write(string text,int x,int y,int s,Color32 c){
 foreach(char ch in text){
 string glyph=font[ch];
 for(int j=0;j<15;j++)if(glyph[j]=='1')Block(x+j%3*s,y+(4-j/3)*s,s,s,c);
 x+=s*4;
 }}
 if(mode!=3){
 string digits=speed.ToString();
 Write(digits,131-14*digits.Length,26,7,ink);
 Write("KM/H",113,10,2,teal);
 Write(reverse?"R":speed>0?"D":"P",33,30,5,reverse?red:ink);
 for(int i=0;i<40;i++)Block(10+i*6,67,5,4,i*3<speed?teal:(Color32)C("20374e"));
 if(lit){
 var beam=highBeam?blue:teal;
 Block(217,35,10,14,beam);
 for(int i=0;i<3;i++)Block(200,35+i*6,14,3,beam);
 }
 if(brake)Block(201,16,26,5,red);
 }
 display.SetPixels32(pixels);display.Apply(false);
 }
 float hour=-1;
 void SetHour(float h){
 if(Mathf.Abs(h-hour)<.001f)return;
 hour=h;
 float altitude=53*Mathf.Sin((h-6)*Mathf.PI/13);
 float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-9,10,altitude));
 float warm=day*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,28,altitude)));
 var sun=RenderSettings.sun;
 // Below the horizon the street pools and contact masks replace solar shadow maps.
 sun.shadows=web&&altitude<0?LightShadows.None:LightShadows.Soft;
 sun.transform.rotation=Quaternion.Euler(Mathf.Max(5,altitude),198+(h-14)*13,0);
 sun.color=Color.Lerp(C("7894d4"),Color.Lerp(Color.white,C("ffac69"),warm),day);
 sun.intensity=Mathf.Lerp(.21f,1.04f,day);
 var tint=Color.Lerp(C("303e64"),Color.Lerp(Color.white,C("ffb482"),warm),day);
 RenderSettings.ambientSkyColor=C("b0bfd3")*tint;
 RenderSettings.ambientEquatorColor=C("939ba4")*tint;
 RenderSettings.ambientGroundColor=C("66625e")*tint;
 RenderSettings.fogColor=C("c3d5df")*tint;
 Shader.SetGlobalVector("_CoastSun",-sun.transform.forward);
 Shader.SetGlobalColor("_CoastTint",tint);
 Shader.SetGlobalFloat("_Day",day);
 Shader.SetGlobalFloat("_Dusk",warm);
 darkness=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,15,altitude));
 Shader.SetGlobalFloat("_Darkness",darkness);
 M("street").SetColor("_EmissionColor",Color.Lerp(C("92968d"),C("fff1bd")*1.18f,darkness));
 M("cyan").SetColor("_EmissionColor",C("32a5c9")*(.04f+.76f*darkness));
 var mirror=GetComponent<CoastMirror>();if(mirror)mirror.Invalidate();
 }
 // Integrate the rear axle's arc. Split long frames so we cannot skip a curb or parked car.
 float MoveCar(float distance,float curvature){
  if(distance==0)return 0;
  int count=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(distance)/.55f));
  float step=distance/count,delta=step*curvature,travel=0;
  float chord=Mathf.Abs(delta)<.001f?step:step*Mathf.Sin(delta*.5f)/(delta*.5f);
  for(int n=0;n<count;n++){
   var before=car.position;
   var rear=before-Quaternion.Euler(0,yaw,0)*Vector3.forward*rearOffset;
   var prior=car.rotation;
   var forward=Quaternion.Euler(0,yaw+.5f*delta*Mathf.Rad2Deg,0)*Vector3.forward;
   float nextYaw=yaw+delta*Mathf.Rad2Deg;
   var rotation=Quaternion.Euler(0,nextYaw,0);
   var next=rear+forward*chord+rotation*Vector3.forward*rearOffset;
   if(!city){
    var center=V(310,0,0);
    var dir=next-center;
    float offset=Offset(Mathf.Atan2(dir.z,-dir.x));
    float radius=Mathf.Clamp(dir.magnitude,103.65f+offset,111.84f+offset);
    if(radius!=dir.magnitude){
     next=center+dir.normalized*radius;
     v*=Mathf.Exp(-Time.deltaTime*4/count);
    }
   }
   bool previousDeck=inGarage;
   if(city){UpdateDeck(before,next);FollowGrade(ref next,ref rotation);}
   car.SetPositionAndRotation(next,rotation);
   if(!Fits()){
    inGarage=previousDeck;car.SetPositionAndRotation(before,prior);
    v=0;break;
   }
   yaw=nextYaw;
   travel+=city?step:Vector3.Dot(next-before,forward);
  }
  return travel;
 }
 void Roll(float travel,float curvature){
  // The inner and outer wheels roll on different radii about one instantaneous centre.
  for(int i=0;i<4;i++){
   var wheel=wheels[activeCar,i];
   if(web&&wheel.gameObject.activeSelf==(mode==2))wheel.gameObject.SetActive(mode!=2);
   var hub=wheel.localPosition;
   float along=1-hub.x*curvature,side=i<2?wheelbase*curvature:0;
   float arc=travel*Mathf.Sqrt(along*along+side*side);
   double spin=(wheelSpin[activeCar,i]+arc*Mathf.Rad2Deg/hub.y)%360;
   wheelSpin[activeCar,i]=spin;
   wheel.localRotation=Quaternion.AngleAxis(Mathf.Atan2(side,along)*Mathf.Rad2Deg,Vector3.up)*
                       Quaternion.AngleAxis((float)spin,Vector3.right);
  }
 }
 void Update(){
 if(!ready)return;
 #if UNITY_WEBGL && !UNITY_EDITOR
 InspectOriginal();
 SetHour(CoastHour());
 float mx=CoastLook(0),my=CoastLook(1);
 #else
 if(Input.GetKeyDown(KeyCode.Tab))SetCapture(Cursor.lockState!=CursorLockMode.Locked);
 freeLook=Cursor.lockState==CursorLockMode.Locked;
 if(Input.GetKeyDown(KeyCode.T))SetHour(hour>=23?5:hour+1);
 float mx=freeLook?Input.GetAxisRaw("Mouse X")*3.4f*sensitivity:0;
 float my=freeLook?Input.GetAxisRaw("Mouse Y")*3.4f*sensitivity:0;
 #endif
 if(web)for(int i=0;i<FleetSize;i++){
  if(i>0){
   bool detailOn=i==activeCar||(cars[i].position-cam.transform.position).sqrMagnitude<64;
   var dash=rigs[i]["cabin"].gameObject;
   if(dash.activeSelf!=detailOn){dash.SetActive(detailOn);rigs[i]["steer"].gameObject.SetActive(detailOn);}
  }
  if(i==activeCar)continue;
  #if UNITY_WEBGL && !UNITY_EDITOR
  if(i==scanId&&loaded&&original&&original.gameObject.activeSelf)continue;
  #endif
  bool nearby=(cars[i].position-cam.transform.position).sqrMagnitude<6400;
  if(cars[i].gameObject.activeSelf!=nearby)cars[i].gameObject.SetActive(nearby);
 }
 if(dashFull){
 // Switch before the door opens. Hysteresis avoids oscillation at the boundary.
 bool detail=activeCar==0&&(moving||mode==2||hinge.localRotation.w<.9999f)||
 (mode==3&&(walker-cars[0].position).sqrMagnitude<(dashFull.enabled?4.84f:4f));
 if(dashFull.enabled!=detail){dashFull.enabled=detail;dashGlass.enabled=!detail;}
 }
 if(moving)return;
 float dt=Time.deltaTime;
 if(probe!=null&&(probe.transform.position-car.position).sqrMagnitude>225 && probe.IsFinishedRendering(capture)){
 probe.transform.position=car.position+Vector3.up*1.3f;capture=probe.RenderProbe();}
 if(Input.GetKeyDown(KeyCode.H)&&darkness>.15f)highBeam=!highBeam;
 if(darkness<=.15f)highBeam=false;
 bool braking=mode!=3&&(demoStop||Input.GetKey(KeyCode.Space)||(v>0&&(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow))));
 Cluster(braking);
 Shader.SetGlobalFloat("_ActiveTucson",activeCar==0?0:1);
 Shader.SetGlobalVector("_MapPose",V(car.position.x,yaw*Mathf.Deg2Rad,car.position.z));
 int switches=Mathf.RoundToInt(hour*4)*32+activeCar*8+(highBeam?4:0)+(braking?2:0)+(v<-.05f?1:0);
 if(lightState!=switches){
 lightState=switches;
 Shader.SetGlobalFloat("_HighBeam",highBeam?1:0);
 Shader.SetGlobalFloat("_Braking",braking?1:0);
 Shader.SetGlobalFloat("_Reverse",v<-.05f?1:0);
 bool santaBrake=activeCar==0&&braking;
 M("marker").SetColor("_EmissionColor",santaBrake?C("ff3731"):Color.Lerp(C("79050b"),C("e80d12"),darkness));
 M("lens").SetColor("_EmissionColor",Color.Lerp(C("450409"),C("9c1112"),darkness));
 for(int i=0;i<FleetSize;i++)paints[i].SetFloat("_Brake",i==activeCar&&braking?1:0);
 M("solid").SetFloat("_Brake",santaBrake?1:0);
 M("stop").SetColor("_EmissionColor",santaBrake?C("ff2424"):Color.black);
 }
 var radial=car.position-V(310,0,0);
 float sector=Mathf.Floor(Mathf.Atan2(radial.z,-radial.x)*78/tau);
 Shader.SetGlobalVector("_StreetPos",city?NearestLamp(car.position):Polar((sector+.5f)*tau/78,111.27f,7.326f));
 if(!web&&Input.GetKeyDown(KeyCode.Escape))Application.Quit();
 if(Input.GetKeyDown(KeyCode.E)){EnterExit();if(moving)return;}
 if(mode!=3&&Input.GetKeyDown(KeyCode.C))mode=(mode+1)%3;
 if(Input.GetKeyDown(KeyCode.R))ResetParking();
 if(mode==3||mode==2){
 if(mode==3){look=(look+mx)%360;pitch=Mathf.Clamp(pitch-my,-72,80);}
 else{head=Mathf.DeltaAngle(0,head+mx);nod=Mathf.Clamp(nod-my,-37,52);}
 if(Input.GetKeyDown(KeyCode.F)){head=0;nod=10;}
 }
 for(int i=0;i<9;i++)if(Input.GetKeyDown((KeyCode)(49+i)))Refinish(activeCar,i);
 int count=palettes[activeCar].Length;
 if(Input.GetKeyDown(KeyCode.Alpha0))Refinish(activeCar,count>=10?9:0);
 if(Input.GetKeyDown(KeyCode.LeftBracket))Refinish(activeCar,(paint+count-1)%count);
 if(Input.GetKeyDown(KeyCode.RightBracket))Refinish(activeCar,(paint+1)%count);
 float throttle=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)||auto?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
 float steer=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
 if(mode==3){
 Walk(Quaternion.Euler(0,look,0)*Vector3.ClampMagnitude(V(steer,0,throttle),1)*Mathf.Min(.16f,dt*(Input.GetKey(KeyCode.LeftShift)?4:1.85f)));
 throttle=steer=v=0;}
 if(auto&&route!=null)throttle=Mathf.Clamp01(6.6f-v);
 if(demoStop||Input.GetKey(KeyCode.Space))v=Mathf.MoveTowards(v,0,12*dt);
 else v=Mathf.Clamp(v+(throttle*(v*throttle<0?9:4.6f)-.004f*v*Mathf.Abs(v))*dt,-8,33);
 if(throttle==0)v=Mathf.MoveTowards(v,0,.7f*dt);
 if(auto)steer=route!=null?routeTurn:city?0:-.024f;turn=Mathf.MoveTowards(turn,steer,dt*(steer==0?4.4f:3.7f));
 float wheel=turn*34/(1+(city?.009f:.027f)*v*v);
 float curvature=Mathf.Tan(wheel*Mathf.Deg2Rad)/wheelbase;
 Roll(MoveCar(v*dt,curvature),curvature);
 M("464851").SetMatrix("_Vehicle",car.worldToLocalMatrix);
 var lightRay=car.InverseTransformDirection(RenderSettings.sun.transform.forward);
 M("464851").SetVector("_ShadowOffset",lightRay/Mathf.Max(.1f,-lightRay.y));
 groups["steer"].localRotation=Quaternion.AngleAxis(-turn*105,V(0,-.42f,1).normalized);

 foreach(Transform t in car)if(t.gameObject.activeSelf==(mode==2)&&t.name=="badge")t.gameObject.SetActive(mode!=2);
 if(mode==0){
 angle=(angle+mx)%360;height=Mathf.Clamp(height-my,-4,82);
 zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.38f,3.1f,11);}
 if(mode==1){
 chaseYaw=Mathf.DeltaAngle(0,chaseYaw+mx);
 chasePitch=Mathf.Clamp(chasePitch-my,-10,55);
 if(Input.GetKeyDown(KeyCode.F))chaseYaw=chasePitch=0;
 }
 if(city)cam.nearClipPlane=walker.y>50&&mode==3?3f:mode==3&&!moving?.16f:.035f;
 cam.fieldOfView=mode==2?75:mode==1?53:mode==3?68:42;
 if(mode==3){
 if(city&&walker.y<12)walker.y=Surface(walker,.35f);
 cam.transform.position=walker+Vector3.up*(1.61f+.016f*Mathf.Sin(steps));
 cam.transform.rotation=Quaternion.Euler(pitch,look,0);}
 else if(mode==2){cam.transform.position=car.TransformPoint(driverEye);cam.transform.rotation=car.rotation*Quaternion.Euler(nod,head+4,0);}
 else{cam.transform.position=car.TransformPoint(mode==1?V(0,.89f,0)+Quaternion.Euler(chasePitch,chaseYaw,0)*V(0,2.39f,-7.6f):Vector3.up*.9f+Quaternion.Euler(-height,angle,0)*Vector3.forward*zoom);cam.transform.LookAt(car.TransformPoint(mode==1?V(0,.83f,3):V(0,.89f,0)));}
 }
 float nextMap;
 int lastHUD=-1,sentPalette=-1;
 public void ActionFromWeb(int action){
 if(!ready||moving)return;
 if(action>=0&&action<10)Refinish(activeCar,action);
 if(action>=100)Refinish(activeCar,action-100);
 if(action>=10&&action<=12&&mode!=3)mode=action-10;
 if(action==13)EnterExit();
 }
 void LateUpdate(){
 if(city&&ready)GarageCamera();
 if(!web||!ready)return;
 #if UNITY_WEBGL && !UNITY_EDITOR
 SyncScan();
 #endif
 if(city&&!moving&&mode!=3&&Time.unscaledTime>=nextMap){
  nextMap=Time.unscaledTime+.1f;
  CoastStage("hud pos "+Mathf.RoundToInt(car.position.x*10)+" "+Mathf.RoundToInt(car.position.z*10)+" "+Mathf.RoundToInt(yaw));
 }
 bool near=Near(),lot=city&&mode==3&&Lot(walker);
 int speed=Mathf.RoundToInt(v*3.6f);
 int state=moving?-2:paint+32*mode+(near?128:0)+(lot?256:0)+512*activeCar+2048*(speed+100);
 if(lastHUD==state)return;
 lastHUD=state;
 if(sentPalette!=activeCar){
  sentPalette=activeCar;
  var data=new System.Text.StringBuilder("hud palette ");
  data.Append(model[activeCar]).Append('|').Append(koreanModel[activeCar]);
  foreach(var option in palettes[activeCar])data.Append('|').Append(option.hex).Append(' ').Append(option.ko);
  CoastStage(data.ToString());
 }
 CoastStage(moving?"hud hide":"hud "+paint+" "+mode+" "+(near?1:0)+" "+speed+" "+activeCar+" "+(lot?1:0));
 }
 void OnGUI(){if(!ready||web&&!moving)return;
 if(moving){if(shade>0)GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(0,0,0,shade),0,0);return;}
 GUI.matrix=Matrix4x4.Scale(V(Screen.width/1280f,Screen.height/720f,1));
 if(!web&&!freeLook){
 GUI.Box(new Rect(448,16,384,72),"Sensitivity   "+sensitivity.ToString("F2")+"x   /   Tab to resume");
 float next=GUI.HorizontalSlider(new Rect(466,56,346,24),sensitivity,.25f,3f);
 if(next!=sensitivity){sensitivity=next;PlayerPrefs.SetFloat("lookSensitivity",next);}
 }
 var st=new GUIStyle(GUI.skin.label){fontSize=19,fontStyle=FontStyle.Bold};
 GUI.Box(new Rect(18,17,340,71),"");GUI.Label(new Rect(34,24,320,30),model[activeCar]+"   /   "+new[]{"ORBIT","CHASE","DRIVER","WALK"}[mode],st);
 var palette=palettes[activeCar];
 GUI.Label(new Rect(34,55,320,26),(paint<10?((paint+1)%10).ToString():"[ ]")+"   "+palette[paint].name);
 for(int i=0;i<palette.Length;i++){GUI.DrawTexture(new Rect(20+i*38,94,32,25),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,C(palette[i].hex),0,4);GUI.backgroundColor=new Color(1,1,1,.15f);if(GUI.Button(new Rect(18+i*38,91,36,31),i==paint?"•":""))Refinish(activeCar,i);}GUI.backgroundColor=Color.white;
 if(mode!=3)for(int i=0;i<3;i++)if(GUI.Button(new Rect(940+i*106,23,102,34),new[]{"Orbit","Chase","Driver"}[i]))mode=i;
 GUI.Box(new Rect(18,659,1244,44),"");
 if(mode==3){
 GUI.Label(new Rect(34,668,1180,28),"W A S D    Walk       SHIFT    Run       Mouse    Look / Tab    Cursor       E    Enter at driver door       [  ]    Paint       R    Reset       F    Center",st);
 if(Near()&&GUI.Button(new Rect(528,558,224,44),"E    /    Enter "+model[activeCar]))EnterExit();
 }else{
 GUI.Label(new Rect(32,668,1060,27),"W / S   Drive & reverse      A / D   Steer      SPACE   Brake      C   Camera      Mouse   Look      Scroll   Zoom      F   Center      E   Exit when stopped      R   Reset");
 GUI.Label(new Rect(1090,666,168,33),(v<0?"R":v==0?"P":"D")+"     "+Mathf.RoundToInt(Mathf.Abs(v)*3.6f)+" km/h",st);}
 if(mode==2&&Mathf.Abs(head)<35&&nod<42&&nod>-18){var p=cam.WorldToScreenPoint(cluster.position);GUI.Label(new Rect(p.x*1280/Screen.width-24,708-p.y*720/Screen.height,90,30),Mathf.RoundToInt(Mathf.Abs(v)*3.6f)+" km/h");}
 }
}
