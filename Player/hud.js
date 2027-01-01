// HTML controls only update on state changes, outside Unity's render loop.
const panel=document.querySelector('#hud');
const cameras=['Orbit','Chase','Driver'];
function hudButton(parent,title,id){
 const button=document.createElement('button');
 button.type='button';button.title=title;button.setAttribute('aria-label',title);
 button.onclick=()=>{window.coast?.SendMessage('Santa Fe','ActionFromWeb',id);canvas.focus()};
 parent.append(button);return button;
}
const colors=panel.querySelector('.swatches'),views=panel.querySelector('.views');
const selectors=cameras.map((name,i)=>{
 const b=hudButton(views,name,10+i);b.textContent=name;return b;
});
const enter=hudButton(panel,'운전석 탑승',13);enter.className='enter';
const approach=document.createElement('div');
approach.className='approach';
approach.textContent='W A S D　원하는 차량의 왼쪽 앞문으로 걸어가세요';
panel.append(approach);
const output=panel.querySelector('output'),finishLabel=panel.querySelector('span');
let swatches=[],modelName='';
function updatePalette(data){
 // Read the exact paint options in Drive.cs when reaching a different driver's door.
 const [model,korean,...finishes]=data.split('|');
 modelName=model;
 const door=korean+' 운전석 탑승';
 enter.textContent='E　'+door;
 enter.title=door;
 enter.setAttribute('aria-label',door);
 colors.replaceChildren();
 swatches=finishes.map((finish,i)=>{
  const b=hudButton(colors,finish.slice(7),100+i);
  b.style.backgroundColor='#'+finish.slice(0,6);
  return b;
 });
}
let lastTrim="";
function updateHUD(detail){
 if(detail.startsWith('hud pos ')){mapView.locate(detail.slice(8));return}
 if(detail.startsWith('hud palette ')){updatePalette(detail.slice(12));return}
 panel.hidden=detail==='hud hide';
 if(panel.hidden)return;
 const [,paint,mode,near,speed,,lot]=detail.split(' ').map(Number);
 approach.hidden=mode!==3||!lot||!!near;
 const trimKey=modelName+'|'+paint+'|'+mode+'|'+near+'|'+lot;
 if(lastTrim!==trimKey){
 lastTrim=trimKey;
 finishLabel.textContent=modelName+'　·　'+(swatches[paint]?.title||'');
 swatches.forEach((b,i)=>b.setAttribute('aria-pressed',String(i===paint)));
 mapView.show(mode!==3);views.hidden=mode===3;enter.hidden=mode!==3||!near;
 selectors.forEach((b,i)=>b.setAttribute('aria-pressed',String(i===mode)));
 output.hidden=mode===3;
 }
 output.textContent=(speed<0?'R':speed?'D':'P')+'　'+Math.abs(speed)+' km/h';
}
