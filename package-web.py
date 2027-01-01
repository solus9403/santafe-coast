from pathlib import Path
import shutil,sys,hashlib,json,gzip
root=Path(__file__).resolve().parent
dst=Path(sys.argv[1]) if len(sys.argv)>1 else root/'dist'
dst.mkdir(parents=True,exist_ok=True)
for f in dst.glob("unity-*.bin"): f.unlink()
shutil.copytree(root/'Player',dst,dirs_exist_ok=True)
shutil.copyfile(root/'Assets'/'Resources'/'Songdo.txt',dst/'songdo.txt')
for src in (root/'Originals').glob('scan-*.bin'):
 shutil.copyfile(src,dst/src.name)
build={'files':{},'bytes':0}
for key,ext,mime in [('loader','loader.js','application/javascript'),('dataUrl','data.unityweb','application/octet-stream'),('frameworkUrl','framework.js.unityweb','application/javascript'),('codeUrl','wasm.unityweb','application/wasm')]:
 data=(root/'Web'/'Build'/('Web.'+ext)).read_bytes()
 gz=data.startswith(b'\x1f\x8b')
 if gz: gzip.decompress(data)
 parts=[]
 build['bytes']+=len(data)
 for i in range(0,len(data),8*1024*1024):
  part=data[i:i+8*1024*1024]
  name='unity-'+hashlib.sha256(part).hexdigest()[:20]+'.bin'
  (dst/name).write_bytes(part)
  parts.append(name)
 build['files'][key]=dict(parts=parts,gzip=gz,mime=mime)
(dst/'manifest.js').write_text('const build='+json.dumps(build)+';')

# Keep local/offline builds self-contained. Sites accepts at most 256 MiB.
if '--sites' in sys.argv:
 names=(root/'Assets/Resources/Scan2.txt').read_text().splitlines()[1:]
 base='https://raw.githubusercontent.com/solus9403/santafe-coast/4e1cba9f50d9f4f3fcb0f5bedca97884379646f1/Originals/'
 remote={}
 for name in names:
  path=dst/name
  assert path.parent==dst and name.startswith('scan-')
  remote[name]=hashlib.sha256(path.read_bytes()).hexdigest()
  path.unlink()
 js="""// Only these immutable scan chunks are hosted separately.
{
 const chunks=new Map(Object.entries(%s));
 const localFetch=window.fetch.bind(window);
 window.fetch=async function(request,options){
  if(!chunks.has(request))return localFetch(request,options);
  const r=await localFetch(%s+request,{credentials:'omit',referrerPolicy:'no-referrer'});
  if(!r.ok)throw Error('Scan download failed');
  const data=await r.arrayBuffer();
  const hash=await crypto.subtle.digest('SHA-256',data);
  if(Array.from(new Uint8Array(hash),x=>x.toString(16).padStart(2,'0')).join('')!==chunks.get(request))
   throw Error('Scan hash mismatch');
  return new Response(data);
 };
}
"""%(json.dumps(remote),json.dumps(base))
 (dst/'manifest.js').write_text(js+(dst/'manifest.js').read_text())
