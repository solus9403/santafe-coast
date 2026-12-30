using UnityEngine;
using UnityEngine.Rendering;

// Built-in render pipeline. Project with the matrix of the last captured frame.
public sealed class CoastMirror : MonoBehaviour {
 const float Level=-1.02f;
 Camera source,mirror;
 RenderTexture target;
 Material water;
 float next;
 Vector3 previousPosition;
 Quaternion previousRotation;
 bool captured,lightweight;
 public void Initialize(Camera view,Material surface,bool web){
  source=view;water=surface;lightweight=web;
  mirror=new GameObject("Sea reflection").AddComponent<Camera>();
  mirror.enabled=false;
  target=new RenderTexture(web?512:1024,web?288:576,16,RenderTextureFormat.ARGB32);
  target.name="Reflected shoreline";target.wrapMode=TextureWrapMode.Clamp;
  target.filterMode=FilterMode.Bilinear;
  target.Create();
  water.SetTexture("_Reflection",target);
 }
 public void Invalidate(){captured=false;}
 void LateUpdate(){
  if(!source||!source.enabled||!source.gameObject.activeInHierarchy)return;
  var eye=source.transform;
  // No nearby sea can be seen when the entire horizontal frustum faces
  // inland from road level. The central ridge hides the opposite shore.
  if(lightweight&&eye.position.y<2.5f){
   Vector3 inland=new Vector3(310-eye.position.x,0,-eye.position.z).normalized;
   float halfWidth=source.aspect*Mathf.Tan(source.fieldOfView*Mathf.Deg2Rad*.5f);
   float minInland=Vector3.Dot(eye.forward,inland)
    -halfWidth*Mathf.Abs(Vector3.Dot(eye.right,inland))
    -halfWidth/source.aspect*Mathf.Abs(Vector3.Dot(eye.up,inland));
   if(captured&&minInland>.18f)return;
  }
  float angle=Quaternion.Angle(eye.rotation,previousRotation);
  if(captured&&angle<9&&Time.unscaledTime<next)return;
  if(captured&&angle<.05f&&(eye.position-previousPosition).sqrMagnitude<.0001f
     &&Mathf.Abs(mirror.fieldOfView-source.fieldOfView)<.01f)return;
  mirror.CopyFrom(source);mirror.enabled=false;mirror.targetTexture=target;
  mirror.useOcclusionCulling=false;mirror.allowMSAA=false;mirror.allowHDR=false;
  mirror.depthTextureMode=DepthTextureMode.None;
  // The road occludes the vehicle from the sea. Skip its hidden interior and road paint.
  mirror.cullingMask=source.cullingMask&~(1<<11);
  if(lightweight)mirror.cullingMask&=~((1<<8)|(1<<12));
  var reflection=Matrix4x4.identity;reflection.m11=-1;reflection.m13=2*Level;
  var view=source.worldToCameraMatrix*reflection;
  mirror.transform.SetPositionAndRotation(reflection.MultiplyPoint3x4(eye.position),
   Quaternion.LookRotation(reflection.MultiplyVector(eye.forward),reflection.MultiplyVector(eye.up)));
  mirror.worldToCameraMatrix=view;
  var point=view.MultiplyPoint3x4(Vector3.up*(Level+.025f));
  var normal=view.MultiplyVector(Vector3.up).normalized;
  mirror.projectionMatrix=source.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(point,normal)));
  bool invert=GL.invertCulling;
  try{
   GL.invertCulling=!invert;
   mirror.Render();
  }finally{GL.invertCulling=invert;}
  water.SetMatrix("_MirrorVP",GL.GetGPUProjectionMatrix(mirror.projectionMatrix,true)*view);
  previousPosition=eye.position;previousRotation=eye.rotation;
  next=Time.unscaledTime+(Time.smoothDeltaTime>.03f?.16f:.09f);
  if(!captured)Debug.Log("Coast mirror "+target.width+" x "+target.height);
  captured=true;
 }
 void OnDestroy(){
  if(mirror)Destroy(mirror.gameObject);
  if(target){target.Release();Destroy(target);}
 }
}
