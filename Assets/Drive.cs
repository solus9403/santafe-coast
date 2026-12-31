using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Collections;
public partial class Drive:MonoBehaviour{
 public Shader shader,sky;
 Renderer dashFull,dashGlass;
 Camera cam;Transform car;Dictionary<string,Transform> groups=new();Dictionary<string,Material> mats=new();
 string[] hex="c2ac88 f9f8f4 b8bec4 53575d 17191c 776c62 777f70 e8e6df 494c52 514f4b".Split(' ');
 string[] names="Baja Sand|Creamy White Pearl|Quantum Silver Pearl|Ecotronic Gray Pearl|Abyss Black Pearl|Mudstone Gray Metallic|Agave Green Metallic|Creamy White Matte|Ecotronic Gray Matte|Meshy Original".Split('|');
 double[] spin=new double[4];Vector3 walker= new Vector3(-3.25f,0,3.42f);float look=141,pitch=9,head=0,nod=10,steps;
 int paint=6,mode=3;float v,yaw,turn,angle=138,height=12,zoom=6.6f;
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
 BuildTucson();
 BuildCluster();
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
 var distances=new float[32];distances[13]=255;distances[14]=144;distances[12]=95;distances[9]=76;distances[10]=city?80:112;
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
 if(Application.absoluteURL.Contains("tucson=1"))SelectCar(true,false);
 ready=true;cam.enabled=true;CoastStage("render");yield return null;yield return null;CoastStage("ready");
 if(web&&Application.absoluteURL.Contains("test=sea")){
 walker=V(-4.5f,0,0);look=-65;pitch=7;
 }
 if(web&&Application.absoluteURL.Contains("test=paint")){
 if(Application.absoluteURL.Contains("test=paint-open"))hinge.localRotation=Quaternion.Euler(0,48,0);
 walker=car.position+V(-3.65f,0,.25f);look=90;pitch=13;paint=1;freeLook=false;
 }

 if(web&&Application.absoluteURL.Contains("test=close"))StartCoroutine(CloseCheck());
 if(web&&Application.absoluteURL.Contains("test=drive"))StartCoroutine(RoadCheck());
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
 bool Near(){var q=car.InverseTransformPoint(walker);return q.x< -1&&q.x> -2.45f&&q.z> -1.08f&&q.z<1.04f;}
 bool Safe(Vector3 p){if(city)return Driveable(p,.18f);var dir=p-V(310,0,0);float r=dir.magnitude-Offset(Mathf.Atan2(dir.z,-dir.x));return r>101.85f&&r<113.72f;}
 void EnterExit(){
 if(moving||Mathf.Abs(v)>.1f||(mode==3&&!Near()))return;
 StartCoroutine(Transfer(mode==3));
 }
 float Ease(float t,float a,float b){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));}
 Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t){
 float h=1-t;return a*h*h*h+3*h*h*t*b+3*h*t*t*c+d*t*t*t;}
 IEnumerator Transfer(bool enter){
 moving=true;v=0;
 if(web)foreach(var pair in groups)if(pair.Key.StartsWith("wheel"))pair.Value.gameObject.SetActive(true);
 var eye=V(-.41f,1.415f,-.292f);
 if(!enter&&mode!=2){
 for(float u=0;u<1;u+=Time.deltaTime*4){shade=Ease(u,0,1);yield return null;}
 mode=2;cam.transform.SetPositionAndRotation(car.TransformPoint(eye),car.rotation*Quaternion.Euler(nod,head+4,0));cam.fieldOfView=75;
 for(float u=0;u<1;u+=Time.deltaTime*4){shade=1-Ease(u,0,1);yield return null;}shade=0;}
 var outside=V(-1.68f,1.61f,-.69f);
 var foot=car.TransformPoint(V(outside.x,0,outside.z));
 if(!enter&&!Safe(foot)){moving=false;yield break;}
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
 pos=Curve(outside,V(-1.31f,1.58f,.09f),V(-.525f,1.17f,.045f),eye,u);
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
 void Walk(Vector3 d){
 var obstacle=Other.InverseTransformPoint(walker+d);
 if(Mathf.Abs(obstacle.x)<1.22f&&Mathf.Abs(obstacle.z)<2.63f)return;
 var q=car.InverseTransformPoint(walker+d);
 if(Mathf.Abs(q.x)<1.22f&&q.z>-2.77f&&q.z<2.51f){
 var old=car.InverseTransformPoint(walker);
 if(Mathf.Abs(old.x)>=1.22f)q.x=Mathf.Sign(old.x)*1.22f;else q.z=old.z<0?-2.77f:2.51f;}
 var next=car.TransformPoint(q);if(Safe(next)){steps+=Vector3.Distance(next,walker)*6;walker=next;}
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
 for(int i=0;i<60;i++)Walk(V(0,0,-.055f));
 for(int i=0;i<26;i++)Walk(V(.055f,0,0));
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
 walker=car.position+V(-3.65f,0,.25f);look=90;pitch=13;
 yield return new WaitForSecondsRealtime(3);
 string report="";
 for(int pass=0;pass<2;pass++){
 double start=Time.realtimeSinceStartupAsDouble;
 int first=Time.frameCount;
 while(Time.realtimeSinceStartupAsDouble-start<5){
 float t=(float)(Time.realtimeSinceStartupAsDouble-start);
 if(pass==1){
 float phase=2*Mathf.PI*t/5;
 walker=car.position+V(-3.65f+1.3f*Mathf.Pow(Mathf.Sin(phase),2),0,.25f+2.5f*Mathf.Sin(phase));
 look=90+Mathf.Atan2(walker.z-.25f,car.position.x-walker.x)*Mathf.Rad2Deg;
 }
 yield return null;
 }
 var fps=(Time.frameCount-first)/(Time.realtimeSinceStartupAsDouble-start);
 report+=(pass==0?"still ":" / moving ")+fps.ToString("F1");
 CoastStage("close "+report+" FPS "+Screen.width+"x"+Screen.height);
 }
 }
 IEnumerator RoadCheck(){
 walker=car.TransformPoint(V(-3.25f,0,3.42f));
 yield return new WaitForSeconds(.7f);
 for(int i=0;i<60;i++)Walk(V(0,0,-.055f));
 for(int i=0;i<26;i++)Walk(V(.055f,0,0));
 look=90;pitch=12;yield return new WaitForSeconds(.6f);
 EnterExit();yield return new WaitUntil(()=>!moving);
 if(mode!=2){CoastStage("entry-failed");yield break;}
 CoastStage("seated");var origin=car.position;auto=true;int first=Time.frameCount;
 yield return new WaitForSeconds(3);auto=false;
 float distance=Vector3.Distance(origin,car.position);
 CoastStage("drive "+mode+" "+distance+" "+v+" "+(Time.frameCount-first));
 demoStop=true;yield return new WaitForSeconds(2);demoStop=false;CoastStage("stopped "+v);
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
 void Update(){
 if(!ready)return;
 #if UNITY_WEBGL && !UNITY_EDITOR
 SetHour(CoastHour());
 float mx=CoastLook(0),my=CoastLook(1);
 #else
 if(Input.GetKeyDown(KeyCode.Tab))SetCapture(Cursor.lockState!=CursorLockMode.Locked);
 freeLook=Cursor.lockState==CursorLockMode.Locked;
 if(Input.GetKeyDown(KeyCode.T))SetHour(hour>=23?5:hour+1);
 float mx=freeLook?Input.GetAxisRaw("Mouse X")*3.4f*sensitivity:0;
 float my=freeLook?Input.GetAxisRaw("Mouse Y")*3.4f*sensitivity:0;
 #endif
 if(web){
  bool nearby=(Other.position-cam.transform.position).sqrMagnitude<6400;
  if(Other.gameObject.activeSelf!=nearby)Other.gameObject.SetActive(nearby);
 }
 if(mode==3&&!moving){
 var otherDoor=Other.InverseTransformPoint(walker);
 if(otherDoor.x< -1&&otherDoor.x> -2.45f&&Mathf.Abs(otherDoor.z)<1.06f)SelectCar(!isTucson,false);
 if(Lot(walker)){
 if(Input.GetKeyDown(KeyCode.Z))SelectCar(false,true);
 if(Input.GetKeyDown(KeyCode.X))SelectCar(true,true);
 }}
 if(dashFull){
 // Switch before the door opens. Hysteresis avoids oscillation at the boundary.
 bool detail=!isTucson&&(moving||mode==2||hinge.localRotation.w<.9999f)||
 (mode==3&&(walker-santa.position).sqrMagnitude<(dashFull.enabled?4.84f:4f));
 if(dashFull.enabled!=detail){dashFull.enabled=detail;dashGlass.enabled=!detail;}
 }
 if(moving)return;
 float dt=Time.deltaTime;
 if(probe!=null&&(probe.transform.position-car.position).sqrMagnitude>225 && probe.IsFinishedRendering(capture)){
 probe.transform.position=car.position+Vector3.up*1.3f;capture=probe.RenderProbe();}
 if(Input.GetKeyDown(KeyCode.H)&&darkness>.15f)highBeam=!highBeam;
 if(darkness<=.15f)highBeam=false;
 bool braking=demoStop||Input.GetKey(KeyCode.Space)||(v>0&&(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)));
 Cluster(braking);
 Shader.SetGlobalFloat("_ActiveTucson",isTucson?1:0);
 Shader.SetGlobalVector("_MapPose",V(car.position.x,yaw*Mathf.Deg2Rad,car.position.z));
 int switches=Mathf.RoundToInt(hour*4)*16+(isTucson?8:0)+(highBeam?4:0)+(braking?2:0)+(v<-.05f?1:0);
 if(lightState!=switches){
 lightState=switches;
 Shader.SetGlobalFloat("_HighBeam",highBeam?1:0);
 Shader.SetGlobalFloat("_Braking",braking?1:0);
 Shader.SetGlobalFloat("_Reverse",v<-.05f?1:0);
 M("drl").SetColor("_EmissionColor",C("c8edff")*(.38f+.68f*darkness));
 M("projector").SetColor("_EmissionColor",C("e6f8ff")*(.06f+darkness*(isTucson&&highBeam?1.4f:.96f)));
 M("tail").SetColor("_EmissionColor",isTucson&&braking?C("ff3f24"):C("f20b10")*(.38f+.59f*darkness));
 M("reverse").SetColor("_EmissionColor",isTucson&&v<-.05f?Color.white:C("41454b"));
 M("media").SetColor("_EmissionColor",Color.white);
 M("marker").SetColor("_EmissionColor",!isTucson&&braking?C("ff3731"):Color.Lerp(C("79050b"),C("e80d12"),darkness));
 M("lens").SetColor("_EmissionColor",Color.Lerp(C("450409"),C("9c1112"),darkness));
 M("shadow").SetFloat("_Brake",!isTucson&&braking?1:0);M("solid").SetFloat("_Brake",!isTucson&&braking?1:0);
 M("tcstop").SetColor("_EmissionColor",isTucson&&braking?C("ff2822"):Color.black);
 M("stop").SetColor("_EmissionColor",!isTucson&&braking?C("ff2424"):Color.black);
 }
 var radial=car.position-V(310,0,0);
 float sector=Mathf.Floor(Mathf.Atan2(radial.z,-radial.x)*78/tau);
 Shader.SetGlobalVector("_StreetPos",city?NearestLamp(car.position):Polar((sector+.5f)*tau/78,111.27f,7.326f));
 if(!web&&Input.GetKeyDown(KeyCode.Escape))Application.Quit();
 if(Input.GetKeyDown(KeyCode.E)){EnterExit();if(moving)return;}
 if(mode!=3&&Input.GetKeyDown(KeyCode.C))mode=(mode+1)%3;
 if(Input.GetKeyDown(KeyCode.R)){Other.gameObject.SetActive(true);santa.position=Vector3.zero;santa.rotation=Quaternion.identity;tucson.position=V(BayX,0,0);tucson.rotation=Quaternion.identity;v=yaw=turn=0;System.Array.Clear(spin,0,4);mode=3;walker=V(-2.4f,0,7.3f);look=180;pitch=9;}
 if(mode==3||mode==2){
 if(mode==3){look=(look+mx)%360;pitch=Mathf.Clamp(pitch-my,-72,80);}
 else{head=Mathf.DeltaAngle(0,head+mx);nod=Mathf.Clamp(nod-my,-37,52);}
 if(Input.GetKeyDown(KeyCode.F)){head=0;nod=10;}
 }
 for(int i=0;i<9;i++)if(Input.GetKeyDown((KeyCode)(49+i)))paint=i;
 if(Input.GetKeyDown(KeyCode.Alpha0))paint=isTucson?0:9;
 if(isTucson){
 M("tc").color=paint==0?C("ad583c"):C(hex[paint]);M("tc").SetFloat("_Glossiness",paint==7||paint==8?.33f:.78f);
 }else{
 M("shadow").SetColor("_Tint",C(hex[paint]));M("shadow").SetFloat("_Apply",paint==9?0:1);M("shadow").SetFloat("_Matte",paint==7||paint==8?1:0);
 M("solid").SetColor("_Tint",C(hex[paint]));M("solid").SetFloat("_Apply",paint==9?0:1);M("solid").SetFloat("_Matte",paint==7||paint==8?1:0);
 M("paint").color=C(hex[paint]);M("paint").SetFloat("_Glossiness",paint>6?.29f:.85f);M("paint").SetFloat("_Metallic",paint>6?.14f:.32f);
 }
 float throttle=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)||auto?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
 float steer=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
 if(mode==3){
 Walk(Quaternion.Euler(0,look,0)*Vector3.ClampMagnitude(V(steer,0,throttle),1)*Mathf.Min(.16f,dt*(Input.GetKey(KeyCode.LeftShift)?4:1.85f)));
 throttle=steer=v=0;}
 if(demoStop||Input.GetKey(KeyCode.Space))v=Mathf.MoveTowards(v,0,12*dt);
 else v=Mathf.Clamp(v+(throttle*(v*throttle<0?9:4.6f)-.004f*v*Mathf.Abs(v))*dt,-8,33);
 if(throttle==0)v=Mathf.MoveTowards(v,0,.7f*dt);
 if(auto)steer=city?0:-.024f;turn=Mathf.MoveTowards(turn,steer,dt*(steer==0?4.4f:3.7f));
 float wheel=turn*34/(1+(city?.009f:.027f)*v*v);
 float tangent=Mathf.Tan(wheel*Mathf.Deg2Rad),curve=tangent/(2*axle);
 Vector3 before=car.position;
 Vector3 rear=car.position-car.forward*axle;
 float dy=v*curve*dt*Mathf.Rad2Deg;
 rear+=Quaternion.Euler(0,yaw+dy*.5f,0)*Vector3.forward*v*dt;
 yaw+=dy; car.rotation=Quaternion.Euler(0,yaw,0);car.position=rear+car.forward*axle;
 Vector3 center=V(310,0,0),dir=car.position-center;float offset=Offset(Mathf.Atan2(dir.z,-dir.x));
 if(city){if(!Fits()){car.position=before;yaw-=dy;car.rotation=Quaternion.Euler(0,yaw,0);v=0;}}else if(dir.magnitude<(103.65f+offset)||dir.magnitude>(111.84f+offset)){car.position=center+dir.normalized*Mathf.Clamp(dir.magnitude,(103.65f+offset),(111.84f+offset));v*=Mathf.Exp(-dt*4);}
 float travel=Vector3.Dot(car.position-before,Quaternion.Euler(0,yaw-dy*.5f,0)*Vector3.forward);
 foreach(var p in groups)if(p.Key.StartsWith("wheel")){
 if(web&&p.Value.gameObject.activeSelf==(mode==2))p.Value.gameObject.SetActive(mode!=2);
 bool front=p.Key.EndsWith("F");float x=p.Value.localPosition.x;
 int wi=(front?0:2)+(x>0?1:0);
 float along=1-x*curve,side=front?tangent:0;
 spin[wi]=(spin[wi]+travel*Mathf.Sqrt(along*along+side*side)*Mathf.Rad2Deg/(isTucson?.367f:.38f))%360;
 p.Value.localRotation=Quaternion.AngleAxis(Mathf.Atan2(side,along)*Mathf.Rad2Deg,Vector3.up)*Quaternion.AngleAxis((float)spin[wi],Vector3.right);}
 Shader.SetGlobalMatrix("_Parked",Other.worldToLocalMatrix);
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
 cam.fieldOfView=mode==2?75:mode==1?53:mode==3?68:42;
 if(mode==3){
 cam.transform.position=walker+Vector3.up*(1.61f+.016f*Mathf.Sin(steps));
 cam.transform.rotation=Quaternion.Euler(pitch,look,0);}
 else if(mode==2){cam.transform.position=car.TransformPoint(V(-.41f,1.415f,-.292f));cam.transform.rotation=car.rotation*Quaternion.Euler(nod,head+4,0);}
 else{cam.transform.position=car.TransformPoint(mode==1?V(0,.89f,0)+Quaternion.Euler(chasePitch,chaseYaw,0)*V(0,2.39f,-7.6f):Vector3.up*.9f+Quaternion.Euler(-height,angle,0)*Vector3.forward*zoom);cam.transform.LookAt(car.TransformPoint(mode==1?V(0,.83f,3):V(0,.89f,0)));}
 }
 int lastHUD=-1;
 public void ActionFromWeb(int action){
 if(!ready||moving)return;
 if(action>=0&&action<10)paint=action;
 if(action>=10&&action<=12&&mode!=3)mode=action-10;
 if(action==13)EnterExit();
 if((action==14||action==15)&&Lot(walker))SelectCar(action==15,true);
 }
 void LateUpdate(){
 if(!web||!ready)return;
 int state=moving?-2:paint+10*mode+(mode==3&&Near()?100:0)+1000*Mathf.RoundToInt(v*3.6f)+(Lot(walker)?200:0)+(isTucson?400:0);
 if(lastHUD==state)return;
 lastHUD=state;
 CoastStage(moving?"hud hide":"hud "+paint+" "+mode+" "+(Near()?1:0)+" "+Mathf.RoundToInt(v*3.6f)+" "+(isTucson?1:0)+" "+(Lot(walker)?1:0));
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
 GUI.Box(new Rect(18,17,340,71),"");GUI.Label(new Rect(34,24,320,30),"MX5   /   10   /   "+new[]{"ORBIT","CHASE","DRIVER","WALK"}[mode],st);
 GUI.Label(new Rect(34,55,320,26),((paint+1)%10)+"   "+names[paint]);
 for(int i=0;i<10;i++){GUI.DrawTexture(new Rect(20+i*38,94,32,25),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,C(hex[i]),0,4);GUI.backgroundColor=new Color(1,1,1,.15f);if(GUI.Button(new Rect(18+i*38,91,36,31),i==paint?"•":""))paint=i;}GUI.backgroundColor=Color.white;
 if(mode!=3)for(int i=0;i<3;i++)if(GUI.Button(new Rect(940+i*106,23,102,34),new[]{"Orbit","Chase","Driver"}[i]))mode=i;
 GUI.Box(new Rect(18,659,1244,44),"");
 if(mode==3){
 GUI.Label(new Rect(34,668,1180,28),"W A S D    Walk       SHIFT    Run       Mouse    Look / Tab    Cursor       E    Enter at driver door       1–9 / 0    Paint       R    Reset       F    Center",st);
 if(Near()&&GUI.Button(new Rect(528,558,224,44),"E    /    Enter Santa Fe"))EnterExit();
 }else{
 GUI.Label(new Rect(32,668,1060,27),"W / S   Drive & reverse      A / D   Steer      SPACE   Brake      C   Camera      Drag   Look      Scroll   Zoom      F   Center      E   Exit when stopped      R   Reset");
 GUI.Label(new Rect(1090,666,168,33),(v<0?"R":v==0?"P":"D")+"     "+Mathf.RoundToInt(Mathf.Abs(v)*3.6f)+" km/h",st);}
 if(mode==2&&Mathf.Abs(head)<35&&nod<42&&nod>-18){var p=cam.WorldToScreenPoint(car.TransformPoint(V(-.41f,1.19f,.48f)));GUI.Label(new Rect(p.x*1280/Screen.width-24,708-p.y*720/Screen.height,90,30),Mathf.RoundToInt(Mathf.Abs(v)*3.6f)+" km/h");}
 }
}
