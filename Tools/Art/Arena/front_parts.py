# The same pieces seen from the front, on the same canvas and in the same palette numbers
from export_parts import *
import export_parts as X
A_=lambda x:[(4.7*x,32.4,2.1),(6.1*x,26.4,1.75),(6.5*x,20.6,1.4)]; L_=lambda x:[(2*x,20,3),(2.4*x,11.8,2.4),(2.6*x,3.4,1.8)]
SIDE={1:'Front',-1:'Back'}
def armseg(x):
    pick=near(A_(x),('Upper_Arm_'+SIDE[x],'Forearm_'+SIDE[x]),None,2.2); return lambda px,py:('Hand_'+SIDE[x],) if py<20.6 else pick(px,py)
def legseg(x):
    pick=near(L_(x),('Thigh_'+SIDE[x],'Shin_'+SIDE[x]),None,2.7); return lambda px,py:('Foot_'+SIDE[x],) if py<2.6 else ('Foot_'+SIDE[x],'Shin_'+SIDE[x]) if py<4.6 else pick(px,py)
def side(x): return lambda f:f.X*x>0
TOR=[(-4.9,32.8),(-3,35),(3,35),(4.9,32.8),(4.4,28),(3.7,23),(4,18.6),(-4,18.6),(-3.7,23),(-4.4,28)]
tor=lambda f:f.poly(TOR); hand=lambda f,x:f.ell(6.6*x,19.2,1.7,1.9); foot=lambda f,x,w=0:f.poly([(2.6*x-2-w,3.8),(2.6*x+2+w,3.8),(2.8*x+2.4+w,0),(2.8*x-2.4-w,0)])
headm=lambda f:f.ell(0,41,3.9,4.1)|f.poly([(-3.2,40),(3.2,40),(2.2,36.4),(-2.2,36.4)])
flat=lambda f,m,r,t:f.paint(m,r,edge=False,flat=t); D=Q.dots; W_,BL,TE=(P.H('f6f6f6'),Q.BLACK,Q.TEETH)
def hd(f): f.paint(headm(f),SKIN); D(f,[(-4,40),(3,40)],SKIN[1]); D(f,[(-4,39),(3,39)],SKIN[0]); D(f,[(-1,40),(-1,39)],SKIN[1]); D(f,[(0,39)],SKIN[0])
base_=P.Fig(1.0); hd(base_); FM=base_.img[...,3]>0
def by(slot,name):
    for p in X.out:
        if p['slot']==slot and p['name']==name: p['front']={}; X.cur={'g':p['front']}; return
    raise KeyError((slot,name))
by('Base','Body')
take('Skin',one('Neck'),lambda f:flat(f,f.limb([(0,34,2),(0,37.4,1.8)]),SKIN,1))
def body(f): f.paint(tor(f),SKIN); D(f,[(-3,31),(-2,31),(1,31),(2,31)],SKIN[1]); D(f,[(0,27),(0,29)],SKIN[1]); D(f,[(0,25)],SKIN[0])
take('Skin',one('Torso'),body)
for x in(1,-1):
    def a(f): f.paint(f.limb(A_(x)),SKIN); f.paint(hand(f,x),SKIN); D(f,[(int(np.floor(6.6*x)),18)],SKIN[0])
    def l(f): f.paint(f.limb(L_(x)),SKIN,clip=f.Y>2.2); f.paint(f.poly([(2.6*x-1.7,3.6),(2.6*x+1.7,3.6),(2.9*x+2.1,0),(2.9*x-2.1,0)]),SKIN)
    take('Skin',armseg(x),a); take('Skin',legseg(x),l); take('Shirt',one('Thigh_'+SIDE[x]),lambda f:flat(f,f.limb(L_(x))&(f.Y>17),SHIRT,2))
take('Shirt',one('Torso'),lambda f:flat(f,tor(f)&(f.Y<22),SHIRT,2))
# faces
def eyes(f,white=W_,pupil=BL,low=True):
    if low: D(f,[(-3,42),(-2,42),(1,42),(2,42)],SKIN[0])
    D(f,[(-3,41),(-2,41),(1,41),(2,41)],white); D(f,[(-2,41),(1,41)],pupil)
RED=P.H('c41c28')
def fgrin(f): hd(f); D(f,[(-3,42),(-2,42),(1,42),(2,42),(-3,41),(-2,41),(1,41),(2,41)],W_); D(f,[(-2,41),(1,42)],RED); D(f,[(-3,43),(2,43)],SKIN[0]); D(f,[(-2,38),(-1,38),(0,38),(1,38)],TE); D(f,[(-3,39),(2,39),(-2,37),(-1,37),(0,37),(1,37)],BL); D(f,[(0,38)],P.H('bfa860'))
def fbust(f): hd(f); eyes(f); D(f,[(1,42),(2,42),(3,41),(1,40),(2,40)],P.H('5b2c5e')); D(f,[(1,41),(2,41)],BL); D(f,[(-1,41),(0,41),(0,40)],P.H('e8e0c8')); D(f,[(-1,38),(0,38),(1,38)],BL); D(f,[(-1,38)],TE); D(f,[(1,37),(0,37)],P.H('6e2a26'))
def fstit(f): hd(f); eyes(f); D(f,[(1,41)],P.H('c9d6d8')); D(f,[(2,41)],P.H('9fb4b8')); D(f,[(1,45),(1,44),(1,43),(1,42),(1,40),(2,39),(2,38)],P.H('a33a3a')); D(f,[(0,44),(2,43),(3,39)],BL); D(f,[(-2,38),(-1,38),(0,38)],BL); D(f,[(0,38)],TE)
def ftong(f): hd(f); eyes(f,P.H('e8dc6a'),RED); D(f,[(-3,40),(-2,40),(1,40),(2,40)],SKIN[0]); D(f,[(-2,38),(-1,38),(0,38),(1,38)],BL); D(f,[(-1,37),(0,37)],P.H('d0506a')); D(f,[(0,36)],P.H('e87a90')); D(f,[(-2,38)],TE)
def ftoot(f): hd(f); eyes(f); D(f,[(-3,43),(2,43),(-1,42)],SKIN[0]); D(f,[(-2,38),(-1,38),(0,38),(1,38),(-2,37),(-1,37),(0,37),(1,37)],BL); D(f,[(-1,38),(1,37)],TE)
for n,fn in(('Grinner',fgrin),('Busted',fbust),('Stitches',fstit),('Tongue',ftong),('Toothless',ftoot)): by('Face',n); take('Skin',one('Head'),fn)
# hair
HR=HAIRR; top=lambda f:headm(f)&((f.Y>43.2)|((np.abs(f.X)>2.9)&(f.Y>41.2))); shave=lambda f:flat(f,headm(f)&((f.Y>43.6)|((np.abs(f.X)>3)&(f.Y>41))),HR,0)
def sp(f,a,l,w=1.5): Q.spike(f,HR,(np.cos(a)*2.6,42.4+np.sin(a)*2.4),(np.cos(a)*l,42.4+np.sin(a)*l),w)
def hmoh(f): shave(f); flat(f,f.poly([(-1.7,42.8),(1.7,42.8),(1.5,47),(-1.5,47)]),HR,1); Q.spike(f,HR,(0,44),(0,52.6),1.7); [Q.spike(f,HR,(0,44),(x,51),1.2) for x in(-1.6,1.6)]
def hlib(f): flat(f,top(f),HR,1); [sp(f,a,9.6) for a in np.linspace(.3,np.pi-.3,7)]
def hmul(f): f.paint(top(f)|f.poly([(-4,42.4),(-3,45.8),(0,46.4),(3,45.8),(4,42.4),(2,43.6),(-2,43.6)]),HR); [f.paint(f.limb([(3.8*x,40,1),(4.6*x,35,1.2),(4.4*x,32.6,.7)]),HR) for x in(-1,1)]
def hhack(f): shave(f); D(f,[(-3,44),(-2,45),(0,45),(1,44),(2,45),(-1,44)],HR[1]); D(f,[(0,44),(1,45)],P.H('9b2a2a'))
def hgre(f): f.paint(top(f)|f.poly([(-4.2,42),(-3,46),(0,46.6),(3,46),(4.2,42),(1.4,44),(.2,42),(-1.2,44)]),HR); [f.paint(f.limb([(3.9*x,42.6,1.1),(4.5*x,36,1.2),(4.2*x,31,.6)]),HR) for x in(-1,1)]; D(f,[(-1,42),(-1,41),(-1,40)],HR[2])
def hhalf(f): shave(f); f.paint(f.poly([(-1.4,44),(-.6,47),(2.4,47.2),(4.8,45.4),(5.4,41),(4.6,36.6),(3.9,40),(2.6,42.6)]),HR)
def hdre(f): f.paint(top(f)|f.ell(0,44.6,3.9,2.3),HR); [flat(f,f.limb([(x,43.6,.85),(x*1.5,38.4,.85),(x*1.55,b,.65)]),HR,1+k%2) for k,(x,b) in enumerate(((-3.6,34.4),(-2.9,31.6),(2.9,31.8),(3.6,34)))]; D(f,[(-6,35),(5,34)],P.H('d9b02a')); D(f,[(-2,45),(1,45)],HR[0])
def hsku(f): [f.paint(f.limb([(3.8*x,41,1),(5*x,36,1.1),(4.8*x,30.8,.5)]),HR) for x in(-1,1)]; D(f,[(-1,46),(0,46),(0,47),(2,46)],HR[1])
def hfri(f):
    m=f.ell(0,43.8,7.4,5.8)&~((np.abs(f.X)<3.3)&(f.Y<43)); f.paint(m,HR); g=f.cover(m); n=np.random.default_rng(3).random(g.shape); f.img[g&(n<.15),:3]=HR[1]; f.img[g&(n>.88),:3]=HR[3]
def hsho(f): flat(f,top(f),HR,1); [sp(f,a,l,1.6) for a,l in((.15,7.6),(.7,9),(1.25,8.6),(1.8,9.2),(2.4,8.6),(2.95,7.6))]
for n,fn in(('Mohawk',hmoh),('Liberty spikes',hlib),('Mullet',hmul),('Hacked off',hhack),('Greasy',hgre),('Half shaved',hhalf),('Dreads',hdre),('Skullet',hsku),('Frizz',hfri),('Shocked',hsho)): by('Hair',n); take('Suit',one('Head'),fn,hd,skip=SKIN)
# clothes
def slv(c,cut):
    def mk(x):
        def go(f): m=f.limb(A_(x)); f.paint(m,c,clip=f.Y>cut); flat(f,m&(f.Y<cut+1)&(f.Y>cut),c,0)
        return go
    return mk
V=lambda f:f.poly([(-1.8,35.2),(1.8,35.2),(0,32)])
def suit(f,hole): t=tor(f); f.paint(t,SUIT,clip=~hole); flat(f,t&(np.abs(f.X)<.6)&~hole,SUIT,0); flat(f,t&(f.Y<22.8)&(f.Y>21.6),SUIT,0); D(f,[(-3,30),(2,30)],SUIT[1])
def tdown(f):
    f.paint(f.poly([(-4.8,24),(4.8,24),(5,18.4),(-5,18.4)]),SUIT); flat(f,f.poly([(-4.8,24),(4.8,24),(4.8,23),(-4.8,23)]),SUIT,3)
    for x in(-1,1): f.paint(f.limb([(1.2*x,22,1.1),(2.2*x,15.4,.95)]),SUIT)
    f.paint(f.ell(0,22,1.7,1.4),SUIT,edge=False,flat=3); D(f,[(-1,21),(0,23)],SUIT[0])
for n,cut,fn in(('Zipped, sleeves rolled',26,lambda f:suit(f,V(f))),('Long sleeves',21,lambda f:suit(f,V(f)&(f.Y>34))),('Sleeves ripped off',30.6,lambda f:suit(f,V(f))),('Open',26,lambda f:suit(f,f.poly([(-2.2,35.4),(2.2,35.4),(1.8,24),(0,22.6),(-1.8,24)]))),('Rolled down',None,tdown)):
    by('Torso',n); take('Suit',one('Torso'),fn)
    if cut: [take('Suit',armseg(x),slv(SUIT,cut)(x)) for x in(1,-1)]
def stripes_(f,m):
    f.paint(m,SHIRT); g=f.cover(m); yy,xx=np.nonzero(g); q=(yy//2)%2==0; f.img[yy[q],xx[q],:3]=P.H('22212a')
for n,cut,fn in(('Tank top',None,lambda f:f.paint(tor(f)&((np.abs(f.X)<3.1)|(f.Y<31))&~((np.abs(f.X)<1.6)&(f.Y>32.4)),SHIRT,shape=tor(f))),('T-shirt',28.6,lambda f:f.paint(tor(f)&~((np.abs(f.X)<1.5)&(f.Y>34)),SHIRT)),('Striped, long',21,lambda f:stripes_(f,tor(f)))):
    by('Shirt',n); take('Shirt',one('Torso'),fn)
    if cut: [take('Shirt',armseg(x),(lambda f:stripes_(f,f.limb(A_(x))&(f.Y>cut))) if n[0]=='S' else slv(SHIRT,cut)(x)) for x in(1,-1)]
for slot,x in(('Front_Leg',1),('Back_Leg',-1)):
    k0=int(np.floor(2.4*x))
    for n,cut in(('Full',3.4),('Rolled up',10),('Ripped',3.4),('Cut off',13)):
        def leg(f):
            m=f.limb(L_(x)); f.paint(m,SUIT,clip=f.Y>cut); D(f,[(k0,14)],SUIT[0])
            if n=='Rolled up': flat(f,m&(f.Y<cut+2)&(f.Y>cut),SUIT,3); flat(f,m&(f.Y<cut+.6)&(f.Y>cut-.4),SUIT,0)
            if n=='Ripped': D(f,[(k0,14),(k0,13),(k0-1,13),(k0,8)],SKIN[2]); D(f,[(k0,15),(k0-1,12),(k0+1,13)],SUIT[0])
            if n=='Cut off': D(f,[(k0-1,14),(k0+1,14)],SKIN[2])
        by(slot,n); take('Suit',legseg(x),leg,skip=SKIN)
for n in('Fingerless','Wraps','Rubber','Leather'):
    by('Hands',n)
    for x in(1,-1):
        def gl(f):
            m=(f.limb(A_(x))|hand(f,x))&(f.Y<dict(Fingerless=22.6,Wraps=24.6,Rubber=25.6,Leather=22.4)[n])
            if n=='Fingerless': m&=f.Y>18.4
            f.paint(m,GLOVES)
            if n=='Wraps': yy,xx=np.nonzero(f.cover(m)); g=(xx+yy)%3==0; f.img[yy[g],xx[g],:3]=GLOVES[0]
        take('Suit',armseg(x),gl)
for n in('Boots','Combat boots','Dead sneakers','Socks and slides'):
    by('Feet',n)
    for x in(1,-1):
        c0=int(np.floor(2.7*x))
        def sh(f):
            if n=='Combat boots': f.paint(f.limb([(a,b,r+.35) for a,b,r in L_(x)])&(f.Y<8.6)&(f.Y>2.4),SHOES); D(f,[(c0,8),(c0,6),(c0,4)],P.H('c4beb2'))
            if n[1]=='o' and n[0]=='S': f.paint(f.limb(L_(x))&(f.Y<7.4)&(f.Y>2.4),SHOES); flat(f,f.limb(L_(x))&(f.Y<6)&(f.Y>5),[P.H('a81c1c')]*4,1)
            f.paint(foot(f,x),SHOES)
            if n!='Boots' and n!='Dead sneakers': flat(f,foot(f,x)&(f.Y<1),[P.BOOT[0]]*4,0)
            if n=='Dead sneakers': flat(f,foot(f,x)&(f.Y<1),SHOES,3); D(f,[(c0,3)],P.H('a81c1c'))
        take('Suit',legseg(x),sh)
# accessories
hc,fc,tc=mark('Hair_Accessory'),mark('Face_Accessory'),mark('Torso_Accessory'); ST,ST2=Q.STEEL,Q.STEEL2
def ban(f): flat(f,f.poly([(-4.2,44.2),(4.2,44.2),(4.2,42),(-4.2,42)]),hc,2); D(f,[(-3,43),(-1,44),(1,43),(3,44)],hc[3]); f.paint(f.limb([(4.2,43,.8),(6,40.6,.7)]),hc,edge=False,flat=1)
def bea(f): f.paint(f.poly([(-4.3,42),(-4.2,44.6),(-2.6,47),(0,47.8),(2.6,47),(4.2,44.6),(4.3,42)]),hc); flat(f,f.poly([(-4.6,43.6),(4.6,43.6),(4.6,41.8),(-4.6,41.8)]),hc,3); D(f,[(x,42) for x in(-4,-2,0,2)],hc[1])
def pho(f): f.paint(f.limb([(-4.2,41,.6),(-3.6,45.6,.6),(0,47.4,.6),(3.6,45.6,.6),(4.2,41,.6)]),hc,edge=False,flat=1); [f.paint(f.ell(4.5*x,40.4,1.3,2.2),hc) for x in(-1,1)]
def buc(f): f.paint(f.poly([(-5.2,37.2),(5.2,37.2),(4,47.2),(-4,47.2)]),hc); flat(f,f.poly([(-5.6,38.6),(5.6,38.6),(5.6,37.2),(-5.6,37.2)]),hc,1); D(f,[(-3,42),(-2,42),(1,42),(2,42),(-3,41),(1,41)],BL); D(f,[(-2,41),(2,41)],RED); f.paint(f.limb([(-5.2,37.6,.5),(-4,34.6,.5),(0,33.4,.5),(4,34.6,.5),(5.2,37.6,.5)]),hc,edge=False,flat=3)
for n,fn in(('Bandana',ban),('Beanie',bea),('Headphones',pho),('Bucket',buc)): by('Hair_Accessory',n); take('Accessory',one('Head'),fn)
def hoc(f): flat(f,f.ell(0,40.2,3.9,4.2),fc,2); D(f,[(-3,41),(-2,41),(1,41),(2,41),(-2,38),(0,38),(-1,37),(1,37),(-1,39)],BL); D(f,[(-1,43),(0,43),(0,44),(-1,44)],P.H('a81c1c')); D(f,[(-4,40),(3,40)],fc[1])
def sha(f): D(f,[(x,y) for x in(-4,-3,-2,1,2,3) for y in(42,41)],fc[1]); D(f,[(-1,42),(0,42)],fc[0]); D(f,[(-3,42),(2,42)],fc[3])
def pat(f): D(f,[(1,42),(2,42),(1,41),(2,41),(3,41),(2,40)],fc[1]); D(f,[(1,42)],fc[2]); D(f,[(0,43),(-1,44),(-2,45),(3,40)],fc[0])
def cigf(f): D(f,[(1,38)],P.H('c98a4a')); D(f,[(2,37),(3,37)],P.H('eeeade')); D(f,[(4,36)],P.H('ff6a1e'))
def muz(f): D(f,[(x,y) for x in(-3,-2,-1,0,1,2) for y in(39,38,37)],BL); D(f,[(x,y) for x in(-3,-2,-1,0,1,2) for y in(39,37)],fc[2]); D(f,[(-3,38),(-1,38),(1,38)],fc[3]); D(f,[(-4,40),(3,40)],P.BOOT[1])
for n,fn in(('Hockey mask',hoc),('Sunglasses',sha),('Eye patch',pat),('Cigarette',cigf),('Muzzle',muz)): by('Face_Accessory',n); take('Accessory',one('Head'),fn)
def col(f): flat(f,f.poly([(-2.9,37),(2.9,37),(2.9,35.2),(-2.9,35.2)]),tc,1); D(f,[(-3,36),(-1,36),(1,36)],ST); D(f,[(-4,36),(3,36)],W_)
def nec(f): D(f,[(-3,35),(-2,34),(-2,33),(-1,32),(0,32),(1,33),(1,34),(2,35)],tc[2]); D(f,[(-1,31),(0,31),(-1,30),(0,30)],tc[3]); D(f,[(0,30)],tc[1])
def ptc(f): flat(f,(f.X>-4.2)&(f.X<-1)&(f.Y>28)&(f.Y<32),P.BOOT,1); D(f,[(-4,31),(-3,31),(-2,31),(-3,30),(-4,29),(-2,29)],Z.C['bone'][3]); flat(f,(f.X>1)&(f.X<4)&(f.Y>25)&(f.Y<28),tc,1); D(f,[(2,27)],W_); D(f,[(1,31),(2,31)],ST)
def stp(f): flat(f,tor(f)&f.poly([(-4,35),(-2,35),(4.6,25.4),(4.2,23.6)]),tc,1); flat(f,tor(f)&f.poly([(4,35),(2,35),(-4.6,25.4),(-4.2,23.6)]),tc,2); D(f,[(-1,30),(0,30),(-1,29),(0,29)],ST)
for n,fn in(('Spiked collar',col),('Gold chain',nec),('Patches',ptc),('Straps',stp)): by('Torso_Accessory',n); take('Accessory',one('Torso'),fn)
for slot,x in(('Front_Leg_Accessory',1),('Back_Leg_Accessory',-1)):
    c=mark(slot); k0=int(np.floor(2.4*x)); s='Front' if x>0 else 'Back'
    by(slot,'Chain'); take('Accessory',one('Thigh_'+s),lambda f:[D(f,[p],c[3 if i%2 else 1]) for i,p in enumerate(((k0+x*2,20),(k0+x*2,19),(k0+x*2,18),(k0+x,17),(k0,17),(k0-x,18)))])
    by(slot,'Knee pad'); take('Accessory',one('Shin_'+s),lambda f:f.paint(f.ell(2.4*x,12.2,2.5,2.4),c))
    def kni(f): m=f.limb(L_(x)); flat(f,m&(f.Y<18)&(f.Y>17),c,1); flat(f,m&(f.Y<14.6)&(f.Y>13.6),c,1); k=k0+x; D(f,[(k,20),(k,19)],c[2]); D(f,[(k-1,18),(k,18),(k+1,18)],ST2); D(f,[(k,17),(k,16),(k,15)],ST); D(f,[(k,14)],W_)
    by(slot,'Knife'); take('Accessory',one('Thigh_'+s),kni)
c=mark('Hand_Accessory')
for n in('Spikes','Rings','Broken cuffs'):
    by('Hand_Accessory',n)
    for x in(1,-1):
        k=int(np.floor(6.6*x)); s=SIDE[x]
        if n=='Spikes': take('Accessory',one('Hand_'+s),lambda f:(D(f,[(k+2*x,20),(k+2*x,18),(k-2*x,19)],c[3]),D(f,[(k,20),(k,19)],c[2])))
        if n=='Rings': take('Accessory',one('Hand_'+s),lambda f:(D(f,[(k,18),(k-x,18)],c[3]),D(f,[(k+x,18)],RED)))
        if n=='Broken cuffs': take('Accessory',one('Forearm_'+s),lambda f:(flat(f,f.limb(A_(x))&(f.Y<23)&(f.Y>21.4),c,2),D(f,[(k+x*2,21),(k+x*2,20),(k+x*3,19),(k+x*2,18)] if x>0 else [(k-2,21)],c[1])))
# tattoos
i=INK[1]
for n,pts in(('Tear',[(2,40),(2,39)]),('Wire',[(-3,43),(-2,44),(-1,43),(0,44),(1,43),(2,44)]),('Jaw',[(-4,38),(-3,38),(-3,37),(-2,36),(2,38),(3,38),(2,37),(1,36)])): by('Face_Tattoo',n); take('Skin',one('Head'),lambda f:D(f,pts,i),hd)
for n in('Bands','Sleeve'):
    by('Arm_Tattoo',n)
    for x in(1,-1):
        def tk(f):
            m=f.limb(A_(x)); rows=((f.Y>28)&(f.Y<30))|((f.Y>23)&(f.Y<24))|((f.Y>25)&(f.Y<26)) if n=='Bands' else (f.Y>21)&(np.sin(f.X*2.2+f.Y*1.1)<.75); g=f.cover(m&rows)&f.cover(m); f.img[g,:3]=i
        take('Skin',armseg(x),tk,lambda f:f.paint(f.limb(A_(x)),SKIN))
for n,pts in(('Cross',[(-1,y) for y in range(26,34)]+[(0,y) for y in range(26,34)]+[(-3,31),(-2,31),(1,31),(2,31)]),('Ribs',[(s*k-(s<0),y) for y in(31,29,27) for k in(1,2,3) for s in(1,-1)]),('Snake',[(-3,33),(-2,34),(-1,33),(0,32),(1,31),(2,30),(1,29),(0,28),(-1,27),(-2,26),(-1,25),(0,25)])): by('Chest_Tattoo',n); take('Skin',one('Torso'),lambda f:D(f,pts,i),body)
for n in('Band','Flames'):
    by('Leg_Tattoo',n)
    for x in(1,-1):
        k=int(np.floor(2.5*x)); pts=[(k+d,y) for y in(8,6) for d in(-1,0,1)] if n=='Band' else [(k-1,5),(k,5),(k+1,5),(k-1,6),(k,6),(k+1,6),(k-1,7),(k+1,7),(k-1,8),(k+1,9)]
        def lt(f): Q.on(f,pts,i,SKIN)
        take('Skin',legseg(x),lt,lambda f:f.paint(f.limb(L_(x)),SKIN))
missing=[(p['slot'],p['name']) for p in X.out if not p.get('front')]; print('without a front:',missing)
lines=[]
def pieces(g,tag):
    for (ly,s),a in g.items(): ys,xs=np.nonzero(a); x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1; lines.append(f"{tag}|{LAYER[ly]}|{SEG.index(s)}|{x0}|{y0}|{x1-x0}|{y1-y0}|{a[y0:y1,x0:x1].tobytes().hex()}")
for p in X.out: lines.append(f"PART|{p['slot']}|{p['name']}|{p['hide'][0]}|{p['hide'][1]}"); pieces(p['g'],'PIECE'); pieces(p.get('front',{}),'FRONT')
lines.append('EMBER|%d'%number(P.H('ff6a1e'))); lines.append('DETAILS|'+'|'.join('%02x%02x%02x'%c for c in X.details)); open('parts_export.txt','w').write('\n'.join(lines)); print(len(lines),'lines',len(X.details),'details')
if __name__=='__main__':
    from PIL import Image
    H=Q.HAIRS; import random; random.seed(5); names={}
    for p in X.out: names.setdefault(p['slot'],[]).append(p['name'])
    swap=[(p,p['g']) for p in X.out]
    for p in X.out: p['g']=p.get('front',{})
    pal=[H[k] for k in('green','pink','red','blue','bleach','black')]+[Z.C['steel'],Z.C['gold'],Z.LEATHER]; ims=[]
    for k in range(14):
        n=[(s,names[s][k%len(names[s])] if s in('Hair','Face','Torso','Hair_Accessory','Face_Accessory','Torso_Accessory','Hands','Feet') else random.choice(names[s])) for s in names if s!='Base' and (s not in('Hair_Accessory','Face_Accessory') or k>9 or k%5==4)]
        c={r:random.choice(pal) for r in RAMPS}; c.update(Skin=Q.SKINS[['pale','tan','olive','brown','dark'][k%5]],Jumpsuit=random.choice([P.ORANGE,Q.SUITS['blue'],Q.SUITS['grey']]),Hair=pal[k%6],Tattoos=[Q.INK]*4,Ink=[Q.INK]*4,Shirt=Q.TANK); X.RAMPS=RAMPS; ims.append(show(n,c))
    o=Image.new('RGB',(34*8*7,58*8*2),(52,53,63))
    for k,a in enumerate(ims): q=Image.fromarray(a).resize((34*8,58*8),0); o.paste(q,((k%7)*34*8,(k//7)*58*8),q)
    o.save('front_check.png')
