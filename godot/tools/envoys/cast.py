import bl,body,sculpt as sc,numpy as np,bpy,os,sys,time
from sculpt import S,G,co
from bl import Mat
EX='expression/units/caucasian/'
POSE={
 'calm':{}, 'blink':{'eye-@-closure':1.},
 'talka':{'mouth-open':.28,'mouth-elevation':.1}, 'talkb':{'mouth-open':.6,'mouth-retraction':.25},
}
ANGER={'eyebrows-@-down':1.,'nose-compression':.7,'nose-@-elevation':.6,'eye-@-slit':.25,'mouth-depression':.5}
def build(race,pose,war):
    D=RACES[race]; t=dict(D['morph']); v=body.morph(t); ex={EX+k:w*(D.get('open',1) if 'mouth-open' in k else D.get('shut',1) if 'closure' in k else 1) for k,w in POSE[pose].items()}
    if war:
        for k,w in ANGER.items(): ex[EX+k]=ex.get(EX+k,0)+w*(1 if pose!='blink' or 'eye' not in k else 0)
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
exec(open(os.path.join(os.path.dirname(__file__),'races.py')).read())
def stage(D,E,war,w,h,accent=False):
    s=bpy.context.scene; c=(E[0][0]+E[1][0])/2; C=np.array([0,c[1]+.6,c[2]]); X=D['cam']
    bl.camera((C[0]+X['off'],C[1]-15,C[2]+X.get('rise',.3)),(C[0]+X['aim'][0],C[1],C[2]+X['aim'][1]),X['lens'],w,h)
    K=D['war' if war else 'light']; L=lambda n,p,e,z,col:bl.light(n,C+np.array(p),C+np.array([0,0,-.3]),e,z,col)
    if accent:
        s.world.node_tree.nodes['Background'].inputs[1].default_value=0; L('rim',(5,4.5,1.6),900,2.5,(1,1,1)); L('rim2',(-5,5,2.4),500,2.,(1,1,1)); return
    L('key',(-4.2,-6.5,3.6),K[0],2.6,K[1]); L('fill',(6,-7,-.5),K[2],5.,K[3]); L('top',(.5,2.5,6),K[4],3.,K[5]); L('kick',(5,3.5,.6),K[6],2.,K[7])
def make(race,pose='calm',war=False,path=None,w=480,h=427,spp=32,accent=False):
    s=bl.reset(); D,v,p,R,P,F,U=build(race,pose,war); E=D['make'](v,p,R,P,F,U,pose,war); stage(D,E,war,w,h,accent)
    if accent:
        for m in bpy.data.materials:
            b=m.node_tree and m.node_tree.nodes.get('Principled BSDF')
            if b:
                for l in list(b.inputs['Emission Strength'].links): m.node_tree.links.remove(l)
                b.inputs['Emission Strength'].default_value=0
    bl.shoot(path or os.path.abspath(f'{race}.png'),spp); return E
if __name__=='__main__':
    a=sys.argv[1:]; T=time.time(); make(a[0],a[1] if len(a)>1 else 'calm',len(a)>2 and a[2]=='war'); print('TIME',time.time()-T)
