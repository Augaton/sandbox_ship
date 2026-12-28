import numpy as np, pack
M,A=pack.load('base.pack'); TM,TA=pack.load('targets.pack')
BASE=A['positions'].reshape(-1,3).astype(float)
def tri(k): return (TA[k+'lo'].astype(np.uint16)|(TA[k+'hi'].astype(np.uint16)<<8)).astype(np.int16)
X=np.stack([tri('x'),tri('y'),tri('z')],1)
def target(n):
    o,c,s=TM['targets'][n]; i=np.cumsum(TA['idx'][o:o+c].astype(int))
    d=(np.cumsum(X[o:o+c].astype(int),0)+32768)%65536-32768
    return i,d*s
def morph(t,base=None):
    v=(BASE if base is None else base).copy()
    for n,w in t.items():
        for m in ([n.replace('*',s) for s in 'lr'] if '*' in n else [n.replace('@',s) for s in ('left','right')] if '@' in n else [n]):
            i,d=target(m); v[i]+=d*w
    return v
def fit(name,v):
    m,a=pack.load('proxies/'+name+'.pack'); r=a['refs'].reshape(-1,3); w=a['weights'].reshape(-1,3); o=a['offsets'].reshape(-1,3)
    s=[abs(v[p,k]-v[q,k])/d for k,(p,q,d) in enumerate(m['scale'])]
    return m,a,(v[r]*w[:,:,None]).sum(1)+o*np.array(s)
def faces(a,shift=0):
    s=a.get('faceSizes'); f=a['faceVerts']; u=a['faceUVs']; uv=a['uvs'].reshape(-1,2)
    if s is None: s=np.full(len(f)//4,4)
    return f.astype(int),s.astype(int),u.astype(int),uv
