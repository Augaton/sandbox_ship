import cast,bpy,os,sys
W,H,CW,UH,LH=720,640,240,152,256; O={'klaed':(200,152,276),'nairan':(202,172,296),'nautolan':(207,158,282),'orghast':(202,166,290),'vahri':(197,186,310),'aelith':(203,191,315),'xyrr':(199,182,306),'mekhane':(201,183,307)}
FULL={'calm':{},'war':dict(war=True),'accent':dict(accent=True),'depth':dict(depth=True)}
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
        if not os.path.exists(path(r,f)): cast.make(r,'calm' if f in FULL else f,path=path(r,f),w=W,h=H,spp=16 if f=='depth' else spp,**FULL.get(f,{}))
