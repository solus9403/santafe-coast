mergeInto(LibraryManager.library,{
 ScanOpen:function(ptr){
  window.coastScan=null;
  fetch(UTF8ToString(ptr)).then(function(r){
   if(!r.ok)throw Error();
   return r.blob();
  }).then(async function(b){
   var bytes=new Uint8Array(await b.slice(0,2).arrayBuffer());
   if(bytes[0]===31&&bytes[1]===139)b=new Response(b.stream().pipeThrough(new DecompressionStream('gzip')));
   window.coastScan=new Uint8Array(await b.arrayBuffer());
  }).catch(function(){window.coastScan=false;});
 },
 ScanSize:function(){return window.coastScan===false?-1:window.coastScan?window.coastScan.length:0;},
 ScanNext:function(o){
  var v=new DataView(window.coastScan.buffer);
  return 8+22*v.getUint32(o,true)+6*v.getUint32(o+4,true);
 },
 ScanCopy:function(p,o,n){HEAPU8.set(window.coastScan.subarray(o,o+n),p);if(o+n===window.coastScan.length)window.coastScan=null;},
 CoastHour:function(){return Number(document.getElementById('hour').value);},
 CoastStage:function(p){window.dispatchEvent(new CustomEvent('coast-stage',{detail:UTF8ToString(p)}));},
 CoastLook:function(axis){
  var pointer=window.coastPointer;
  if(!pointer)return 0;
  var delta=pointer[axis];
  pointer[axis]=0;
  return delta;
 }
});
