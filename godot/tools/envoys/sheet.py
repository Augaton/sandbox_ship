import sys,numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as blur,distance_transform_edt as near,median_filter as median,binary_dilation as grow
from bake import W,H,CW,UH,LH,O,path
from cast import UPPER,LOWER,GAZE
GLINT={'klaed':161,'orghast':161}
SPAN=96; SET=128
SIZE=(W*2,H+UH+LH*2)
def places():
    for i,f in enumerate(UPPER): yield f,((W+i%3*CW,i//3*UH) if i<6 else ((i-6)*CW,H))
    for i,f in enumerate(LOWER): yield f,(i%6*CW,H+UH+i//6*LH)
def picture(r,f):
    im=Image.open(path(r,f)).convert('RGBA')
    if r not in GLINT or f in LOWER: return im
    if f in UPPER: im=im.resize((CW,UH)); x,y=0,0
    else: x,y=O[r][:2]
    x+=GLINT[r]; y+=70; a=np.asarray(im).copy(); b=a[y:y+45,x:x+26,:3].astype(float); m=np.stack([median(b[...,i],15) for i in range(3)],-1); w=blur(grow((b-m).mean(-1)>28,iterations=2)*1.,.8)[...,None]; a[y:y+45,x:x+26,:3]=b*(1-w)+m*w; return Image.fromarray(a)
def half(a): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((W//2,H//2),Image.BOX))
def spread(a,k,s): return blur(a[tuple(near(k<.5,return_distances=False,return_indices=True))],s)
def rgba(r,f): return np.asarray(picture(r,f)).astype(float)/255
def raw(r,f):
    a=np.asarray(Image.open(path(r,'drift-'+f)).convert('RGBA')).astype(float)/255; k=a[...,3]>.6; return np.where(k[...,None],(a[...,:2]*255-SET)/255*SPAN,0),np.where(k,a[...,2],-1.)
def drift(r,f):
    d,z=raw(r,f); o=d.copy(); m=np.hypot(d[...,0],d[...,1]); best=m.copy(); soft=2.4
    if f in GAZE: soft=1.
    elif f in UPPER: o*=np.clip((near(np.hypot(*np.moveaxis(raw(r,'side')[0],-1,0))<1)-2)/12,0,1)[...,None]
    else:
        for R in range(1,13):
            for t in np.arange(0,2*np.pi,np.pi/6):
                s=lambda q:np.roll(q,(int(round(np.sin(t)*R)),int(round(np.cos(t)*R))),(0,1)); w=s(m)*(1-R/13); i=(s(z)>z+.12)&(w>best); o[i]=(s(d)*(1-R/13))[i]; best[i]=w[i]
    x,y,h=(O[r][0],O[r][1],UH) if f in UPPER else (O[r][0],O[r][2],LH); g=np.mgrid[:h,:CW]; w=np.clip(np.minimum(np.minimum(g[1],CW-1-g[1]),np.minimum(g[0],h-1-g[0]))/22,0,1)
    return np.stack([np.asarray(Image.fromarray((np.asarray(Image.fromarray(blur(o[...,i],soft).astype(np.float32)).resize((W,H),Image.BILINEAR))[y:y+h,x:x+CW]*w).astype(np.float32)).resize((CW//4,h//4),Image.BOX)) for i in range(2)]+[np.zeros((h//4,CW//4))],-1)
def main(out,races):
    for r in races:
        im=Image.new('RGBA',SIZE); im.paste(picture(r,'calm'),(0,0))
        for f,at in places(): im.paste(picture(r,f).resize((CW,UH if f in UPPER else LH)),at)
        c,w,l,d,b=(rgba(r,f) for f in ('calm','war','accent','depth','mass')); k=half((c[...,3]>.98)*1.); g=Image.new('RGB',(W//2,H))
        q=np.stack([spread(half(blur(w[...,i],1.5)),k,1.2)/np.maximum(spread(half(blur(c[...,i],1.5)),k,1.2),.02) for i in range(3)],-1)
        z=d[...,0]/np.maximum(d[...,3],.01); hz=half(z); z=blur(np.where(k>.5,hz,spread(hz,k,10)),9 if r in ('vahri','aelith','xyrr') else 5)
        g.paste(Image.fromarray(np.uint8(np.clip(np.sqrt(np.clip(q,0,4))/2,0,1)*255)),(0,0)); t=half(b[...,0]/np.maximum(b[...,3],.01)); t=blur(np.where(k>.5,t,spread(t,k,6)),5); s=np.stack([half(l[...,:3].max(-1)*l[...,3]),np.clip(z,0,1),np.clip(t,0,1)],-1); g.paste(Image.fromarray(np.uint8(np.clip(s,0,1)*255)),(0,H//2))
        m=np.zeros((LH//2+UH//2,CW*6//4,3))
        for top,l in ((0,LOWER),(LH//2,UPPER)):
            for i,f in enumerate(l): c=drift(r,f); h,w=c.shape[:2]; m[top+i//6*h:top+i//6*h+h,i%6*w:i%6*w+w]=c
        Image.fromarray(np.uint8(np.clip(np.round(m/48*127+128),0,255))).save(f'{out}/{r}-drift.png',optimize=True)
        im.save(f'{out}/{r}.webp',quality=90,method=6,alpha_quality=95); g.save(f'{out}/{r}-light.webp',quality=92,method=6)
if __name__=='__main__': main(sys.argv[1],sys.argv[2:] or O)
