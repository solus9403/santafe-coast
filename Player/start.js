const canvas=document.querySelector('canvas'),bar=document.querySelector('progress'),start=document.querySelector('#start'),msg=document.querySelector('#msg');
document.querySelector('#full').onclick=()=>document.fullscreenElement?document.exitFullscreen():document.querySelector('#stage').requestFullscreen();
start.onclick=async()=>{
 startLook();start.disabled=true;start.hidden=true;bar.hidden=false;
 let received=0;
 function progress(v){bar.value=v;msg.textContent='주행 준비 중 · '+Math.floor(v*100)+'%'}
 progress(0);
 try{
 if(!window.WebAssembly||!window.WebGL2RenderingContext)throw Error('WebGL 2가 지원되는 브라우저에서 열어 주세요.');
 const config={fullscreenElementID:'stage',companyName:'Coast',productName:'Santa Fe Coast',productVersion:'10.1',matchWebGLToCanvasSize:false,devicePixelRatio:1,arguments:[],streamingAssetsUrl:'StreamingAssets'};
 const urls=[];
 await Promise.all(Object.entries(build.files).map(async ([key,item])=>{
 const parts=await Promise.all(item.parts.map(async name=>{
 let r=await fetch(name);if(!r.ok)throw Error('게임 데이터를 불러오지 못했습니다.');
 let data=await r.arrayBuffer();received+=data.byteLength;progress(.62*received/build.bytes);return data;
 }));
 let blob=new Blob(parts);
 if(item.gzip&&new Uint8Array(await blob.slice(0,1).arrayBuffer())[0]===31)blob=await new Response(blob.stream().pipeThrough(new DecompressionStream('gzip'))).blob();
 let url=URL.createObjectURL(new Blob([blob],{type:item.mime}));urls.push(url);config[key]=url;
 }));
 await new Promise((ok,fail)=>{let s=document.createElement('script');s.onload=ok;s.onerror=fail;s.src=config.loader;document.body.append(s)});
 delete config.loader;
 let seatedAt=0,report='',prevTick=0,maxGap=0,longestTask=0,misses=0,blurred=false;
 const intervals=[];
 function sampleDrive(){
  if(!seatedAt||report)return;
  const now=performance.now(),gap=now-prevTick;
  if(gap>1)intervals.push(gap);
  prevTick=now;maxGap=Math.max(maxGap,gap);
  if(gap>33.5)misses++;
  blurred ||= document.hidden;
  requestAnimationFrame(sampleDrive);
 }
 if(location.search.includes('test=drive')&&window.PerformanceObserver?.supportedEntryTypes?.includes('longtask')){
  new PerformanceObserver(list=>{
   for(const e of list.getEntries())if(seatedAt&&e.startTime>=seatedAt)longestTask=Math.max(longestTask,e.duration);
  }).observe({type:'longtask'});
 }
 const stages={lighting:'조명',vehicle:'차량',materials:'소재',terrain:'주변 환경',road:'도로',render:'첫 화면'};
 const ready=new Promise((resolve,reject)=>{
  const timer=setTimeout(()=>reject(Error('화면 준비가 지연됩니다. 다른 3D 탭을 닫고 다시 시도하세요.')),120000);
  window.addEventListener('coast-stage',({detail})=>{
   if(detail.startsWith('scan ')){document.querySelector('#scan').textContent=detail.slice(5);return}
   if(detail.startsWith('hud ')){updateHUD(detail);return}
   console.info('Coast',detail);
   if(detail.startsWith('close '))document.querySelector('header small').textContent=detail;
   if(detail==='ready'){clearTimeout(timer);resolve()}
   if(stages[detail]){bar.value=.86+.02*Object.keys(stages).indexOf(detail);msg.textContent=stages[detail]+' 준비 중…'}
   if(location.search.includes('test=drive')||location.search.includes('test=enter')){
    if(detail==='seated'&&location.search.includes('test=drive')){
     seatedAt=prevTick=performance.now();requestAnimationFrame(sampleDrive);
    }
    if(detail.startsWith('drive ')){
     const seconds=(performance.now()-seatedAt)/1000;
     intervals.sort((a,b)=>a-b);
     const median=intervals[Math.floor(intervals.length/2)];
     report=detail+' · '+seconds.toFixed(2)+'s · '+(Number(detail.split(' ')[4])/seconds).toFixed(1)+' FPS · RAF '+(median?median.toFixed(2):'-')+'ms · max '+Math.round(maxGap)+'ms · gaps '+misses+' · task '+Math.round(longestTask)+'ms'+(blurred?' · hidden':'');
    }
    document.querySelector('header small').textContent=report?(report+(detail.startsWith('stopped')?' · '+detail:'')):detail;
   }
  });
  canvas.addEventListener('webglcontextlost',()=>reject(Error('그래픽 연결이 끊겼습니다. 다시 시작하세요.')),{once:true});
 });
 const result=await Promise.all([createUnityInstance(canvas,config,v=>progress(.62+.23*v)),ready]);
 window.coast=result[0];
 const quality=document.querySelector('#quality');
 function resizePlayer(){
  const width=Number(quality.value);
  if(canvas.width!==width||canvas.height!==width*9/16){
   canvas.width=width;canvas.height=width*9/16;
   window.dispatchEvent(new Event('resize'));
  }
 }
 quality.addEventListener('change',resizePlayer);
 resizePlayer();
 const caption=document.querySelector('header small');
 if(!['drive','enter','close'].includes(new URLSearchParams(location.search).get('test'))){
  let previous=performance.now(),frames=0;
  function measure(now){
   frames++;
   if(now-previous>=1000){
    caption.textContent=Math.round(1000*frames/(now-previous))+' FPS · '+canvas.width+' × '+canvas.height;
    previous=now;frames=0;
   }
   requestAnimationFrame(measure);
  }
  requestAnimationFrame(measure);
 }
 document.querySelector('#splash').hidden=true;canvas.focus();readyLook();urls.forEach(url=>URL.revokeObjectURL(url));
 }catch(e){stopLook();console.error(e);bar.hidden=true;msg.textContent=String(e.message||e).slice(0,150);start.hidden=false;start.disabled=false;start.textContent='다시 시도';start.onclick=()=>location.reload()}
};
