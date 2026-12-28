import bpy,cast,os,sys,numpy as np
from bake import W,H,O,path
from cast import UPPER,LOWER
SPAN=96
def spots():
    s=bpy.context.scene; d={}
    for o in s.objects:
        if o.type!='MESH': continue
        v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); d[o.name]=v.reshape(-1,3)
    return d
def flat(v):
    s=bpy.context.scene; m=np.array(s.camera.calc_matrix_camera(bpy.context.evaluated_depsgraph_get(),x=W,y=H)@s.camera.matrix_world.inverted()); q=np.c_[v,np.ones(len(v))]@m.T; q=q[:,:2]/q[:,3:]
    return np.c_[(q[:,0]+1)*W/2,(1-q[:,1])*H/2]
def main(r):
    real=cast.bl.shoot; cast.bl.shoot=lambda p,n:None; at={}
    for f in [f for f in (*UPPER,*LOWER) if not os.path.exists(path(r,'drift-'+f))]: cast.make(r,f,w=W,h=H); at[f]=spots()
    keep={}
    def shoot(p,n):
        s=bpy.context.scene; home=spots(); e=s.view_layers[0].material_override.node_tree
        glow=[x for x in e.nodes if x.type=='EMISSION'][0].inputs[0]; deep=glow.links[0].from_socket; t=e.nodes.new('ShaderNodeAttribute'); t.attribute_name='drift'; sp=e.nodes.new('ShaderNodeSeparateXYZ'); e.links.new(t.outputs['Vector'],sp.inputs[0]); j=e.nodes.new('ShaderNodeCombineXYZ')
        for i in range(2): e.links.new(sp.outputs[i],j.inputs[i])
        e.links.new(deep,j.inputs[2]); e.links.new(j.outputs[0],glow)
        s.render.image_settings.color_depth='16'; s.render.resolution_percentage=50; s.cycles.use_adaptive_sampling=False
        for f in at:
            for k,v in home.items():
                o=bpy.data.objects[k]; a=o.data.attributes.get('drift') or o.data.attributes.new('drift','FLOAT_VECTOR','POINT'); w=at[f].get(k)
                g=np.zeros((len(v),3),np.float32)+.5
                if w is not None and len(w)==len(v): g[:,:2]=.5+(flat(w)-flat(v))/SPAN
                else: print('SKIP',f,k)
                a.data.foreach_set('vector',np.clip(g,0,1).ravel())
            real(path(r,'drift-'+f),12)
    cast.bl.shoot=shoot; cast.make(r,'calm',w=W,h=H,depth=True)
if __name__=='__main__': os.makedirs('out',exist_ok=True); main(sys.argv[1])
