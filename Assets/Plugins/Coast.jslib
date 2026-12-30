mergeInto(LibraryManager.library,{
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
