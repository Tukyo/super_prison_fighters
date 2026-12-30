# People facing you, painted with the same brushes, body size and colors as the players
import numpy as np, prisoner as P, parts as Q
from parts import dots,dot,SKINS,HAIRS,SUITS,TANK,BLACK,TEETH,W,H
B0=P.BOOT
def flat(f,m,r,t): f.paint(m,r,edge=False,flat=t)
def face(f,s,r,dy,awake=True):
    e=lambda x,row,c: f.px(x+.5,row-.5+dy,c)
    hd=f.ell(0,41+dy,3.9,4.1)|f.poly([(-3.2,40+dy),(3.2,40+dy),(2.2,36.4+dy),(-2.2,36.4+dy)]); f.paint(hd,s); [e(x,40,s[1]) for x in(-4,3)]; [e(x,39,s[0]) for x in(-4,3)]
    k=int(r.integers(5)); 
    if not awake: [e(x,41,s[0]) for x in(-3,-2,1,2)]; e(-1,38,s[0]); e(0,38,BLACK); return hd
    look=int(r.integers(2)); [e(x,42,s[0]) for x in(-3,-2,1,2)]
    for x in(-3,1): e(x,41,W); e(x+1,41,W); e(x+look,41,BLACK if k!=1 else H('c41c28'))
    e(-1,40,s[1]); e(0,40,s[2]); e(-1,39,s[1]); e(0,39,s[0])
    if k in(0,1): [e(x,38,TEETH) for x in(-2,-1,0,1)]; [e(x,37,BLACK) for x in(-2,-1,0,1)]; e(-3,38,BLACK); e(2,38,BLACK)
    if k==2: [e(x,38,BLACK) for x in(-2,-1,0,1)]; [e(x,37,BLACK) for x in(-1,0)]; e(-1,38,TEETH)
    if k==3: [e(x,38,BLACK) for x in(-2,-1,0,1)]; [e(x,37,H('d0506a')) for x in(-1,0)]; e(0,36,H('e87a90'))
    if k==4: [e(x,38,s[0]) for x in(-2,-1,0,1)]; [e(1,y,H('a33a3a')) for y in(44,43,42,40,39)]
    return hd
def hair(f,h,kind,dy,hd,away=False):
    g=lambda p:[(x,y+dy) for x,y in p]
    if away and kind!=6: f.paint(hd&(f.Y>37.5+dy),h)
    top=hd&((f.Y>43.2+dy)|((np.abs(f.X)>2.9)&(f.Y>41.2+dy)))
    sp=lambda a,l,w=1.5: Q.spike(f,h,(np.cos(a)*2.6,42.4+dy+np.sin(a)*2.4),(np.cos(a)*l,42.4+dy+np.sin(a)*l),w)
    if kind==0: flat(f,top,h,1); [sp(a,9.4) for a in np.linspace(.35,np.pi-.35,6)]
    if kind==1: Q.spike(f,h,(0,43+dy),(0,52+dy),2.0); flat(f,f.poly(g([(-1.6,42.6),(1.6,42.6),(1.4,46.4),(-1.4,46.4)])),h,2)
    if kind==2: f.paint(top|f.poly(g([(-4,42),(-3,45.6),(0,46.2),(3,45.6),(4,42),(2.4,43.6),(-1,43.8)])),h); [f.paint(f.limb([(x*3.9,43+dy,1.1),(x*4.6,38+dy,1.2),(x*4.4,33+dy,.7)]),h) for x in(-1,1)]
    if kind==3: f.paint(top,h)
    if kind==4: m=f.ell(0,43.6+dy,7,5.4)&~((np.abs(f.X)<3.4)&(f.Y<43+dy)); f.paint(m,h); c=f.cover(m); n=np.random.default_rng(3).random(c.shape); f.img[c&(n<.14),:3]=h[1]; f.img[c&(n>.9),:3]=h[3]
    if kind==5: f.paint(top,h); [flat(f,f.limb([(x,43.5+dy,.8),(x*1.5,38+dy,.8),(x*1.55,33.4+dy+abs(x)%2,.6)]),h,1+int(abs(x)*2)%2) for x in(-3.4,-2.7,2.7,3.4)]
def inmate(pose,seed,sway=0.):
    r=np.random.default_rng(seed); s=SKINS[['pale','tan','olive','brown','dark'][r.integers(5)]]; o=SUITS[['orange','orange','orange','grey'][r.integers(4)]]; h=HAIRS[['black','brown','green','pink','bleach','red','blue','grey'][r.integers(8)]]; kind=int(r.integers(7)); wear=int(r.integers(4)); shirt=int(r.integers(3))
    f=P.Fig(1.0); fr=P.Fig(1.0); sit=pose in('bed','toilet'); dy=-9 if sit else sway; o=[tuple(c) for c in o]
    T=[(-4.9,32.8),(-3,35),(3,35),(4.9,32.8),(4.4,28),(3.7,23),(4,19),(-4,19),(-3.7,23),(-4.4,28)]; T=[(x,y+dy) for x,y in T]; t=f.poly(T)
    # legs
    for x in(-1,1):
        if pose=='toilet':
            f.paint(f.limb([(x*2.3,11.4,2.5),(x*3,9.6,2.2),(x*3.1,3.6,1.6)]),s); f.paint(f.limb([(x*3-1.2,4,1.5),(x*3+1.2,4,1.5)]),o); f.paint(f.poly([(x*3.1-1.9,2),(x*3.1+1.9,2),(x*3.3+2,0),(x*3.3-2,0)]),B0)
        elif sit: f.paint(f.limb([(x*3.2,10,2.3),(x*3.3,3.4,1.8)]),o); f.paint(f.ell(x*2.9,11.6,2.7,2.3),o); f.paint(f.poly([(x*3.3-2,3.2),(x*3.3+2,3.2),(x*3.4+2.3,0),(x*3.4-2.3,0)]),B0)
        else: f.paint(f.limb([(x*2,20,3),(x*2.4,11.8,2.4),(x*2.6,3.4,1.8)]),o); f.paint(f.poly([(x*2.6-2,3.6),(x*2.6+2,3.6),(x*2.8+2.3,0),(x*2.8-2.3,0)]),B0); dots(f,[(int(x*2.4)-1,13)],o[0])
    flat(f,f.limb([(0,34+dy,2),(0,37.4+dy,1.8)]),s,1)
    # body
    bare=wear==0 or pose=='toilet'
    if bare and shirt==0: f.paint(t,s); [f.px(x+.5,30.5+dy,s[1]) for x in(-3,-2,1,2)]; f.px(.5,26.5+dy,s[1])
    elif bare: f.paint(t,s); f.paint(t&((np.abs(f.X)<3)|(f.Y<31+dy))&~((np.abs(f.X)<1.6)&(f.Y>32.6+dy)),TANK,shape=t)
    else:
        f.paint(t,o); flat(f,t&(np.abs(f.X)<.6),o,0); flat(f,t&(f.Y<22.8+dy)&(f.Y>21.6+dy),o,0); flat(f,f.poly([(-1.7,35.2+dy),(1.7,35.2+dy),(0,32+dy)]),TANK,2)
        if wear==1: flat(f,t&(np.abs(f.X)<1.7)&(f.Y>23+dy),TANK if shirt else s,2)
    if wear==0 and pose!='toilet': f.paint(f.poly([(-4.6,24+dy),(4.6,24+dy),(4.9,19+dy),(-4.9,19+dy)]),o); [f.paint(f.limb([(x*1.3,22+dy,1),(x*2,16.4+dy,.8)]),o) for x in(-1,1)]
    a=s if bare or wear==2 else o
    def arm(F,pts,sleeve=None): m=F.limb(pts); F.paint(m,s); (F.paint(F.limb(pts[:2]),o) if a is o else None)
    hd=f.ell(0,41+dy,3.9,4.1)
    if pose=='away': f.paint(hd|f.poly([(-3,40+dy),(3,40+dy),(2,36.4+dy),(-2,36.4+dy)]),s); hair(f,h,kind if kind!=6 else 6,dy,hd,True)
    else: hd=face(f,s,r,dy); hair(f,h,kind,dy,hd)
    for x in(-1,1):
        S=(x*4.7,32.4+dy,2.1)
        if pose=='grip': arm(f,[S,(x*7,27,1.7)]); arm(fr,[(x*7,27,1.7),(x*6.6,32.4,1.4)]); fr.paint(fr.ell(x*6.6,33.6,1.7,1.7),s); fr.px(x*6.6,32.6,s[0])
        elif pose=='cheer': k=sway*1.6*x; arm(f,[S,(x*7.6,34+dy+k,1.7),(x*6.8,41+dy+k,1.3)]); f.paint(f.ell(x*6.7,42.6+dy+k,1.7,1.7),s)
        elif pose=='cross': arm(f,[S,(x*6,26.8+dy,1.8)]); f.paint(f.limb([(x*5.6,27.2+dy,1.6),(-x*2.6,28.6+dy+x*.6,1.3)]),s)
        elif pose=='bed': arm(f,[S,(x*6.2,17.6,1.7),(x*3.6,13.4,1.4)]); f.paint(f.ell(x*3.2,13,1.6,1.5),s)
        elif pose=='away': arm(f,[S,(x*6,26+dy,1.7),(x*3.4,21.4+dy,1.3)])
        elif pose=='toilet': arm(f,[S,(x*7,18,1.7),(x*6.4,20.6,1.4)])
    if pose=='toilet':
        n=f.poly([(-7,25),(7,25),(7.4,15),(-7.4,15)]); pap=[H('8d897b'),H('aaa595'),H('c8c3b1'),H('dcd7c6')]; f.paint(n,pap,edge=False,flat=2); flat(f,n&(np.abs(f.X)<.6),pap,0)
        [f.px(x+.5,y+.5,pap[0]) for y in(22,20,18,16) for x in(-6,-5,-4,-3,2,3,4,5) if (x+y)%5]; [f.px(x+.5,23.5,BLACK) for x in(-6,-5,-4,-3,-2)]; [f.paint(f.ell(x*7,19.6,1.4,1.5),s) for x in(-1,1)]
    return f.img,fr.img
def sleeper(seed):     # on his back, under a blanket
    r=np.random.default_rng(seed); s=SKINS[['pale','tan','olive','brown'][r.integers(4)]]; h=HAIRS[['black','brown','green','pink','red'][r.integers(5)]]; o=SUITS['orange']; f=P.Fig(1.0); b=[H('2f3a35'),H('45534b'),H('5c6c60'),H('71827a')]
    f.paint(f.limb([(-9,4.4,2.6),(15,3.4,2.2)]),b); f.paint(f.poly([(-10,1),(17,1),(17,3),(-10,3)]),b,edge=False,flat=1); f.paint(f.limb([(-10,4.6,2.6),(-8,4.6,2.6)]),o); f.paint(f.ell(-14,4.8,3.6,3.3),s); f.paint(f.ell(-15.6,5.4,2.6,3.2),h); f.px(-13.5,6.5,s[0]); f.px(-12.5,6.5,s[0]); f.paint(f.limb([(-9,2.6,1.3),(-5,1.4,1.2)]),s); return f.img
