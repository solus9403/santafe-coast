using UnityEngine;
using System.Collections;
using System.Runtime.InteropServices;
public partial class Drive {
#if UNITY_WEBGL && !UNITY_EDITOR
 [DllImport("__Internal")] static extern void ScanOpen(string file);
 [DllImport("__Internal")] static extern int ScanSize();
 [DllImport("__Internal")] static extern void ScanCopy(byte[] target,int start,int size);
 [DllImport("__Internal")] static extern int ScanNext(int offset);
 Transform original;
 int scanId,requestId;
 bool streaming,loaded,manualOff;
 float waiting;
 readonly Transform[] scanWheels=new Transform[4];
 void SyncScan(){
  if(!loaded||!original||!original.gameObject.activeSelf)return;
  original.SetPositionAndRotation(cars[scanId].position,cars[scanId].rotation);
  for(int i=0;i<4;i++)scanWheels[i].localRotation=wheels[scanId,i].localRotation;
 }
 // Keep every face and its original positions. A face belongs to exactly one pivot.
 void PartitionScan(int id,Vector3[] v,Vector3[] normals,Vector2[] uv,int[] indices){
  var bins=new System.Collections.Generic.List<int>[5];
  float radius=id==1?.368f:id==2?.390f:.373f;
  float longRadius=id==1?.410f:id==2?.394f:.395f;
  float front=scanWheels[0].localPosition.z,rear=scanWheels[2].localPosition.z;
  for(int k=0;k<indices.Length;k+=3){
   var p=(v[indices[k]]+v[indices[k+1]]+v[indices[k+2]])/3;
   float dz=(p.z-(p.z>0?front:rear))/longRadius,dy=(p.y-radius)/radius;
   int part=Mathf.Abs(p.x)>.55f&&dz*dz+dy*dy<1.032f?(p.z>0?0:2)+(p.x>0?1:0):4;
   var dest=bins[part]??(bins[part]=new System.Collections.Generic.List<int>());
   dest.Add(indices[k]);dest.Add(indices[k+1]);dest.Add(indices[k+2]);
  }
  for(int j=0;j<5;j++){
   if(bins[j]==null)continue;
   var mesh=new Mesh{vertices=v,normals=normals,uv=uv};
   mesh.SetTriangles(bins[j],0);mesh.RecalculateTangents();mesh.UploadMeshData(true);
   var parent=j==4?original:scanWheels[j].GetChild(0);
   Attach(parent,"Scan",mesh,paints[id]);
  }
 }
 void InspectOriginal(){
  if(Input.GetKeyDown(KeyCode.G)){manualOff=!manualOff;waiting=0;}
  int id=0;
  if(!manualOff&&!moving&&mode==3&&hinge.localRotation.w>.9999f){
   float best=36;
   for(int j=1;j<4;j++){
    var delta=cars[j].position+Vector3.up*.9f-cam.transform.position;
    if(delta.sqrMagnitude<best && Vector3.Dot(delta.normalized,cam.transform.forward)>.77f){
     best=delta.sqrMagnitude;id=j;
    }
   }
  }
  if(!manualOff&&!moving&&(mode==0||mode==1))id=activeCar;
  if(id!=requestId){
   requestId=id;waiting=Time.unscaledTime+1.3f;
  }
  if(original&&loaded){
   bool show=id==scanId; if(show)original.SetPositionAndRotation(cars[id].position,cars[id].rotation);
   if(show&&cars[scanId].gameObject.activeSelf)cars[scanId].gameObject.SetActive(false);
   if(original.gameObject.activeSelf!=show){
    original.gameObject.SetActive(show);cars[scanId].gameObject.SetActive(!show);
    CoastStage(show?"scan 원본 "+Resources.Load<TextAsset>("Scan"+id).text.Split((char)10)[0]+" △":"scan ");
   }
  }
  if(id!=0&&!streaming&&scanId!=id&&Time.unscaledTime>waiting)StartCoroutine(StreamOriginal(id));
 }
 IEnumerator StreamOriginal(int id){
  streaming=true;loaded=false;
  if(original)ReleaseOriginal();
  scanId=id;
  original=Node("Meshy original",null,cars[id].position);
  original.rotation=cars[id].rotation;original.gameObject.SetActive(false);
  for(int w=0;w<4;w++){
   var pivot=wheels[id,w].localPosition;
   pivot.y=id==1?.368f:id==2?.390f:.373f;
   pivot.z=id==1?(w<2?1.402f:-1.314f):id==2?(w<2?1.576f:-1.347f):(w<2?1.502f:-1.382f);
   scanWheels[w]=Node("Hub",original,pivot);
   Node("Wheel coordinates",scanWheels[w],-pivot);
  }
  string manifest=Resources.Load<TextAsset>("Scan"+id).text;
  var files=manifest.Split('\n');
  int total=0;
  for(int i=1;i<files.Length&&requestId==id;i++){
   CoastStage("scan 원본 로딩 "+i+" / "+(files.Length-1));
   ScanOpen(files[i]);
   while(ScanSize()==0)yield return null;
   int size=ScanSize();if(size<0)break;
   int offset=0;
   var buffer=new byte[1500000];
   while(offset<size&&requestId==id){
    int bytes=ScanNext(offset);
    if(bytes<8||bytes>buffer.Length||offset+bytes>size)break;
    ScanCopy(buffer,offset,bytes);
    offset+=bytes;
    using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(buffer,0,bytes))){
     int n=r.ReadInt32(),faces=r.ReadInt32();
     var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];
     var indices=new int[faces*3];
     for(int k=0;k<n;k++)v[k]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     for(int k=0;k<n;k++)normals[k]=V(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())/32767f;
     for(int k=0;k<n;k++)uv[k]=new Vector2(r.ReadUInt16(),r.ReadUInt16())/65535f;
     for(int k=0;k<indices.Length;k++)indices[k]=r.ReadUInt16();
     PartitionScan(id,v,normals,uv,indices);total+=faces;
    }
    yield return null;
   }
   if(offset!=size)break;
  }
  if(total==int.Parse(files[0])){
   loaded=true;CoastStage("scan 원본 "+total+" △");
  }else{
   if(requestId==id){manualOff=true;CoastStage("scan 원본 로딩 실패 · G 재시도");}
   else CoastStage("scan ");
   ReleaseOriginal();
  }
  streaming=false;
 }
 void ReleaseOriginal(){
  if(original){
   foreach(var mf in original.GetComponentsInChildren<MeshFilter>(true))Destroy(mf.sharedMesh);
   Destroy(original.gameObject);original=null;
  }
  scanId=0;loaded=false;
 }
#endif
}
