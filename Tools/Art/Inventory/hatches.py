"""The six hatches weapons come out of, and what lies on the floor."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from prison import Piece
from inventory import ST, WOOD, GRN, BRASS, GLASS, FIRE, RAG, F
W,D,SW=36,12,14          # width, depth in the stone, how far the doors hang out
YEL=((66,46,14),(184,126,28),(232,178,58)); AMBER=(255,176,60); ALARM=(255,48,36); NIGHT=np.array((.80,.86,1.08))
def hatch(state,lamp=None):
    """drawn for a ceiling, opening down; the stone ends at y = D"""
    p=Piece(W,D+SW,2); p.rect(0,0,W,D,ST[1]).rect(0,0,W,1,ST[3]).rect(0,1,1,D-1,ST[3]).rect(W-1,1,1,D-1,ST[0]).speck(1,1,W-2,D-1,(74,40,28),.06)
    for x in (1,W-3): p.rect(x,2,2,2,ST[3]).px(x+1,3,ST[0])
    if state=='open':
        p.rect(4,2,28,D-2,(5,6,9)).rect(4,2,28,1,(0,0,0)).rect(5,4,26,1,(16,18,24)).rect(5,7,26,1,(16,18,24))
        for x,o in ((3,1),(30,0)):
            for y in range(D,D+SW): p.rect(x,y,3,1,YEL[1] if (y//3)%2 else YEL[0]).rect(x+(0 if o else 2),y,1,1,ST[3])
            p.rect(x,D+SW-1,3,1,ST[2])
    else:
        p.rect(4,3,28,2,ST[2]).rect(4,3,28,1,ST[3]).rect(4,5,28,D-5,ST[1])
        for x in range(4,32):
            if x in (17,18): continue
            for y in range(6,D): p.px(x,y,YEL[1] if ((x+y)//4)%2 else YEL[0])
            p.px(x,6,ST[3]); p.px(x,D-1,YEL[2] if ((x+D-1)//4)%2 else YEL[0])
        p.rect(17,6,2,D-6,(14,15,19))
    for x in (0,W-3): p.rect(x,D-4,3,4,ST[0]).rect(x,D-3,3,3,lamp or (70,34,26)); lamp and p.px(x+1,D-2,(255,240,210))
    q=p.a[...,:3].astype(float)     # the doors sit back in the frame, and the frame is as worn as the stone
    q[0]*=.66; q[1:D,0]*=.66; q[1,1:-1]*=.8
    if state!='open': q[5,4:32]*=.45; q[6,4:32]*=.62; q[7,4:32]*=.8; q[6:D,4]*=.6; q[6:D,31]*=.6
    p.a[...,:3]=q; return p.a
SWING=(0,18,40,62,80,90)     # degrees of each picture, from closed to open
def swinging(k):
    """one picture of the doors on their way: each half turns around its outer end"""
    if k==0: return np.concatenate([hatch('closed')[:D],np.zeros((SW,W,4),np.uint8)])
    a=hatch('open').copy(); a[D:]=0; t=np.radians(SWING[k]); q=(90-SWING[k])/90; thick=3+3*q
    for right in (0,1):
        hx,hy=(31.5,D-1.) if right else (3.5,D-1.); sx=-1 if right else 1
        for y in range(5,D+SW):
            for x in range(3,33):
                dx,dy=(x-hx)*sx,y-hy; along=dx*np.cos(t)+dy*np.sin(t); up=dx*np.sin(t)-dy*np.cos(t)      # up is into the hatch
                if not(-.5<=along<13.6 and -.6<=up<thick-.6): continue
                c=YEL[1] if (int(along+(up if q>.5 else 0)+1)//(4 if q>.5 else 3))%2 else YEL[0]
                if up>=thick-1.6: c=ST[3]
                if along>=12.6: c=ST[2]
                a[y,x]=(*c,255)
    return a
def small(s):
    c={'.':None,'s':ST[3],'l':ST[4],'m':ST[2],'d':ST[1],'k':ST[0],'W':WOOD[2],'w':WOOD[1],'v':WOOD[0],'B':BRASS[2],'b':BRASS[1],'G':GRN[3],'g':GRN[2],'h':GRN[1],'n':GRN[0],'C':GLASS[2],'c':GLASS[1],'o':(176,110,36),'R':RAG[1],'f':FIRE[1],'x':(84,70,57),'y':(43,35,29)}
    s=s.split(); a=np.zeros((len(s),max(map(len,s)),4),np.uint8)
    for y,r in enumerate(s):
        for x,q in enumerate(r):
            if c[q]: a[y,x]=(*c[q],255)
    return a
PISTOL=small('.d........d .sssssssssk .mddmmmmmmm .dddddddd.. .yxy....... .yxy....... yxxy....... yyy........')
AK=small('.............m......m. WWWWmsssssmWWWWsssssss wwwwmmmmmmmwwwwmdddd.. vv..dvvdsddd........... .....vv..sdd........... .....vv...sdd.......... ...........sd..........')
MAG_L=small('Bb. smd sdd smd sdd sss'); MAG_H=small('Bb.. smd. sdd. smd. .sdd .smd ..sd'); NADE=small('.ss. .msl gGgh ghgh hggn .hn.'); MOLO=small('..f. .RR. .Cc. Cooc Cooc cooc')
FLIP=lambda a:a[::-1]
def put(im,a,x,y,k=1.):
    h,w=a.shape[:2]
    for j in range(h):
        for i in range(w):
            if a[j,i,3] and 0<=y+j<im.shape[0] and 0<=x+i<im.shape[1]: im[y+j,x+i]=np.clip(a[j,i,:3]*k,0,255)
def lit(im,a,x,y,c=(255,226,150)):      # with a thin line around it: you can pick this up
    m=np.pad(a[...,3]>0,1); e=m.copy(); e[1:]|=m[:-1]; e[:-1]|=m[1:]; e[:,1:]|=m[:,:-1]; e[:,:-1]|=m[:,1:]; q=np.zeros(m.shape+(4,),np.uint8); q[e&~m]=(*c,255); put(im,q,x-1,y-2); put(im,a,x,y-1)
ME=(575,504); REACH=60      # the player in blue, and how close he has to be
def dark(im,a,x,y): put(im,a,x,y,.95); glint(im,x+a.shape[1]//2+1,y+a.shape[0]//2)
def glow(im,x,y,c,r,s):
    yy,xx=np.mgrid[0:im.shape[0],0:im.shape[1]]; d=np.clip(1-np.hypot(xx-x,yy-y)/r,0,1)**2; im+=d[...,None]*np.array(c)*s; np.clip(im,0,255,im)
PLACES=[('ceiling',138,24),('ceiling',786,24),('pillar',138,276),('pillar',786,276),('left',24,327),('right',910,327)]
def place(im,i,state,lamp=None):
    kind,x,y=PLACES[i]; a=hatch(state,lamp)
    if kind=='left': a=np.rot90(a,1)
    if kind=='right': a=np.rot90(a,-1)
    stone=np.zeros(im.shape[:2],bool)
    if kind=='ceiling': stone[:36]=1
    elif kind=='pillar': stone[y-40:288,x:x+W]=1
    elif kind=='left': stone[:,:36]=1
    else: stone[:,924:]=1
    body=np.zeros(im.shape[:2],bool); h_,w_=a.shape[:2]; body[y:y+h_,x:x+w_]=a[...,3]>0; body&=stone; rng=np.random.default_rng(i+3); ring=body.copy()
    for k in (.42,.7,.84,.93):      # a dark gap in the stone around it, then dirt that fades out
        g=ring.copy(); g[1:]|=ring[:-1]; g[:-1]|=ring[1:]; g[:,1:]|=ring[:,:-1]; g[:,:-1]|=ring[:,1:]; new=g&~ring&stone
        im[new]*=k if k<.5 else (k+rng.uniform(-.1,.1,(new.sum(),1))); ring=g
    down=y+h_ if kind in('left','right') else None
    if down:                        # rust and water run down the wall below it
        for cx in range(x+(0 if kind=='left' else SW)+1,x+(D if kind=='left' else w_)-1):
            l=int(rng.integers(0,15)) if rng.random()<.6 else 0
            for j in range(l): im[down+1+j,cx]=im[down+1+j,cx]*(1-.5*(1-j/l))+np.array((62,32,24))*.5*(1-j/l)
    # the light that falls on the stone there falls on it too
    lum=BASE.sum(2); clean=stone.copy()
    if kind=='pillar': clean[y:]=0; clean[:,[x,x+W-1]]=0      # not the stripes that were there before
    near=np.zeros_like(stone); near[max(0,y-10):y+h_+10,max(0,x-10):x+w_+10]=1; mid=np.median(lum[near&clean]); put(im,a,x,y,NIGHT)
    for yy,xx in np.argwhere(body):
        q=slice(max(0,(yy if kind!='pillar' else y-4)-3),(yy if kind!='pillar' else y-4)+4),slice(max(0,xx-3),xx+4)
        im[yy,xx]=np.clip(im[yy,xx]*np.clip(lum[q][clean[q]].mean()/mid,.8,1.15),0,255)
    if kind=='pillar':              # its edges run on past the hatch
        for e in (x,x+W-1): im[y:y+D-4,e]=BASE[y-14:y-14+D-4,e]*.8
    if lamp:
        e={'ceiling':((x+1,y+D),(x+W-2,y+D)),'pillar':((x+1,y+D),(x+W-2,y+D)),'left':((x+D,y+1),(x+D,y+W-2)),'right':((x+SW,y+1),(x+SW,y+W-2))}[kind]
        for q in e: glow(im,*q,lamp,34,.33)
def glint(im,x,y): 
    for i,j,k in ((0,0,1.),(1,0,.6),(-1,0,.6),(0,1,.6),(0,-1,.6),(2,0,.25),(-2,0,.25),(0,2,.25),(0,-2,.25)): im[y+j,x+i]=im[y+j,x+i]*(1-k)+255*k
def big(im,box,z): return Image.fromarray(np.clip(im,0,255).astype(np.uint8)).crop(box).resize(((box[2]-box[0])*z,(box[3]-box[1])*z),0)
BASE=np.asarray(Image.open('arena_px.png').convert('RGB')).astype(float)
def turned(a,deg): return np.asarray(Image.fromarray(a).rotate(deg,Image.NEAREST,expand=True))
if __name__=='__main__':
    # every place, every state
    st=[('Closed','closed',None),('Warning: blinks','closed',AMBER),('Something special is coming','closed',ALARM),('Open','open',AMBER)]
    bx=[(0,(112,8,200,68),'Ceiling'),(2,(112,250,200,310),'Pillar bottom'),(4,(0,315,88,375),'Side wall')]; Z=5; cw,ch=88*Z,60*Z
    o=Image.new('RGB',(4*(cw+20)+20,3*(ch+20)+740),(24,25,31)); d=ImageDraw.Draw(o)
    for c,(t,s,l) in enumerate(st): d.text((20+c*(cw+20),14),t,font=F(24,True),fill=(240,236,225))
    for r,(i,b,n) in enumerate(bx):
        for c,(t,s,l) in enumerate(st):
            im=BASE.copy(); place(im,i,s,l)
            if s=='open': put(im,turned((PISTOL,AK,MAG_H)[r],(-60,25,40)[r]),*((150,42),(146,292),(54,338))[r])
            x,y=20+c*(cw+20),50+r*(ch+20); o.paste(big(im,b,Z),(x,y)); d.text((x+8,y+6),n,font=F(18),fill=(225,222,214))
    y0=50+3*(ch+20)+10; d.text((20,y0),'On the floor',font=F(24,True),fill=(240,236,225)); im=BASE.copy(); im2=BASE.copy(); fl=504; X=262
    for a,n,g in ((FLIP(PISTOL),'Pistol',1),(AK,'AK',1),(np.rot90(MAG_L),'Light magazine',0),(np.rot90(MAG_H),'Heavy magazine',0),(NADE,'Grenade',0),(np.rot90(MOLO),'Molotov',0)):
        put(im,a,X,fl-a.shape[0],.95); lit(im2,a,X,fl-a.shape[0]); g and glint(im,X+8,fl-a.shape[0]+(6 if n=='Pistol' else 1)); d.text((20+(X-250)*11,y0+36),n,font=F(18),fill=(205,203,196)); X+=30 if n in('Pistol','AK') else 26
    o.paste(big(im,(250,484,418,509),11),(20,y0+62)); d.text((20,y0+350),'With a thin line around what you can pick up',font=F(24,True),fill=(240,236,225)); o.paste(big(im2,(250,484,418,509),11),(20,y0+388)); o.save('hatches_parts.png')
    # in the game
    im=BASE.copy()
    for i,(s,l) in enumerate((('open',AMBER),('closed',None),('closed',None),('closed',ALARM),('closed',AMBER),('closed',None))): place(im,i,s,l)
    put(im,turned(PISTOL,-50),150,62); [(lit if abs(x-ME[0])<REACH and abs(f-ME[1])<REACH else dark)(im,a,x,f-a.shape[0]) for a,x,f in ((FLIP(PISTOL),230,396),(AK,520,298),(np.rot90(MAG_L),690,396),(np.rot90(MAG_H),350,504),(FLIP(PISTOL),598,504))]
    big(im,(0,0,960,540),2).save('hatches_in_game.png')
    # moving: the wall hatch throws a pistol out
    box=(0,300,300,512); fr=[]; dt=1/25; pos=np.array([44.,345.]); v=np.array([215.,-95.]); a=0.; w=-700.; rest=0
    for n in range(112):
        t=n*dt; im=BASE.copy(); warn=.6<=t<2.1; op=2.1<=t<3.2; on=warn and int(t*8)%2==0
        place(im,4,'open' if op else 'closed',AMBER if on or op else None)
        if t>=2.1:
            for _ in range(4):
                h=dt/4; v[1]+=520*h; new=pos+v*h; half=4
                floor=396 if 156<=new[0]<=336 and pos[1]+half<=396.5 else 504
                if new[1]+half>=floor and v[1]>0:
                    new[1]=floor-half; v=np.array([v[0]*.62,-v[1]*.38]); w*=.5
                    if abs(v[1])<22: v[1]=0; v[0]*=.8; a=round(a/180)*180; w=0
                pos=new; a+=w*h
            g=turned(PISTOL,a%360); (lit if w==0 else put)(im,g,int(pos[0]-g.shape[1]/2),int(round(pos[1]+4-g.shape[0])) if w==0 else int(pos[1]-g.shape[0]/2))
        fr.append(big(im,box,4))
    mix=Image.new('RGB',(1200,848*3)); [mix.paste(fr[k],(0,j*848)) for j,k in enumerate((2,16,56))]; pal=mix.quantize(255,Image.MEDIANCUT,kmeans=2)
    fr=[f.quantize(palette=pal,dither=Image.NONE) for f in fr]
    fr[0].save('hatch_opening.gif',save_all=True,append_images=fr[1:],duration=40,loop=0)
