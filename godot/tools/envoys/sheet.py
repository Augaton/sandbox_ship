import sys,numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as blur,distance_transform_edt as near
from bake import W,H,CW,UH,LH,O,path
from cast import UPPER,LOWER
SIZE=(W*2,H+UH+LH*2)
def places():
    for i,f in enumerate(UPPER): yield f,((W+i%3*CW,i//3*UH) if i<6 else ((i-6)*CW,H))
    for i,f in enumerate(LOWER): yield f,(i%6*CW,H+UH+i//6*LH)
def half(a): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((W//2,H//2),Image.BOX))
def spread(a,k,s): return blur(a[tuple(near(k<.5,return_distances=False,return_indices=True))],s)
def rgba(r,f): return np.asarray(Image.open(path(r,f)).convert('RGBA')).astype(float)/255
def main(out,races):
    for r in races:
        im=Image.new('RGBA',SIZE); im.paste(Image.open(path(r,'calm')),(0,0))
        for f,at in places(): im.paste(Image.open(path(r,f)).resize((CW,UH if f in UPPER else LH)),at)
        c,w,l,d=(rgba(r,f) for f in ('calm','war','accent','depth')); k=half((c[...,3]>.98)*1.); g=Image.new('RGB',(W//2,H))
        q=np.stack([spread(half(blur(w[...,i],1.5)),k,1.2)/np.maximum(spread(half(blur(c[...,i],1.5)),k,1.2),.02) for i in range(3)],-1)
        z=d[...,0]/np.maximum(d[...,3],.01); hz=half(z); z=blur(np.where(k>.5,hz,spread(hz,k,10)),5)
        g.paste(Image.fromarray(np.uint8(np.clip(np.sqrt(np.clip(q,0,4))/2,0,1)*255)),(0,0)); s=np.stack([half(l[...,:3].max(-1)*l[...,3]),np.clip(z,0,1),0*z],-1); g.paste(Image.fromarray(np.uint8(np.clip(s,0,1)*255)),(0,H//2))
        im.save(f'{out}/{r}.webp',quality=90,method=6,alpha_quality=95); g.save(f'{out}/{r}-light.webp',quality=92,method=6)
if __name__=='__main__': main(sys.argv[1],sys.argv[2:] or O)
