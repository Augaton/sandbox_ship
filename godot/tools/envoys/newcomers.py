from scipy.spatial import cKDTree
def cells(R,gap,seed,flat=1.):
    rng=np.random.default_rng(seed); pk=[]; T=R*np.array([1,1,flat])
    for i in rng.permutation(len(R))[:6000]:
        if not pk or np.linalg.norm(T[pk]-T[i],axis=1).min()>gap: pk.append(i)
    dist,j=cKDTree(T[pk]).query(T,k=2); return dist[:,1]-dist[:,0],j[:,0],rng.random(len(pk))
def calm_zone(c,E,q): return S(.24,.62,np.minimum(*[np.linalg.norm((q+c-e)*[1,.6,1],axis=1) for e,_ in E]))*S(.30,.75,np.hypot(q[:,0]*.8,(q[:,2]+.80)*1.1)+(q[:,1]>.6)*9)
def flat_shade(o): o.data.polygons.foreach_set('use_smooth',np.zeros(len(o.data.polygons),bool)); return o
def gem(name,b,t,r,m,seg=6,waist=.62,flat=1.):
    b,t=np.array(b,float),np.array(t,float); s=np.array([0,.02,waist,.985]); return flat_shade(sc.tube(name,[b+(t-b)*k for k in s],[r*.8,r*.85,r,.012],m,seg,None,flat))
def look_at(c,pose): return np.array([1.2,c[1]-15,c[2]+.2])+np.array(pose.get('gaze',(0,0,0)))
def pads(c,at,mats,n,r0,wide,name='pl',arc=2.4,step=.36,thick=.09,bevel=.02,nu=40,ridge=0.):
    for s in(-1,1):
        m0=c+np.array([s*at[0],at[1],at[2]])
        for k in range(n):
            def fn(u,t,k=k):
                a=(u-.5)*arc; b=.04+t*.66+k*step; r=r0-.05*k; e=ridge*np.exp(-(a/.4)**2)*t; return m0+np.array([s*(np.sin(b)*r*wide+e),-np.sin(a)*np.cos(b*.35)*r*1.02,np.cos(b)*np.cos(a*.75)*r*.95-.05*k])
            sc.grid(f'{name}{s}{k}',fn,nu,10,mats[k%len(mats)],False,thick,0 if bevel else 1,bevel)
def orghast(v,p,R,P,F,U,pose,war):
    E=sc.eyes(v); c,q=head(R,E); x,y,z=q.T; ax=np.abs(x); N=sc.normals(P,F); soft=calm_zone(c,E,q)
    e,j,h=cells(R,.42,7,1.25); e2,j2,h2=cells(R,.17,3); crack=(1-S(.0,.055,e))*(.30+.70*soft); d=((h[j]-.35)*.13*S(.0,.07,e))*soft-crack*.045+(h2[j2]-.5)*.022*S(0,.03,e2)*soft
    d+=G(z-(.30+.08*ax),.13)*S(.95,.6,ax)*S(.9,-.2,y)*.17+G(z+1.15,.16)*S(.6,.2,ax)*S(.3,-.3,y)*.12+G(ax-.72,.16)*G(z+.95,.25)*.10
    V=P+N*d[:,None]; m,lum=skin('stone','skin_old_african_male_bare.jpg'); n1=m.noise(2.2,9,.7); n2=m.noise(22.,8,.75); vo=m.voro(9.,'DISTANCE_TO_EDGE'); fis=m.ramp(vo,(0.,0.),(.05,1.))
    base=m.mix(m.ramp(n1,(.36,0.),(.64,1.)),(.075,.066,.053),(.26,.235,.19)); base=m.mix(m.ramp(n2,(.55,0.),(.7,.6)),base,(.42,.39,.32)); base=m.mix(m.ramp(lum,(.05,.5),(.4,0.)),base,(.03,.026,.02)); base=m.mix(m.at('crack'),base,(.02,.012,.005)); base=m.mix(m.ramp(m.noise(4.,6,.7),(.60,0.),(.68,.55)),base,(.13,.15,.07))
    m.set(Base_Color=base,Roughness=.86,Specular_IOR_Level=.3,Emission_Color=(1.,.52,.10),Emission_Strength=m.math('MULTIPLY',m.math('POWER',m.at('crack'),3.),m.math('MULTIPLY',m.ramp(m.noise(1.4,3,.6),(.42,0.),(.62,1.)),7. if war else 3.2))).bump((n2,.03),(n1,.05),(fis,.012),(lum,.02))
    o=sc.quads('head',V,F,m.m,U); bl.attr(o,'crack',np.clip(crack*S(1.6,.9,np.abs(y))*S(-2.2,-1.2,z),0,1))
    for i,(e_,r) in enumerate(E): sc.eyeball(f'eye{i}',e_+[0,.3*(pose.get('shut')),0],r,look_at(c,pose),((.46,.22,.03),(.30,.07,.004)),(.05,.035,.02),1.6 if war else .5,(.17,.17),.66)
    teeth(p,(.42,.36,.27)); gold=rust('gold',(.62,.38,.10),1.,.32,(1.,.8,.4),.25); rock=Mat('rock'); a=rock.noise(1.6,9,.7); b=rock.noise(18.,8,.75); pt=rock.n('NewGeometry').outputs['Pointiness']
    rock.set(Base_Color=rock.mix(rock.ramp(pt,(.50,0.),(.56,.8)),rock.mix(rock.ramp(a,(.35,0.),(.65,1.)),(.045,.040,.032),(.135,.12,.095)),(.36,.33,.27)),Roughness=.88).bump((b,.04),(a,.08)); gl=Mat('gl').set(Base_Color=(0.,0.,0.),Emission_Color=(1.,.55,.12),Emission_Strength=11. if war else 7.)
    def block(name,at,size,rot=0.,mat=None,bev=.045):
        w,dp,hh=np.array(size)/2; B=np.array([[i*w,j_*dp,k*hh] for i in(-1,1) for j_ in(-1,1) for k in(-1,1)]); co_,si=np.cos(rot),np.sin(rot); B=np.stack([B[:,0]*co_-B[:,1]*si,B[:,0]*si+B[:,1]*co_,B[:,2]],1)
        o=bl.mesh(name,B+np.array(at),[[0,1,3,2],[4,6,7,5],[0,4,5,1],[2,3,7,6],[0,2,6,4],[1,5,7,3]],mat or rock.m,smooth=False); b_=o.modifiers.new('b','BEVEL'); b_.width=bev; b_.segments=3; return o
    for i,a_ in enumerate(np.linspace(-1.95,1.95,9)):
        hgt=.62 if i%2==0 else .34; block(f'cr{i}',c+[np.sin(a_)*.90,.45-np.cos(a_)*.98,.98+hgt/2-.10*np.cos(a_)],(.40,.34,hgt),-a_*-1.)
    sc.grid('band',lambda u,t:c+np.array([np.sin(u*2*np.pi)*(.96+.02*t),.45-np.cos(u*2*np.pi)*(1.04+.02*t),.70+.26*t-.10*np.cos(u*2*np.pi)]),96,4,gold.m,True,.10,0,.02)
    block('jewel',c+[0,-.67,.74],(.20,.12,.24),0,gl.m,.03)
    NN=sc.normals(R,F); sc.shell('under',R,F,NN,(z<-1.75)*1.,.05,rock.m,.06)
    for k,(r0,z0,z1) in enumerate(((1.62,-2.75,-2.25),(1.42,-2.32,-1.80),(1.24,-1.90,-1.50))):
        for i in range(14):
            a_=(i+.5*(k%2))/14*2*np.pi; f=np.cos(a_); w=2*np.pi*r0/14*1.02; block(f'ng{k}{i}',c+[np.sin(a_)*r0*1.12,.98-f*r0*.98,(z0+z1)/2-.12*f],(w,.34,z1-z0+.02),a_)
    sc.grid('col',lambda u,t:c+np.array([np.sin(u*2*np.pi)*1.46*1.12,.98-np.cos(u*2*np.pi)*1.46*1.04,-2.33+.08*t-.12*np.cos(u*2*np.pi)]),96,3,gl.m,True,.05,0)
    for s in(-1,1):
        for k,(dx,dz,w,hh) in enumerate(((1.75,-2.42,1.05,.62),(2.45,-2.72,.95,.75),(2.95,-3.25,.75,.85),(2.05,-3.05,1.3,.7))):
            block(f'sh{s}{k}',c+[s*dx,.75,dz],(w,1.9-.2*k,hh),s*.10,None,.07)
        for k in range(3): block(f'bt{s}{k}',c+[s*(1.55+.52*k),.35,-1.98-.13*k*k-.05*k],(.34,.42,.42),s*.1)
        block(f'gd{s}',c+[s*2.45,-.17,-2.72],(.34,.10,.34),s*.10,gold.m,.03); block(f'gg{s}',c+[s*2.45,-.23,-2.72],(.15,.08,.15),s*.10,gl.m,.02)
    block('ch0',c+[0,-.12,-3.30],(1.2,.4,1.0)); block('ch1',c+[-1.05,-.05,-3.3],(.8,.4,1.0)); block('ch2',c+[1.05,-.05,-3.3],(.8,.4,1.0)); block('chg',c+[0,-.36,-3.12],(.34,.1,.42),0,gl.m,.03); return E
def vahri(v,p,R,P,F,U,pose,war):
    E=sc.eyes(v); c,q=head(R,E); x,y,z=q.T; ax=np.abs(x); N=sc.normals(P,F); ex=abs(E[0][0][0]-c[0]); d=np.zeros(len(R))
    for k in range(4): d+=G(ax-.10-.13*k-.12*(z-.4),.035)*S(.42,.7,z)*S(.9,.2,y)*.028
    scar=G(x-.36+.10*(z+.1),.020)*S(.62,.50,z)*S(-.62,-.5,z)*S(.5,.1,y)*S(.10,.17,np.abs(z)); d-=scar*.03; under=np.clip(S(-2.0,-2.3,z)+S(.95,1.12,ax)*S(-1.45,-1.65,z),0,1); V=P+N*(d-.16*under)[:,None]
    m,lum=skin('hide','skin_young_asian_female_bare.jpg'); big=m.noise(1.6,6,.6); fine=m.noise(34.,5,.6); sp=m.voro(15.); base=m.mix(m.ramp(big,(.35,0.),(.68,1.)),(.045,.085,.095),(.13,.19,.19)); base=m.mix(m.math('MULTIPLY',m.at('spot'),m.ramp(sp,(.22,.85),(.34,0.))),base,(.025,.05,.055))
    base=m.mix(m.ramp(lum,(.10,.6),(.5,0.)),base,(.03,.035,.045)); base=m.mix(m.at('ink'),base,(.015,.22,.21)); base=m.mix(m.at('kohl'),base,(.012,.016,.02)); base=m.mix(m.at('lip'),base,(.055,.035,.05)); base=m.mix(m.at('scar'),base,(.42,.33,.32)); base=m.mix(m.at('under'),base,(.03,.026,.026))
    m.set(Base_Color=base,Roughness=m.math('ADD',.34,m.math('MULTIPLY',fine,.2)),Subsurface_Weight=.3,Subsurface_Radius=(.07,.06,.05),Subsurface_Scale=.5,Emission_Color=(.05,1.,.9),Emission_Strength=m.math('MULTIPLY',m.at('ink'),1.3 if war else .55)).bump((fine,.007),(lum,.016))
    o=sc.quads('head',V,F,m.m,U); ink=np.maximum.reduce([G(z+.30+.28*(ax-.4)+.10*k,.018)*S(.40+.03*k,.46+.03*k,ax)*S(.98,.80,ax+.05*k) for k in range(3)])*S(1.,.5,y)+G(ax,.022)*S(.32,.4,z)*S(1.0,.85,z)*S(.7,.3,y)+G(ax,.025)*S(-1.08,-1.13,z)*S(-1.45,-1.35,z)*S(.6,.2,y)
    bl.attr(o,'under',S(.1,.5,under)); bl.attr(o,'ink',S(.35,.7,ink)); bl.attr(o,'kohl',np.clip(G(np.hypot((ax-ex-.06-.25*np.clip(z,0,1))/1.65,(z-.02-.20*(ax-ex))),.135)*S(.8,.3,y)*1.25,0,.93)); bl.attr(o,'spot',np.clip(S(.35,.75,ax+.25*np.abs(z))+S(-1.3,-1.6,z),0,1)); bl.attr(o,'scar',S(.3,.8,scar)); bl.attr(o,'lip',target_mask(p,U,V))
    for i,(e,r) in enumerate(E): sc.eyeball(f'eye{i}',e+[0,.30 if pose.get('shut') else .03,0],r*.99,look_at(c,pose),((.03,.42,.35),(.004,.10,.11)),(.30,.32,.29),.5 if war else .10,(.11,.34),.66)
    teeth(p,(.78,.74,.62)); bl_=Mat('blade'); al=bl_.at('along'); bl_.set(Base_Color=bl_.mix(bl_.ramp(al,(.35,0.),(.75,1.)),(.035,.045,.052),(.02,.42,.40)),Metallic=.35,Roughness=.33,Emission_Color=(.05,1.,.9),Emission_Strength=bl_.math('MULTIPLY',bl_.ramp(al,(.7,0.),(1.,1.)),.9 if war else .4)); bl_.bump((bl_.noise(20.,5,.6),.006))
    for s in(-1,1):
        for k in range(6):
            b=c+np.array([s*(.16+.13*k),.02+.20*k,1.02-.045*k*k*.55]); l=1.22-.08*k; sc.tube(f'cb{s}{k}',sc.bez([b-[0,.0,.22],b+[s*.05,-.02,.28],b+[s*(.16+.10*k),.65,.62*l-.10*k],b+[s*(.34+.24*k),1.45,.92*l-.22*k]],50),(.105-.006*k)*(np.sin(np.linspace(.5,np.pi,50))**.7)+.004,bl_.m,16,None,.32)
        b=c+np.array([s*.82,.34,-.10]); sc.tube(f'ear{s}',sc.bez([b-[s*.12,0,.05],b+[s*.2,.05,.12],b+[s*.42,.42,.40],b+[s*.55,.95,.70]],40),.17*(1-np.linspace(0,1,40)**1.7)+.004,m.m,20,None,.5)
    gold=rust('gold',(.60,.40,.16),1.,.28,(1.,.85,.5),.2); st=rust('steel',(.10,.12,.13),1.,.36,(.5,.55,.55),.5); lea=Mat('lea'); g=lea.voro(38.); w=lea.noise(3.,7,.65); lea.set(Base_Color=lea.mix(w,(.022,.020,.022),(.075,.062,.055)),Roughness=.52).bump((g,.010),(w,.05)); clo=Mat('clo'); cw=clo.noise(2.4,6,.6); clo.set(Base_Color=clo.mix(cw,(.008,.10,.105),(.02,.24,.23)),Roughness=.8,Sheen_Weight=.4).bump((clo.noise(60.,3,.5),.006),(cw,.05)); gl=Mat('gl').set(Base_Color=(0.,0.,0.),Emission_Color=(.05,1.,.85),Emission_Strength=9. if war else 5.)
    for k,(s,dz) in enumerate(((1,-.42),(1,-.56),(-1,-.42))): a=np.linspace(0,2*np.pi,30); b=c+np.array([s*.70,.26,dz+.02]); sc.tube(f'rg{k}',[b+[np.sin(t)*.03,np.sin(t)*.075,np.cos(t)*.085] for t in a],np.full(30,.016),gold.m,10)
    NN=sc.normals(R,F); sc.shell('suit',R,F,NN,(z<-1.80)*1.,.10,lea.m,.06,2)
    def coll(u,t): a=(u-.5)*2*np.pi*.86; b=(1-np.cos(a))/2; r=1.06+.16*t+.38*t**2*(.4+.6*b); hh=(.42+1.05*S(.1,.85,b)); return c+np.array([np.sin(a)*r*1.10,1.0-np.cos(a)*r*.98,-2.12+hh*t-.28*(1-b)+.05*np.sin(a*9)*t*.4])
    sc.grid('collar',coll,130,14,lea.m,False,.07,1); sc.tube('trim',[np.array(coll(u,1.)) for u in np.linspace(0,1,130)],np.full(130,.026),st.m,10)
    def scarf(u,t): a=u*2*np.pi; r=1.30+.22*np.sin(np.pi*t)+.045*np.sin(a*5+t*4)+.03*np.sin(a*11); return c+np.array([np.sin(a)*r*1.12,1.0-np.cos(a)*r*1.06,-2.44+.32*t-.26*np.cos(a)+.05*np.sin(a*4+2*t)])
    sc.grid('scarf',scarf,150,18,clo.m,True,.04,1)
    pads(c,(1.72,1.0,-2.98),[st.m,lea.m,st.m],4,1.22,1.08,ridge=.10); 
    for s in(-1,1):
        for k in range(4): b=c+np.array([s*(1.78+.30*k),.45+.12*k,-1.98-.17*k*k*.6]); sc.tube(f'sf{s}{k}',sc.bez([b-[0,0,.15],b+[s*.06,0,.25],b+[s*.30,.3,.62-.05*k],b+[s*.62,.7,.86-.10*k]],36),.10*(np.sin(np.linspace(.6,np.pi,36))**.8)+.003,bl_.m,14,None,.3)
    b0=c+np.array([-1.3,.0,-2.25]); pt=sc.bez([b0,b0+[.5,-.55,-.55],b0+[1.3,-.65,-1.0],b0+[2.3,-.35,-2.2]],70); sc.tube('belt',pt,np.full(70,.13),lea.m,4,None,.25)
    for i in range(6,66,9): sc.tube(f'cr{i}',[pt[i]+[0,-.10,-.10],pt[i]+[0,-.10,.10]],[.045,.045],gold.m,12); 
    sc.balls('gem',[pt[30]+[0,-.14,0]],.085,gl.m); return E
def aelith(v,p,R,P,F,U,pose,war):
    E=sc.eyes(v); c,q=head(R,E); x,y,z=q.T; ax=np.abs(x); soft=calm_zone(c,E,q); k=S(.2,1.1,z); R2=R+np.stack([-x*.10*k,k*.22,k*.20],1); P=P+(R2-R); N=sc.normals(P,F)
    e,j,h=cells(np.stack([ax,y,z],1),.30,11); n=j.max()+1; side=j+n*(x<0); num=np.bincount(side,minlength=2*n).astype(float); mid=np.stack([np.bincount(side,P[:,i],2*n) for i in range(3)],1)/np.maximum(num,1)[:,None]; nn=np.stack([np.bincount(side,N[:,i],2*n) for i in range(3)],1); nn/=np.maximum(np.linalg.norm(nn,axis=1,keepdims=True),1e-9)
    off=((P-mid[side])*nn[side]).sum(1); V=P-nn[side]*(off*(.10+.82*soft))[:,None]
    m,lum=skin('crystal','skin_young_asian_female_bare.jpg'); big=m.noise(1.2,4,.5); fr=m.n('LayerWeight',{0:.35}).outputs['Facing']; vein=m.ramp(m.noise(3.2,5,.6,1.6),(.485,0.),(.5,1.),(.515,0.)); tone=m.at('tone')
    base=m.mix(tone,(.16,.018,.13),(.50,.13,.38)); base=m.mix(m.ramp(big,(.4,0.),(.7,.7)),base,(.085,.012,.17)); base=m.mix(m.ramp(lum,(.10,.35),(.5,0.)),base,(.16,.02,.16)); base=m.mix(m.at('lip'),base,(.50,.02,.20)); base=m.mix(m.at('shade'),base,(.20,.02,.22))
    m.set(Base_Color=base,Roughness=.12,Subsurface_Weight=.22,Subsurface_Radius=(.20,.05,.18),Subsurface_Scale=.5,Coat_Weight=1.,Coat_Roughness=.03,Specular_IOR_Level=.8,Emission_Color=m.mix(m.at('edge'),(.95,.25,.75),(1.,.80,1.)),Emission_Strength=m.math('ADD',m.math('MULTIPLY',m.at('edge'),1.5 if war else .75),m.math('ADD',m.math('MULTIPLY',vein,.22),m.math('MULTIPLY',fr,.05)))).bump((lum,.004))
    o=sc.quads('head',V,F,m.m,U); bl.attr(o,'edge',(1-S(.0,.016,e))*soft); bl.attr(o,'tone',h[j]*soft+.55*(1-soft)); bl.attr(o,'lip',target_mask(p,U,P)); bl.attr(o,'shade',np.clip(G(np.hypot((ax-abs(E[0][0][0]-c[0])-.05)/1.5,z-.04),.16)*S(.8,.3,y)*.8,0,.8))
    for i,(e_,r) in enumerate(E): sc.eyeball(f'eye{i}',e_+[0,.30 if pose.get('shut') else .04,0],r*.99,look_at(c,pose),((.42,.07,.32),(.13,.006,.12)),(.06,.005,.07),.9 if war else .30,(.16,.16),.80)
    teeth(p,(.95,.80,.92)); cr=Mat('gem'); al=cr.at('along'); f=cr.n('LayerWeight',{0:.4}).outputs['Facing']; cn=cr.noise(2.5,4,.6,1.); cr.set(Base_Color=cr.mix(al,cr.mix(cn,(.045,.006,.10),(.20,.025,.22)),(.80,.12,.42)),Roughness=.07,Subsurface_Weight=.2,Subsurface_Radius=(.2,.05,.2),Subsurface_Scale=.5,Coat_Weight=1.,Coat_Roughness=.02,Specular_IOR_Level=.9,Emission_Color=cr.mix(al,(.7,.12,.75),(1.,.35,.65)),Emission_Strength=cr.math('ADD',cr.math('MULTIPLY',f,.05),cr.math('MULTIPLY',cr.math('POWER',al,3.),1.3 if war else .5)))
    rng=np.random.default_rng(5)
    for s in(-1,1):
        for i in range(8):
            a=.10+.26*i; b=c+np.array([s*np.sin(a)*.72,.30+.10*i,.98+.30*np.cos(a)-.05*i]); t=np.array([s*np.sin(a*.80)*.95,.35+.05*i,np.cos(a*.80)*1.25]); l=(1.12 if i==0 else .95-.05*i)*(1+.32*(i%2)); gem(f'cw{s}{i}',b-t*.25,b+t*l,.17-.008*i,cr.m)
            gem(f'cx{s}{i}',b-t*.2+[s*.06,.22,0],b+t*l*.62+[s*.18,.35,.05],.12,cr.m)
        b=c+np.array([s*.78,.22,-.12]); gem(f'er{s}0',b-[s*.1,0,0],b+[s*.42,.35,.62],.085,cr.m); gem(f'er{s}1',b+[0,.05,-.12],b+[s*.38,.35,.18],.06,cr.m)
        for i in range(3): i0=np.argmin((q[:,0]-s*(.50+.05*i))**2+(z+.42+.15*i)**2+(y>.6)*9); gem(f'ck{s}{i}',R[i0]+[0,.06,0],R[i0]+[s*.13,-.03,.16-.02*i],.035,cr.m)
    gem('brow',c+[0,-.60,.62],c+[0,-.80,.98],.07,cr.m); NN=sc.normals(R,F); pale=rust('pale',(.52,.42,.56),1.,.22,(1.,.92,1.),.05); gl=Mat('gl').set(Base_Color=(0.,0.,0.),Emission_Color=(1.,.45,.85),Emission_Strength=9. if war else 6.); veil=Mat('veil').set(Base_Color=(.10,.02,.16),Roughness=.35,Metallic=.3,Coat_Weight=.6)
    sc.shell('suit',R,F,NN,(z<-1.95)*1.,.05,veil.m,.05,4)
    for k,(r0,z0,sz,n) in enumerate(((1.12,-2.02,.80,15),(1.42,-2.40,.95,17))):
        for i in range(n):
            a=(i+.5*k)/n*2*np.pi; bk=(1-np.cos(a))/2; b=c+np.array([np.sin(a)*r0*1.10,1.0-np.cos(a)*r0,z0-.24*np.cos(a)]); l=sz*(.16+1.25*bk**1.3)*(1+.35*((i*7)%3)/2); gem(f'cl{k}{i}',b-[0,0,.22],b+[np.sin(a)*.45*l,-np.cos(a)*.30*l-.06,l],.10+.08*bk+.03*((i*5)%3),cr.m)
    sc.tube('ring',[c+np.array([np.sin(a)*1.32*1.12,1.0-np.cos(a)*1.32*1.02,-2.42-.22*np.cos(a)]) for a in np.linspace(0,2*np.pi,90)],np.full(90,.05),pale.m,12); pads(c,(1.62,1.0,-3.0),[veil.m,pale.m,veil.m],3,1.06,1.12,thick=.06,bevel=0,nu=60,ridge=.15)
    for s in(-1,1):
        for i in range(7): a=-.9+.3*i; b=c+np.array([s*(1.75+.10*(3-abs(i-3))),.95+np.sin(a)*.8,-2.28-.12*abs(i-3)]); t=np.array([s*(.45+.10*(i%2)),np.sin(a)*.25,.95]); gem(f'sg{s}{i}',b-t*.3,b+t*(1.15-.17*abs(i-3)+.12*(i%2)),.15,cr.m)
    gem('heart0',c+[0,-.10,-2.62],c+[0,-.30,-3.35],.17,gl.m,6,.4); gem('heart1',c+[0,-.10,-2.66],c+[0,-.12,-2.35],.17,gl.m,6,.1); return E
def xyrr(v,p,R,P,F,U,pose,war):
    E=sc.eyes(v); c,q=head(R,E); x,y,z=q.T; ax=np.abs(x); soft=calm_zone(c,E,q); k=S(.1,1.1,z); nose=G(x,.26)*G(z+.36,.34)*S(.2,-.3,y); R2=R+np.stack([x*.16*k,k*.55*S(-.6,.6,y)+nose*.04,-k*.12],1); P=P+(R2-R); N=sc.normals(P,F); N0=sc.normals(R2,F); d=np.zeros(len(R))
    t=z*.9-(y-.2)*.55-.10*ax; w=(t*3.1)%1.; plate=S(.0,.85,w)*(1-S(.90,1.,w)); d+=plate*.085*soft*S(.25,.5,z+.5*y); jaw=(z*4.4+ax*1.3)%1.; d+=S(0,.8,jaw)*(1-S(.88,1.,jaw))*.04*S(.42,.60,ax)*S(.1,-.3,z)*S(1.,.5,y); d+=G(x,.07)*S(.25,.6,z)*.12; d-=G(ax-.16-.10*(z-.3),.03)*S(.3,.5,z)*S(.8,.3,y)*.04
    for a in range(5): d+=G(z+1.35+.19*a,.055)*S(1.1,.8,y)*.07
    V=P+N*d[:,None]; V0=R2+N0*d[:,None]; m,lum=skin('chitin','skin_old_asian_male_bare.jpg'); big=m.noise(1.7,6,.6); fine=m.noise(36.,5,.65); st=m.noise(4.5,8,.75,1.4)
    base=m.mix(m.ramp(big,(.36,0.),(.66,1.)),(.075,.040,.010),(.30,.185,.035)); base=m.mix(m.ramp(st,(.55,0.),(.62,.85)),base,(.025,.014,.006)); base=m.mix(m.ramp(lum,(.05,.5),(.4,0.)),base,(.03,.018,.006)); base=m.mix(m.at('mark'),base,(.55,.62,.04)); base=m.mix(m.at('soft'),base,(.24,.17,.075)); base=m.mix(m.at('lip'),base,(.10,.03,.012))
    m.set(Base_Color=base,Roughness=m.math('ADD',.20,m.math('MULTIPLY',fine,.2)),Subsurface_Weight=.12,Subsurface_Radius=(.10,.06,.02),Subsurface_Scale=.4,Coat_Weight=.65,Coat_Roughness=.10,Emission_Color=(.75,1.,.08),Emission_Strength=m.math('MULTIPLY',m.at('mark'),.9 if war else .35)).bump((fine,.008),(st,.012),(lum,.022))
    o=sc.quads('head',V,F,m.m,U); bl.attr(o,'mark',np.clip(G(np.hypot((ax-.33)*1.4,z-.60),.10)*S(.6,.1,y),0,1)); bl.attr(o,'soft',(1-soft)*S(-1.2,-.9,z)*.7); bl.attr(o,'lip',target_mask(p,U,V))
    for i,(e_,r) in enumerate(E): sc.eyeball(f'eye{i}',e_+[0,.30 if pose.get('shut') else -.01,0],r*1.05,look_at(c,pose),((.62,.85,.04),(.14,.22,.004)),(.05,.04,.004),.8 if war else .16,(.30,.46),.98)
    teeth(p,(.35,.25,.10)); ey=Mat('omma'); hv=ey.voro(26.); ey.set(Base_Color=ey.mix(ey.ramp(hv,(.10,0.),(.45,1.)),(.62,.85,.05),(.10,.14,.005)),Roughness=.10,Coat_Weight=1.,Emission_Color=(.7,1.,.08),Emission_Strength=1.6 if war else .6).bump((hv,.02))
    spots=[]; rad=[]
    for s in(-1,1):
        for a,b_,r_ in((.24,.52,.085),(.44,.40,.075),(.62,.30,.060)): i=np.argmin((q[:,0]-s*a)**2+(z-b_)**2+(y>.6)*9); spots.append(V0[i]-N0[i]*.01); rad.append(r_)
    sc.balls('spots',spots,np.array(rad),ey.m); h=Mat('claw'); al=h.at('along'); nz=h.noise(8.,7,.7); h.set(Base_Color=h.mix(h.ramp(al,(.25,0.),(.95,1.)),h.mix(nz,(.10,.055,.012),(.26,.16,.03)),(.018,.010,.005)),Roughness=.22,Coat_Weight=.7,Coat_Roughness=.08).bump((nz,.015)); joint=lambda n:(lambda t,th:1+.16*np.abs(np.sin(t*np.pi*n))**.6)
    for s in(-1,1):
        t0=np.argmin((q[:,0]-s*.55)**2+(z+.72)**2+(y>.6)*9); g=V[t0]-V0[t0]; b=V0[t0]+g; h0=V0[t0]+g*[.3,.3,.8]
        sc.tube(f'bb{s}0',sc.bez([b-N0[t0]*.12,b+[s*.30,-.10,.10],h0+[s*.34,-.46,-.02],h0+[s*.02,-.72,-.30],h0+[-s*.44,-.60,-.40]],50),.120*(1-np.linspace(0,1,50)**2.4)+.006,h.m,20,joint(5))
        for k_ in range(3): sc.tube(f'bb{s}{k_+1}',sc.bez([b+[-s*.05*k_,.0,-.10-.02*k_],h0+[s*(.20-.10*k_),-.34,-.22],h0+[s*(.05-.12*k_),-.42,-.62-.06*k_]],30),.045*(1-np.linspace(0,1,30)**2)+.006,h.m,12,joint(4))
        a0=np.argmin((q[:,0]-s*.24)**2+(z-.80)**2+(y>.5)*9); b=V0[a0]; sc.tube(f'ant{s}',sc.bez([b-N0[a0]*.1,b+[s*.10,-.30,.45],b+[s*.75,-.25,1.15],b+[s*1.45,.0,1.15],b+[s*1.75,-.15,.60]],90),np.linspace(.060,.020,90),h.m,14,joint(16)); sc.balls(f'tip{s}',[b+[s*1.75,-.15,.60]],.062,ey.m)
        for k_ in range(4): b=c+np.array([s*(.80-.03*k_),.30+.22*k_,.55-.10*k_]); sc.tube(f'sp{s}{k_}',sc.bez([b-[s*.15,0,.1],b+[s*.16,.10,.16],b+[s*.34,.42,.42]],24),.075*(1-np.linspace(0,1,24)**1.6)+.004,h.m,12)
    NN=sc.normals(R,F); sh=rust('shell',(.20,.125,.022),.15,.24,(.45,.34,.08),.45); sh.set(Coat_Weight=.6,Coat_Roughness=.08); dk=rust('dark',(.045,.028,.010),.1,.3,(.2,.14,.03),.3); dk.set(Coat_Weight=.5); gl=Mat('gl').set(Base_Color=(.1,.14,0.),Emission_Color=(.72,1.,.10),Emission_Strength=5. if war else 2.6,Roughness=.2)
    sc.shell('under',R,F,NN,(z<-1.85)*1.,.06,dk.m,.06)
    for k in range(4):
        r0=1.10+.15*k; sc.grid(f'nk{k}',lambda u,t:c+np.array([np.sin(u*2*np.pi)*(r0+.16*t)*1.12,1.0-np.cos(u*2*np.pi)*(r0+.16*t),-1.86-.22*k-.20*t-.14*np.cos(u*2*np.pi)+.03*np.abs(np.sin(u*np.pi*9))]),108,8,(sh if k%2==0 else dk).m,True,.10,1)
    pads(c,(1.75,1.0,-2.95),[sh.m,dk.m],5,1.30,1.10,thick=.12,bevel=0,step=.30,ridge=.12); sc.balls('lamps',[c+np.array([s*(1.85+.30*k_),-.12+.08*k_,-2.28-.17*k_-.05*k_*k_]) for s in(-1,1) for k_ in range(4)],np.array([.13,.12,.10,.08]*2),gl.m)
    for k in range(4): sc.grid(f'ab{k}',lambda u,t:c+np.array([(u-.5)*2.1*(1-.06*k),-.16-.08*np.cos((u-.5)*np.pi)-.06*k+.05*t,-2.62-.34*k-.36*t+.10*np.abs(u-.5)*2]),30,6,(sh if k%2 else dk).m,False,.09,1)
    wg=Mat('wing'); vn=wg.voro(3.4,'DISTANCE_TO_EDGE'); ln=wg.ramp(vn,(.015,1.),(.05,0.)); wg.set(Base_Color=wg.mix(ln,(.10,.24,.36),(.10,.07,.015)),Roughness=.10,Transmission_Weight=.35,Alpha=wg.math('ADD',.42,wg.math('MULTIPLY',ln,.5)),Coat_Weight=1.,Specular_IOR_Level=.9,Emission_Color=(.10,.35,.55),Emission_Strength=.10)
    for s in(-1,1):
        for k,(l,up,wd) in enumerate(((3.6,.95,.62),(2.9,.35,.50))):
            D=np.array([s*np.cos(up),.10,np.sin(up)]); W=np.array([-s*np.sin(up),.05,np.cos(up)]); b=c+np.array([s*.75,2.1+.15*k,-2.15-.3*k]); sc.grid(f'wg{s}{k}',lambda u,t:b+D*l*u+W*(t-.5)*2*wd*np.sin(np.pi*min(1,.06+u*.94))**.55*(.35+.9*u),70,20,wg.m,False,.012,1)
    return E
def mekhane(v,p,R,P,F,U,pose,war):
    E=sc.eyes(v); c,q=head(R,E); x,y,z=q.T; ax=np.abs(x); N=sc.normals(P,F); ex=abs(E[0][0][0]-c[0]); L=lambda a,w,*g:G(a,w)*np.prod(g,axis=0); fr=S(.75,.55,y)
    seam=np.maximum.reduce([L(ax-(.20+.10*S(.25,.9,z)),.016,S(.27,.32,z),S(1.05,.9,y)),L(z-.32-.10*ax,.016,S(.18,.21,ax),fr),L(ax-(.62-.12*(z+.5)),.016,S(.30,.26,z),S(-1.05,-1.,z),S(.8,.6,y)),L(z+.40+.45*(ax-.45),.015,S(.33,.37,ax),S(.66,.62,ax),fr),L(ax-.19-.10*(z+1.15),.014,S(-.98,-1.02,z),S(-1.5,-1.4,z),fr),L(z+1.42,.016,S(.9,.7,y)),L(y-.42,.016,S(-.9,-.7,z)),L(z-.92,.016,S(1.2,1.,y))])
    d=-seam*.030; dome=S(.30,.34,z-.10*ax)*S(.19,.23,ax-.10*S(.25,.9,z))*fr; d+=dome*.022+S(.40,.44,y)*S(-.9,-.7,z)*.03+S(.60,.64,ax+.12*(z+.5))*S(.28,.24,z)*S(-1.05,-1.,z)*fr*.022; V=P+N*d[:,None]
    m,lum=skin('plate','skin_young_caucasian_male_bare.jpg'); n1=m.noise(3.,6,.6); n2=m.noise(40.,5,.65); sr=m.noise(3.,10,.75,vec=m.n('Mapping',{0:m.pos(),3:(1.,1.,10.)}).outputs[0]); pt=m.n('NewGeometry').outputs['Pointiness']
    base=m.mix(m.at('dark'),m.mix(n1,(.34,.33,.40),(.50,.49,.56)),m.mix(n1,(.035,.034,.045),(.085,.08,.10))); base=m.mix(m.ramp(pt,(.52,0.),(.56,.6)),base,(.75,.73,.82)); base=m.mix(m.at('lip'),base,(.06,.05,.09)); base=m.mix(m.at('seam'),base,(.012,.010,.02))
    m.set(Base_Color=base,Metallic=.88,Roughness=m.math('ADD',.24,m.math('MULTIPLY',m.math('ADD',sr,n2),.13)),Emission_Color=(.50,.22,1.),Emission_Strength=m.math('MULTIPLY',m.at('glow'),9. if war else 4.5)).bump((n2,.003),(sr,.003))
    o=sc.quads('head',V,F,m.m,U); bl.attr(o,'seam',S(.3,.8,seam)); bl.attr(o,'glow',S(.55,.95,np.maximum(L(ax-(.62-.12*(z+.5)),.016,S(.10,.06,z),S(-.75,-.70,z),S(.8,.6,y)),L(ax-(.20+.10*S(.25,.9,z)),.016,S(.40,.45,z),S(1.05,.9,y))))); bl.attr(o,'dark',np.clip(S(.40,.43,y)+S(-1.40,-1.43,z)+G(np.hypot((ax-ex)/1.35,z-.02),.19)*1.3*S(.8,.3,y),0,1)); bl.attr(o,'lip',target_mask(p,U,V))
    for i,(e_,r) in enumerate(E): sc.eyeball(f'eye{i}',e_+[0,.30 if pose.get('shut') else .02,0],r*1.,look_at(c,pose),((.24,.09,.46),(.07,.01,.30)),(.012,.010,.02),2.4 if war else 1.,(.13,.13),.60)
    teeth(p,(.30,.29,.36)); tit=rust('tit',(.40,.39,.46),1.,.26,(.85,.83,.95),.10); dk=rust('dk',(.045,.043,.058),.95,.34,(.35,.33,.42),.2); pur=rust('pur',(.16,.05,.42),.8,.28,(.5,.35,.9),.1); rub=Mat('rub').set(Base_Color=(.015,.014,.02),Roughness=.45); gl=Mat('gl').set(Base_Color=(0.,0.,0.),Emission_Color=(.52,.25,1.),Emission_Strength=13. if war else 8.); hot=Mat('hot').set(Base_Color=(0.,0.,0.),Emission_Color=(.85,.75,1.),Emission_Strength=8.)
    def disc(name,at,nrm,prof,mat,seg=48):
        nrm=np.array(nrm,float); nrm/=np.linalg.norm(nrm); a=np.cross(nrm,[.1,.2,1.]); a/=np.linalg.norm(a); b=np.cross(nrm,a); pr=np.array(prof,float); return sc.grid(name,lambda u,t:np.array(at)+nrm*np.interp(t,np.linspace(0,1,len(pr)),pr[:,1])+(np.cos(u*2*np.pi)*a+np.sin(u*2*np.pi)*b)*np.interp(t,np.linspace(0,1,len(pr)),pr[:,0]),seg,(len(pr)-1)*3+1,mat,True,0,0)
    for s in(-1,1):
        b=c+np.array([s*.84,.42,-.12]); n=[s,-.30,.02]; disc(f'ea{s}',b,n,[(.36,-.15),(.36,.06),(.33,.10),(.25,.10),(.24,.05),(.0,.05)],tit.m); disc(f'eb{s}',b,n,[(.245,.05),(.235,.085),(.17,.085),(.165,.05)],gl.m); disc(f'ec{s}',b,n,[(.15,.04),(.15,.14),(.11,.17),(.0,.17)],pur.m)
        for k in range(2): bb=b+np.array([s*.02,.12+.22*k,.28]); sc.tube(f'an{s}{k}',[bb,bb+[s*.03,.05,.62-.16*k],bb+[s*.05,.10,1.35-.45*k]],[.045,.030,.012],dk.m,10); sc.balls(f'at{s}{k}',[bb+[s*.05,.10,1.35-.45*k]],.035,gl.m)
    hc=c+np.array([0,1.75,.35]); hr=1.72
    for k,(r0,w,mt) in enumerate(((hr,.085,dk),(hr-.12,.028,gl),(hr+.13,.030,tit))): a=np.linspace(-.62*np.pi,.62*np.pi,140); sc.tube(f'halo{k}',[hc+np.array([np.sin(t)*r0,0,np.cos(t)*r0]) for t in a],np.full(140,w),mt.m,12)
    for i,t in enumerate(np.linspace(-.56,.56,9)*np.pi): u=np.array([np.sin(t),0,np.cos(t)]); sc.tube(f'hn{i}',[hc+u*(hr-.10),hc+u*(hr+.22)],[.10,.075],(pur if i%2 else tit).m,6); 
    NN=sc.normals(R,F); sc.shell('under',R,F,NN,(z<-1.62)*1.,.03,rub.m,.04)
    for k in range(6): r0=.80+.012*k*k; sc.tube(f'nr{k}',[c+np.array([np.sin(a)*r0*1.02,.92-np.cos(a)*r0*.96,-1.52-.135*k-.13*np.cos(a)]) for a in np.linspace(0,2*np.pi,72)],np.full(72,.052),(tit if k%2 else dk).m,10)
    for s in(-1,1):
        for k in range(3): b=c+np.array([s*(.42+.17*k),.05+.13*k,-1.28]); sc.tube(f'cb{s}{k}',sc.bez([b,b+[s*.16,-.12,-.38],b+[s*.34,-.14,-.75],b+[s*.42,-.02,-1.15]],40),np.full(40,.050-.006*k),rub.m,12,lambda t,th:1+.10*np.sin(t*130))
    sc.grid('gorget',lambda u,t:c+np.array([np.sin(u*2*np.pi)*(1.12+.42*t)*1.12,1.0-np.cos(u*2*np.pi)*(1.12+.42*t),-2.05-.36*t-.18*np.cos(u*2*np.pi)]),12,4,tit.m,True,.12,0,.03); sc.tube('gring',[c+np.array([np.sin(a)*1.13*1.12,1.0-np.cos(a)*1.13,-2.02-.18*np.cos(a)]) for a in np.linspace(0,2*np.pi,90)],np.full(90,.03),gl.m,10)
    sc.shell('chest',R,F,NN,((z<-2.35)&(z>-4.4)&(ax>.16)&(ax<1.45)&(NN[:,1]<.15))*1.,.17,tit.m,.08,16,.03); sc.shell('chest2',R,F,NN,((z<-2.35)&(z>-4.4)&(ax<.30)&(NN[:,1]<.15))*1.,.09,dk.m,.06,12,.02); b=c+np.array([0,-.24,-2.98]); disc('core',b,(0,-1,.12),[(.30,-.1),(.30,.10),(.26,.13),(.20,.13),(.19,.06),(.0,.06)],tit.m); disc('core2',b,(0,-1,.12),[(.19,.07),(.17,.10),(.0,.12)],gl.m); disc('core3',b,(0,-1,.12),[(.07,.10),(.06,.16),(.0,.17)],hot.m)
    pads(c,(1.78,1.0,-2.95),[tit.m,dk.m,pur.m],3,1.18,1.12,step=.40,arc=2.2,bevel=.03)
    for s in(-1,1):
        b=c+np.array([s*2.05,.10,-2.32]); disc(f'jn{s}',b+[s*.35,-.12,-.42],(s*.55,-1,.25),[(.30,-.2),(.30,.10),(.25,.13),(.17,.13),(.165,.08),(.0,.08)],dk.m); disc(f'jg{s}',b+[s*.35,-.12,-.42],(s*.55,-1,.25),[(.16,.09),(.15,.115),(.0,.12)],gl.m)
        for k in range(2): sc.tube(f'rl{s}{k}',[c+np.array([s*(1.45+.30*k),-.05+.9*k*.2,-1.98-.12*k]),c+np.array([s*(1.55+.30*k),.55,-1.72-.12*k]),c+np.array([s*(1.65+.3*k),1.35,-1.80-.12*k])],[.07,.07,.07],pur.m,12)
    return E
CAM=dict(LOW,aim=(.10,-.40),lens=82)
RACES['orghast']=dict(make=orghast,brow=1.7,open=1.1,glee=1.5,morph={'macrodetails/caucasian-male-old':.6,'macrodetails/african-male-young':.4,'macrodetails/universal-male-young-maxmuscle-averageweight':1.,'head/head-square':1.,'head/head-scale-horiz-incr':.7,'chin/chin-width-incr':1.3,'chin/chin-prominent-incr':.6,'chin/chin-bones-incr':1.,'eyebrows/eyebrows-trans-forward':1.,'eyebrows/eyebrows-trans-down':.5,'nose/nose-scale-horiz-incr':.9,'nose/nose-volume-incr':.4,'nose/nose-compression-compress':.6,'neck/neck-scale-horiz-incr':.9,'ears/*-ear-scale-decr':1.6,'mouth/mouth-scale-horiz-incr':.6,'mouth/mouth-angles-down':.4,'cheek/*-cheek-bones-incr':.8},
  cam=dict(CAM,aim=(.10,-.20),lens=76),light=(1650,(1.,.90,.76),300,(.40,.5,.75),800,(.85,.85,1.),1500,(1.,.66,.28)),war=(1350,(1.,.62,.42),200,(.5,.25,.2),500,(1.,.55,.35),2300,(1.,.32,.08)))
RACES['vahri']=dict(make=vahri,shut=0.92,glee=.8,open=.85,rage=.6,morph={'macrodetails/asian-female-young':.35,'macrodetails/caucasian-female-young':.65,'macrodetails/universal-female-young-averagemuscle-averageweight':1.,'eyes/*-eye-scale-incr':.7,EX+'eye-@-closure':0.42,'eyes/*-eye-corner2-up':1.2,'eyes/*-eye-height2-incr':-.1,'eyebrows/eyebrows-angle-up':-.5,'eyebrows/eyebrows-trans-forward':.4,'nose/nose-scale-horiz-decr':.4,'nose/nose-point-up':.3,'cheek/*-cheek-bones-incr':1.,'cheek/*-cheek-volume-decr':.8,'chin/chin-width-decr':.4,'chin/chin-prominent-incr':.3,'head/head-diamond':.6,'ears/*-ear-scale-decr':1.6,'mouth/mouth-scale-horiz-incr':.4},
  cam=dict(CAM,aim=(.10,-.22),lens=80),light=(1350,(1.,.92,.84),240,(.30,.6,.7),800,(.7,.9,1.),950,(.15,.95,.85)),war=(1150,(1.,.72,.60),200,(.5,.25,.3),600,(1.,.7,.6),2200,(1.,.28,.16)))
RACES['aelith']=dict(make=aelith,shut=0.98,open=.75,rage=.45,glee=.7,morph={'macrodetails/asian-female-young':.4,'macrodetails/caucasian-female-young':.6,'macrodetails/universal-female-young-averagemuscle-minweight':1.,'eyes/*-eye-scale-incr':1.5,'eyes/*-eye-corner2-up':1.,EX+'eye-@-closure':0.36,'nose/nose-scale-horiz-decr':.9,'nose/nose-volume-decr':.8,'cheek/*-cheek-bones-incr':1.,'cheek/*-cheek-volume-decr':.9,'chin/chin-width-decr':.7,'head/head-diamond':.8,'ears/*-ear-scale-decr':1.8,'neck/neck-scale-vert-incr':.6,'neck/neck-scale-horiz-decr':.4,'mouth/mouth-scale-horiz-decr':.3},
  cam=dict(CAM,aim=(.10,-.10),lens=76),light=(1000,(1.,.94,1.),220,(.6,.5,1.),800,(1.,.85,1.),1300,(1.,.35,.75)),war=(850,(1.,.75,.85),180,(.6,.2,.4),550,(1.,.7,.8),2100,(1.,.18,.25)))
RACES['xyrr']=dict(make=xyrr,shut=0.95,brow=1.5,open=.9,glee=1.1,morph={EX+'eye-@-closure':0.24,'macrodetails/african-female-young':.5,'macrodetails/asian-female-old':.5,'macrodetails/universal-female-young-averagemuscle-minweight':1.,'eyes/*-eye-scale-incr':2.6,'eyes/*-eye-trans-out':1.3,'eyes/*-eye-corner2-up':1.4,'eyes/*-eye-height2-incr':.4,'nose/nose-scale-depth-decr':1.2,'nose/nose-compression-compress':.8,'nose/nose-volume-decr':1.,'cheek/*-cheek-bones-incr':1.,'cheek/*-cheek-volume-decr':1.,'chin/chin-width-decr':.8,'head/head-invertedtriangular':1.,'ears/*-ear-scale-decr':2.,'neck/neck-scale-horiz-decr':.3,'mouth/mouth-scale-horiz-decr':.2},
  cam=dict(CAM,aim=(.10,-.10),lens=74),light=(1450,(1.,.93,.78),260,(.35,.6,.8),850,(.9,.95,.8),800,(.65,1.,.25)),war=(1200,(1.,.72,.45),200,(.5,.3,.15),550,(1.,.7,.4),2200,(1.,.35,.05)))
RACES['mekhane']=dict(shut=0.9,make=mekhane,brow=1.2,open=.85,rage=.6,glee=.7,morph={EX+'eye-@-closure':0.24,'macrodetails/caucasian-male-young':.7,'macrodetails/caucasian-female-young':.3,'macrodetails/universal-male-young-averagemuscle-averageweight':1.,'head/head-rectangular':.6,'eyes/*-eye-scale-incr':.7,'eyebrows/eyebrows-trans-forward':.3,'nose/nose-scale-horiz-decr':.6,'nose/nose-volume-decr':.5,'chin/chin-width-incr':.4,'cheek/*-cheek-bones-incr':.8,'cheek/*-cheek-volume-decr':.6,'ears/*-ear-scale-decr':2.,'mouth/mouth-scale-horiz-decr':.1},
  cam=dict(CAM,aim=(.10,-.12),lens=78),light=(1450,(.96,.95,1.),260,(.5,.45,.9),900,(.9,.88,1.),1600,(.55,.35,1.)),war=(1200,(1.,.78,.80),200,(.5,.2,.35),600,(1.,.8,.85),2300,(1.,.22,.20)))
