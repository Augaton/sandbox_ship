import bpy, numpy as np, bl, body
from bl import co
S=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
G=lambda x,w:np.exp(-(x/w)**2)
def dense(v,cut,lvl=3):
    f=body.A['faceVerts'].reshape(-1,4).astype(int); u=body.A['faceUVs'].reshape(-1,4).astype(int); uv=body.A['uvs'].reshape(-1,2)
    B=co(v[:13380]); keep=(B[f][:,:,2]>cut).all(1)
    o=bl.mesh('tmp',B,f[keep].ravel(),sizes=np.full(keep.sum(),4),uv=uv,fu=u[keep].ravel(),sub=lvl)
    d=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(d); m=e.to_mesh()
    n=len(m.vertices); V=np.zeros(n*3,np.float32); m.vertices.foreach_get('co',V); L=np.zeros(len(m.loops),np.int32); m.loops.foreach_get('vertex_index',L)
    U=np.zeros(len(L)*2,np.float32); m.uv_layers[0].data.foreach_get('uv',U); used=np.zeros(n,bool); used[L]=True
    e.to_mesh_clear(); bpy.data.objects.remove(o); r=np.cumsum(used)-1
    return V.reshape(-1,3)[used].astype(float),r[L].reshape(-1,4),U.reshape(-1,2)
def normals(V,F):
    n=np.cross(V[F[:,2]]-V[F[:,0]],V[F[:,3]]-V[F[:,1]]); N=np.zeros_like(V)
    for k in range(4): 
        for a in range(3): N[:,a]+=np.bincount(F[:,k],n[:,a],len(V))
    return N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
def relax(V,F,k=2,w=None):
    for _ in range(k):
        s=np.zeros_like(V); c=np.zeros(len(V))
        for a,b in ((0,1),(1,2),(2,3),(3,0)):
            for x,y in ((a,b),(b,a)):
                for q in range(3): s[:,q]+=np.bincount(F[:,x],V[F[:,y],q],len(V))
                c+=np.bincount(F[:,x],minlength=len(V))
        A=s/np.maximum(c,1)[:,None]; V=A if w is None else V+(A-V)*w[:,None]
    return V
def quads(name,V,F,mat,U=None,**k): return bl.mesh(name,V,F.ravel(),mat,sizes=np.full(len(F),4),uv=U,fu=None if U is None else np.arange(len(U)),**k)
def shell(name,V,F,N,mask,off,mat,thick=.07,soft=3,bevel=.02):
    M=mask(V) if callable(mask) else mask; keep=(M[F]>0).all(1); f=F[keep]; used=np.zeros(len(V),bool); used[f]=True; r=np.cumsum(used)-1
    P=(V+N*(off if np.isscalar(off) else off[:,None]))[used]; f=r[f]; P=relax(P,f,soft)
    o=quads(name,P,f,mat); s=o.modifiers.new('t','SOLIDIFY'); s.thickness=thick; s.offset=1; s.use_even_offset=False
    if bevel: b=o.modifiers.new('b','BEVEL'); b.width=bevel; b.segments=2; b.limit_method='ANGLE'; b.angle_limit=1
    return o,P
def tube(name,P,R,mat,seg=24,ring=None,flat=1.):
    P=np.asarray(P,float); n=len(P); T=np.gradient(P,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); up=np.array([.13,.21,.97]); V=[]
    a=np.cross(T[0],up); a/=np.linalg.norm(a); th=np.linspace(0,2*np.pi,seg,endpoint=False)
    for i in range(n):
        a=a-T[i]*(a@T[i]); a/=np.linalg.norm(a); b=np.cross(T[i],a); r=R[i]*(1 if ring is None else ring(i/(n-1),th))
        V.append(P[i]+(np.cos(th)*r)[:,None]*a+(np.sin(th)*r*flat)[:,None]*b)
    V=np.concatenate(V+[P[-1:]]); F=[[i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j] for i in range(n-1) for j in range(seg)]+[[(n-1)*seg+j,(n-1)*seg+(j+1)%seg,n*seg] for j in range(seg)]
    o=bl.mesh(name,V,F,mat); bl.attr(o,'along',np.append(np.repeat(np.linspace(0,1,n),seg),1)); return o
def bez(p,n=60):
    p=[np.array(x,float) for x in p]; t=np.linspace(0,1,n)[:,None]
    while len(p)>1: p=[a*(1-t)+b*t for a,b in zip(p[:-1],p[1:])]
    return p[0]
def grid(name,fn,nu,nv,mat,closed=False,thick=.05,sub=1,bevel=0):
    u=np.linspace(0,1,nu,endpoint=not closed); v=np.linspace(0,1,nv); V=np.array([[fn(a,b) for b in v] for a in u],float).reshape(-1,3)
    F=np.array([[i*nv+j,((i+1)%nu)*nv+j,((i+1)%nu)*nv+j+1,i*nv+j+1] for i in range(nu if closed else nu-1) for j in range(nv-1)]); o=quads(name,V,F,mat)
    if thick: m=o.modifiers.new('t','SOLIDIFY'); m.thickness=thick; m.offset=0
    if bevel: b=o.modifiers.new('b','BEVEL'); b.width=bevel; b.segments=2; b.limit_method='ANGLE'; b.angle_limit=.9
    if sub: m=o.modifiers.new('s','SUBSURF'); m.levels=m.render_levels=sub
    return o
def balls(name,P,r,mat,squash=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8); s=bpy.context.object; b=np.array([x.co for x in s.data.vertices]); fs=[list(p.vertices) for p in s.data.polygons]; bpy.data.objects.remove(s)
    r=np.broadcast_to(r,len(P)); V=np.concatenate([p+b*q for p,q in zip(P,r)]); return bl.mesh(name,V,[[i+k*len(b) for i in f] for k in range(len(P)) for f in fs],mat)
def eyes(v):
    _,a,p=body.fit('eyes_high-poly',v); p=co(p); out=[]
    for s in (p[:,0]<0,p[:,0]>0):
        q=p[s]; c=(q.min(0)+q.max(0))/2; c[1]=q[:,1].max()-(q[:,0].max()-q[:,0].min())/2; out.append((c,(q[:,0].max()-q[:,0].min())/2))
    return out
def eyeball(name,c,r,look,iris,sclera,glow,pupil=(.16,.16),size=.52):
    m=bl.Mat(name); n=m.n; d=np.array(look,float)-c; d/=np.linalg.norm(d)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=64,ring_count=32,radius=r,location=c); o=bpy.context.object; o.data.materials.append(m.m); bpy.ops.object.shade_smooth()
    x=np.cross([0,0,1],d); x/=np.linalg.norm(x); y=np.cross(d,x); g=n('NewGeometry').outputs['Normal']
    dot=lambda k:n('VectorMath',{0:g,1:tuple(k)},operation='DOT_PRODUCT').outputs['Value']
    X,Y=dot(x),dot(y); R=m.math('SQRT',m.math('ADD',m.math('MULTIPLY',X,X),m.math('MULTIPLY',Y,Y))); front=m.math('GREATER_THAN',dot(d),0.)
    ang=m.math('ARCTAN2',Y,X); cv=n('CombineXYZ',{0:m.math('MULTIPLY',ang,3.),1:m.math('MULTIPLY',R,2.)}); fib=m.noise(5.,4,.7,vec=cv.outputs[0])
    irisc=m.mix(m.ramp(R,(size*.35,0.),(size*.95,1.)),iris[0],iris[1]); irisc=m.mix(m.ramp(fib,(.35,.0),(.7,.8)),irisc,tuple(min(1,k*2.2) for k in iris[0]))
    e=m.math('SQRT',m.math('ADD',m.math('POWER',m.math('DIVIDE',m.math('ABSOLUTE',X),pupil[0]),2.),m.math('POWER',m.math('DIVIDE',m.math('ABSOLUTE',Y),pupil[1]),2.)))
    pu=m.ramp(e,(.85,0.),(1.,1.)); ir=m.math('MULTIPLY',m.ramp(R,(size*.92,1.),(size,0.)),front); limb=m.ramp(R,(size*.75,1.),(size*.98,.15))
    vein=m.ramp(m.noise(9/r*.2,6,.7,1.5),(.45,0.),(.6,.5)); sc=m.mix(vein,sclera,tuple(k*.6 for k in sclera))
    col=m.mix(ir,sc,m.mix(pu,(0.002,.002,.002),m.mix(limb,(.01,.01,.01),irisc))); m.set(Base_Color=col,Roughness=.25,Coat_Weight=1.,Coat_Roughness=.02,Subsurface_Weight=.0)
    if glow: m.set(Emission_Color=irisc,Emission_Strength=m.math('MULTIPLY',m.math('MULTIPLY',ir,pu),glow))
    return o
