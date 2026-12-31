const coastHour=document.querySelector('#hour');
function showClock(){
 const m=Math.round(Number(coastHour.value)*60);
 document.querySelector('#clockValue').value=[Math.floor(m/60),m%60].map(n=>String(n).padStart(2,'0')).join(':');
}
if(new URLSearchParams(location.search).has('night'))coastHour.value='22';
coastHour.oninput=showClock;
showClock();
const pointerCanvas=document.querySelector('canvas');
const controls=document.querySelector('#lookSettings');
const sensitivity=document.querySelector('#sensitivity');
const captureButton=document.querySelector('#capture');
const delta=window.coastPointer=[0,0];
let playing=false,started=false,edgeMode=false,edgeSpeed=0;
let testPreview=new URLSearchParams(location.search).has('test');
const edgeButton=document.querySelector('#edgeMode');
function setEdge(enabled){
 edgeMode=enabled;edgeSpeed=0;
 pointerCanvas.style.cursor=enabled?'none':'';
 refreshPointer();
}
edgeButton.onclick=()=>{pointerCanvas.focus();setEdge(true)};
let lastTime=0;
function edgeFrame(now){
 if(edgeMode&&edgeSpeed)delta[0]+=edgeSpeed*Math.min(50,now-lastTime)*.13*Number(sensitivity.value);
 lastTime=now;
 requestAnimationFrame(edgeFrame);
}
requestAnimationFrame(edgeFrame);
pointerCanvas.addEventListener('mouseleave',()=>{edgeSpeed=0});
const locked=()=>document.pointerLockElement===pointerCanvas;
function clearMotion(){delta[0]=delta[1]=0}
function refreshPointer(){
 clearMotion();
 controls.hidden=!playing||locked()||edgeMode||testPreview;
 if(locked())pointerCanvas.focus({preventScroll:true});
}
function capture(){
 if(locked())return;
 testPreview=false;
 pointerCanvas.focus({preventScroll:true});
 try{
  const request=pointerCanvas.requestPointerLock();
  if(request)request.catch(lockError);
 }catch{lockError()}
}
function lockError(error){
 if(error?.message)console.warn("Pointer Lock",error.name,error.message);
 if(locked())return;
 refreshPointer();
 edgeButton.hidden=false;captureButton.textContent='다시 고정';
 document.querySelector('#lockHint').textContent='게임 창을 활성화하고 다시 고정하거나 가장자리 회전을 선택하세요.';
}
function release(){
 if(edgeMode)setEdge(false);
 clearMotion();
 if(locked())document.exitPointerLock();
}
try{sensitivity.value=localStorage.getItem('coast.look')||'1'}catch{}
function showValue(){
 document.querySelector('#gain').textContent=Number(sensitivity.value).toFixed(2)+'×';
}
showValue();
sensitivity.oninput=()=>{
 showValue();
 try{localStorage.setItem('coast.look',sensitivity.value)}catch{}
};
document.querySelector('#resetLook').onclick=()=>{sensitivity.value='1';sensitivity.oninput()};
captureButton.onclick=capture;
document.addEventListener('pointerlockchange',()=>{
 if(locked()){
  edgeButton.hidden=true;setEdge(false);captureButton.textContent='시점 조작 재개';
  document.querySelector('#lockHint').textContent='Tab 또는 화면 클릭으로 다시 고정';
 }
 refreshPointer();
});
document.addEventListener('pointerlockerror',lockError);
window.addEventListener('keydown',event=>{
 if(!started||event.code!=='Tab'||event.ctrlKey||event.metaKey||event.altKey)return;
 event.preventDefault();event.stopImmediatePropagation();
 if(!event.repeat){
  if(testPreview){testPreview=false;refreshPointer()}
  else if(locked()||edgeMode)release();
  else capture();
 }
},true);
window.addEventListener('blur',release);
document.addEventListener('visibilitychange',()=>{if(document.hidden)release()});
document.addEventListener('mousemove',event=>{
 if(!playing)return;
 if(!locked()){
  if(!edgeMode||event.target!==pointerCanvas){edgeSpeed=0;return}
  const rect=pointerCanvas.getBoundingClientRect();
  const x=(event.clientX-rect.left)/rect.width;
  edgeSpeed=x<.06?x/.06-1:x>.94?(x-.94)/.06:0;
 }
 const scale=.16*Number(sensitivity.value);
 delta[0]+=event.movementX*scale;
 delta[1]-=event.movementY*scale;
},true);
pointerCanvas.addEventListener('click',e=>{
 if(!playing||locked()||edgeMode)return;
 const rect=pointerCanvas.getBoundingClientRect();
 const y=(e.clientY-rect.top)/rect.height;
 // Keep Unity paint, camera and entry controls clickable while unlocked.
 if(y>.18&&y<.76)capture();
});
function startLook(){
 started=true;
 if(!testPreview)capture();
}
function readyLook(){
 playing=true;
 refreshPointer();
}
function stopLook(){playing=started=false;release();refreshPointer()}
