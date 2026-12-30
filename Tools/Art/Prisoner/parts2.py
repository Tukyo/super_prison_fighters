from parts import *
import parts as Q
C=dict(RAMPS); C.update(rust=R('3a1e14','6a3520','8f7a6a','b9b4ac'),gold=R('6b4a10','a87a1a','dcb03a','f8e07a'),steel=R('3a404e','5f6878','98a2b2','d4dae4'),leather=LEATHER,brownleather=R('3a2012','5e3620','84502e','a86e44'),bone=R('7d6f58','b5a686','dccfae','f3ead0'),wrap=WRAP,rubber=RUBBER,sneak=SNEAK,boot=P.BOOT,dirty=TANK,ink=[INK]*4)
def flat(f,m,ramp,t): f.paint(m,ramp,edge=False,flat=t)
HEADM=P.head
# ---------- faces
def scab(f,s): return H('6e2a26')
def busted2(f,s):
    busted(f,s); dots(f,[(4,38),(3,37)],scab(f,s)); dot(f,4,39,s[1]); dot(f,2,37,s[0]); dots(f,[(2,38),(3,38)],BLACK); dot(f,3,38,TEETH)
def toothless(f,s):
    head_base(f,s); dots(f,[(1,43),(2,43)],s[0]); dots(f,[(3,42),(2,42)],s[0]); dot(f,2,41,W); dot(f,3,41,BLACK); dots(f,[(1,41),(1,40),(2,40)],s[1]); dots(f,[(1,38),(2,38),(3,38),(1,37),(2,37),(3,37)],BLACK); dot(f,1,38,TEETH); dot(f,3,37,TEETH); dots(f,[(0,39),(0,38)],s[0])
    on(f,[(0,37),(1,36),(2,36),(-1,38)],s[0],s)
FACES=[('Grinner',grinner),('Busted',busted2),('Stitches',stitches),('Tongue',tongue),('Toothless',toothless)]
# ---------- tattoos: on skin only, before any clothes
T_FACE=dict(tear=[(2,40),(2,39)],wire=[(-2,43),(-1,43),(0,43),(1,43),(2,43),(3,43),(-1,44),(1,44),(0,42),(2,42)],jaw=[(-1,38),(0,38),(0,37),(1,36),(1,38),(-1,39),(2,36)])
T_ARM=dict(bands=[(0,31),(1,31),(2,31),(1,30),(6,30),(6,29),(6,28),(8,31),(8,30),(8,29)],sleeve=[(x,r) for x in range(-3,9) for r in range(25,36) if (x,r) not in((-1,33),(0,33),(0,32),(1,31),(2,29),(3,29),(3,28),(5,29),(6,29),(6,30))])
T_CHEST=dict(cross=[(-3,33),(-3,32),(-3,31),(-3,30),(-3,29),(-4,31),(-2,31)],ribs=[(-4,31),(-3,31),(-2,31),(-4,29),(-3,29),(-2,29),(-4,27),(-3,27),(-2,27),(-1,27)],snake=[(-3,33),(-4,33),(-4,32),(-4,31),(-3,30),(-2,29),(-2,28),(-2,27),(-3,26),(-3,25),(-2,24),(-1,24),(0,24),(1,25),(-3,34)])
T_LEG=dict(band=[(2,8),(3,8),(4,8),(2,6),(3,6),(4,6)],flames=[(2,5),(3,5),(4,5),(2,6),(3,6),(4,6),(2,7),(4,7),(2,8),(4,8),(4,9)])
def ink(f,t,area,key,s,c=INK,shift=0):
    if not key: return
    inside={'arm':P.ARM_F}.get(area); m=f.cover(f.limb(inside)) if inside else None
    on(f,[(x+shift,r) for x,r in t[key] if m is None or m[int(P.HT-3-r+.5),int(x+shift+.5+P.OX)]],c,s)
# ---------- legs, each one by itself: skin, tattoo, cloth
def leg2(f,front,kind,o,s,tat=None,tc=INK):
    L=P.LEG_F if front else P.LEG_B; m=f.limb(L); k=(lambda r:r) if front else dim; o,s=k(o),k(s); f.paint(m,s,clip=f.Y>2.4); ink(f,T_LEG,'leg',tat,s,tc if front else dim([tc])[0],0 if front else -7)
    cut={'full':3.4,'rolled':10 if front else 9.4,'ripped':3.4,'cutoff':13.2 if front else 12.6}[kind]; f.paint(m,o,clip=f.Y>cut); kx=3 if front else -4
    if kind!='cutoff': on(f,[(kx,14),(kx+1,14)],o[0],o)
    if kind=='rolled': flat(f,m&(f.Y<cut+2)&(f.Y>cut),o,3); flat(f,m&(f.Y<cut+.6)&(f.Y>cut-.4),o,0)
    if kind=='cutoff': on(f,[(kx-2,13),(kx,13),(kx+2,13)],s[2],o); on(f,[(kx-1,13),(kx+1,13)],o[0],o)
    if kind=='ripped':
        on(f,[(kx,14),(kx+1,14),(kx,13),(kx+1,13),(kx-1,13),(kx-1,8),(kx-1,7),(kx,7)] if front else [(kx,14),(kx+1,14),(kx,13),(kx+1,13),(kx-1,8),(kx-2,8)],s[2],o); on(f,[(kx+1,12),(kx-1,15),(kx,15),(kx,6),(kx-1,9)],o[0],o)
    grime(f,o,9+front,.05)
LEGK=[('Full','full'),('Rolled up','rolled'),('Ripped','ripped'),('Cut off','cutoff')]
# ---------- shirt, under the jumpsuit
def stripes(f,m,c):
    f.paint(m,c); g=f.cover(m); yy,xx=np.nonzero(g); q=(yy//2)%2==0; f.img[yy[q],xx[q],:3]=(f.img[yy[q],xx[q],:3]*.32).astype(np.uint8)
def shirt_torso(f,kind,c):
    t=f.poly(P.TORSO)
    if kind=='tank': f.paint(t&f.poly([(-4.9,20),(-4.9,30.8),(-2.9,33),(-2.6,36),(-1,36),(-.4,33.2),(1.6,32.4),(2.8,33.4),(3,36),(4.2,36),(4.2,32),(5,30),(4.6,20)]),c,shape=t); on(f,[(-3,27),(0,24),(1,24)],c[1],c)
    if kind=='tee': f.paint(t,c); on(f,[(-3,30),(-2,30),(-3,28)],c[1],c)
    if kind=='striped': stripes(f,t,c)
SLEEVE=dict(tank=None,tee=2.6,striped=10)
SHIRTS=[('None',None),('Tank top','tank'),('T-shirt','tee'),('Striped, long','striped')]
# ---------- how the jumpsuit is worn
CUT=dict(zipped=4.4,long=10,ripped=1.2,open=4.4,down=None)
def top2(f,kind,o):
    t=f.poly(P.TORSO)
    if kind=='down': tied(f,o); return
    hole={'zipped':COLLAR(f),'long':f.poly([(1.4,35.9),(3.6,35),(3.2,34)]),'ripped':COLLAR(f),'open':f.poly([(-.4,36),(3.4,36),(5.2,31),(4.9,24),(2.8,21),(.8,24),(.4,30)])}[kind]
    f.paint(t,o,clip=~hole); flat(f,t&(f.Y<22.6)&(f.Y>21.4),o,0); on(f,[(2,19),(3,19)],o[0],o); on(f,[(-4,27),(-3,27)],o[0],o)
    if kind=='open': on(f,[(0,35),(0,34),(0,33),(0,31),(0,29),(0,27),(1,25)],o[0],o)
    if kind=='ripped': on(f,[(-1,34),(1,33)],o[0],o)
    grime(f,o,3,.07)
TOPK=[('Zipped, sleeves rolled','zipped'),('Long sleeves','long'),('Sleeves ripped off','ripped'),('Open','open'),('Rolled down','down')]
def arm2(f,front,s,o,topk,shirt,sc,tat,tc):
    L=P.ARM_F if front else P.ARM_B; a=f.limb(L); k=(lambda r:r) if front else dim; s,o,sc=k(s),k(o),k(sc); f.paint(a,s)
    if front: hands(f,s); ink(f,T_ARM,'arm',tat,s,tc)
    cut=SLEEVE.get(shirt); ex=0 if front else 1.2
    if cut:
        m=a&(f.X<min(cut+ex,9.6))
        if shirt=='striped': stripes(f,m,sc)
        else: f.paint(a,sc,clip=f.X<cut+ex); flat(f,a&(f.X<cut+ex+.3)&(f.X>cut+ex-.7),sc,0)
    c=CUT[topk]
    if c is not None: f.paint(a,o,clip=f.X<c+ex); flat(f,a&(f.X<c+ex+.5)&(f.X>c+ex-.5),o,0)
    if c==1.2 and front: on(f,[(1,34),(1,30),(1,28)],o[2],o)
# ---------- hands and feet
HANDK=[('Bare','none'),('Fingerless','fingerless'),('Wraps','wraps'),('Rubber','rubber'),('Leather','leather')]
def hand2(f,front,kind,c):
    if kind=='none': return
    a=f.limb(P.ARM_F)|f.ell(11.5,30.1,1.9,1.9) if front else f.limb(P.ARM_B); c=c if front else dim(c); lo,hi=dict(fingerless=(7.8,11.6),wraps=(5.6,12.2),rubber=(5.2,99),leather=(8.2,99))[kind]; m=a&(f.X>lo)&(f.X<hi); f.paint(m,c)
    if kind=='wraps': yy,xx=np.nonzero(f.cover(m)); g=(xx+yy)%3==0; f.img[yy[g],xx[g],:3]=c[0]
    if kind in('rubber','leather'): flat(f,m&(f.X<lo+1),c,0)
SHOE_OWN=dict(boots='boot',combat='leather',sneakers='sneak',barefoot='boot',slides='dirty'); GLOVE_OWN=dict(none='boot',fingerless='leather',wraps='wrap',rubber='rubber',leather='brownleather')
# ---------- accessories, on top of everything in their spot
def bandana(f,c): m=HEADM(f)&(f.Y>41.8)&(f.Y<44.2)|f.poly([(-3.6,44),(4.2,44),(4.4,42.2),(-3.6,42)]); flat(f,m,c,2); on(f,[(-2,43),(0,44),(2,43)],c[3],c); f.paint(f.limb([(-3.6,43,.9),(-6,41,.8),(-6.6,38.6,.6)]),c,edge=False,flat=1); f.paint(f.limb([(-3.6,43,.8),(-7,43,.6)]),c,edge=False,flat=2)
def beanie(f,c): m=f.poly([(-4,42),(-4.2,44),(-2.8,46.6),(0,47.6),(2.8,46.8),(4.4,44.4),(4.4,42.2)]); f.paint(m,c); flat(f,f.poly([(-4.4,43.4),(4.8,43.6),(4.8,41.8),(-4.4,41.6)]),c,3); on(f,[(x,42) for x in range(-4,5,2)],c[1],c)
def phones(f,c): f.paint(f.limb([(-.8,40.8,.6),(-1.6,45.4,.6),(.4,47,.6),(1.6,46,.55)]),c,edge=False,flat=1); f.paint(f.ell(-.6,40.4,1.9,2.2),c); dot(f,-1,41,c[3])
def bucket(f,c):     # upside down over his whole head, with two holes punched in it
    f.paint(f.poly([(-5,37.2),(5.6,37.6),(4.2,47.2),(-3.6,47.2)]),c); flat(f,f.poly([(-5.2,38.4),(5.8,38.8),(5.8,37.6),(-5.2,37.2)]),c,1); on(f,[(-3,45),(-3,44),(-2,43),(1,46),(-1,40),(0,40)],c[1],c)
    dots(f,[(2,42),(4,42),(2,41),(4,41)],BLACK); dots(f,[(4,41)],H('c41c28')); f.paint(f.limb([(-4.6,38,.5),(-4,35.4,.5),(0,33.8,.5),(4,35.6,.5),(5.2,38,.5)]),c,edge=False,flat=3)
HAIRACC=[('Bandana',bandana,'red'),('Beanie',beanie,'black'),('Headphones',phones,'yellow'),('Bucket',bucket,'rust')]
HATMASK={'Beanie':lambda f:f.Y>42,'Bucket':lambda f:f.Y>38,'Bandana':lambda f:(f.Y>41.9)&(f.Y<44.1),'Headphones':lambda f:f.Y<-99}
def hockey(f,c): m=f.poly([(.2,43.6),(4.4,43.4),(4.9,40),(4.2,36.4),(1.4,36.2),(-.2,39)]); f.paint(m,c,edge=False,flat=2); on(f,[(0,41),(0,40),(1,37)],c[1],c); dots(f,[(2,41),(3,41)],BLACK); dots(f,[(1,38),(3,38),(4,40),(1,40),(2,37)],BLACK); on(f,[(2,43),(3,43)],H('a81c1c'),c); flat(f,f.poly([(-3.4,41.2),(.2,41.2),(.2,40.4),(-3.4,40.4)]),P.BOOT,1)
def shades(f,c): dots(f,[(1,42),(2,42),(3,42),(4,42),(2,41),(3,41),(4,41),(2,40),(3,40)],c[1]); dots(f,[(0,42),(-1,42),(1,41)],c[0]); dot(f,2,42,c[3]); dot(f,3,41,c[2])
def patch(f,c): dots(f,[(2,42),(3,42),(2,41),(3,41),(2,40),(3,40)],c[1]); dots(f,[(2,42)],c[2]); dots(f,[(1,43),(0,43),(-1,44),(-2,44),(4,42)],c[0])
def cig(f,c): dots(f,[(4,38),(5,38),(6,38)],H('eeeade')); dot(f,4,38,H('c98a4a')); dot(f,7,38,H('ff6a1e')); dots(f,[(7,40),(8,42),(7,43)],H('8c8c97'))
def muzzle(f,c):
    dots(f,[(x,r) for x in(1,2,3,4) for r in(39,38,37)],BLACK); dots(f,[(x,39) for x in range(0,6)]+[(x,37) for x in range(1,6)],c[2]); dots(f,[(1,38),(3,38),(5,38)],c[3]); dots(f,[(-1,40),(-2,40),(-3,41)],P.BOOT[1])
FACEACC=[('Hockey mask',hockey,'white'),('Sunglasses',shades,'black'),('Eye patch',patch,'black'),('Cigarette',cig,'white'),('Muzzle',muzzle,'steel')]
def collar(f,c): flat(f,f.poly([(-2.6,37.2),(2.4,37.2),(2.6,35.6),(-2.6,35.6)]),c,1); dots(f,[(-2,37),(0,37),(2,37)],STEEL); dots(f,[(-3,37),(3,36)],W)
def necklace(f,c): dots(f,[(-1,36),(0,36),(1,35),(2,34),(3,33)],c[2]); dots(f,[(3,32),(4,32),(3,31),(4,31)],c[3]); dot(f,4,31,c[1])
def patches(f,c): flat(f,f.poly(P.TORSO)&(f.X<0)&(f.X>-4)&(f.Y>27)&(f.Y<32),P.BOOT,1); dots(f,[(-3,31),(-2,31),(-1,31),(-3,30),(-1,30),(-3,29),(-2,29),(-1,29),(-2,28)],C['bone'][3]); flat(f,(f.X>0)&(f.X<3)&(f.Y>23)&(f.Y<26),c,1); dot(f,1,25,W); dots(f,[(-3,25),(-2,25),(-1,25)],STEEL)
def straps(f,c): t=f.poly(P.TORSO); flat(f,t&f.poly([(-3.4,35),(-1.8,35.6),(4.8,26.4),(4.6,24.4)]),c,1); flat(f,t&(f.Y>25)&(f.Y<27),c,2); dots(f,[(-1,27),(-1,26)],STEEL); dots(f,[(-3,26),(1,26)],c[0]); dot(f,3,28,STEEL)
TORSOACC=[('Spiked collar',collar,'black'),('Gold chain',necklace,'gold'),('Patches',patches,'pink'),('Straps',straps,'brownleather')]
def legs_at(front): return (0,0) if front else (-6,0)
def chain(f,c,front):
    if not front: c=dim(c)
    for i,(x,y) in enumerate(((-2,20),(-1,18),(0,17),(1,17),(2,18),(3,20),(-2,19),(3,19)) if front else ((-4,19),(-4,18),(-3,17),(-2,17))): dot(f,x,y,c[3 if i%2 else 1])
def kneepad(f,c,front):
    c=c if front else dim(c); x,y=(4.2,12.6) if front else (-1.6,12); f.paint(f.ell(x,y,1.9,2.4),c); L=f.limb(P.LEG_F if front else P.LEG_B); flat(f,L&(f.Y<y+.6)&(f.Y>y-.5)&(f.X<x-1.2),P.BOOT,1)
def knife(f,c,front):
    c=c if front else dim(c); L=f.limb(P.LEG_F if front else P.LEG_B); y=17; flat(f,L&(f.Y<y+1)&(f.Y>y-.1),c,1); flat(f,L&(f.Y<y-2.9)&(f.Y>y-4),c,1); x=1 if front else -3; dots(f,[(x,19),(x,20)],c[2]); dots(f,[(x-1,18),(x,18),(x+1,18)],STEEL2); dots(f,[(x,17),(x,16),(x,15)],STEEL); dot(f,x,14,W)
LEGACC=[('Chain',chain,'steel'),('Knee pad',kneepad,'leather'),('Knife',knife,'brownleather')]
def spikes(f,c): dots(f,[(7,32),(9,33),(11,33),(8,28),(10,28)],c[3]); dots(f,[(8,31),(10,32),(9,30)],c[2])
def rings(f,c): dots(f,[(11,30),(12,30),(11,29)],c[3]); dots(f,[(11,31)],c[2]); dot(f,12,31,H('c41c28'))
def cuffs(f,c): flat(f,f.limb(P.ARM_F)&(f.X>6.6)&(f.X<8.2),c,2); dots(f,[(7,29)],c[0]); dots(f,[(7,27),(8,26),(7,25),(8,24)],c[2]); dots(f,[(8,27),(8,25)],c[1])
HANDACC=[('Spikes',spikes,'steel'),('Rings',rings,'gold'),('Broken cuffs',cuffs,'steel')]
def spurs(f,c): 
    for x,k in((-1,c),(-9,dim(c,.85))): dots(f,[(x,3),(x-1,3)],k[2]); dot(f,x-2,3,k[3]); dots(f,[(x-1,4),(x-1,2)],k[3])
def ball(f,c): dots(f,[(-6,5),(-5,5),(-4,5)],c[3]); dots(f,[(-8,4),(-9,3),(-10,2),(-11,3)],c[2]); f.paint(f.ell(-13,2.4,2.6,2.5),c); dot(f,-14,4,c[3])
FEETACC=[('Spurs',spurs,'gold'),('Ball and chain',ball,'steel')]
def acc(f,table,i,color,*a):
    if i is None: return
    n,fn,d=table[i]; fn(f,C[color or d],*a)
D=dict(skin='tan',face=0,hair=None,hc='black',top='zipped',suit='orange',shirt='tank',sc='dirty',fl='full',bl='full',hand='none',gc=None,shoe='boots',oc=None,tface=None,tarm=None,tchest=None,tleg=None,ink='ink',ah=None,af=None,at=None,afl=None,abl=None,ad=None,ao=None,cah=None,caf=None,cat=None,cafl=None,cabl=None,cad=None,cao=None,gun=True,wear=2)
def build(**kw):    # wear: 0 skin, 1 clothes, 2 accessories too
    a=dict(D); a.update(kw); n=type('A',(),a); f=P.Fig(1.0); s=SKINS[n.skin]; o=C[n.suit]; sc=C[n.sc]; tc=C[n.ink][1]; on_=n.wear>=1; ac=n.wear>=2; shirt=n.shirt if on_ else None; topk=n.top if on_ else 'down'
    g=C[n.gc or GLOVE_OWN[n.hand]]; sh=C[n.oc or SHOE_OWN[n.shoe]]
    arm2(f,False,s,o,topk,shirt,sc,None,tc); on_ and hand2(f,False,n.hand,g)
    def leg_(front,kind,c,x,ai,ca):
        if on_: leg2(f,front,kind,C[c],s,n.tleg,tc)
        else: L=P.LEG_F if front else P.LEG_B; q=s if front else dim(s); f.paint(f.limb(L),q,clip=f.Y>2.4); ink(f,T_LEG,'leg',n.tleg,q,tc if front else dim([tc])[0],0 if front else -7)
        shoe(f,x,None,s,n.shoe if on_ else 'barefoot',front,sh)
        if ac: acc(f,LEGACC,ai,ca,front)
    leg_(False,n.bl,n.suit,-5.6,n.abl,n.cabl); leg_(True,n.fl,n.suit,2.4,n.afl,n.cafl); ac and acc(f,FEETACC,n.ao,n.cao)
    flat(f,f.limb([(-.1,34.5,2.0),(.3,37.5,1.8)]),s,1); skin_torso(f,s); ink(f,T_CHEST,'chest',n.tchest,s,tc)
    if on_: shirt_torso(f,shirt,sc); top2(f,n.top,o)
    else: flat(f,f.poly(P.TORSO)&(f.Y<22)|f.limb(P.LEG_F)&(f.Y>17),sc,2); 
    if ac: acc(f,TORSOACC,n.at,n.cat)
    FACES[n.face][1](f,s); ink(f,T_FACE,'face',n.tface,s,tc); poke=ac and n.ah==1 and n.hair in(0,1,9); hide=ac and n.ah==3
    if ac and n.af is not None and n.af!=3: acc(f,FACEACC,n.af,n.caf)
    if n.hair is not None:
        bare=f.img.copy(); HAIR[n.hair][1](f,HAIRS.get(n.hc) or C[n.hc])
        if ac and n.ah is not None:      # the hat's mask: hair inside it is hidden, what hangs below stays
            hid=HATMASK[HAIRACC[n.ah][0]](f); hid=hid.reshape(f.h,f.n,f.w,f.n).mean((1,3))>=.5; f.img[hid]=bare[hid]
    if ac: acc(f,HAIRACC,n.ah,n.cah); n.af==3 and acc(f,FACEACC,3,None)
    if n.gun: P.gun(f)
    arm2(f,True,s,o,topk,shirt,sc,n.tarm,tc); on_ and hand2(f,True,n.hand,g); ac and acc(f,HANDACC,n.ad,n.cad)
    return f.img
def shot(**kw):     # every layer its own hole, smaller the deeper it is
    ims=[build(wear=2,**kw),build(wear=1,**kw),build(wear=0,**kw)]; m,b=P.Fig(1.0),P.Fig(1.0); P.muscle(m); P.bones(b); r=ims[0].copy(); rng=np.random.default_rng(8); yy,xx=np.mgrid[0:r.shape[0],0:r.shape[1]]; X=xx+.5-P.OX; Y=P.HT-3-(yy+.5); nz=rng.random(X.shape)*1.3; body=ims[2][...,3]>0
    for x,y,q in((-2.6,29,5.6),(3.4,15,5.2),(.6,43,4.0),(6,29,3.4)):
        d=np.hypot(X-x,Y-y)+nz
        for im,k in((ims[1],q+1),(ims[2],q),(m.img,q*.62),(b.img,q*.4)): w=(d<k)&body&(im[...,3]>0); r[w]=im[w]
    return r
