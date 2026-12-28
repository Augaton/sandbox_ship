from scipy.spatial import cKDTree as tree
TAU=2*np.pi
def unit(v): v=np.array(v,float); return v/max(np.linalg.norm(v),1e-9)
def frame(n,up=(0,0,1)):
    n=unit(n); a=np.cross(up,n); a=unit(a if np.linalg.norm(a)>1e-3 else np.cross((0,1,0),n)); return a,np.cross(n,a),n
def box(name,at,size,mat,n=(0,-1,0),up=(0,0,1),bev=.02,taper=1.):
    a,b,k=frame(n,up); w,h,d=np.array(size)/2; V=[np.array(at)+a*i*w*(taper if j>0 else 1)+b*j*h+k*l*d for i in(-1,1) for j in(-1,1) for l in(-1,1)]
    o=bl.mesh(name,V,[[0,1,3,2],[4,6,7,5],[0,4,5,1],[2,3,7,6],[0,2,6,4],[1,5,7,3]],mat,smooth=False)
    if bev: x=o.modifiers.new('b','BEVEL'); x.width=bev; x.segments=2
    return o
def ring(name,at,n,r,w,mat,seg=36,sx=1.): a,b,_=frame(n); return sc.tube(name,[np.array(at)+a*np.cos(t)*r*sx+b*np.sin(t)*r for t in np.linspace(0,TAU,seg)],np.full(seg,w),mat,10)
def spike(name,b,mid,tip,r,mat,flat=1.,curve=1.7,seg=18,rib=0.): t=np.linspace(0,1,36); return sc.tube(name,sc.bez([b,mid,tip],36),r*(1-t**curve)+.004,mat,seg,(lambda k,th:1+rib*np.sin(k*70)*(1-k)) if rib else None,flat)
def chain(name,pts,size,mat):
    P=np.array(pts,float); s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]; n=int(s[-1]/(size*1.45)); t=np.linspace(0,s[-1],n); Q=np.stack([np.interp(t,s,P[:,i]) for i in range(3)],1); T=np.gradient(Q,axis=0); VV=[]; FF=[]; th=np.linspace(0,TAU,12,endpoint=False); ph=np.linspace(0,TAU,6,endpoint=False)
    for i in range(n):
        k=unit(T[i]); a=unit(np.cross(k,(0,-1,.2) if i%2 else (1,0,.3))); o=np.cross(k,a); base=sum(len(v) for v in VV)
        VV.append(np.array([Q[i]+k*np.cos(u)*size+a*np.sin(u)*size*.6+(k*np.cos(u)+a*np.sin(u))*np.cos(v)*size*.24+o*np.sin(v)*size*.24 for u in th for v in ph])); FF+=[[base+x*6+y,base+((x+1)%12)*6+y,base+((x+1)%12)*6+(y+1)%6,base+x*6+(y+1)%6] for x in range(12) for y in range(6)]
    return bl.mesh(name,np.concatenate(VV),FF,mat)
def sag(a,b,d,n=40): a,b=np.array(a,float),np.array(b,float); return sc.bez([a,(a*2+b)/3+[0,-.05,-d],(a+b*2)/3+[0,-.05,-d],b],n)
def stack(name,b,tip,r,mat,glow,rim=None):
    b,tip=np.array(b,float),np.array(tip,float); k=unit(tip-b); L=np.linalg.norm(tip-b); prof=[(0,1.),(.12,1.),(.13,1.18),(.20,1.18),(.21,1.),(.55,.94),(.56,1.1),(.62,1.1),(.63,.94),(.88,.94),(.89,1.22),(1.,1.22)]
    o=sc.tube(name,[b+k*L*t for t,_ in prof]+[tip-k*.02],[r*q for _,q in prof]+[r*.95],mat,28); a,c_,_=frame(k); 
    ring(name+'r',tip,k,r*1.1,r*.16,rim or mat); sc.balls(name+'g',[tip-k*.01],r*.82,glow)
    for i in range(10): t=i/10*TAU; d=a*np.cos(t)+c_*np.sin(t); box(f'{name}v{i}',b+k*L*.75+d*r*.95,(r*.18,L*.17,.02),glow,d,k,0)
    return o
def skull(name,at,s,n,bone,dark):
    a,b,k=frame(n); at=np.array(at,float); B=lambda nm,p,r,m: sc.balls(name+nm,[at+(a*p[0]+b*p[1]+k*p[2])*s],r*s,m)
    B('c',(0,.18,-.10),.62,bone); B('f',(0,-.02,.18),.44,bone); B('l',(-.24,-.20,.30),.20,bone); B('r',(.24,-.20,.30),.20,bone)
    for i in(-1,1): B(f'e{i}',(.21*i,.08,.50),.155,dark); B(f'b{i}',(.24*i,.28,.44),.14,bone)
    box(name+'n',at+(b*-.14+k*.60)*s,(.12*s,.16*s,.1*s),dark,n,b,0,.3); box(name+'j',at+(b*-.46+k*.30)*s,(.46*s,.30*s,.42*s),bone,n,b,.05*s,1.2)
    for i in range(6): sc.tube(f'{name}t{i}',[at+(a*(i-2.5)*.082+b*-.30+k*.545)*s,at+(a*(i-2.5)*.082+b*-.52+k*.53)*s],[.042*s,.030*s],bone,8)
def bolts(name,pts,r,mat): return sc.balls(name,[np.array(p) for p in pts],r,mat)
def dome(at,s,r,tilt=0.,wide=1.,deep=1.02,high=.95,peak=0.):
    def fn(u,t,k=0.):
        a=(u-.5)*2.5; b=-.35+t*1.75; e=peak*np.exp(-(a/.35)**2); q=np.array([np.sin(b)*r*wide+e*np.sin(b),-np.sin(a)*np.cos(b*.35)*r*deep,np.cos(b)*np.cos(a*.75)*r*high+e*np.cos(b)*.7]); ct,st=np.cos(tilt),np.sin(tilt); x,z=q[0]*ct+q[2]*st,-q[0]*st+q[2]*ct; return np.array(at)+np.array([s*x,q[1],z])+unit([s*np.sin(b),-np.sin(a)*.6,np.cos(b)])*k
    return fn
def bulwark(name,fn,mats,trim,bolt,rows=((0,.36),(.33,.70),(.67,1.)),lift=.07,thick=.10,rivets=9,nu=48):
    for i,(t0,t1) in enumerate(rows):
        g=lambda u,t,i=i,t0=t0,t1=t1: fn(u,t0+(t1-t0)*t,lift*(len(rows)-1-i)+.03*t); sc.grid(f'{name}p{i}',g,nu,10,mats[i%len(mats)],False,thick,0,.02)
        sc.tube(f'{name}e{i}',[g(u,1.) for u in np.linspace(0,1,nu)],np.full(nu,thick*.62),trim,10); sc.tube(f'{name}f{i}',[g(u,.0) for u in np.linspace(0,1,nu)],np.full(nu,thick*.4),trim,8)
        if rivets: bolts(f'{name}b{i}',[fn(u,t0+(t1-t0)*.80,lift*(len(rows)-1-i)+.03+thick*.55) for u in np.linspace(.06,.94,rivets)],.042,bolt)
        for j,u in enumerate((.27,.50,.73)): a=[g(u,t)+0 for t in np.linspace(.12,.66,12)]; m_=unit(fn(u,(t0+t1)/2,1.)-fn(u,(t0+t1)/2,0.)); sc.tube(f'{name}s{i}{j}',[p+m_*thick*.52 for p in a],np.full(12,.013),MATS['seam'],6)
MATS={}
def bench():
    MATS.clear(); mk=lambda n,**k:MATS.__setitem__(n,Mat(n).set(**k).m)
    mk('seam',Base_Color=(.008,.007,.007),Roughness=.9); mk('bone',Base_Color=(.42,.35,.25),Roughness=.6); mk('soot',Base_Color=(.012,.010,.010),Roughness=.8)
    return MATS
class Face:
    def __init__(s,R,P,F,c):
        s.R,s.P,s.F,s.c=R,P,F,c; s.eye=None; s.q=R-c; s.o=bpy.data.objects['head']; n=len(s.o.data.vertices); v=np.empty(n*3,np.float32); s.o.data.vertices.foreach_get('co',v); s.V=v.reshape(-1,3).astype(float); s.N=sc.normals(s.V,F); s.push=np.zeros(n); s.still=0*R
    def carve(s,**k):
        x,y,z=s.q.T; ax=np.abs(x); fr=S(.75,.35,y); d=np.zeros(len(x)); g=lambda n:k.get(n,0.)
        d-=g('hollow')*G(ax-.56+.10*(z+.75),.15)*G(z+.78,.30)*S(1.,.5,y)*.16
        d+=g('bones')*G(z+.34-.35*(ax-.5),.09)*S(.34,.50,ax)*S(.95,.80,ax)*S(1.,.6,y)*.10
        d-=g('folds')*(G(ax-(.20-.42*(z+.42)),.030)*S(-1.05,-.92,z)*S(-.40,-.50,z)+G(ax-(.36-.30*(z+.8)),.022)*S(-1.18,-1.05,z)*S(-.62,-.74,z)*.7)*fr*.055
        d-=g('frown')*(G(ax-.075,.026)*S(.04,.12,z)*S(.46,.34,z)+G(z+.05+.25*ax,.024)*S(.20,.12,ax)*.8)*fr*.055
        d-=g('lines')*sum(G(z-(.42+.115*i+.05*np.cos(ax*5+i)),.020) for i in range(4))*S(.60,.40,ax)*fr*.035
        d-=g('bags')*sum(G(np.hypot((ax-.42)/1.25,z-.03)-(.24+.065*i),.016)*S(.05,-.05,z) for i in range(3))*fr*.030
        d-=g('crow')*sum(G(z-.03-(i-1)*.55*(ax-.62),.014) for i in range(4))*S(.64,.70,ax)*S(.88,.78,ax)*S(.9,.6,y)*.03
        w=x+.10*np.sin(z*5.+y*3); u=z+.12*np.sin(x*6+y*4); d+=g('veins')*(G(np.sin(w*5.+2.2*np.sin(u*2.6)),.10)*S(.5,.75,ax+.4*np.clip(z,0,1))*S(-.2,.1,z+.3)+G(np.sin((x*1.2+y)*6+1.8*np.sin(z*3.2)),.10)*S(-1.3,-1.6,z))*.028
        d+=g('cords')*G(ax-(.30-.10*(z+1.8)),.055)*S(-1.32,-1.55,z)*S(.8,.4,y)*.085
        for a,b,w_,h in k.get('scars',()):
            a,b=np.array(a),np.array(b); t=np.clip(((x-a[0])*(b-a)[0]+(z-a[1])*(b-a)[1])/((b-a)@(b-a)),0,1); r=np.hypot(x-a[0]-t*(b-a)[0]+.012*np.sin(t*23),z-a[1]-t*(b-a)[1]); m=S(.8,.4,y); d-=(G(r,w_)-.75*G(r-w_*1.9,w_*.8))*h*m
        s.push+=d
    def done(s): V=s.V+s.N*s.push[:,None]; s.o.data.vertices.foreach_set('co',V.astype(np.float32).ravel()); s.o.data.update(); s.V=V
    def at(s,x,z,y=.7): i=np.argmin((s.q[:,0]-x)**2+(s.q[:,2]-z)**2+(s.q[:,1]>y)*9); return s.V[i],s.N[i]
    def slip(s,x,z,y=.7): i=np.argmin((s.q[:,0]-x)**2+(s.q[:,2]-z)**2+(s.q[:,1]>y)*9); return s.P[i]-s.R[i]-s.still[i]
    def cap(s,name,mask,off,mat,thick=.05,soft=3,bevel=.012): return sc.shell(name,s.V,s.F,s.N,mask(*s.q.T)*1.,off,mat,thick,soft,bevel)
def might_klaed(f,c,war,M):
    iron,dark,red,horn,hot=(bpy.data.materials[k] for k in('iron','dark','red','horn','hot')); bone=M['bone']
    f.carve(hollow=.9,bones=.8,folds=1.1,frown=1.4,lines=1.,bags=1.,crow=1.,veins=1.,cords=1.,scars=(((-.50,.30),(-.30,-.62),.020,.045),((-.62,-.30),(-.34,-.48),.016,.03),((.10,-1.02),(.30,-1.28),.018,.035))); f.done()
    for s in(-1,1):
        p,n=f.at(s*.30,-.93); spike(f'tk{s}',p-n*.10,p+n*.20+[s*.10,-.04,-.02],p+n*.12+[s*.12,-.02,.44],.080,bone,rib=.05); ring(f'tr{s}',p+n*.055+[s*.03,0,.04],(s*.2,-.3,1),.082,.016,iron)
        p,n=f.at(s*.13,-.95); spike(f'tj{s}',p-n*.06,p+n*.10,p+n*.05+[0,0,.17],.034,bone)
    p,n=f.at(0,-.50); ring('nose',p+[0,-.02,-.09],(0,-.55,.4),.105,.020,iron)
    for i,(z_,l) in enumerate(((.62,.34),(.86,.50),(1.05,.66),(1.16,.72))): p,n=f.at(0,z_,3.); d=unit(n+[0,.25,.55]); spike(f'crest{i}',p-n*.12,p+d*l*.5,p+d*l+[0,.18,.04],.10,horn,.42); box(f'cp{i}',p+n*.01,(.34,.20,.08),iron,n)
    for s in(-1,1):
        b=c+np.array([s*.74,.35,.72]); H=sc.bez([b-np.array([s*.2,0,.12]),b+[s*.80,.05,.05],b+[s*1.45,.10,.55],b+[s*1.05,-.25,1.75]],90)
        for i,w in((26,.262),(33,.250),(56,.190)): ring(f'hb{s}{i}',H[i],H[i+2]-H[i-2],w,.030,iron)
    for s in(-1,1):
        fn=dome(c+[s*2.30,1.05,-2.55],s,1.55,.10,1.12,1.0,1.02,.10); bulwark(f'bw{s}',fn,[iron,red,iron],dark,iron,lift=.10,thick=.13)
        for i,(u,t,l) in enumerate(((.30,.12,.95),(.52,.20,1.25),(.70,.12,.85),(.32,.55,.80),(.56,.60,1.0),(.76,.55,.7))): p=fn(u,t,.18); n=unit(fn(u,t,1.)-fn(u,t,0.)); spike(f'pk{s}{i}',p-n*.12,p+n*l*.62,p+n*l*.85+[s*.05,-.05,l*.42],.17,horn if i%2 else iron,rib=.03 if i%2 else 0); ring(f'pr{s}{i}',p,n,.18,.035,dark)
        for i,(dx,h) in enumerate(((1.42,.55),(1.98,.98),(2.52,.62))): stack(f'st{s}{i}',c+[s*dx,2.25,-2.6],c+[s*(dx+.16),2.45,h-.55],.21,dark,hot,iron)
    for s in(-1,1): skull(f'sk{s}',c+[s*1.72,-.72,-2.42],.36,(s*.25,-1,-.25),bone,M['soot'])
    skull('sk',c+[0,-.62,-2.95],.44,(0,-1,-.2),bone,M['soot'])
    for i in range(15): a=(i-7)/15*TAU*.62; p=c+np.array([np.sin(a)*1.30,.98-np.cos(a)*1.17,-1.62+.20*np.cos(a)*-1+.10]); d=np.array([np.sin(a)*.10,-np.cos(a)*.10,.30+.10*(i%2)]); spike(f'gz{i}',p-d*.4,p+d*.5,p+d,.075,iron,.5)
    for i,(a,b,d) in enumerate((((-1.35,-.30,-2.35),(1.35,-.30,-2.35),.75),((-1.6,-.25,-2.5),(.5,-.38,-2.5),.95))): chain(f'ch{i}',sag(c+a,c+b,d),.085,iron)
def might_nairan(f,c,war,M):
    tit,dk,gl=(bpy.data.materials[k] for k in('tit','dk','gl')); gold=rust('gilt',(.46,.36,.20),1.,.26,(1.,.9,.65),.2).m
    f.carve(hollow=1.,bones=.5,folds=.2,frown=.35,bags=.25,cords=1.,veins=.35,scars=(((.52,.05),(.60,-.62),.012,.022),)); f.done()
    strike('fin','node')
    p,n=f.at(0,.42); sc.balls('gm',[p+n*.03],.075,gl); ring('gmr',p+n*.02,n,.095,.020,gold)
    f.cap('diad',lambda x,y,z:(z>.52+.35*np.clip(.34-np.abs(x),0,1)*-1+.10*np.abs(x))&(z<.74+.30*np.exp(-(x/.20)**2))&(y<.9),.03,gold,.045,2,.01)
    f.cap('jaw',lambda x,y,z:(np.abs(x)>.52-.0*z)&(z<-.42-.55*(y-.2)+.30*(y>.4))&(z>-1.18+.55*(y-.2))&(y<.95)&(y>-.02),.03,tit,.045,3,.01)
    H=c+np.array([0,1.75,.10]); n_=9
    for i in range(n_):
        a=(i-(n_-1)/2)/(n_-1)*2.75; d=np.array([np.sin(a),.05,np.cos(a)]); l=2.15-.42*abs(a)+(.25 if i%2==0 else -.12); b=H+d*.75; sc.tube(f'cr{i}',sc.bez([b,b+d*l*.5+[0,.12,0],b+d*l],40),(.17*np.sin(np.linspace(.30,np.pi,40))**.7+.004),tit if i%2==0 else dk,20,None,.22); sc.tube(f'cl{i}',[b+d*t+[0,-.055,0] for t in np.linspace(.25,l*.72,20)],np.full(20,.014),gl if i%2==0 else gold,8)
    for k,(r,w,m) in enumerate(((1.02,.055,gold),(1.18,.030,tit),(1.42,.022,gl))): sc.tube(f'ha{k}',[H+np.array([np.sin(a)*r,-.06,np.cos(a)*r]) for a in np.linspace(-2.1,2.1,90)],np.full(90,w),m,10)
    for i in range(13): a=(i-6)/6*1.95; H_=H+np.array([np.sin(a)*1.10,-.12,np.cos(a)*1.10]); sc.balls(f'hj{i}',[H_],.055 if i%3 else .085,gold if i%3 else gl)
    for s in(-1,1):
        for k in range(4):
            b=c+np.array([s*(1.35+.42*k),1.05+.12*k,-2.25-.22*k]); t=b+np.array([s*(1.05+.30*k),.55,1.95-.42*k]); m=b+np.array([s*(.15+.15*k),.05,1.25-.28*k]); sc.tube(f'wg{s}{k}',sc.bez([b-[0,0,.5],m,t],60),(.50*np.sin(np.linspace(.55,np.pi,60))**.75+.004),tit if k%2==0 else dk,28,None,.20); sc.tube(f'we{s}{k}',[q_+[0,-.12,0] for q_ in sc.bez([b-[0,0,.5],m,t],60)[8:50]],np.full(42,.018),gl if k%2==0 else gold,8)
        fn=dome(c+[s*1.95,.95,-2.95],s,1.25,.05,1.12,1.0,.95,.12); bulwark(f'bw{s}',fn,[tit,dk,tit],gold,gold,lift=.06,thick=.06,rivets=7)
        p=fn(.42,.30,.16); n=unit(fn(.42,.30,1.)-fn(.42,.30,0)); sc.balls(f'sg{s}',[p],.13,gl); ring(f'sr{s}',p,n,.17,.035,gold); ring(f'ss{s}',p,n,.25,.020,tit)
        for k in range(3): a,_=f.at(s*.80,-.02+.0*k,1.4); chain(f'jc{s}{k}',sag(c+[s*.30,-.36,.60-.02*k],c+[s*(.86),.25,-.05-.22*k],.14+.10*k,30),.026,gold)
    for k in range(6): r=.70+.02*k; sc.tube(f'nk{k}',[c+np.array([np.sin(a)*r*.98,.98-np.cos(a)*r*.98,-1.52-.115*k-.13*np.cos(a)]) for a in np.linspace(0,TAU,60)],np.full(60,.038),gold if k%3==0 else tit,10)
    for i in range(11): u=.08+.084*i; a=(u-.5)*TAU*.9; b=(1-np.cos(a))/2; p=c+np.array([np.sin(a)*1.42,1.02-np.cos(a)*1.30-(1-b)*.2,-1.95+1.5*S(.15,1.,b)-.3*(1-b)]); sc.balls(f'cb{i}',[p],.06,gold)
def strike(*names):
    for o in list(bpy.data.objects):
        if any(o.name.startswith(k) for k in names): bpy.data.objects.remove(o)
def mantle(c,s): return dome(c+[s*2.20,1.05,-2.60],s,1.50,.10,1.12,1.0,1.02,.10)
def root(fn,u,t,k=.15): p=fn(u,t,k); return p,unit(fn(u,t,1.)-fn(u,t,0.))
def might_nautolan(f,c,war,M):
    wet,ch,rb,gl,fr=(bpy.data.materials[k] for k in('wet','chit','rib','gl','frill')); bone=M['bone']; rng=np.random.default_rng(8)
    f.carve(hollow=.7,bones=.6,folds=.9,frown=1.3,lines=1.1,bags=1.2,crow=.6,veins=1.3,cords=.8,scars=(((-.62,.40),(-.38,-.30),.022,.045),)); f.done()
    for s in(-1,1):
        for k in range(6):
            p,n=f.at(s*(.05+.085*k),-.90+.012*k); spike(f'nt{s}{k}',p-n*.05,p+n*.09,p+n*.05+[0,-.01,.20-.05*(k%2)],.028,bone)
            p,n=f.at(s*(.09+.085*k),-.70+.0*k); spike(f'nu{s}{k}',p-n*.05,p+n*.08,p+n*.05+[0,-.01,-.15-.05*(k%2)],.024,bone)
    p,n=f.at(0,.72); q=sc.bez([p-n*.1,p+[.05,-.35,.95],p+[.10,-1.35,1.35],p+[.42,-1.25,.62]],70); sc.tube('lure',q,np.linspace(.085,.022,70),wet,14,lambda t,th:1+.10*np.sin(t*60)); sc.balls('bulb',[q[-1]],.15,gl)
    for k in range(5): spike(f'lf{k}',q[-1],q[-1]+[.10*np.cos(k*1.3),0,-.16],q[-1]+[.20*np.cos(k*1.3),.05*np.sin(k),-.36],.022,fr)
    for i in range(11):
        a=(i-5)/5*1.75; p,n=f.at(np.sin(a)*.72,.62+.45*np.cos(a),3.); d=unit([np.sin(a)*.95,.35,.55+.75*np.cos(a)]); l=.62+.55*np.cos(a*.8)+.16*(i%2); spike(f'cn{i}',p-d*.15,p+d*l*.55+[0,.12,0],p+d*l+[0,.10,.10],.115,rb if i%2 else bone,.6,1.4,18,.05)
        if i%2==0: b=p+d*l*.45; spike(f'cm{i}',b,b+d*.12+[.10*np.sign(a+.01),0,.08],b+[.24*np.sign(a+.01),0,.30],.055,bone)
    for s in(-1,1):
        for k,(x,l,o,r) in enumerate(((.50,1.9,.95,.13),(.33,2.2,.45,.115),(.62,1.5,1.45,.10))):
            p,n=f.at(s*x,-.98); g=f.slip(s*x,-.98); T=sc.bez([p-n*.08+[0,.05,-.02],p+n*.30+[s*.10,-.12,-.35],p-g*.8+[s*o*.8,-.55,-l*.75],p-g+[s*(o*.35),-.62,-l],p-g+[s*(o+.25),-.55,-l*.92]],80); t=sc.tube(f'gt{s}{k}',T,r*(1-np.linspace(0,1,80)**2.0)+.014,wet,18,lambda t,th:1+.06*np.sin(t*80)); bl.attr(t,'pale',np.append(np.repeat(np.linspace(.0,.6,80),18),.6)); sc.balls(f'gs{s}{k}',[T[i]+[0,-r*(1-(i/80)**2)*.92,0] for i in range(14,72,5)],np.array([.036*(1-i/110) for i in range(14,72,5)]),rb)
        fn=mantle(c,s); bulwark(f'bw{s}',fn,[ch,rb,ch],rb,bone,lift=.10,thick=.13,rivets=0)
        for i,(u,t,l) in enumerate(((.28,.10,1.0),(.46,.16,1.45),(.62,.14,1.2),(.78,.12,.8),(.35,.55,.8),(.55,.60,1.0),(.75,.55,.7))): p,n=root(fn,u,t); spike(f'pk{s}{i}',p-n*.12,p+n*l*.6+[0,0,.1],p+n*l*.75+[s*.18,.15,l*.55],.13,bone,.7,1.4,18,.05)
        B=[];r=[]
        for i in range(26): p,n=root(fn,rng.uniform(.1,.9),rng.uniform(.05,.95),.12+.05*rng.random()); w=rng.uniform(.05,.12); sc.tube(f'bn{s}{i}',[p,p+n*w*1.1,p+n*w*1.3],[w*1.25,w*.85,w*.72],bone if i%3 else rb,12); B.append(p+n*w*1.12); r.append(w*.62)
        sc.balls(f'bd{s}',B,np.array(r),M['soot']); sc.balls(f'pg{s}',[root(fn,u,.42,.20)[0] for u in(.2,.35,.5,.65,.8)],.085,gl)
def might_orghast(f,c,war,M):
    rock,gold,gl=(bpy.data.materials[k] for k in('rock','gold','gl')); iron=rust('iron',(.15,.14,.13),1.,.45).m
    f.carve(hollow=1.,bones=1.,folds=.8,frown=1.6,scars=(((-.60,.40),(-.25,-.50),.030,.06),)); f.done(); strike('jewel')
    for i,(x,z,w,l) in enumerate(((-.42,-1.00,.24,.50),(-.21,-1.10,.24,.80),(0,-1.13,.26,1.05),(.21,-1.10,.24,.74),(.42,-1.00,.24,.52))): p,n=f.at(x,z); box(f'brd{i}',p+[x*.10,-.10,-l*.36],(w,l,.26),rock,(x*.4,-1,-.12),(0,0,1),.035,1.); box(f'brg{i}',p+[x*.13,-.17,-l*.36-l*.40],(w*1.06,.09,.32),gold,(x*.4,-1,-.12),(0,0,1),.015)
    for s in(-1,1): p,n=f.at(s*.36,.40); box(f'brow{s}',p+n*.05+[0,0,-.03],(.60,.22,.26),rock,unit(n+[0,-.6,0]),(s*.34,0,1),.05)
    for i in range(9):
        a=(i-4)/4*1.95; p=c+np.array([np.sin(a)*.98,.45-np.cos(a)*1.06,.90]); 
        if i%2==0: spike(f'cs{i}',p,p+[np.sin(a)*.10,-.04,.5],p+[np.sin(a)*.16,.0,1.15+.35*(i==4)],.10,gold,.6)
    ring('sig',c+[0,-.70,.84],(0,-1,0),.15,.035,gold); sc.balls('sge',[c+[0,-.68,.84]],.11,gl)
    for s in(-1,1):
        T=c+np.array([s*2.45,1.05,-2.0])
        for k in range(4):
            r=1.02-.06*k; n_=9
            for i in range(n_): a=(i+.5*(k%2))/n_*TAU; d=np.array([np.sin(a),-np.cos(a),0]); box(f'tw{s}{k}{i}',T+d*r+[0,0,.42*k-.35],(TAU*r/n_*.97,.41,.34),rock,d,(0,0,1),.035)
        for i in range(8): a=(i+.5)/8*TAU; d=np.array([np.sin(a),-np.cos(a),0]); box(f'tc{s}{i}',T+d*.98+[0,0,1.42],(.40,.44,.30),rock,d,(0,0,1),.035)
        sc.tube(f'tb{s}',[T+[np.sin(a)*1.03,-np.cos(a)*1.03,1.12] for a in np.linspace(0,TAU,40)],np.full(40,.07),gold,10); sc.tube(f'tg{s}',[T+[np.sin(a)*.80,-np.cos(a)*.80,1.24] for a in np.linspace(0,TAU,40)],np.full(40,.09),gl,8)
        for i in range(3): a=(-.62+.62*i)*1.; d=np.array([np.sin(a),-np.cos(a),0]); box(f'tv{s}{i}',T+d*1.10+[0,0,.34],(.13,.44,.10),gl,d,(0,0,1),.02); box(f'tl{s}{i}',T+d*1.12+[0,0,.62],(.28,.10,.20),rock,d,(0,0,1),.02)
        for i,(dx,dz,w,h,t) in enumerate(((1.35,-2.05,.9,.7,.25),(3.15,-2.75,.95,1.1,.35),(1.55,-2.95,1.2,.8,.1),(2.75,-3.45,1.1,.9,.2))): box(f'sl{s}{i}',c+[s*dx,.0+.1*i,dz],(w,h,1.1),rock,(s*t,-1,.1),(-s*t*.4,0,1),.06)
        chain(f'cc{s}',sag(c+[s*.25,-.62,-2.55],c+[s*2.3,-.30,-2.10],.55),.10,iron)
    ring('seal',c+[0,-.85,-2.75],(0,-1,0),.40,.07,gold); box('sea',c+[0,-.80,-2.75],(.62,.62,.10),rock,(0,-1,0),(1,0,1),.02)
    for k,(w,h) in enumerate(((.17,.20),(.08,.10))): sc.tube(f'ru{k}',[c+[x*w,-.88,-2.75+z*h] for x,z in((-1,-1),(-1,1),(1,1),(1,-1),(-1,-1))],np.full(5,.024),gl,8)
def might_vahri(f,c,war,M):
    blade,gold,st,lea,clo,gl=(bpy.data.materials[k] for k in('blade','gold','steel','lea','clo','gl')); bone=M['bone']; rng=np.random.default_rng(6)
    f.carve(hollow=1.,bones=.8,folds=.25,frown=.9,bags=.4,cords=1.,veins=.5,scars=(((-.20,-.62),(-.52,-.98),.016,.035),((.12,.62),(.34,.30),.016,.03))); f.done(); strike('scarf','sf')
    e=f.q[:,0]; m=lambda x,y,z:(x<-.10)&(y<.95)&(z<.62)&(z>-.60+.30*(x+.8))&(np.hypot((x+.40)/1.25,z-.02)>.25)&~((x>-.30)&(z<.05)); f.cap('mask',m,.035,st,.045,2,.012)
    p,n=f.at(-.40,.03); h=unit([.30,-1,-.27]); ring('mk',f.eye[0]+h*.30,h,.29,.032,gold,40,1.05); ring('mk2',f.eye[0]+h*.36,h,.25,.014,gl,40,1.05)
    for i,(x,z) in enumerate(((-.16,.40),(-.40,.50),(-.66,.38),(-.80,.0),(-.72,-.32))): p,n=f.at(x,z,1.2); sc.balls(f'mb{i}',[p+n*.085],.035,gold)
    for k in range(3): a,n=f.at(-.70+.03*k,.30-.20*k,1.2); sc.tube(f'tb{k}',sc.bez([a+n*.05,a+n*.35+[-.10,0,.05],c+[-1.15,.7,-.6-.1*k],c+[-1.05,1.2,-1.9]],40),np.full(40,.045-.006*k),lea,10,lambda t,th:1+.12*np.sin(t*120))
    for s in(-1,1): p,n=f.at(s*.10,-.93); ring(f'lr{s}',p+n*.01+[0,0,-.01],(1,0,.2),.050,.012,gold)
    N=[c+np.array([np.sin(a)*1.05,.55-np.cos(a)*1.12,-1.95-.42*np.cos(a)**3]) for a in np.linspace(-1.5,1.5,17)]; sc.tube('cord',N,np.full(17,.022),lea,8)
    for i,p in enumerate(N): l=.24+.10*np.cos((i-8)/8*1.4)+.05*(i%2); spike(f'to{i}',p+[0,-.02,.03],p+[0,-.10,-l*.5],p+[.03*(-1)**i,-.03,-l],.052,bone if i%4 else gold,.7)
    for s in(-1,1):
        fn=mantle(c,s); bulwark(f'bw{s}',fn,[st,lea,st],gold,gold,lift=.08,thick=.09)
        for i in range(9): u=i/8; b=c+np.array([s*(1.05+1.75*u),1.25+.25*np.sin(u*3),-1.95-.55*u*u]); l=3.0-1.3*u; d=unit([s*(.35+1.0*u),.20,1.45-.80*u]); sc.tube(f'mf{s}{i}',sc.bez([b-d*.3,b+d*l*.5+[-s*.10,0,.06],b+d*l+[s*.30,.1,-.10]],44),.19*(np.sin(np.linspace(.5,np.pi,44))**.7)+.004,blade,16,None,.22); sc.tube(f'mr{s}{i}',[q+[0,-.05,0] for q in sc.bez([b-d*.3,b+d*l*.5+[-s*.10,0,.06],b+d*l+[s*.30,.1,-.10]],44)[4:38]],np.linspace(.022,.008,34),st,6); sc.tube(f'mw{s}{i}',[b+d*l*.10,b+d*l*.20],[.12,.11],gold if i%2 else lea,12)
        for i,(u,t,l) in enumerate(((.35,.45,.55),(.55,.45,.70),(.72,.45,.5))): p,n=root(fn,u,t); spike(f'pk{s}{i}',p-n*.1,p+n*l*.6,p+n*l*.8+[s*.1,-.1,l*.4],.11,st)
    skull('sk',c+[1.62,-.62,-2.45],.32,(.25,-1,-.15),bone,M['soot']); skull('sk2',c+[2.12,-.42,-2.72],.27,(.4,-1,-.15),bone,M['soot'])
    b=c+np.array([-1.15,1.75,-1.9]); d=unit([-.42,.10,1.]); sc.tube('gun',[b,b+d*1.1,b+d*1.12,b+d*2.0,b+d*2.02,b+d*2.55],[.16,.16,.11,.11,.15,.15],st,8); ring('gu1',b+d*1.1,d,.17,.035,gold); ring('gu2',b+d*2.55,d,.13,.03,gl); box('gub',b+d*.6+[-.12,-.10,0],(.18,.7,.18),lea,(0,-1,0),d,.03)
def might_aelith(f,c,war,M):
    cr,pale,gl,veil=(bpy.data.materials[k] for k in('gem','pale','gl','veil')); rng=np.random.default_rng(9)
    f.carve(hollow=.9,bones=.7,frown=.6,cords=.6); f.done(); strike('sg')
    def crystal(n,b,t,r): b,t=np.array(b,float),np.array(t,float); o=gem(n,b,t,r,cr,6,.70+.10*rng.random()); return o
    f.cap('visor',lambda x,y,z:(z>.30+.55*np.clip(.30-np.abs(x),-.1,1)*-1+.10)&(z<.62+.10*np.abs(x))&(y<.8),.035,pale,.05,2,.01)
    p,n=f.at(0,.50); gem('eye3',p+n*.02+[0,0,-.13],p+n*.10+[0,0,.20],.09,gl,6,.5)
    for i in range(11): a=(i-5)/5*1.35; p=c+np.array([np.sin(a)*.80,-.02+.40*abs(a),.72+.28*np.cos(a)]); d=unit([np.sin(a)*.8,-.04,1.1*np.cos(a)+.25]); crystal(f'kr{i}',p-d*.15,p+d*(.95-.38*abs(a)+.22*(i%2==0)),.085)
    for s in(-1,1):
        for i in range(8):
            u=i/7; b=c+np.array([s*(1.10+1.95*u),1.55-.45*u,-2.25-.70*u]); d=unit([s*(.18+.95*u),.12,1.5-.95*u]); l=2.55-1.25*u+(.45 if i%2==0 else -.25); crystal(f'wa{s}{i}',b-d*.4,b+d*l,.27-.07*u)
            for j in range(3): q=b+np.array([s*rng.uniform(-.2,.25),-.30-.12*j,rng.uniform(-.1,.2)]); e=unit(d+np.array([s*rng.uniform(-.3,.4),-.35,rng.uniform(-.2,.2)])); crystal(f'wb{s}{i}{j}',q-e*.2,q+e*l*rng.uniform(.22,.48),rng.uniform(.07,.14))
        fn=mantle(c,s); bulwark(f'bw{s}',fn,[veil,pale,veil],pale,gl,lift=.07,thick=.07,rivets=5)
        for i in range(12): p,n=root(fn,rng.uniform(.12,.88),rng.uniform(.1,.9),.05); crystal(f'pc{s}{i}',p-n*.15,p+n*rng.uniform(.35,.85)+[0,0,rng.uniform(0,.3)],rng.uniform(.07,.14))
    for i in range(16): a=rng.uniform(-1.9,1.9); r=rng.uniform(1.65,2.6); p=c+np.array([np.sin(a)*r,1.6+rng.uniform(-.3,.5),.25+np.cos(a)*r*.75]); d=unit([np.sin(a)+rng.uniform(-.3,.3),0,np.cos(a)+rng.uniform(-.2,.5)]); l=rng.uniform(.10,.24); gem(f'fl{i}',p-d*l,p+d*l*1.4,l*.36,gl if i%4==0 else cr,6,.4)
    [crystal(f'hs{i}',c+[np.sin(a)*.10,-.40,-2.72+np.cos(a)*.10],c+[np.sin(a)*.46,-.52,-2.72+np.cos(a)*.46],.075) for i,a in enumerate(np.linspace(0,TAU,9)[:-1])]; sc.balls('hrt',[c+[0,-.46,-2.72]],.13,gl)
def might_xyrr(f,c,war,M):
    om,cl,sh,dk,gl=(bpy.data.materials[k] for k in('omma','claw','shell','dark','gl')); rng=np.random.default_rng(12)
    f.carve(hollow=1.3,bones=1.1,folds=.7,frown=1.2,lines=.9,bags=.6,cords=1.2,veins=.5); f.done(); knots=lambda k:(lambda t,th:1+.13*np.abs(np.sin(t*np.pi*k))**.5)
    for i,(x,z,r) in enumerate(((.13,.36,.050),(.25,.30,.040),(.58,.46,.055),(.74,.20,.050),(.72,.02,.040),(.10,.84,.060))):
        for s in(-1,1): p,n=f.at(s*x,z,1.2); sc.balls(f'xe{s}{i}',[p+n*.005],r,om)
    for s in(-1,1):
        p,n=f.at(s*.50,-.86); T=sc.bez([p-n*.10,p+[s*.62,-.30,-.05],p+[s*.55,-.75,-.55],p+[-s*.18,-.72,-.70]],60); sc.tube(f'md{s}',T,.155*(1-np.linspace(0,1,60)**2.2)+.006,cl,20,knots(4))
        for i in range(5): q=T[18+8*i]; spike(f'mt{s}{i}',q,q+[-s*.10,-.02,.0],q+[-s*.20,-.04,-.05],.036,cl)
        for i in range(3): p,n=f.at(s*(.30-.10*i),-.92); spike(f'ft{s}{i}',p-n*.04,p+n*.10,p+n*.05+[0,-.02,-.20+.03*i],.032,cl)
        for k,(x,l) in enumerate(((1.35,1.),(2.15,.82))):
            b=c+np.array([s*x,2.1,-2.4-.2*k]); e=b+np.array([s*(.75+.55*k),-.15,3.55*l]); t=e+np.array([s*(.75+.3*k),-1.2,-1.75*l]); sc.tube(f'la{s}{k}',sc.bez([b,b+[s*.05,0,1.2*l],e-[s*.1,0,.2],e],40),np.linspace(.21,.15,40),sh,16,knots(3)); sc.balls(f'lj{s}{k}',[e],.20,dk); sc.tube(f'ls{s}{k}',sc.bez([e,e+[s*.65,-.40,.35],t+[s*.40,.25,.60],t],60),.21*(np.sin(np.linspace(.75,np.pi,60))**.8)+.005,cl,20,None,.36)
            Q=sc.bez([e,e+[s*.65,-.40,.35],t+[s*.40,.25,.60],t],60)
            for i in range(7): q=Q[8+6*i]; spike(f'lt{s}{k}{i}',q,q+[-s*.12,-.05,-.10],q+[-s*.20,-.08,-.24],.045,cl)
        fn=mantle(c,s); bulwark(f'bw{s}',fn,[sh,dk,sh],cl,gl,rows=((0,.27),(.24,.52),(.49,.76),(.73,1.)),lift=.09,thick=.13,rivets=0)
        for i in range(16): p,n=root(fn,rng.uniform(.08,.92),(i%4)*.25+.12); l=rng.uniform(.35,.85); spike(f'pk{s}{i}',p-n*.1,p+n*l*.6,p+n*l*.8+[s*.10,-.05,l*.42],.085,cl)
        for i in range(60): p,n=root(fn,rng.uniform(.05,.95),rng.uniform(.02,.98),.10); l=rng.uniform(.16,.34); d=unit(n+rng.uniform(-.35,.35,3)+[0,0,.2]); sc.tube(f'hr{s}{i}',[p,p+d*l*.6,p+d*l+[0,0,-.03]],[.011,.008,.002],dk,5)
        sc.balls(f'eg{s}',[c+[s*x,-.52+.06*abs(x),z] for x,z in((.34,-2.45),(.62,-2.62),(.30,-2.85),(.88,-2.42),(.60,-3.05))],np.array([.17,.15,.15,.12,.13]),om)
    for i in range(9): a=(i-4)/4*1.5; p,n=f.at(np.sin(a)*.62,.75+.30*np.cos(a),3.); d=unit([np.sin(a)*.9,.55,.35+.8*np.cos(a)]); l=.45+.55*np.cos(a); sc.tube(f'cp{i}',sc.bez([p-d*.15,p+d*l*.5,p+d*l+[0,.35,.05]],36),.17*(np.sin(np.linspace(.7,np.pi,36))**.8)+.005,sh if i%2==0 else cl,16,None,.4)
def might_mekhane(f,c,war,M):
    tit,dk,pur,rub,gl,hot=(bpy.data.materials[k] for k in('tit','dk','pur','rub','gl','hot')); gold=rust('gilt',(.40,.30,.18),1.,.28,(.9,.75,.5),.3).m
    f.carve(hollow=1.7,bones=1.5,folds=.0,frown=.8,cords=1.); f.done()
    for s in(-1,1):
        for k,(x0,z0,x1,z1,y) in enumerate(((.74,-.35,.42,-1.02,1.2),(.80,-.55,.55,-1.12,1.2))):
            a,n=f.at(s*x0,z0,y); b,m=f.at(s*x1,z1,y); a=a+n*.10; b=b+m*.08; k_=unit(b-a); L=np.linalg.norm(b-a); sc.tube(f'pi{s}{k}',[a,a+k_*L*.55],[.052,.052],dk,14); sc.tube(f'pj{s}{k}',[a+k_*L*.5,b],[.028,.028],gold,10); sc.balls(f'pb{s}{k}',[a,b],.060,tit)
        for i in range(4): p,n=f.at(s*(.07+.11*i),-1.02); box(f'vt{s}{i}',p+n*.012,(.045,.17,.03),bpy.data.materials['soot'],n,(0,0,1),0)
    for i,(x,z,r) in enumerate(((-.50,.42,.115),(-.27,.52,.080),(-.66,.24,.070),(-.42,.64,.060))): p,n=f.at(x,z,1.2); ring(f'ln{i}',p+n*.03,n,r,r*.30,dk); sc.balls(f'lo{i}',[p+n*.005],r*.80,gl); 
    for s in(-1,1):
        for k in range(5): a,n=f.at(s*(.25+.16*k),.95-.12*k,3.); b=c+np.array([s*(.9+.22*k),1.9,-2.0]); sc.tube(f'cv{s}{k}',sc.bez([a-n*.05,a+n*.55+[s*.10,.35,.10],b+[s*.45,.2,1.5-.2*k],b],60),np.full(60,.058-.006*k),rub if k%2 else dk,12,lambda t,th:1+.13*np.sin(t*170)); ring(f'cw{s}{k}',a+n*.03,n,.075,.022,gold)
        fn=mantle(c,s); bulwark(f'bw{s}',fn,[tit,dk,pur],tit,gold,lift=.10,thick=.11)
        for i,u in enumerate((.36,.62)): p,n=root(fn,u,.16,.12); sc.tube(f'rc{s}{i}',[p-n*.1,p+n*.22,p+n*.23,p+n*.30],[.27,.27,.31,.31],dk,24); ring(f'rd{s}{i}',p+n*.30,n,.25,.045,tit); sc.balls(f're{s}{i}',[p+n*.24],.19,gl); [box(f'rf{s}{i}{j}',p+n*.36,(.50,.030,.03),dk,n,(np.sin(j*1.047),0,np.cos(j*1.047)),0) for j in range(3)]
        for i in range(6): p,n=root(fn,.18+.13*i,.52,.16); box(f'vn{s}{i}',p,(.10,.30,.05),gl if i%2==0 else dk,n,(0,0,1),.01)
        for k,(x,h) in enumerate(((1.25,1.55),(1.95,1.05))):
            b=c+np.array([s*x,2.3,-2.4]); e=b+np.array([s*(.75+.4*k),0,h+1.0]); t=e+np.array([s*(.75-.2*k),-1.15,.42]); sc.tube(f'ar{s}{k}',[b,(b+e)/2,e],[.17,.13,.12],tit,14); sc.balls(f'aj{s}{k}',[b,e],.20,dk); sc.tube(f'as{s}{k}',[e,t],[.10,.075],dk,12); sc.tube(f'ap{s}{k}',[e+[0,-.1,.14],t+[0,.1,.10]],[.03,.03],gold,8); ring(f'aw{s}{k}',t,t-e,.12,.04,tit)
            d=unit(t-e); a_,b_,_=frame(d)
            for j in range(3): w=a_*np.cos(j*2.09)+b_*np.sin(j*2.09); spike(f'ac{s}{k}{j}',t+w*.06,t+w*.30+d*.22,t+w*.05+d*.62,.055,tit,.6)
            sc.balls(f'ag{s}{k}',[t+d*.04],.07,hot)
    hc=c+np.array([0,1.75,.35])
    for i in range(13): a=(i-6)/6*1.80; u=np.array([np.sin(a),0,np.cos(a)]); l=.62 if i%2==0 else .34; sc.tube(f'hb{i}',[hc+u*1.86,hc+u*(1.86+l*.5),hc+u*(1.86+l)],[.10,.12,.004],tit if i%2==0 else pur,4,None,.35)
    for i in range(3): box(f'cb{i}',c+[0,-.50,-2.42-.16*i],(.72-.10*i,.07,.10),gl,(0,-1,.1),(0,0,1),.01)
def ennoble(race,R,P,F,E,war,still):
    c=(E[0][0]+E[1][0])/2; g=globals().get('might_'+race)
    if g: f=Face(R,P,F,c); f.eye=[e for e,_ in E]; f.still=still; g(f,c,war,bench())
