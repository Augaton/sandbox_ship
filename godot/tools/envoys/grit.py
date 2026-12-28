import numpy as np,bpy,bl
SKIN={'hide','pearl','wet','stone','crystal','chitin','plate','frill'}
GLASS={'crystal','gem','wing'}
LIT={'gl','hot','ome','omma'}
def gray(c,k): m=sum(c)/3; return tuple(m+(x-m)*k for x in c)
def lamps(K): return (K[0]*2.05,gray(K[1],.85),K[2]*1.9,gray(K[3],.5),K[4]*.8,gray(K[5],.4),K[6]*1.15,gray(K[7],.48))
def bend(c,seed):
    r=np.random.default_rng(seed); W=r.uniform(.7,1.7,(5,3))*r.choice([-1,1],(5,3)); A=r.uniform(-1,1,(5,3))*np.array([.030,.014,.034]); f=r.uniform(0,6.28,5)
    for o in bpy.context.scene.objects:
        if o.type!='MESH' or o.name.startswith('eye'): continue
        m=o.matrix_world; n=len(o.data.vertices); v=np.empty(n*3,np.float32); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3); q=v+np.array(m.translation)-c
        o.data.vertices.foreach_set('co',(v+np.sin(q@W.T+f)@A-np.sin(f)@A).astype(np.float32).ravel()); o.data.update()
def material(m,race):
    x=bl.Mat.__new__(bl.Mat); x.m=m; x.t=m.node_tree; x.b=x.t.nodes.get('Principled BSDF'); x.out=x.t.nodes.get('Material Output'); b=x.b.inputs; got=lambda k:b[k].links[0].from_socket if b[k].links else (tuple(b[k].default_value)[:3] if b[k].type=='RGBA' else b[k].default_value)
    eye=m.name.startswith('eye'); lit=m.name.split('.')[0] in LIT; skin=m.name in SKIN and m.name!='plate'; steel=m.name=='plate'; metal=not b['Metallic'].links and b['Metallic'].default_value>.5
    b['Emission Strength'].links and x.set(Emission_Strength=x.math('MULTIPLY',got('Emission Strength'),.45)) or setattr(b['Emission Strength'],'default_value',b['Emission Strength'].default_value*(.28 if lit else .10 if eye else .45))
    if eye: h=x.ramp(x.n('AmbientOcclusion',{'Distance':.30},samples=8).outputs['AO'],(.30,.10),(.95,1.)); x.set(Base_Color=x.mix(1.,x.n('HueSaturation',{'Saturation':.70,'Value':.36,'Color':got('Base Color')}).outputs[0],h,'MULTIPLY'),Roughness=.16,Coat_Weight=.5,Coat_Roughness=.06); return
    if lit: return
    ao=x.n('AmbientOcclusion',{'Distance':.38},samples=6).outputs['AO']; cav=x.ramp(ao,(.25,1.),(.85,0.)); a=x.noise(2.7,9,.72,.8); d=x.noise(9.,9,.78,.5); s=x.noise(55.,4,.7)
    c=x.n('HueSaturation',{'Saturation':.88 if skin else .85,'Value':.62 if m.name in GLASS else 1.,'Color':got('Base Color')}).outputs[0]
    warm,cool=((.24,.10,.055),(.045,.06,.05)) if skin else ((.13,.065,.03),(.03,.032,.03))
    c=x.mix(x.math('MULTIPLY',x.ramp(a,(.50,0.),(.72,1.)),.34 if skin else .30),c,warm); c=x.mix(x.math('MULTIPLY',x.ramp(a,(.30,1.),(.46,0.)),.38),c,cool)
    c=x.mix(x.math('MULTIPLY',x.ramp(d,(.56,0.),(.66,1.)),.45),c,(.02,.015,.012)); c=x.mix(x.math('MULTIPLY',cav,.80),c,(.016,.011,.009)); c=x.mix(1.,c,x.ramp(s,(.25,.95 if m.name in GLASS else .6),(.75,1.05 if m.name in GLASS else 1.3)),'MULTIPLY')
    old=got('Roughness'); wear=x.ramp(d,(.3,1.),(.7,0.)); glass=m.name in GLASS
    r=x.math('ADD',x.math('MULTIPLY',old,.62 if metal or steel else .66 if skin else .9),x.math('MULTIPLY',wear,.10 if glass else .20 if metal or steel else .26)); r=x.math('ADD',x.math('ADD',r,.05 if glass else 0. if metal or steel else .04 if skin else .08),x.math('MULTIPLY',cav,.35)); r=x.math('ADD',r,x.math('MULTIPLY',x.ramp(s,(.3,0.),(.7,1.)),.02 if glass else .04 if metal or steel else .10))
    for k in ('Coat Weight','Sheen Weight'):
        for l in list(b[k].links): x.t.links.remove(l)
        b[k].default_value*=.6 if m.name in GLASS else .12
    b['Subsurface Weight'].default_value*=.35; b['Specular IOR Level'].default_value=min(b['Specular IOR Level'].default_value,.55)
    x.set(Base_Color=c,Roughness=r); n=b['Normal'].links[0].from_socket if b['Normal'].links else None; vec=x.n('VectorMath',{0:x.n('TexNoise',{'Scale':3.5,'Detail':4.,'Vector':x.pos()}).outputs[1],1:(.12,.12,.12),2:x.pos()},operation='MULTIPLY_ADD').outputs[0]; dull=metal or steel or glass
    for h,q in ((x.ramp(x.voro(21.,'DISTANCE_TO_EDGE',vec=vec),(0.,0.),(.22,1.)),.0 if dull else .016 if skin else .006),(x.voro(46.,vec=vec),.001 if dull else .010 if skin else .005),(x.noise(7.,10,.8,.6),.012 if dull else .06 if skin else .05)):
        u=x.n('Bump',{'Height':h,'Distance':q,'Strength':1.}); n and x.put(u.inputs['Normal'],n); n=u.outputs[0]
    x.put(b['Normal'],n)
def world():
    w=bpy.context.scene.world; x=bl.Mat.__new__(bl.Mat); x.t=w.node_tree; g=x.n('TexCoord').outputs['Generated']; z=x.n('SeparateXYZ',{0:g}).outputs[2]
    n=x.n('TexNoise',{'Scale':2.6,'Detail':5.,'Roughness':.7,'Vector':g}).outputs[0]; c=x.mix(x.ramp(z,(.0,0.),(.55,1.)),(.05,.035,.025),(.20,.23,.27)); c=x.mix(1.,c,x.ramp(n,(.40,.05),(.62,2.2)),'MULTIPLY'); x.put(x.t.nodes['Background'].inputs[0],c)
def weather(race,c):
    world()
    bend(c,sum(map(ord,race)))
    for m in list(bpy.data.materials):
        if m.users and m.node_tree and m.node_tree.nodes.get('Principled BSDF'): material(m,race)
