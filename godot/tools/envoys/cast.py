import bl,body,grit,sculpt as sc,numpy as np,bpy,os,sys,time
from sculpt import S,G,co
from bl import Mat
EX='expression/units/caucasian/'
ANGER={'eyebrows-@-down':1.7,'eyebrows-@-inner-up':-.6,'nose-compression':.7,'nose-@-elevation':.6,'eye-@-slit':.25}
JOY={'eyebrows-@-up':.9,'eyebrows-@-extern-up':.5,'eye-@-slit':.7}
SAD={'eyebrows-@-inner-up':2.4,'eyebrows-@-extern-up':-.8,'eye-@-closure':.22}
AWE={'eyebrows-@-up':2.4,'eye-@-opened-up':1.}
DOUBT={'eyebrows-left-down':1.5,'eyebrows-right-up':2.,'eyebrows-right-extern-up':1.3,'eye-@-slit':.45}
STERN={'eyebrows-@-down':1.2,'eyebrows-@-inner-up':-.8,'nose-compression':.35,'eye-@-slit':.15}
SHUT={'eye-@-closure':1.}
A={'mouth-open':.75}; E_={'mouth-open':.34,'mouth-retraction':.8,'mouth-parling':.35}; O={'mouth-open':.55,'mouth-retraction':-1.3}
RAGE={'mouth-depression-retraction':.7,'mouth-upward-retraction':.7}; GLEE={'mouth-corner-puller':1.}
def add(*d):
    o={}
    for x in d:
        for k,v in x.items(): o[k]=max(o.get(k,0),v) if k.startswith('eye-') else o.get(k,0)+v
    return o
UPPER={'blink':SHUT,'anger':ANGER,'angerblink':add(ANGER,SHUT),'joy':JOY,'joyblink':add(JOY,SHUT),'sad':SAD,'sadblink':add(SAD,SHUT),'awe':AWE,'doubt':DOUBT,'doubtblink':add(DOUBT,SHUT),'side':{},'down':{'eye-@-closure':.25}}
LOWER={'smile':{'mouth-corner-puller':1.1},'frown':{'mouth-depression':1.},'sneer':add(RAGE,{'mouth-parling':.6}),'a':A,'e':E_,'o':O,'f':{'mouth-open':.12,'mouth-parling':.25},'ragea':add(A,RAGE),'ragee':add(E_,RAGE),'gleea':add({'mouth-open':.45},GLEE),'gleee':add({'mouth-open':.18,'mouth-parling':.3},GLEE),'gasp':{'mouth-open':.32,'mouth-retraction':-.7}}
FACES={'calm':{},**UPPER,**LOWER}
GAZE={'side':(9,0,-.5),'down':(3,0,-6.)}
def build(race,pose):
    D=RACES[race]; t=dict(D['morph']); g=D.get('stern',.6)
    for k,w in STERN.items(): t[EX+k]=t.get(EX+k,0)+w*g
    v=body.morph(t); ex={EX+k:w*(D.get('open',1) if 'mouth-open' in k else D.get('shut',1) if 'closure' in k else D.get('rage',1) if 'upward' in k or 'depression-r' in k else D.get('glee',1) if 'puller' in k else D.get('brow',1) if 'brows' in k else 1) for k,w in FACES[pose].items()}
    p=body.morph(ex,v); cut=sc.eyes(v)[0][0][2]-5.2; R,F,U=sc.dense(v,cut); P,_,_=sc.dense(p,cut) if ex else (R,F,U)
    return D,v,p,R,P,F,U
def teeth(p,col):
    for n,c,f in(('teeth_teeth_base',col,'teeth_teeth_base.png'),('tongue_tongue01',(.45,.12,.12),None)):
        _,a,q=body.fit(n,p); fv,z,u,uv=body.faces(a); m=Mat(n); b=m.img(body.pack.ASSETS+'/textures/'+f) if f else c
        m.set(Base_Color=m.mix(1.,b,c,'MULTIPLY') if f else c,Roughness=.25); bl.mesh(n,co(q),fv,m.m,sizes=z,uv=uv,fu=u,sub=1)
def skin(name,tex): 
    m=Mat(name); return m,m.n('RGBToBW',{0:m.img(body.pack.ASSETS+'/textures/'+tex)}).outputs[0]
def rust(name,base,metal=1.,rough=.42,edge=(.55,.5,.46),grime=.6,tint=0.):
    m=Mat(name); n1=m.noise(2.2,8,.65); n2=m.noise(14.,6,.7); sc_=m.noise(3.,10,.75,vec=m.n('Mapping',{0:m.pos(),3:(1.,1.,14.)}).outputs[0])
    pt=m.n('NewGeometry').outputs['Pointiness']; wear=m.math('MULTIPLY',m.ramp(pt,(.505,0.),(.54,1.)),m.ramp(n2,(.35,.2),(.6,1.)))
    dirt=m.ramp(m.math('ADD',m.math('MULTIPLY',n1,.6),m.math('MULTIPLY',n2,.4)),(.38,1.),(.62,0.)); cav=m.ramp(pt,(.46,1.),(.5,0.))
    c=m.mix(m.math('MULTIPLY',dirt,grime),base,(.05,.028,.018)); c=m.mix(cav,c,(.012,.01,.01)); c=m.mix(wear,c,edge)
    m.set(Base_Color=c,Metallic=metal,Roughness=m.math('ADD',rough-.12,m.math('MULTIPLY',m.math('ADD',sc_,m.math('MULTIPLY',dirt,.6)),.28))); m.bump((n2,.006),(sc_,.004)); return m
for part in ('races','newcomers','might'): exec(open(os.path.join(os.path.dirname(__file__),part+'.py')).read())
def stage(D,E,war,w,h,accent=False):
    s=bpy.context.scene; c=(E[0][0]+E[1][0])/2; C=np.array([0,c[1]+.6,c[2]]); X=D['cam']
    Z=X.get('far',15.); bl.camera((C[0]+X['off']*Z/15,C[1]-Z,C[2]+X.get('rise',.3)),(C[0]+X['aim'][0],C[1],C[2]+X['aim'][1]),X['lens']*Z/15,w,h)
    K=grit.lamps(D['war' if war else 'light']); L=lambda n,p,e,z,col:bl.light(n,C+np.array(p),C+np.array([0,0,-.3]),e,z,col)
    if accent:
        s.world.node_tree.nodes['Background'].inputs[1].default_value=0; L('rim',(5,4.5,1.6),900,2.5,(1,1,1)); L('rim2',(-5,5,2.4),500,2.,(1,1,1)); return
    L('key',(-7.2,-3.9,4.4),K[0],1.3,K[1]); B=L('fill',(6,-7,-.5),K[2],5.,K[3]); T=L('top',(.5,2.5,6),K[4],3.,K[5]); k=L('kick',(5,3.5,.6),K[6],2.,K[7]); g=bpy.data.collections.new('lit'); [g.objects.link(o) for o in s.objects if o.type=='MESH' and not o.name.startswith('eye')]; k.light_linking.receiver_collection=g; T.light_linking.receiver_collection=g; B.light_linking.receiver_collection=g; h=bpy.data.collections.new('gaze'); [h.objects.link(o) for o in s.objects if o.name.startswith('eye')]; L('spark',(1.6,-7.,.6),K[2]*.8,1.6,K[3]).light_linking.receiver_collection=h
BODY=('lj','ls','lt','aj','as','ap','aw','ac','ag','st','gu','mr','mw','we'); HEAD=('head','fr','ry','gt','gs','bb','brd','brg')
def weigh(c):
    for o in bpy.context.scene.objects:
        if o.type!='MESH': continue
        v=np.array([o.matrix_world@x.co for x in o.data.vertices])-c; low=v[:,2].min(); far=abs((v[:,0].min()+v[:,0].max())/2)
        head=o.name.startswith(HEAD) or not o.name.startswith(BODY) and (low>-.45 or low>-1.6 and far<1.1); bl.attr(o,'mass',(np.ones(len(v)) if o.name.startswith(('fr','ry')) else S(-2.1,-1.35,v[:,2]))*head)
def make(race,pose='calm',war=False,path=None,w=480,h=427,spp=32,accent=False,depth=False,mass=False):
    s=bl.reset(); D,v,p,R,P,F,U=build(race,pose); E=D['make'](v,p,R,P,F,U,dict(shut='blink' in pose,gaze=np.array(GAZE.get(pose,(0,0,0)))+D['cam'].get('gaze',(0,0,0))),war); ennoble(race,R,P,F,E,war,0*R); grit.weather(race,(E[0][0]+E[1][0])/2); stage(D,E,war,w,h,accent)
    if accent:
        for m in bpy.data.materials:
            b=m.node_tree and m.node_tree.nodes.get('Principled BSDF')
            if b:
                for l in list(b.inputs['Emission Strength'].links): m.node_tree.links.remove(l)
                b.inputs['Emission Strength'].default_value=0
    if depth:
        m=Mat('depth'); y=m.n('SeparateXYZ',{0:m.n('NewGeometry').outputs['Position']}).outputs[1]; near=E[0][0][1]-1.
        m.t.links.new(m.n('Emission',{0:m.math('DIVIDE',m.math('SUBTRACT',near+3.4,y),3.4)}).outputs[0],m.out.inputs[0]); s.view_layers[0].material_override=m.m
        s.view_settings.view_transform='Raw'; s.view_settings.look='None'; s.cycles.use_denoising=False
    if mass:
        weigh((E[0][0]+E[1][0])/2); m=Mat('mass'); m.t.links.new(m.n('Emission',{0:m.at('mass')}).outputs[0],m.out.inputs[0]); s.view_layers[0].material_override=m.m
        s.view_settings.view_transform='Raw'; s.view_settings.look='None'; s.cycles.use_denoising=False
    bl.shoot(path or os.path.abspath(f'{race}.png'),spp); return E
if __name__=='__main__':
    a=sys.argv[1:]; T=time.time(); make(a[0],a[1] if len(a)>1 else 'calm',len(a)>2 and a[2]=='war'); print('TIME',time.time()-T)
