"""Download one original Poly Haven CC0 package; record exact URLs and hashes."""
from pathlib import Path
import subprocess,json,hashlib,concurrent.futures,sys
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Builds/AssetResearch144/Pine'
ASSET='fir_sapling_medium'
def get(url,path):
 path.parent.mkdir(parents=True,exist_ok=True)
 subprocess.run(['curl','-fSL','--retry','2','--retry-all-errors','--connect-timeout','20','--max-time','900',url,'-o',str(path)],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
 return path.read_bytes()
raw=get('https://api.polyhaven.com/files/'+ASSET,OUT/'source-api.json');files=json.loads(raw)
b=files['blend']['1k']['blend']
items=[(ASSET+'_1k.blend',b)]+list(b['include'].items())
assert sum(v['size'] for _,v in items)<70*1048576
if '--textures-only' in sys.argv: items=items[1:]
records=[]
def download(item):
 name,info=item;p=OUT/'Source'/name
 data=p.read_bytes() if p.is_file() else b''
 if len(data)!=info['size'] or hashlib.md5(data).hexdigest()!=info['md5']: data=get(info['url'],p)
 assert len(data)==info['size'],name
 assert hashlib.md5(data).hexdigest()==info['md5'],name
 return {'path':str(p.relative_to(ROOT)),'url':info['url'],'bytes':len(data),'md5':info['md5'],'sha256':hashlib.sha256(data).hexdigest()}
with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
 for r in pool.map(download,items):
  records.append(r);print(r['path'],r['bytes'],flush=True)
(OUT/'source-files.json').write_text(json.dumps({'asset':ASSET,'source':'https://polyhaven.com/a/'+ASSET,'license':'CC0-1.0','licenseUrl':'https://polyhaven.com/license','files':records},indent=2)+'\n')
print('SOURCE_COMPLETE',sum(r['bytes'] for r in records),flush=True)
