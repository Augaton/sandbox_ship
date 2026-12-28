LOW=dict(off=3.0,far=9.,rise=-2.2,gaze=(0,0,-2.6))
EX='expression/units/caucasian/'
def head(R,E):
    c=(E[0][0]+E[1][0])/2; return c,R-c
def klaed(v,p,R,P,F,U,pose,war):
    E=sc.eyes(v); c,q=head(R,E); x,y,z=q.T; ax=np.abs(x); face=S(-1.9,-1.2,z)
    N=sc.normals(P,F); up=S(.12,.5,z); d=np.zeros(len(R))
    crest=G(x,.085)*S(.25,.6,z)*.13; d+=crest
    for i,k in enumerate((.26,.47,.68)):
        a=ax-(k+.10*(z-.3)); d+=G(a,.05)*S(.32+.05*i,.6,z)*(.085-.012*i)
    brow=G(z-(.27+.10*ax),.11)*S(.95,.6,ax)*S(.9,-.2,y)*S(.05,.2,ax+.08); d+=brow*.10
    d+=G(z+.42-.35*ax,.07)*S(.3,.5,ax)*S(1.0,.7,ax)*.06*S(1.2,0,y)
    for k in(-1.15,-1.3,-1.45): d+=G(z-k,.035)*S(.6,.2,ax)*S(.6,-.2,y)*.03
    V=P+N*d[:,None]; 
    m,lum=skin('hide','skin_old_african_male_bare.jpg'); big=m.noise(1.6,6,.6); fine=m.noise(26.,5,.65); vor=m.voro(13.,'DISTANCE_TO_EDGE',vec=m.n('VectorMath',{0:m.pos(),1:m.n('TexNoise',{'Scale':4.,'Vector':m.pos()}).outputs[1]},operation='ADD').outputs[0]); crack=m.ramp(vor,(0.,0.),(.10,1.))
    base=m.mix(m.ramp(big,(.35,0.),(.65,1.)),(.20,.035,.022),(.42,.105,.055)); base=m.mix(m.ramp(lum,(.05,.75),(.45,0.)),base,(.045,.012,.012)); bone=m.at('bone'); base=m.mix(m.math('MULTIPLY',bone,.75),base,(.055,.04,.036)); base=m.mix(m.math('MULTIPLY',m.at('paint'),m.ramp(m.noise(11.,6,.75),(.40,0.),(.52,.85))),base,(.62,.55,.45))
    m.set(Base_Color=base,Roughness=m.math('ADD',.36,m.math('MULTIPLY',fine,.25)),Subsurface_Weight=.25,Subsurface_Radius=(.12,.03,.015),Subsurface_Scale=.5,Specular_IOR_Level=.5).bump((crack,.008),(fine,.012),(lum,.03))
    o=sc.quads('head',V,F,m.m,U); bl.attr(o,'bone',np.clip(d/.075,0,1)*face)
    paint=((G(x-.36,.035)+G(x-.47,.03))*S(-.95,-.55,z)*S(.75,.55,z)*S(.6,.1,y)); bl.attr(o,'paint',S(.35,.6,paint))
    look=np.array([1.2,c[1]-15,c[2]+.2])+np.array(pose.get('gaze',(0,0,0))); hot=2.2 if war else .8
    for i,(e,r) in enumerate(E): sc.eyeball(f'eye{i}',e+[0,.3*(pose.get('shut')),0],r,look,((1.,.42,.05),(.7,.08,.01)),(.10,.03,.02),hot,(.07,.26),.60)
    teeth(p,(.62,.5,.34))
    h=Mat('horn'); al=h.at('along'); rg=h.n('TexWave',{'Scale':1.}).outputs[0]; nz=h.noise(9.,8,.7)
    h.set(Base_Color=h.mix(h.ramp(al,(0.,0.),(.85,1.)),h.mix(nz,(.03,.02,.017),(.13,.085,.06)),(.34,.25,.17)),Roughness=.42).bump((nz,.02))
    rings=lambda t,th:1+.045*np.sin(t*95)*(1-t)+.03*np.sin(3*th+t*5)
    for s in(-1,1):
        b=c+np.array([s*.74,.35,.72]); sc.tube(f'horn{s}',sc.bez([b-np.array([s*.2,0,.12]),b+[s*.80,.05,.05],b+[s*1.45,.10,.55],b+[s*1.05,-.25,1.75]],90),.25*(1-np.linspace(0,1,90)**1.5)+.004,h.m,40,rings)
        b=c+np.array([s*.80,.42,.36]); sc.tube(f'horb{s}',sc.bez([b-np.array([s*.15,0,0]),b+[s*.3,-.02,-.05],b+[s*.42,-.05,-.4],b+[s*.32,-.35,-.75]],50),.13*(1-np.linspace(0,1,50)**1.6)+.003,h.m,28,rings)
        for k,(a,l) in enumerate(((.30,.17),(.50,.20),(.68,.16))):
            i=np.argmin((q[:,0]-s*a)**2+(z-(.36+.1*a))**2+(q[:,1]>.6)*9); b=V[i]; n=N[i]; sc.tube(f'sp{s}{k}',sc.bez([b-n*.08,b+n*l*.6,b+n*l+[0,.05,l*.9]],16),np.linspace(.07,.003,16),h.m,16)
        i=np.argmin((q[:,0]-s*.30)**2+(z+1.38)**2+(q[:,1]>.5)*9); b=V[i]; n=N[i]; sc.tube(f'ch{s}',sc.bez([b-n*.06,b+n*.14,b+n*.24+[0,-.02,-.16]],16),np.linspace(.065,.003,16),h.m,16)
    armour_iron(R,F,c,war); return E
def armour_iron(R,F,c,war):
    N=sc.normals(R,F); q=R-c; ax=np.abs(q[:,0]); z=q[:,2]
    iron=rust('iron',(.17,.16,.155),1.,.45); dark=rust('dark',(.06,.057,.056),1.,.5,(.3,.27,.25)); red=rust('red',(.23,.02,.012),.35,.42,(.45,.4,.36),.7)
    hot=Mat('hot'); f=hot.noise(5.,6,.7); hot.set(Base_Color=(.02,.01,.01),Emission_Color=hot.ramp(f,(.3,(1.,.12,.01)),(.7,(1.,.5,.08))),Emission_Strength=9. if war else 5.)
    sc.shell('under',R,F,N,(z<-1.72-.12*np.clip(1-ax,0,1))*1.,.05,dark.m,.05)
    f1=S(-1.80,-1.86,z+.10*ax); 
    sc.shell('breast',R,F,N,((z<-2.05)&(z>-4.3)&(ax>.05)&(ax<1.75)&(q[:,1]<.9))*1.,.16,iron.m,.10,6,.03)
    sc.shell('back',R,F,N,((z<-2.0)&(ax<1.9)&(q[:,1]>1.0))*1.,.14,iron.m,.10,6,.03)
    sc.shell('strap',R,F,N,((z<-1.9)&(np.abs(ax-1.15)<.17)&(q[:,1]<1.2))*1.,.27,red.m,.05,6,.02)
    def ring(k,r0,r1,z0,z1,mat,front):
        def fn(u,t):
            a=u*2*np.pi; r=r0+(r1-r0)*t; f=np.cos(a); return (c[0]+np.sin(a)*r*1.12, c[1]+.98-f*r*.98, c[2]+z0+(z1-z0)*t+.18*f*(-1)*front-.10*f)
        return sc.grid('ring'+str(k),fn,96,8,mat,True,.10,0,.02),fn
    rv=[]
    for k,a in enumerate(((1.62,1.42,-2.62,-2.18,iron.m,.5),(1.42,1.20,-2.28,-1.86,dark.m,.8),(1.24,1.12,-1.98,-1.46,iron.m,1.15))):
        o,fn=ring(k,*a); rv+=[np.array(fn(u,.22)) for u in np.linspace(0,1,28,endpoint=False)] if k!=1 else []
    o,fn=ring(9,1.36,1.30,-2.12,-2.05,hot.m,.75)
    for s in(-1,1):
        m0=c+np.array([s*2.02,1.0,-2.95])
        for k in range(4):
            def fn(u,t,k=k):
                a=(u-.5)*2.5; b=.05+t*.62+k*.40; r=1.32-.05*k; return m0+np.array([s*np.sin(b)*r*1.05,-np.sin(a)*np.cos(b*.35)*r*1.02,np.cos(b)*np.cos(a*.75)*r*.98-.05*k])
            sc.grid(f'pl{s}{k}',fn,40,10,(red if k in(1,) else iron).m,False,.09,0,.02); rv+=[np.array(fn(u,.75))*1. for u in np.linspace(.08,.92,9)]
        for k in range(3):
            b=m0+np.array([s*(.1+.42*k),-.35,1.33-.16*k*k]); h=bpy.data.materials['horn']; sc.tube(f'ps{s}{k}',sc.bez([b-[0,0,.1],b+[s*.05,0,.2],b+[s*.2,.02,.5-.06*k]],20),np.linspace(.12,.004,20),iron.m,20)
    C=np.array([c[0],c[1]+1.,0]); sc.balls('rivets',[r+np.append((r-C)[:2]/max(np.linalg.norm((r-C)[:2]),.1)*.045,.03) for r in rv],.052,iron.m)
RACES={
 'klaed':dict(make=klaed,shut=.95,brow=1.6,open=1.15,glee=1.5,morph={'macrodetails/caucasian-male-old':.35,'macrodetails/african-male-young':.65,'macrodetails/universal-male-young-maxmuscle-averageweight':1.,'head/head-square':.7,'head/head-scale-horiz-incr':.4,'eyebrows/eyebrows-trans-down':.6,'eyebrows/eyebrows-trans-forward':.7,'eyebrows/eyebrows-angle-down':1.1,EX+'eye-@-closure':.14,EX+'eyebrows-@-down':.7,'chin/chin-width-incr':.9,'chin/chin-prominent-incr':.5,'chin/chin-bones-incr':.8,'cheek/*-cheek-bones-incr':.9,'cheek/*-cheek-volume-decr':.7,'nose/nose-compression-compress':.8,'nose/nose-scale-horiz-incr':.5,'nose/nose-flaring-incr':.7,'neck/neck-scale-horiz-incr':.6,'ears/*-ear-scale-decr':.6,'ears/*-ear-shape-pointed':1.,'mouth/mouth-scale-horiz-incr':.5,'mouth/mouth-angles-down':.6,'head/head-age-incr':.5},
  cam=dict(LOW,aim=(.10,-.36),lens=84),
  light=(1500,(1.,.86,.72),260,(.35,.5,.8),700,(.7,.8,1.),1400,(1.,.45,.2)),war=(1300,(1.,.55,.38),200,(.5,.2,.2),500,(1.,.5,.35),2200,(1.,.22,.06))),
}
def warp(R,P,fn): d=fn(R); return R+d,P+d
def nairan(v,p,R,P,F,U,pose,war):
    E=sc.eyes(v); c,q=head(R,E); x,y,z=q.T; ax=np.abs(x)
    k=S(.15,1.1,z)*S(-.4,.9,y+z*.5); R2=R+np.stack([-x*.06*k,k*.85,k*.34],1); P=P+(R2-R)
    N=sc.normals(P,F); d=np.zeros(len(R))
    line=lambda a,w:G(a,w)
    seam=line(ax-(.20+.32*S(.3,1.6,z)),.022)*S(.30,.5,z)+line(z+.30+.55*(ax-.5),.020)*S(.42,.55,ax)*S(1.05,.9,ax)*S(1.1,.6,y)+line(x,.018)*S(-1.02,-.95,z)*S(-.72,-.78,z)*S(.6,.2,y)
    seam=np.clip(seam,0,1); d-=seam*.018; d+=G(x,.16)*S(.35,.9,z)*.05
    V=P+N*d[:,None]
    m,lum=skin('pearl','skin_young_asian_female_bare.jpg'); big=m.noise(1.3,5,.55); fine=m.noise(40.,4,.6); fr=m.voro(34.)
    base=m.mix(m.ramp(big,(.35,0.),(.7,1.)),(.085,.15,.25),(.20,.29,.40)); base=m.mix(m.ramp(lum,(.12,.55),(.5,0.)),base,(.03,.05,.12)); base=m.mix(m.at('deep'),base,(.02,.04,.12)); base=m.mix(m.math('MULTIPLY',m.at('deep'),m.ramp(fr,(.25,.8),(.32,0.))),base,(.22,.42,.62)); base=m.mix(m.at('lip'),base,(.05,.07,.15))
    m.set(Base_Color=base,Roughness=m.math('ADD',.27,m.math('MULTIPLY',fine,.16)),Subsurface_Weight=.35,Subsurface_Radius=(.05,.07,.12),Subsurface_Scale=.6,Coat_Weight=.25,Coat_Roughness=.18,Sheen_Weight=.15,Emission_Color=(.25,.65,1.),Emission_Strength=m.math('MULTIPLY',m.at('seam'),6. if war else 3.)).bump((fine,.004),(lum,.012))
    o=sc.quads('head',V,F,m.m,U); bl.attr(o,'seam',S(.4,.9,seam)); bl.attr(o,'deep',np.clip(S(.55,1.25,z+.45*y)*S(.02,.3,ax+.1)*.8+S(-1.2,-1.8,z)*.35+.75*G(np.hypot((ax-abs(E[0][0][0]-c[0])-.04)/1.5,z-.03),.21)*S(.8,.3,y),0,1)); 
    lp=target_mask(p,U,V); bl.attr(o,'lip',lp)
    look=np.array([1.2,c[1]-15,c[2]+.2])+np.array(pose.get('gaze',(0,0,0)))
    for i,(e,r) in enumerate(E): sc.eyeball(f'eye{i}',e+[0,.30 if pose.get('shut') else .06,0],r*.985,look,((.05,.32,.75),(.003,.02,.09)),(.006,.008,.02),.7 if war else .12,(.40,.40),.93)
    teeth(p,(.85,.88,.92))
    tit=rust('tit',(.62,.66,.70),1.,.27,(.9,.92,.95),.03); dk=rust('dk',(.05,.065,.09),.9,.30,(.4,.45,.5),.1); gl=Mat('gl').set(Base_Color=(0.,0.,0.),Emission_Color=(.2,.6,1.),Emission_Strength=9. if war else 6.)
    Q=R-c
    NN=sc.normals(R,F); zz=Q[:,2]; aa=np.abs(Q[:,0])
    sc.shell('suit',R,F,NN,(zz<-2.0)*1.,.04,dk.m,.05,4)
    sc.shell('chest',R,F,NN,((zz<-2.35-.0*aa)&(zz>-4.4)&(aa>.10+.10*(zz<-3))&(aa<1.45)&(NN[:,1]<.15))*1.,.13,tit.m,.07,14,.03)
    zn=np.array([0,1.02,0])+c
    def coll(o0,h,fl,lo,wd):
        def fn(u,t):
            a=(u-.5)*2*np.pi*wd; b=(1-np.cos(a))/2; back=S(.15,1.,b); r=1.0+o0+fl*t**1.6*(.35+.65*back); return zn+np.array([np.sin(a+0)*r*1.06*1.,-np.cos(a)*r*.98-(1-back)*.30*(1-t),lo+t*(h[0]+(h[1]-h[0])*back)-.30*(1-back)])
        return fn
    f3=coll(-.27,(.42,.62),.10,-2.02,1.); sc.grid('col3',f3,120,12,dk.m,True,.05,1,.0)
    f1=coll(.10,(.35,1.75),.62,-2.10,.90); sc.grid('col1',f1,120,16,tit.m,False,.05,1,.0)
    f2=coll(.02,(.45,1.05),.18,-2.05,.93); sc.grid('col2',f2,120,12,dk.m,False,.05,1,.0)
    sc.tube('edge',[np.array(f1(u,1.0))+[0,0,.02] for u in np.linspace(.0,1.,120)],np.full(120,.028),tit.m,12); sc.tube('glow',[np.array(f2(u,1.0))+[0,0,.015] for u in np.linspace(.0,1.,120)],np.full(120,.016),gl.m,10)
    for s in(-1,1):
        m0=c+np.array([s*1.55,1.0,-2.98])
        for k in range(3):
            def fn(u,t,k=k):
                a=(u-.5)*2.3; b=.02+t*.95+k*.34; r=1.02-.045*k; pt=.30*np.exp(-(a/.55)**2)*t; return m0+np.array([s*(np.sin(b)*r*1.15+pt*.5),-np.sin(a)*np.cos(b*.4)*r*1.0,np.cos(b)*np.cos(a*.7)*r*.85-.03*k-pt*.2])
            sc.grid(f'pl{s}{k}',fn,48,16,(dk if k==1 else tit).m,False,.045,1)
        sc.tube(f'pg{s}',[np.array(m0)+np.array([s*np.sin(.62)*1.19,-np.sin(a)*np.cos(.25)*1.03,np.cos(.62)*np.cos(a*.7)*.90]) for a in np.linspace(-.95,.95,50)],np.full(50,.014),gl.m,8)
        b0=c+np.array([s*.80,.72,.05]); sc.tube(f'fin{s}',sc.bez([b0+[0,-.18,-.34],b0+[s*.06,.1,.25],b0+[s*.10,.95,.75],b0+[-s*.12,2.1,1.05]],70),(.15*np.sin(np.linspace(.35,np.pi,70))**.8+.004),tit.m,24,None,.34)
        sc.balls(f'node{s}',[b0+[s*.07,-.12,-.18]],.085,gl.m)
    return E
def target_mask(p,U,V):
    i,d=body.target('mouth/mouth-upperlip-volume-incr'); i2,d2=body.target('mouth/mouth-lowerlip-volume-incr'); w=np.zeros(20000); w[i]+=np.linalg.norm(d,axis=1)/np.linalg.norm(d,axis=1).max(); w[i2]+=np.linalg.norm(d2,axis=1)/np.linalg.norm(d2,axis=1).max()
    sel=np.where(w[:13380]>.25)[0]; from scipy.spatial import cKDTree
    q=co(p[sel]); dist,k=cKDTree(q).query(V,k=4); return np.clip((w[sel][k]*np.exp(-(dist/.05)**2)).sum(1)/1.2,0,1)
RACES['nairan']=dict(make=nairan,shut=1.15,open=.75,rage=.45,glee=.62,morph={'macrodetails/asian-female-young':.5,'macrodetails/caucasian-female-young':.5,'macrodetails/universal-female-young-averagemuscle-minweight':1.,'eyes/*-eye-scale-incr':1.7,EX+'eye-@-slit':.45,EX+'eye-@-closure':.26,'eyes/*-eye-height2-incr':-.2,'eyes/*-eye-corner2-up':1.6,'eyebrows/eyebrows-trans-forward':.5,'eyebrows/eyebrows-angle-up':-.4,'eyes/*-eye-trans-out':.35,'nose/nose-scale-horiz-decr':.7,'nose/nose-volume-decr':.6,'nose/nose-scale-vert-incr':.3,'cheek/*-cheek-bones-incr':.9,'cheek/*-cheek-volume-decr':.6,'chin/chin-width-decr':.6,'head/head-invertedtriangular':.7,'ears/*-ear-scale-decr':1.6,'neck/neck-scale-vert-incr':.9,'neck/neck-scale-horiz-decr':.4,'mouth/mouth-scale-horiz-decr':.35,'head/head-scale-vert-incr':.3},
  cam=dict(LOW,aim=(.10,-.12),lens=80),light=(1250,(.95,.95,1.),260,(.4,.6,1.),900,(.8,.9,1.),1500,(.3,.6,1.)),war=(1100,(.8,.86,1.),200,(.5,.3,.5),700,(.8,.85,1.),2200,(.9,.25,.3)))
def nautolan(v,p,R,P,F,U,pose,war):
    E=sc.eyes(v); c,q=head(R,E); x,y,z=q.T; ax=np.abs(x); face=S(-1.9,-1.2,z)
    k=S(.1,.9,z); nose=G(x,.30)*G(z+.34,.30)*S(.25,-.25,y)
    R2=R+np.stack([x*.20*k*S(-.6,.4,y),k*.30*S(0,1,y),k*.16],1); R2[:,1]+=nose*.05; P=P+(R2-R); P0=P
    N=sc.normals(P,F); rng=np.random.default_rng(4); d=np.zeros(len(R))
    from scipy.spatial import cKDTree
    cand=np.where((z>-1.6)&((z>.38+.1*ax)|(y>.45)|((ax>.62)&(y>.1))))[0]; pk=[]; 
    for i in rng.permutation(cand):
        if all(np.linalg.norm(R[i]-R[j])>.17 for j in pk): pk.append(i)
        if len(pk)>150: break
    size=rng.uniform(.045,.085,len(pk)); dist,j=cKDTree(R[pk]).query(R,k=3); bump=np.maximum.reduce([np.clip(1-(dist[:,a]/size[j[:,a]])**2,0,1)**.6*size[j[:,a]]*.55 for a in range(3)]); d+=bump
    for s in(.30,.56): d+=G(ax-s*(1-.25*z),.05)*S(.45,.7,z)*.05
    d+=G(np.hypot((ax-abs(E[0][0][0]-c[0]))/1.25,z)-.31,.05)*S(.7,.1,y)*.035
    for a in range(4): d-=G(z+1.25+.17*a+.25*(y-.3),.03)*S(.45,.6,ax)*S(1.0,.7,y)*S(-.2,.05,y)*.06
    N0=sc.normals(R2,F); V0=R2+N0*d[:,None]; V=P+N*d[:,None]; glowers=np.array(pk)[(rng.random(len(pk))<.45)]; dg=cKDTree(R[glowers]).query(R)[0]
    m,lum=skin('wet','skin_old_asian_male_bare.jpg'); big=m.noise(1.5,6,.6); fine=m.noise(30.,5,.6); vo=m.voro(16.,'SMOOTH_F1')
    base=m.mix(m.ramp(big,(.36,0.),(.64,1.)),(.018,.075,.045),(.10,.24,.10)); base=m.mix(m.ramp(m.noise(5.,7,.7,1.2),(.52,0.),(.60,.85)),base,(.012,.035,.035)); base=m.mix(m.at('pale'),base,(.42,.46,.24)); base=m.mix(m.ramp(lum,(.05,.6),(.4,0.)),base,(.01,.03,.025)); base=m.mix(m.at('spot'),base,(.35,.8,.45))
    m.set(Base_Color=base,Roughness=m.math('ADD',.27,m.math('MULTIPLY',fine,.28)),Subsurface_Weight=.4,Subsurface_Radius=(.04,.12,.05),Subsurface_Scale=.7,Coat_Weight=.3,Coat_Roughness=.2,Emission_Color=(.2,1.,.45),Emission_Strength=m.math('MULTIPLY',m.at('spot'),2.6 if war else 1.3)).bump((vo,.012),(fine,.008),(lum,.02))
    o=sc.quads('head',V,F,m.m,U); bl.attr(o,'spot',np.clip(1-dg/.05,0,1)**.7*(z>-1.5)); bl.attr(o,'pale',np.clip(S(-.55,-1.0,z)*S(.7,.1,y)*S(.7,.3,ax)*.7+S(-1.1,-1.7,z)*S(.6,.0,y)*.5,0,.8))
    look=np.array([1.2,c[1]-15,c[2]+.2])+np.array(pose.get('gaze',(0,0,0)))
    for i,(e,r) in enumerate(E): sc.eyeball(f'eye{i}',e+[0,.3*(pose.get('shut')),0],r*1.03,look,((.95,.75,.12),(.25,.35,.03)),(.03,.05,.02),1.3 if war else .22,(.42,.13),.80)
    teeth(p,(.5,.5,.34))
    fm=Mat('frill'); al=fm.at('ray'); ed=fm.at('rim'); mix=fm.mix(ed,(.03,.16,.10),(.75,.22,.12)); mix=fm.mix(al,mix,(.02,.06,.04)); fm.set(Base_Color=mix,Roughness=.25,Subsurface_Weight=.6,Subsurface_Radius=(.12,.08,.04),Subsurface_Scale=.5,Coat_Weight=.5,Transmission_Weight=.0,Emission_Color=(.9,.3,.12),Emission_Strength=fm.math('MULTIPLY',ed,.12))
    for s in(-1,1):
        for lay,(ln,a0,a1,oy) in enumerate(((1.05,-1.05,1.15,.55),(.72,-.95,.75,.34))):
            nu=140; nv=30; b0=c+np.array([s*.86,oy,-.12])
            def fn(u,t):
                a=a0+(a1-a0)*u; ray=np.cos(u*np.pi*2*7); L=ln*(.72+.28*np.sin(np.pi*min(1,u*1.05)))*(1+.10*ray); r=t*L; flare=.55+.10*lay; wav=.05*ray*t
                return b0+np.array([s*(np.cos(a)*r*flare+.10*t),r*.62+wav-.10*np.sin(np.pi*t),np.sin(a)*(.32+r)])
            o=sc.grid(f'fr{s}{lay}',fn,nu,nv,fm.m,False,.018,1); uu=np.repeat(np.linspace(0,1,nu),nv); tt=np.tile(np.linspace(0,1,nv),nu); bl.attr(o,'ray',S(.75,1.,np.cos(uu*np.pi*14))*(1-tt*.4)); bl.attr(o,'rim',S(.55,1.,tt+.12*np.sin(uu*90)*.3))
            for r_ in range(8):
                u=min(1,max(0,r_/7)); sc.tube(f'ry{s}{lay}{r_}',[np.array(fn(u,t)) for t in np.linspace(0,1.06,24)],np.linspace(.035,.007,24),m.m,10)
    i,_=body.target('mouth/mouth-lowerlip-volume-incr'); lipz=co(v[i])[:,2].mean()-c[2]; tm=m
    for s in(-1,1):
        for k_,(a,zz,l,r0) in enumerate(((.42,.10,1.25,.075),(.30,-.22,.95,.062),(.14,-.36,1.05,.07),(.55,-.10,.8,.05))):
            t0=np.argmin((q[:,0]-s*a)**2+(z-(lipz+zz))**2+(y>.55)*9); g=V[t0]-V0[t0]; n=N0[t0]; b=V0[t0]+g*[.3,.3,.8]; sw=.10*np.sin(k_*2.1+s)
            pt=sc.bez([V[t0]-n*.07,V0[t0]+g*[.6,.6,1.]+n*.22+[s*.05,0,0],b+[s*(.22+sw),-.28,-.45*l],b+[s*(.02+sw*2),-.18,-1.0*l],b+[s*(.28-sw),-.30,-1.22*l]],60); o=sc.tube(f'bb{s}{k_}',pt,r0*(1-np.linspace(0,1,60)**2.2)+.012,m.m,18,lambda t,th:1+.05*np.sin(t*70)); bl.attr(o,'spot',np.repeat(S(.90,.97,np.linspace(0,1,60)),18).tolist()+[1.]); bl.attr(o,'pale',np.append(np.repeat(np.linspace(.1,.55,60),18),.5))
    ch=rust('chit',(.055,.075,.05),.0,.24,(.30,.32,.18),.5); ch.set(Coat_Weight=.6,Coat_Roughness=.12); rb=rust('rib',(.13,.12,.06),0.,.3,(.4,.38,.22),.5); gl=Mat('gl').set(Base_Color=(0.,.05,.02),Emission_Color=(.15,1.,.4),Emission_Strength=6. if war else 3.5)
    NN=sc.normals(R,F); Q=R-c; zz=Q[:,2]; aa=np.abs(Q[:,0])
    off=.10+.05*np.sin(zz*13+aa*3)**2
    sc.shell('ches',R,F,NN,((zz<-1.95+.10*aa))*1.,off,ch.m,.06,4,.0)
    sc.shell('ster',R,F,NN,((zz<-2.25)&(aa<.62+.18*np.sin(zz*6))&(Q[:,1]<.8))*1.,.24+.04*np.cos(zz*16),rb.m,.09,5,.03)
    for s in(-1,1):
        m0=c+np.array([s*1.98,1.0,-2.98])
        for k_ in range(5):
            def fn(u,t,k_=k_):
                a=(u-.5)*2.5; b=-.25+t*.55+k_*.33; r=1.22-.05*k_+.07*np.sin(np.pi*t); tooth=.10*abs(np.sin(u*np.pi*4))*t; return m0+np.array([s*(np.sin(b)*r+tooth),-np.sin(a)*np.cos(b*.4)*r*1.02,np.cos(b)*np.cos(a*.75)*r*.95-tooth])
            sc.grid(f'pl{s}{k_}',fn,64,12,ch.m if k_%2 else rb.m,False,.07,1)
        for k_ in range(5):
            b=c+np.array([s*(.70+.24*k_),.55-.02*k_,-1.95-.05*k_*k_]); sc.tube(f'th{s}{k_}',sc.bez([b-[0,0,.25],b+[s*.02,-.05,.2],b+[s*.16,-.02,.48-.03*k_]],24),np.linspace(.13,.006,24),rb.m,18)
    sc.balls('gems',[c+np.array([s*(.62+.27*k_),-.02+.13*k_-(.0),-2.42-.10*k_]) for s in(-1,1) for k_ in range(3)],.07,gl.m)
    return E
RACES['nautolan']=dict(shut=0.95,make=nautolan,brow=1.6,open=.9,morph={EX+'eye-@-closure':0.16,'macrodetails/african-male-young':.6,'macrodetails/asian-male-old':.4,'macrodetails/universal-male-young-averagemuscle-averageweight':1.,'eyes/*-eye-scale-incr':1.5,'eyes/*-eye-trans-out':1.2,'eyes/*-eye-height2-incr':.8,'nose/nose-scale-depth-decr':1.4,'nose/nose-compression-compress':1.,'nose/nose-scale-vert-decr':.8,'nose/nose-volume-decr':1.,'mouth/mouth-scale-horiz-incr':1.3,'mouth/mouth-lowerlip-volume-incr':.5,'mouth/mouth-angles-down':.7,'head/head-scale-horiz-incr':.7,'head/head-round':.4,'ears/*-ear-scale-decr':2.,'chin/chin-prominent-decr':.6,'neck/neck-scale-horiz-incr':.9,'cheek/*-cheek-bones-incr':.8},
  cam=dict(LOW,aim=(.10,-.36),lens=82),light=(1300,(.92,1.,.88),260,(.2,.6,.5),800,(.7,1.,.85),1500,(.25,1.,.55)),war=(1100,(1.,.9,.6),200,(.4,.3,.1),600,(.9,1.,.6),2200,(1.,.4,.1)))
