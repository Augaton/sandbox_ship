import sys,numpy as np
from PIL import Image
from bake import W,H,CW,CH,O
def main(out):
    for r in sys.argv[2:] or O:
        im=Image.new('RGBA',(W*2,H+CH))
        for k,m in enumerate(('calm','war')):
            im.paste(Image.open(f'out/{r}-{m}-calm.png'),(k*W,0))
            for i,p in enumerate(('blink','talka','talkb')): im.paste(Image.open(f'out/{r}-{m}-{p}.png').resize((CW,CH)),((k*3+i)*CW,H))
        im.save(f'{out}/{r}.webp',quality=90,method=6,alpha_quality=95)
        a=np.asarray(Image.open(f'out/{r}-accent.png')).astype(float); l=np.uint8(a[...,:3].max(-1)*a[...,3]/255); Image.fromarray(l).resize((W//2,H//2),Image.LANCZOS).save(f'{out}/{r}-rim.webp',quality=85,method=6)
if __name__=='__main__': main(sys.argv[1])
