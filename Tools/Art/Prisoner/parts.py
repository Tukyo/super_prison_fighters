import numpy as np, prisoner as P
from PIL import Image, ImageDraw, ImageFont
P.W,P.HT,P.OX=42,62,17      # room for tall and long hair
R,H=P.R,P.H
dim=lambda r,k=.73:[tuple(int(c*k) for c in x) for x in r]
SKINS=dict(pale=R('9c7468','c79c8a','e0bfa8','f2d8c2'),tan=P.SKIN,olive=R('7d5a38','a37c50','c49b68','dab582'),brown=R('4d2f20','6e4630','8c5d40','a67553'),dark=R('2e1c16','452b21','5e3c2e','77503d'))
HAIRS=dict(black=R('0e0d14','1b1a24','2b2a38','40404f'),brown=P.HAIR,green=R('1c4a14','2f7d1c','55b526','9be83c'),pink=R('6b1244','a81c68','e03a90','ff7fc0'),bleach=R('8a6a24','c09a38','e6c960','fbeea0'),red=R('5a0f0c','8f1a12','c92e1a','ee5a34'),blue=R('12305c','1a4f94','2a7dcc','62b4f0'),grey=R('46464e','6c6c74','96969c','c2c2c6'))
SUITS=dict(orange=P.ORANGE,blue=R('163a6b','2257a0','2f74cc','5a9be8'),green=R('1f5427','2f7a38','429c4b','6cc072'),purple=R('4b2370','6c37a0','8b4dc6','ad78e0'),grey=R('4a4a52','6b6b75','8c8c97','aeaeb8'))
BLACKS=R('15141b','23222c','353440','4c4b5a')
RAMPS=dict(HAIRS,**SUITS,white=R('8f8f96','c4c4c8','e4e4e6','f6f6f6'),cloth_black=BLACKS)
SUITS['black']=BLACKS; SUITS['pink']=HAIRS['pink']; SUITS['red']=HAIRS['red']; SUITS['yellow']=R('6b5210','a8841a','d9b02a','f2d75a'); RAMPS.update(SUITS); TANK=R('77736a','a8a397','ccc7ba','e2ded2'); LEATHER=R('17120f','2c211b','453429','5f4a3a'); WRAP=R('8a7f68','b8ab8e','d8ccb0','eee5cd'); RUBBER=R('6b5210','a8841a','d9b02a','f2d75a'); SNEAK=R('5e5a56','96918a','c4bfb6','e6e2da')
INK=H('2b3a4c'); BLOOD=H('8f111c'); BLOOD2=H('5c0a12'); TEETH=H('e9dfb8'); BLACK=H('14121a'); STEEL=H('9aa3b3'); STEEL2=H('5a6272')
def dot(f,x,row,c): f.px(x+.5,row-.5,c)
def dots(f,pts,c):
    for x,r in pts: dot(f,x,r,c)
def get(f,x,row):
    c=int(x+.5+P.OX); r=int(P.HT-3-row+.5); return tuple(int(v) for v in f.img[r,c,:3]) if f.img[r,c,3] else None
def on(f,pts,c,ramp):     # only where that material shows
    for x,r in pts:
        if get(f,x,r) in ramp: dot(f,x,r,c)
def grime(f,ramp,seed,share=.1):
    rng=np.random.default_rng(seed); 
    for i in(1,2,3):
        m=(f.img[...,3]>0)&(f.img[...,:3]==np.array(ramp[i])).all(-1); n=rng.random(m.shape); m&=n<share; f.img[m,:3]=ramp[i-1]
# ---------- heads
def head_base(f,s):
    h=P.head(f); f.paint(h,s); dots(f,[(4,40)],s[2]); dots(f,[(4,39)],s[1]); dots(f,[(-1,41)],s[1]); dots(f,[(-1,40)],s[2]); dots(f,[(-2,40)],s[0])
W=H('f6f6f6')
def grinner(f,s):
    head_base(f,s); dots(f,[(1,43),(2,44),(3,43)],s[0]); dots(f,[(2,42),(3,42),(2,41),(1,41),(3,40),(2,40)],W); dot(f,3,41,H('c41c28')); dots(f,[(1,42),(1,40)],s[0])
    dots(f,[(0,39),(1,39)],s[0]); dots(f,[(1,38),(2,38),(3,38)],TEETH); dots(f,[(0,38),(1,37),(2,37),(3,37)],BLACK); dot(f,2,38,H('bfa860'))
def busted(f,s):
    head_base(f,s); dots(f,[(2,42),(3,42),(1,41),(1,40),(2,40),(3,40)],H('5b2c5e')); dots(f,[(1,42),(0,41)],H('7d4a6e')); dots(f,[(2,41),(3,41)],BLACK); dot(f,3,43,s[0])
    dots(f,[(4,41)],H('e8e0c8')); dots(f,[(3,40)],H('e8e0c8')); dot(f,5,39,s[1]); dots(f,[(4,38),(3,37)],BLOOD); dots(f,[(2,38),(3,38)],BLACK); dot(f,4,39,BLOOD); dot(f,0,38,H('9a5a50')); dot(f,2,36+1,BLOOD2)
def inked(f,s):
    head_base(f,s); dots(f,[(2,42),(3,42)],s[0]); dot(f,2,41,W); dot(f,3,41,BLACK); dot(f,2,42,s[0]); dots(f,[(2,40),(2,39)],INK); dots(f,[(-1,44),(0,43),(1,44),(1,42),(-1,42),(3,44),(2,44)],INK)
    dots(f,[(0,39),(-1,38),(0,38),(1,38),(0,37)],INK); dots(f,[(2,38),(3,38)],s[0]); dot(f,4,38+1,STEEL); dot(f,-1,39,STEEL)
def stitches(f,s):
    head_base(f,s); dots(f,[(2,42),(3,42)],s[0]); dot(f,2,41,H('c9d6d8')); dot(f,3,41,H('9fb4b8')); cut=H('a33a3a'); dots(f,[(1,45),(1,44),(1,43),(1,42),(1,40),(0,39),(0,38)],cut); dots(f,[(0,44),(2,44),(0,42),(2,42),(-1,39)],BLACK)
    dots(f,[(2,38),(3,38)],BLACK); dot(f,3,38,TEETH); dot(f,2,39,s[0])
def tongue(f,s):
    head_base(f,s); dots(f,[(1,42),(1,41),(1,40),(2,40),(3,40),(2,42),(3,42)],s[0]); dot(f,2,41,H('e8dc6a')); dot(f,3,41,H('c41c28')); dots(f,[(0,39),(1,39),(0,38)],s[0]); dots(f,[(1,38),(2,38),(3,38)],BLACK); dot(f,2,38,TEETH)
    dots(f,[(3,37),(4,37),(4,36)],H('d0506a')); dot(f,5,36,H('e87a90')); dots(f,[(0,37),(2,37)],s[1])
HEADS=[('Grinner',grinner),('Busted',busted),('Inked',inked),('Stitches',stitches),('Tongue',tongue)]
# ---------- hair; the back part goes behind the body
def skull(f,cond): return P.head(f)&cond
def stub(f,h,cond=None):   # shaved: a shadow over the skin
    m=f.cover(P.head(f)&(((f.Y>42)&(f.X<2.6))|((f.X<-.8)&(f.Y>39.8)))); f.img[m,:3]=(f.img[m,:3]*.55+np.array(h[1])*.45).astype(np.uint8)
def spike(f,h,root,tip,w):
    (x0,y0),(x1,y1)=root,tip; l=np.hypot(x1-x0,y1-y0); c,s=(x1-x0)/l,(y1-y0)/l; m=f.poly([(x0-s*w,y0+c*w),(x0+s*w,y0-c*w),(x1+s*.45,y1-c*.45),(x1-s*.45,y1+c*.45)]); t=((f.X-x0)*c+(f.Y-y0)*s)/l
    f.paint(m,h,edge=False,flat=1); f.paint(m,h,edge=False,flat=2,clip=t>.3); f.paint(m,h,edge=False,flat=3,clip=t>.68)
def mohawk(f,h):
    stub(f,h); f.paint(f.poly([(-4,40.6),(-4.4,44),(-2.6,46.4),(.4,47.4),(3.2,46.2),(3.8,43.8),(1,44.4),(-1.6,43.6),(-2.8,41)]),h,edge=False,flat=1)
    for r,t in(((-3.4,42),(-7.2,43.6)),((-3,44.2),(-6,47.8)),((-1.6,45.4),(-3,51)),((.4,45.8),(.5,52.6)),((2.4,45),(4.4,51))): spike(f,h,r,t,1.45)
def liberty(f,h):
    stub(f,h); f.paint(skull(f,(f.Y>43.2)|((f.X<-1.6)&(f.Y>41))),h,edge=False,flat=1)
    for a in(12,42,72,101,130,160,190):
        a=np.radians(a+4); c,q=np.cos(a),np.sin(a)
        if a<.5: continue
        spike(f,h,(-.2+c*2.6,42+q*2.6),(-.2+c*10,42+q*10.2),1.5)
def mullet(f,h):
    f.paint(f.poly([(-3,43),(-4.6,40),(-5.2,36),(-5.8,32.4),(-4.6,33.6),(-4,31.6),(-3,33.4),(-1.8,32.6),(-1.4,38),(-.8,42)]),h); f.paint(skull(f,(f.Y>42.6)|((f.X<-1)&(f.Y>40)))|f.poly([(-3,43),(-2.4,46),(.6,46.8),(3.6,45.8),(4.6,44.2),(2,43)]),h)
def patchy(f,h):
    stub(f,h); dots(f,[(-3,43),(-2,44),(-2,43),(0,45),(1,45),(-3,41),(-2,42),(1,44)],h[1]); dots(f,[(-1,44),(0,44),(-1,43)],None or H('a33a3a')) if 0 else None; dots(f,[(-1,43)],H('9b2a2a')); dots(f,[(0,43)],H('9b2a2a'))
def greasy(f,h):
    f.paint(skull(f,(f.Y>42.2)|(f.X<-.6))|f.poly([(-3.6,43),(-1.5,46),(1.6,46.1),(4,44.4),(4.4,42),(-1,41.6)]),h)
    for x,b in((-4,31.6),(-2.6,30.4),(-1.2,32.6),(3.6,37.2)): f.paint(f.limb([(x+.3,43,1),(x,38,.95),(x-.2,b,.45)]),h)
    dots(f,[(1,42),(1,41),(1,40)],h[2])
def sideshave(f,h):
    stub(f,h); f.paint(f.poly([(-1.8,44.2),(-.8,46.8),(2,47.6),(4.6,46.2),(5.8,43),(5.6,39.8),(4.9,37.8),(4.6,41),(3.4,43.4),(.4,43.8)]),h); dots(f,[(-2,42),(-1,42),(0,42)],h[0])
def dreads(f,h):
    f.paint(skull(f,(f.Y>42.4)|((f.X<-1)&(f.Y>40)))|f.ell(-.2,44.4,3.6,2.3),h)
    for i,(x0,x1,b) in enumerate(((-3,-7.6,37),(-2.8,-6.4,33.6),(-2.2,-4.4,31),(-1.4,-2.2,32.4))): f.paint(f.limb([(x0,43.6-i*.4,.8),((x0+x1)/2-.7,39.8,.8),(x1,b,.7)]),h,edge=False,flat=1+i%2*1)
    for k,x in enumerate((-3,-1,1)): dot(f,x,45-(k==0),h[0])
    f.paint(f.limb([(2.4,44.8,.8),(4.8,42.8,.75),(5.3,39.2,.7)]),h,edge=False,flat=2); dots(f,[(-7,38),(-5,33),(5,40)],H('d9b02a'))
def skullet(f,h):
    f.paint(f.poly([(-2.2,42.2),(-4.6,41.4),(-6.6,37),(-6,34.6),(-5.2,36.2),(-4.8,31.4),(-3.8,33.4),(-3,30.2),(-2,33.6),(-1.2,38),(-.8,41)]),h); dots(f,[(0,46),(1,46),(1,47),(-2,46)],h[1])
def frizz(f,h):
    rng=np.random.default_rng(3); m=f.ell(-.8,44.4,6.6,5.6)&~((f.X>1.4)&(f.Y<43.2))&((f.Y>39.4)|(f.X<-1.4)); 
    for a in range(20,265,17):
        a=np.radians(a); l=rng.uniform(6.6,8.6); c,s=np.cos(a),np.sin(a); m|=f.limb([(-.8+c*4,43.6+s*3.6,1.4),(-.8+c*l,43.8+s*l*.85,.5)])&~((f.X>1.4)&(f.Y<43.2))
    f.paint(m,h); g=f.cover(m); n=rng.random(g.shape); 
    f.img[g&(n<.16),:3]=h[1]; f.img[g&(n>.88),:3]=h[3]
def shocked(f,h):
    f.paint(skull(f,(f.Y>42.6)|((f.X<-1.2)&(f.Y>40.4))),h,edge=False,flat=1)
    for r,t in(((-2.8,41.4),(-6.8,40.2)),((-3,42.8),(-7,44.4)),((-2.4,44),(-5.4,48.4)),((-1,44.6),(-1.8,50.6)),((.8,44.8),(2.2,50.2)),((2.2,44.2),(6,48))): spike(f,h,r,t,1.55)
HAIR=[('Mohawk',mohawk),('Liberty spikes',liberty),('Mullet',mullet),('Hacked off',patchy),('Greasy',greasy),('Half shaved',sideshave),('Dreads',dreads),('Skullet',skullet),('Frizz',frizz),('Shocked',shocked)]
BALD=('Bald',lambda f,h:None)
# ---------- tops: torso and both arms
def arm(f,L,skin,ramp,cut,frayed=False,cuff=True):
    a=f.limb(L); f.paint(a,skin)
    if cut is None: return
    f.paint(a,ramp,clip=f.X<cut)
    if cuff: f.paint(a&(f.X<cut+.5)&(f.X>cut-.5),ramp,edge=False,flat=0)
def hands(f,s): f.paint(f.ell(11.6,29.9,1.7,1.7),s,edge=False,flat=2); dots(f,[(12,29),(12,31)],s[0])
def torso_suit(f,o):
    t=f.poly(P.TORSO); f.paint(t,o); f.paint(t&(f.Y<22.6)&(f.Y>21.4),o,edge=False,flat=0); dots(f,[(2,19),(3,19)],o[0])
COLLAR=lambda f:f.poly([(.2,35.9),(3.6,35),(3,32.4)])
def zipped(f,o,s): torso_suit(f,o); f.paint(COLLAR(f),TANK,edge=False,flat=2); dots(f,[(-4,27),(-3,27)],BLACK); grime(f,o,1)
def patched(f,o,s):
    torso_suit(f,o); dots(f,[(1,36),(2,36),(2,35)],s[1]); grime(f,o,2,.08)
    f.paint((f.X>-4)&(f.X<1)&(f.Y>27)&(f.Y<32),R('1b1a24','1b1a24','2b2a38','2b2a38'),edge=False,flat=1,clip=f.poly(P.TORSO)&~f.limb(P.ARM_F)); bone=H('e8e2d0'); on(f,[(-3,31),(-2,31),(-1,31),(-3,30),(-1,30),(-3,29),(-2,29),(-1,29),(-2,28)],bone,[H('1b1a24')])
    f.paint((f.X>0)&(f.X<3)&(f.Y>23)&(f.Y<26),R('6b1244','a81c68','a81c68','a81c68'),edge=False,flat=1); dots(f,[(1,25)],W); dots(f,[(-3,25),(-2,25),(-1,25)],STEEL)
def openfront(f,o,s):
    torso_suit(f,o); m=f.poly([(-.4,36),(3.4,35.6),(4.9,31),(4.4,24),(2.6,21),(.8,24),(.4,30)]); f.paint(m&f.poly(P.TORSO),TANK,edge=False,flat=2); f.paint(m&f.poly(P.TORSO)&(f.X>3),TANK,edge=False,flat=1)
    dots(f,[(0,35),(0,34),(0,33),(0,31),(0,29),(0,27),(1,25)],o[0]); dots(f,[(1,35),(2,36)],s[1]); on(f,[(2,31),(3,30),(2,30),(3,27),(2,26)],BLOOD,TANK); on(f,[(3,31),(2,28)],TANK[0],TANK); grime(f,o,3)
def skin_torso(f,s):
    t=f.poly(P.TORSO); f.paint(t,s); dots(f,[(1,31),(2,31),(3,31)],s[1]); dots(f,[(3,32)],s[0]); dots(f,[(1,27),(2,27),(1,25),(2,25),(2,23)],s[1])
def tied(f,o):      # the top half hanging around his hips, sleeves knotted in front
    f.paint(f.poly([(-4.9,23.8),(4.5,23.8),(4.9,21.4),(4.2,17.6),(-4.6,17.6),(-5.3,21.4)]),o,edge=False,flat=1); f.paint(f.poly([(-4.9,23.8),(4.5,23.8),(4.7,22.8),(-5.1,22.8)]),o,edge=False,flat=2)
    dots(f,[(x,22) for x in range(-5,2)],o[0]); dots(f,[(-4,20),(-3,20),(-2,20)],o[2]); dots(f,[(x,18) for x in range(-5,2)],o[0])
    for col,top,bot in((1,21,16),(4,21,14)):
        for r in range(bot,top+1): dot(f,col-1,r,o[0]); dot(f,col,r,o[3] if r>bot else o[0]); 
        for r in range(bot,top+1): dot(f,col+1,r,o[2] if r>bot else o[0])
    f.paint(f.ell(3,22.3,1.7,1.4),o,edge=False,flat=3); dots(f,[(2,22),(3,21),(4,23)],o[0])
def tanktop(f,o,s):
    skin_torso(f,s); t=f.poly(P.TORSO)&f.poly([(-4.9,24),(-4.9,30.8),(-2.9,33),(-2.6,36),(-1,36),(-.4,33.2),(1.6,32.4),(2.8,33.4),(3,36),(4.2,36),(4.2,32),(5,30),(4.6,22),(-4.6,22)]); f.paint(t,TANK,shape=f.poly(P.TORSO)); on(f,[(-1,29),(0,29),(0,28)],TANK[1],TANK); on(f,[(0,27),(1,27),(1,26),(0,26),(1,25)],BLOOD,TANK); on(f,[(0,25),(2,26)],BLOOD2,TANK); tied(f,o)
def shirtless(f,o,s):
    skin_torso(f,s); on(f,[(-3,33),(-2,33),(-1,33),(-3,32),(-2,32),(-1,32),(-3,31),(-1,31),(-2,30),(-3,30),(-1,30),(-2,29),(-2,28),(-2,27),(-3,28),(-1,28)],INK,s); on(f,[(-2,32)],s[3],[INK]); on(f,[(1,27),(2,27),(3,26)],H('a33a3a'),s); tied(f,o)
LONG,ROLL,BARE=10.0,4.4,None
TOPS=[('Zipped, sleeves rolled',zipped,ROLL),('Patched, long sleeves',patched,LONG),('Sleeves ripped off',patched,1.2),('Open, shirt under',openfront,ROLL),('Rolled down, tank top',tanktop,BARE),('Rolled down, bare',shirtless,BARE)]
def arm_ink(f,s): on(f,[(0,32),(1,32),(2,31),(-1,32),(0,30),(1,30),(2,30),(3,29),(6,30),(6,29),(6,28),(8,31),(8,30),(8,29)],INK,s)
# ---------- legs
def legs(f,o,s,kind):
    ob,sb=dim(o),dim(s); lb,lf=f.limb(P.LEG_B),f.limb(P.LEG_F)
    cb,cf={'full':(3.4,3.4),'rolled':(9.4,9.4),'ripped':(3.4,3.4),'shorts':(12.6,13.2),'one':(3.4,10.2)}[kind]
    f.paint(lb,sb,clip=f.Y>2.4); f.paint(lb,ob,clip=f.Y>cb); 
    if cb>5: f.paint(lb&(f.Y<cb+1.6)&(f.Y>cb),ob,edge=False,flat=3 if kind!='shorts' else 0)
    return lambda:_front(f,o,s,kind,lf,cf)
def _front(f,o,s,kind,lf,cf):
    f.paint(lf,s,clip=f.Y>2.4); f.paint(lf,o,clip=f.Y>cf); dots(f,[(3,14),(4,14)],o[0])
    if kind in('rolled','one'): f.paint(lf&(f.Y<cf+2.1)&(f.Y>cf),o,edge=False,flat=3); f.paint(lf&(f.Y<cf+.6)&(f.Y>cf-.4),o,edge=False,flat=0); on(f,[(2,8),(3,8),(4,8),(3,7),(3,6)],INK,s)
    if kind=='shorts': on(f,[(1,13),(3,13),(5,13)],s[2],o); dots(f,[(2,13),(4,12)],o[1]); on(f,[(2,8),(3,8),(4,8),(3,7),(3,6)],INK,s); on(f,[(4,11),(3,11)],H('a33a3a'),s)
    if kind=='ripped': dots(f,[(3,14),(4,14),(5,14),(3,13),(4,13)],s[2]); dots(f,[(3,15),(5,13),(2,13),(4,12)],o[0]); dots(f,[(1,19),(2,18)],s[1]); dots(f,[(3,7),(2,6)],s[1]); dots(f,[(4,13)],H('a33a3a'))
    if kind=='one':
        for x,y in((-2,20),(-1,18),(0,17),(1,17),(2,18),(3,20)): dot(f,x,y,STEEL)
        for x,y in((-1,19),(3,19)): dot(f,x,y,STEEL2)
    grime(f,o,9,.06)
LEGS=[('Full','full'),('Rolled up','rolled'),('Ripped','ripped'),('Cut-off shorts','shorts'),('One rolled, chain','one')]
# ---------- shoes
def shoe(f,x,ramp,skin,kind,front,own=None):
    BOOTC=own or P.BOOT; LEATHER_=own or LEATHER; SNEAK_=own or SNEAK; SOCK=own or TANK
    b=P.boot(f,x); e=int(np.floor(x))
    if kind=='boots': f.paint(b,BOOTC if front else dim(BOOTC))
    if kind=='combat':
        r=LEATHER_ if front else dim(LEATHER_); L=P.LEG_F if front else P.LEG_B; f.paint(f.limb([(p[0],p[1],p[2]+.35) for p in L])&(f.Y<8.6)&(f.Y>2.5),r); f.paint(b,r); c=(196,190,178) if front else (140,136,128)
        for k,row in enumerate((8,6,4)): dot(f,int(np.floor(x+1.6+(row-4)*.18)),row,c)
        dots(f,[(e+i,1) for i in range(-2,5)],BLACK)
    if kind=='sneakers':
        r=SNEAK_ if front else dim(SNEAK_); f.paint(b,r); dots(f,[(e+i,1) for i in range(-2,5)],r[3]); dots(f,[(e,3),(e+1,2)],H('a81c1c') if front else H('741414')); dot(f,e+2,3,r[0])
    if kind=='barefoot':
        r=skin if front else dim(skin); f.paint(f.poly([(x-1.8,3.6),(x+1.4,3.6),(x+2,2.2),(x+4.2,1.4),(x+4.4,0),(x-2,0)]),r); dots(f,[(e+3,1)],r[0]); dots(f,[(e-1,1),(e+1,1)],r[0])
    if kind=='slides':
        r=SOCK if front else dim(SOCK); L=P.LEG_F if front else P.LEG_B; f.paint(f.limb(L)&(f.Y<7.4)&(f.Y>2.5),r); f.paint(b,r); on(f,[(e-1,6),(e,6),(e+1,6),(e+2,6)],H('a81c1c'),r); k=P.BOOT if front else P.BOOT_B; dots(f,[(e+i,1) for i in range(-2,5)],k[0]); dots(f,[(e+1,3),(e+2,2),(e+1,2)],k[1])
SHOES=[('Boots','boots'),('Combat boots','combat'),('Dead sneakers','sneakers'),('Barefoot','barefoot'),('Socks and slides','slides')]
# ---------- gloves
GCOL=dict(rubber=RUBBER,wraps=WRAP,spiked=P.BOOT,fingerless=LEATHER)
def glove(f,kind,skin,own=None):
    if kind=='none': return
    G=own or GCOL[kind]
    for front,L,c in((False,P.ARM_B,(12.2,31.2,1.45)),(True,P.ARM_F,(11.5,30.1,1.9))):
        a=f.limb(L)|(f.ell(*c[:2],c[2],c[2])); k=(lambda r:r) if front else dim
        if not front: continue
        if kind=='fingerless': f.paint(a&(f.X>7.8)&(f.X<11.6),G); dots(f,[(8,31)],STEEL)
        if kind=='wraps':
            m=a&(f.X>5.6)&(f.X<12.2); f.paint(m,G); w=f.cover(m); yy,xx=np.nonzero(w); g=(xx+yy)%3==0; f.img[yy[g],xx[g],:3]=G[0]; on(f,[(10,31),(11,31),(11,30)],BLOOD,G+[G[0]])
        if kind=='rubber': f.paint(a&(f.X>5.2),G); f.paint(a&(f.X>5)&(f.X<6.2),G,edge=False,flat=0)
        if kind=='spiked': f.paint(a&(f.X>7.2)&(f.X<11.8),G); dots(f,[(7,32),(9,33),(8,28),(10,28)],STEEL); dots(f,[(8,31),(10,32)],STEEL)
GLOVES=[('Bare hands','none'),('Fingerless','fingerless'),('Bloody wraps','wraps'),('Rubber','rubber'),('Spiked','spiked')]
# ---------- everything together, back to front
def build(skin='tan',suit='orange',head=0,hair=None,color='black',top=0,leg='full',shoes='boots',gloves='none',gun=True,ink=False,pants=None,shoe_color=None,glove_color=None,shirt=None):
    old=TANK[:]; 
    if shirt: TANK[:]=RAMPS[shirt]
    p=SUITS[pants or suit]; so,go=(RAMPS[c] if c else None for c in(shoe_color,glove_color))
    f=P.Fig(1.0); s,o,h=SKINS[skin],SUITS[suit],HAIRS[color]; sb,ob=dim(s),dim(o); _,tf,cut=TOPS[top]
    arm(f,P.ARM_B,sb,ob,None if cut is None else cut+(1.2 if cut<9 else .6),cuff=cut is not None)
    if gloves in('rubber','wraps','spiked','fingerless'):
        r=dim(go or GCOL[gloves]); f.paint(f.limb(P.ARM_B)&(f.X>8),r)
    behind=hair is not None and HAIR[hair][0] in('Mullet','Greasy','Dreads','Skullet')
    front=legs(f,p,s,leg); shoe(f,-5.6,P.BOOT_B,s,shoes,False,so); front(); shoe(f,2.4,P.BOOT,s,shoes,True,so)
    f.paint(f.limb([(-.1,34.5,2.0),(.3,37.5,1.8)]),s,edge=False,flat=1); tf(f,o,s); HEADS[head][1](f,s)
    if hair is not None: HAIR[hair][1](f,h)
    if gun: P.gun(f)
    arm(f,P.ARM_F,s,o,cut); hands(f,s)
    if ink or cut in(None,1.2): arm_ink(f,s)
    glove(f,gloves,s,go); TANK[:]=old; return f.img
