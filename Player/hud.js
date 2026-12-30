// HTML controls only update on state changes, outside Unity's render loop.
const panel=document.querySelector('#hud');
const colors=['c2ac88','f9f8f4','b8bec4','53575d','17191c','776c62','777f70','e8e6df','494c52','514f4b'];
const finishes=['Baja Sand','Creamy White Pearl','Quantum Silver Pearl','Ecotronic Gray Pearl','Abyss Black Pearl','Mudstone Gray Metallic','Agave Green Metallic','Creamy White Matte','Ecotronic Gray Matte','Meshy Original'];
const cameras=['Orbit','Chase','Driver','Walk'];
function hudButton(parent,title,id){
 const button=document.createElement('button');
 button.type='button';button.title=title;button.setAttribute('aria-label',title);
 button.onclick=()=>{window.coast?.SendMessage('Santa Fe','ActionFromWeb',id);canvas.focus()};
 parent.append(button);return button;
}
const swatches=colors.map((color,i)=>{
 const b=hudButton(panel.querySelector('.swatches'),finishes[i],i);
 b.style.backgroundColor='#'+color;return b;
});
const views=panel.querySelector('.views');
const selectors=cameras.slice(0,3).map((name,i)=>{
 const b=hudButton(views,name,10+i);b.textContent=name;return b;
});
const enter=hudButton(panel,'운전석 탑승',13);enter.textContent='E　운전석 탑승';enter.className='enter';
const output=panel.querySelector('output'),finishLabel=panel.querySelector('span');
function updateHUD(detail){
 panel.hidden=detail==='hud hide';
 if(panel.hidden)return;
 const [,paint,mode,near,speed]=detail.split(' ').map(Number);
 finishLabel.textContent=cameras[mode].toUpperCase()+'　·　'+finishes[paint];
 swatches.forEach((b,i)=>b.setAttribute('aria-pressed',String(i===paint)));
 views.hidden=mode===3;enter.hidden=mode!==3||!near;
 selectors.forEach((b,i)=>b.setAttribute('aria-pressed',String(i===mode)));
 output.hidden=mode===3;
 output.textContent=(speed<0?'R':speed?'D':'P')+'　'+Math.abs(speed)+' km/h';
}
