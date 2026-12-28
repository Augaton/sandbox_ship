import cast,bpy,os,sys
W,H,CW,UH,LH=720,640,240,152,256; O={'klaed':(218,174,298),'nairan':(219,201,325),'nautolan':(219,175,299),'orghast':(221,194,318),'vahri':(219,191,315),'aelith':(221,204,328),'xyrr':(221,204,328),'mekhane':(220,201,325)}
FULL={'calm':{},'war':dict(war=True),'accent':dict(accent=True),'depth':dict(depth=True),'mass':dict(mass=True)}
def path(r,f): return os.path.abspath(f'out/{r}-{f}.png')
if __name__=='__main__':
    r,spp=sys.argv[1],int(sys.argv[2]); part,of=map(int,sys.argv[3].split('/')) if len(sys.argv)>3 else (0,1); os.makedirs('out',exist_ok=True); real=cast.bl.shoot
    for f in ([*FULL]+[*cast.UPPER]+[*cast.LOWER])[part::of]:
        def shoot(p,n):
            s=bpy.context.scene
            if f not in FULL:
                x=O[r][0]; y,h=(O[r][1],UH) if f in cast.UPPER else (O[r][2],LH); s.render.use_border=True; s.render.use_crop_to_border=True
                s.render.border_min_x=x/W; s.render.border_max_x=(x+CW)/W; s.render.border_max_y=1-y/H; s.render.border_min_y=1-(y+h)/H
            s.cycles.adaptive_threshold=.015; real(p,n)
        cast.bl.shoot=shoot
        if not os.path.exists(path(r,f)): cast.make(r,'calm' if f in FULL else f,path=path(r,f),w=W,h=H,spp=16 if f in ('depth','mass') else spp,**FULL.get(f,{}))
