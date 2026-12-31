"""Hydrate pinned, CC0 Poly Haven production models/HDRI outside Unity Assets."""
import time,urllib.error,hashlib,json,concurrent.futures,urllib.request,urllib.parse
from pathlib import Path
root=Path(__file__).resolve().parent
manifest=json.loads((root/'assets_v03.json').read_text())
for extra in ('district.json','district_nature.json','district_street.json','surfaces.json'):
    manifest.update(json.loads((root/extra).read_text()))
cache=root/'.asset-cache'
def download(job):
    name,relative,spec=job
    path=cache/name/relative
    assert path.resolve().is_relative_to(cache.resolve()),relative
    assert urllib.parse.urlparse(spec['url']).netloc=='dl.polyhaven.org',spec['url']
    def verify(p):
        if not p.is_file() or p.stat().st_size!=spec['size']:return False
        with p.open('rb') as f:return hashlib.file_digest(f,'md5').hexdigest()==spec['md5']
    if verify(path): return
    path.parent.mkdir(parents=True,exist_ok=True)
    tmp=path.with_suffix(path.suffix+'.tmp')
    request=urllib.request.Request(spec['url'],headers={'User-Agent':'THE-LAST-BELL/0.3 cinematic production'})
    with urllib.request.urlopen(request,timeout=180) as req,tmp.open('wb') as out:
        while chunk:=req.read(1024*1024):out.write(chunk)
    if not verify(tmp):tmp.unlink(missing_ok=True);raise RuntimeError('Publisher checksum mismatch: '+relative)
    tmp.replace(path)
    print(f'{name}/{relative}: verified {spec["size"]} bytes',flush=True)
def retry(job):
    for attempt in range(4):
        try:return download(job)
        except (urllib.error.URLError,TimeoutError,ConnectionError):
            if attempt==3:raise
            time.sleep(2**attempt)
jobs=[]
for name,a in manifest.items():
    files=a['files']
    assert isinstance(files,dict),'Unpinned file list for '+name
    jobs.extend((name,p,spec) for p,spec in files.items())
with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
    list(pool.map(retry,jobs))
print('All offline cinematic sources verified.')
