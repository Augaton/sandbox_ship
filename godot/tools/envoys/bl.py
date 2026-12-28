import bpy, numpy as np, math
from mathutils import Vector
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene; s.render.engine='CYCLES'; c=s.cycles; c.device='CPU'; c.use_denoising=True; c.denoiser='OPENIMAGEDENOISE'
    c.max_bounces=6; c.transparent_max_bounces=12; c.use_adaptive_sampling=True; c.adaptive_threshold=.03
    s.render.film_transparent=True; s.view_settings.view_transform='AgX'; s.view_settings.look='AgX - Medium High Contrast'
    s.render.image_settings.file_format='PNG'; s.render.image_settings.color_mode='RGBA'; s.render.use_persistent_data=True
    w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.02,.03,.05,1)
    return s
def co(v): v=np.asarray(v,float); return np.stack([v[...,0],-v[...,2],v[...,1]],-1)
def mesh(name,v,f,mat=None,smooth=True,sub=0,uv=None,sizes=None,fu=None):
    m=bpy.data.meshes.new(name); v=np.asarray(v,np.float32)
    if sizes is None: sizes=np.array([len(x) for x in f]); f=np.concatenate([np.asarray(x) for x in f])
    m.vertices.add(len(v)); m.vertices.foreach_set('co',v.ravel()); m.loops.add(len(f)); m.loops.foreach_set('vertex_index',np.asarray(f,np.int32))
    m.polygons.add(len(sizes)); m.polygons.foreach_set('loop_start',np.concatenate([[0],np.cumsum(sizes)[:-1]]).astype(np.int32))
    if uv is not None:
        l=m.uv_layers.new(name='UVMap'); l.data.foreach_set('uv',uv[fu].astype(np.float32).ravel())
    m.update(calc_edges=True); m.validate()
    m.polygons.foreach_set('use_smooth',np.full(len(m.polygons),smooth)); o=bpy.data.objects.new(name,m); bpy.context.scene.collection.objects.link(o)
    if mat: m.materials.append(mat)
    if sub: d=o.modifiers.new('s','SUBSURF'); d.levels=d.render_levels=sub
    return o
def attr(o,name,val):
    a=o.data.attributes.new(name,'FLOAT','POINT'); a.data.foreach_set('value',np.asarray(val,np.float32)); return a
class Mat:
    def __init__(s,name):
        s.m=bpy.data.materials.new(name); s.m.use_nodes=True; s.t=s.m.node_tree; s.b=s.t.nodes['Principled BSDF']; s.out=s.t.nodes['Material Output']
    def n(s,kind,ins={},**p):
        x=s.t.nodes.new('ShaderNode'+kind)
        for k,v in p.items(): setattr(x,k,v)
        for k,v in ins.items(): s.put(x.inputs[k],v)
        return x
    def put(s,i,v):
        if isinstance(v,bpy.types.NodeSocket): s.t.links.new(v,i)
        elif isinstance(v,bpy.types.Node): s.t.links.new(v.outputs[0],i)
        else:
            i.default_value=(*v,1) if isinstance(v,tuple) and len(v)==3 and i.type=='RGBA' else v
    def set(s,**k):
        for a,v in k.items(): s.put(s.b.inputs[a.replace('_',' ')],v)
        return s
    def pos(s,scale=1.):
        g=s.n('TexCoord').outputs['Object']; return g
    def noise(s,scale,detail=6,rough=.55,dist=0,vec=None): return s.n('TexNoise',{'Scale':scale,'Detail':detail,'Roughness':rough,'Distortion':dist,'Vector':vec or s.pos()}).outputs[0]
    def voro(s,scale,feature='F1',vec=None,rnd=1.): return s.n('TexVoronoi',{'Scale':scale,'Randomness':rnd,'Vector':vec or s.pos()},feature=feature).outputs[0]
    def ramp(s,f,*st):
        r=s.n('ValToRGB',{0:f}); e=r.color_ramp.elements
        while len(e)<len(st): e.new(.5)
        for x,(p,c) in zip(list(e),st): x.position=p; x.color=(*c,1) if isinstance(c,tuple) else (c,c,c,1)
        return r.outputs[0]
    def math(s,op,a,b=0.,c=0.): return s.n('Math',{0:a,1:b,2:c},operation=op).outputs[0]
    def mix(s,f,a,b,mode='MIX'):
        x=s.t.nodes.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type=mode; s.put(x.inputs[0],f); s.put(x.inputs[6],a); s.put(x.inputs[7],b); return x.outputs[2]
    def at(s,name): return s.n('Attribute',attribute_name=name).outputs['Fac']
    def img(s,path,data=False):
        x=s.n('TexImage'); x.image=bpy.data.images.load(path)
        if data: x.image.colorspace_settings.name='Non-Color'
        return x.outputs[0]
    def bump(s,*hs):
        n=None
        for h,d in hs:
            b=s.n('Bump',{'Height':h,'Distance':d,'Strength':1.})
            if n: s.put(b.inputs['Normal'],n)
            n=b.outputs[0]
        s.put(s.b.inputs['Normal'],n); return s
def light(name,loc,at,power,size,col=(1,1,1)):
    l=bpy.data.lights.new(name,'AREA'); l.energy=power; l.size=size; l.color=col; o=bpy.data.objects.new(name,l); o.location=loc
    o.rotation_euler=(Vector(at)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); bpy.context.scene.collection.objects.link(o); return o
def camera(loc,at,lens,w,h):
    s=bpy.context.scene; c=bpy.data.cameras.new('c'); c.lens=lens; o=bpy.data.objects.new('c',c); o.location=loc; o.rotation_euler=(Vector(at)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    s.collection.objects.link(o); s.camera=o; s.render.resolution_x=w; s.render.resolution_y=h; return o
def shoot(path,spp): s=bpy.context.scene; s.cycles.samples=spp; s.render.filepath=path; bpy.ops.render.render(write_still=True)
