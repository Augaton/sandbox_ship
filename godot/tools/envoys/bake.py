import cast,bpy,os,sys
W,H,CW,CH=720,640,240,352; O={'klaed':(200,125),'nairan':(202,141),'nautolan':(207,150)}
if __name__=='__main__':
    r=sys.argv[1]; spp=int(sys.argv[2]); os.makedirs('out',exist_ok=True)
    real=cast.bl.shoot
    for war in (False,True):
        for pose in ('calm','blink','talka','talkb'):
            def shoot(path,n):
                s=bpy.context.scene
                if pose!='calm':
                    x,y=O[r]; s.render.use_border=True; s.render.use_crop_to_border=True; s.render.border_min_x=x/W; s.render.border_max_x=(x+CW)/W; s.render.border_max_y=1-y/H; s.render.border_min_y=1-(y+CH)/H
                s.cycles.adaptive_threshold=.015; real(path,n)
            cast.bl.shoot=shoot; p=os.path.abspath(f'out/{r}-{"war" if war else "calm"}-{pose}.png')
            if not os.path.exists(p): cast.make(r,pose,war,p,W,H,spp)
    cast.bl.shoot=real; cast.make(r,'calm',False,os.path.abspath(f'out/{r}-accent.png'),W,H,spp,True)
