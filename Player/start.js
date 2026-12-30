const canvas=document.querySelector('canvas'),bar=document.querySelector('progress'),start=document.querySelector('#start'),msg=document.querySelector('#msg');
document.querySelector('#full').onclick=()=>document.fullscreenElement?document.exitFullscreen():document.querySelector('#stage').requestFullscreen();
start.onclick=async()=>{
 startLook();start.disabled=true;start.hidden=true;bar.hidden=false;
 let received=0;
 function progress(v){bar.value=v;msg.textContent='해안도로 준비 중 · '+Math.floor(v*100)+'%'}
 progress(0);
 try{
 if(!window.WebAssembly||!window.WebGL2RenderingContext)throw Error('WebGL 2가 지원되는 브라우저에서 열어 주세요.');
 const config={fullscreenElementID:'stage',companyName:'Coast',productName:'Santa Fe Coast',productVersion:'10.1',devicePixelRatio:Math.min(devicePixelRatio,1120/Math.max(1,canvas.clientWidth)),arguments:[],streamingAssetsUrl:'StreamingAssets'};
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
 let seatedAt=0,report='';
 const stages={lighting:'조명',vehicle:'차량',materials:'소재',terrain:'해안 지형',road:'도로',render:'첫 화면'};
 const ready=new Promise((resolve,reject)=>{
  const timer=setTimeout(()=>reject(Error('화면 준비가 지연됩니다. 다른 3D 탭을 닫고 다시 시도하세요.')),120000);
  window.addEventListener('coast-stage',({detail})=>{
   console.info('Coast',detail);
   if(detail==='ready'){clearTimeout(timer);resolve()}
   if(stages[detail]){bar.value=.86+.02*Object.keys(stages).indexOf(detail);msg.textContent=stages[detail]+' 준비 중…'}
   if(location.search.includes('test=drive')){
    if(detail==='seated')seatedAt=performance.now();
    if(detail.startsWith('drive ')){
     const seconds=(performance.now()-seatedAt)/1000;
     report=detail+' · '+seconds.toFixed(2)+'s · '+(Number(detail.split(' ')[4])/seconds).toFixed(1)+' FPS';
    }
    document.querySelector('header small').textContent=report?(report+(detail.startsWith('stopped')?' · '+detail:'')):detail;
   }
  });
  canvas.addEventListener('webglcontextlost',()=>reject(Error('그래픽 연결이 끊겼습니다. 다시 시작하세요.')),{once:true});
 });
 const result=await Promise.all([createUnityInstance(canvas,config,v=>progress(.62+.23*v)),ready]);
 window.coast=result[0];
 // Only change the drawing buffer. Keep the CSS size and Unity input mapping intact.
 let budget=1120,previous=0,elapsed=0,frames=0,fastWindows=0;
 let slowFrames=0,settleUntil=0,raiseAfter=0;
 const testing=new URLSearchParams(location.search).get('test')==='drive';
 const caption=document.querySelector('header small');
 document.addEventListener('visibilitychange',()=>{
  previous=elapsed=frames=fastWindows=slowFrames=0;
 });
 function adapt(now){
  const previousTime=previous,dt=now-previous;previous=now;
  if(document.hidden||!previousTime||dt<=0||now<settleUntil){elapsed=frames=slowFrames=0}
  else {
   elapsed+=dt;frames++;if(dt>30)slowFrames++;
   if(frames<4||elapsed<800){requestAnimationFrame(adapt);return}
   const fps=1000*frames/elapsed;
   if(!testing)caption.textContent=Math.round(fps)+' FPS · '+canvas.width+' × '+canvas.height;
   // Ignore one-off stalls but respond to sustained misses of a 45 Hz budget.
   fastWindows=fps>=56&&slowFrames<=1?fastWindows+1:0;
   if(fps<44||slowFrames>frames*.18){
    budget=Math.max(640,budget-(fps<24?320:160));
    raiseAfter=now+9000;
   }
   else if(fastWindows>=5&&now>=raiseAfter){budget=Math.min(1280,budget+160);fastWindows=0}
   const ratio=Math.min(devicePixelRatio,budget/Math.max(1,canvas.clientWidth));
   if(result[0].Module.devicePixelRatio!==ratio){
    result[0].Module.devicePixelRatio=ratio;
    window.dispatchEvent(new Event('resize'));
    settleUntil=now+350;
   }
   elapsed=frames=slowFrames=0;
  }
  requestAnimationFrame(adapt);
 }
 requestAnimationFrame(t=>{previous=t;requestAnimationFrame(adapt)});
 document.querySelector('#splash').hidden=true;canvas.focus();readyLook();urls.forEach(url=>URL.revokeObjectURL(url));
 }catch(e){stopLook();console.error(e);bar.hidden=true;msg.textContent=String(e.message||e).slice(0,150);start.hidden=false;start.disabled=false;start.textContent='다시 시도';start.onclick=()=>location.reload()}
};
