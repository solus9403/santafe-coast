// World coordinates match the Songdo.txt local metre grid. Paint the static
// geometry once, then copy only the window around the driver at most 10 Hz.
const mapView=(()=>{
 const view=document.getElementById('navMap');
 const ctx=view.getContext('2d'),sheet=document.createElement('canvas');
 const chart=sheet.getContext('2d'),streetNames=['컨벤시아대로','센트럴로','테크노파크로','하모니로','인천타워대로','해돋이로','아트센터대로','송도국제대로','송도바이오대로'];
 const roads=[];
 let enabled=true,active=false,ready=false,last='',pose=null;
 function prepare(data){
  const bytes=Uint8Array.from(atob(data.split('\n').slice(4).join('')),c=>c.charCodeAt(0));
  const reader=new DataView(bytes.buffer),shapes=[];
  let i=0;
  function u16(){const v=reader.getUint16(i,true);i+=2;return v}
  function deci(){const v=reader.getInt16(i,true);i+=2;return v*.1}
  while(i<bytes.length){
   const type=String.fromCharCode(bytes[i++]),count=u16(),width=u16()/10,style=bytes[i++];
   const path=new Path2D();let x,z;
   for(let n=0;n<count;n++){
    const a=deci(),b=deci();
    if(n)path.lineTo(a,-b);else path.moveTo(a,-b);
    if(n&&type==='r'&&style>=32)roads.push([x,z,a-x,b-z,streetNames[(style>>2)-8]]);
    x=a;z=b;
   }
   if(type!=='r'&&type!=='f'){const skip=u16();i+=skip*2}
   shapes.push({type,width,style,path});
  }
  sheet.width=1400;sheet.height=2350;chart.scale(.5,.5);chart.translate(1750,1700);
  chart.fillStyle='#142632';chart.fillRect(-1750,-1700,2800,4700);
  chart.lineJoin='round';chart.lineCap='round';
  for(const k of ['g','w','b','r'])for(const s of shapes){
   if(s.type!==k)continue;
   if(k==='r'){
    chart.strokeStyle=s.style>0?'#81a1b3':'#547688';
    chart.lineWidth=s.width;chart.stroke(s.path);
   }else{
    chart.fillStyle=k==='g'?'#21564e':k==='w'?'#166f9c':s.style?'#597b88':'#2a414f';
    chart.fill(s.path);
   }
  }
  chart.fillStyle='#466576';chart.fillRect(-43,-39.6,88,61.6);chart.fillRect(55,-39.6,52,61.6);
  ready=true;render();
 }
 function render(){
  view.hidden=!(enabled&&active&&ready&&pose);
  if(view.hidden||last===pose)return;
  last=pose;
  const [x,z,rotation]=pose.split(' ').map(Number);
  const px=x/10,pz=z/10;
  let street='송도국제도시',best=210;
  if(Math.abs(px-32)<77&&Math.abs(pz-10)<34)street='송도컨벤시아 주차장';
  else for(const [ax,az,dx,dz,name] of roads){
   const t=Math.min(1,Math.max(0,((px-ax)*dx+(pz-az)*dz)/(dx*dx+dz*dz||1)));
   const d=(px-ax-dx*t)**2+(pz-az-dz*t)**2;
   if(d<best){best=d;street=name}
  }
  ctx.fillStyle='#0d1922';ctx.fillRect(0,0,460,308);
  ctx.drawImage(sheet,(1750+px-190)/2,(1700-pz-109)/2,190,109,0,0,460,264);
  for(const [bx,bz,label] of [[217,-1126,'현대아울렛'],[-950,-2673,'삼성바이오로직스'],[181,-1340,'트리플스트리트']]){
   const dx=(bx-px)*460/380,dy=(pz-bz)*264/218;
   if(Math.abs(dx)>225||Math.abs(dy)>128)continue;
   ctx.fillStyle='#ffdc93';ctx.font='bold 17px system-ui';
   ctx.fillText(label,Math.max(5,Math.min(450-ctx.measureText(label).width,230+dx)),Math.max(21,132+dy));
  }
  const hx=230+(-2.4-px)*460/380,hz=132+pz*264/218;
  ctx.beginPath();ctx.arc(hx,hz,9,0,2*Math.PI);ctx.fillStyle='#f8b15e';ctx.fill();
  ctx.save();ctx.translate(230,132);ctx.rotate(rotation*Math.PI/180);
  ctx.beginPath();ctx.moveTo(0,-20);ctx.lineTo(14,15);ctx.lineTo(0,9);ctx.lineTo(-14,15);ctx.closePath();
  ctx.lineWidth=5;ctx.strokeStyle='#0a252c';ctx.stroke();ctx.fillStyle='#93ffdc';ctx.fill();ctx.restore();
  ctx.fillStyle='#e0ecf2';ctx.font='600 21px system-ui';ctx.fillText(street,16,294);
  ctx.fillStyle='#9dc2c8';ctx.font='18px system-ui';ctx.fillText('M',425,294);
 }
 document.addEventListener('keydown',e=>{
  if(e.code==='KeyM'&&!e.repeat&&!e.metaKey&&!e.ctrlKey&&!e.altKey){enabled=!enabled;render()}
 });
 if(!/[?&](coast=1|test=sea)/.test(location.search))
  fetch('songdo.txt?v=144').then(r=>r.text()).then(prepare).catch(()=>{view.hidden=true});
 return {locate(p){pose=p;render()},show(b){active=b;render()}};
})();
