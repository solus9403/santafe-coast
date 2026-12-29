const canvas=document.querySelector('canvas'),bar=document.querySelector('progress'),start=document.querySelector('#start'),msg=document.querySelector('#msg');
document.querySelector('#full').onclick=()=>document.fullscreenElement?document.exitFullscreen():document.querySelector('#stage').requestFullscreen();
start.onclick=async()=>{
 start.disabled=true;start.hidden=true;bar.hidden=false;
 let received=0;
 function progress(v){bar.value=v;msg.textContent='해안도로 준비 중 · '+Math.floor(v*100)+'%'}
 progress(0);
 try{
 if(!window.WebAssembly||!document.createElement('canvas').getContext('webgl2'))throw Error('WebGL 2가 지원되는 브라우저에서 열어 주세요.');
 const config={fullscreenElementID:'stage',companyName:'Coast',productName:'Santa Fe Coast',productVersion:'10',devicePixelRatio:Math.min(1.5,devicePixelRatio),streamingAssetsUrl:'StreamingAssets'};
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
 window.coast=await createUnityInstance(canvas,config,v=>progress(.62+.38*v));
 document.querySelector('#splash').hidden=true;canvas.focus();urls.forEach(url=>URL.revokeObjectURL(url));
 }catch(e){console.error(e);bar.hidden=true;msg.textContent=String(e.message||e).slice(0,150);start.hidden=false;start.disabled=false;start.textContent='다시 시도';start.onclick=()=>location.reload()}
};
