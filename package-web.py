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
