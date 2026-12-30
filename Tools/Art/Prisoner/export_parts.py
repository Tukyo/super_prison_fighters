# Cuts every approved part into (layer, segment) pieces and writes palette numbers instead of colors
import numpy as np, prisoner as P
import parts as Q, parts2 as Z
P.W,P.HT,P.OX=34,58,13
RAMPS=['Jumpsuit','Skin','Detail_0','Hair','Shoes','Shirt','Metal','Grip','Muscle','Bone','Brain','Gut','Liver','Lung','Heart','Gloves','Ink','Hair_Accessory','Face_Accessory','Torso_Accessory','Front_Leg_Accessory','Back_Leg_Accessory','Hand_Accessory']
mark=lambda n:[(RAMPS.index(n)+1,t,251) for t in range(4)]
SUIT,SKIN,HAIRR,SHOES,SHIRT,GLOVES,INK=(mark(n) for n in('Jumpsuit','Skin','Hair','Shoes','Shirt','Gloves','Ink'))
ident=lambda r,k=.73:list(r)
for m in(Q,Z): m.dim=ident
SEG=['Hand_Front','Forearm_Front','Upper_Arm_Front','Weapon','Head','Torso','Neck','Thigh_Front','Shin_Front','Foot_Front','Thigh_Back','Shin_Back','Foot_Back','Upper_Arm_Back','Forearm_Back','Hand_Back']
LAYER=dict(Skin=0,Accessory=3,Suit=4,Shirt=5)
def near(L,names,handx=None,joint=0):
    def d(x,y,a,b):
        dx,dy=b[0]-a[0],b[1]-a[1]; t=min(1,max(0,((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy))); return np.hypot(x-a[0]-t*dx,y-a[1]-t*dy)
    def pick(x,y):
        if handx and x>handx: return (names[2],)
        if joint and np.hypot(x-L[1][0],y-L[1][1])<=joint: return names[:2]
        return (names[0],) if d(x,y,L[0],L[1])<=d(x,y,L[1],L[2]) else (names[1],)
    return pick
ARMF=near(P.ARM_F,('Upper_Arm_Front','Forearm_Front','Hand_Front'),9.9,2.4); ARMB=near(P.ARM_B,('Upper_Arm_Back','Forearm_Back','Hand_Back'),10.4,2.1)
LEGF=near(P.LEG_F,('Thigh_Front','Shin_Front'),None,2.9); LEGB=near(P.LEG_B,('Thigh_Back','Shin_Back'),None,2.7)
one=lambda n:(lambda x,y:(n,))
footF=lambda x,y:('Foot_Front',) if y<3 else ('Foot_Front','Shin_Front') if y<5 else LEGF(x,y)
footB=lambda x,y:('Foot_Back',) if y<3 else ('Foot_Back','Shin_Back') if y<5 else LEGB(x,y)
details=[]     # fixed colors, in the order they turn up
def number(c):
    c=tuple(int(v) for v in c)
    if c[2]==251: return 1+(c[0]-1)*4+c[1]
    for i,d in enumerate(details):
        if sum(abs(a-b) for a,b in zip(c,d))<=14: break
    else: details.append(c); i=len(details)-1
    r,t=divmod(i,4); return 1+(2 if r==0 else len(RAMPS)+r-1)*4+t
out=[]; cur=None
def part(slot,name,hide=(0,0)): global cur; cur=dict(slot=slot,name=name,hide=hide,g={}); out.append(cur)
def take(layer,seg,fn,prep=None,only=None,skip=None,outside=None):
    f=P.Fig(1.0)
    if prep: prep(f)
    a=f.img.copy(); fn(f); ch=(f.img!=a).any(-1)&(f.img[...,3]>0)
    for r,c in zip(*np.nonzero(ch)):
        col=tuple(int(v) for v in f.img[r,c,:3])
        if skip and col in skip: continue
        if only and col not in only: continue
        ly=layer
        if outside is not None and not outside[r,c]: ly='Suit'     # sticks out past the body, so it's never part of it
        for s in seg(c+.5-P.OX,P.HT-3-(r+.5)): cur['g'].setdefault((ly,s),np.zeros((f.h,f.w),np.uint8))[f.h-1-r,c]=number(col)
hb=P.Fig(1.0); Q.head_base(hb,SKIN); HEADM=hb.img[...,3]>0
# --- the body everyone has
part('Base','Body')
take('Skin',one('Neck'),lambda f:Z.flat(f,f.limb([(-.1,34.5,2.0),(.3,37.5,1.8)]),SKIN,1)); take('Skin',one('Torso'),lambda f:Z.skin_torso(f,SKIN))
def af(f): f.paint(f.limb(P.ARM_F),SKIN); Q.hands(f,SKIN)
take('Skin',ARMF,af); take('Skin',ARMB,lambda f:f.paint(f.limb(P.ARM_B),SKIN))
for L,x,s,front in((P.LEG_F,2.4,footF,True),(P.LEG_B,-5.6,footB,False)):
    def lg(f): f.paint(f.limb(L),SKIN,clip=f.Y>2.4); Q.shoe(f,x,None,SKIN,'barefoot',True)
    take('Skin',s,lg)
take('Shirt',one('Torso'),lambda f:Z.flat(f,f.poly(P.TORSO)&(f.Y<22),SHIRT,2)); take('Shirt',one('Thigh_Front'),lambda f:Z.flat(f,f.limb(P.LEG_F)&(f.Y>17),SHIRT,2)); take('Shirt',one('Thigh_Back'),lambda f:Z.flat(f,f.limb(P.LEG_B)&(f.Y>17),SHIRT,1))
# --- hair, with the shaved shadow as a real shade
def stub(f,h,cond=None): m=P.head(f)&(((f.Y>42)&(f.X<2.6))|((f.X<-.8)&(f.Y>39.8))); f.img[f.cover(m),:3]=h[0]
Q.stub=stub; base=lambda f:Q.head_base(f,SKIN)
for n,fn in Q.HAIR: part('Hair',n); take('Suit',one('Head'),lambda f:fn(f,HAIRR),base,skip=SKIN)
for n,fn in Z.FACES: part('Face',n); take('Skin',one('Head'),lambda f:fn(f,SKIN),outside=HEADM)
# --- clothes
def sleeve(kind,c,front,shirt):
    ex=0 if front else 1.2
    def go(f):
        a=f.limb(P.ARM_F if front else P.ARM_B); cut=(Z.SLEEVE if shirt else Z.CUT)[kind]
        if cut is None: return
        if shirt and kind=='striped': Z.stripes(f,a&(f.X<min(cut+ex,9.6)),c); return
        f.paint(a,c,clip=f.X<cut+ex); Z.flat(f,a&(f.X<cut+ex+(.3 if shirt else .5))&(f.X>cut+ex-(.7 if shirt else .5)),c,0)
        if cut==1.2 and front: Z.on(f,[(1,34),(1,30),(1,28)],c[2],c)
    return go
def stripes(f,m,c):
    f.paint(m,c); g=f.cover(m); yy,xx=np.nonzero(g); q=(yy//2)%2==0; lit=f.img[yy[q],xx[q],1]>1; f.img[yy[q],xx[q],:3]=np.where(lit[:,None],np.array(P.H('35343c')),np.array(P.H('22212a')))
Z.stripes=stripes
for n,k in Z.TOPK:
    part('Torso',n); take('Suit',one('Torso'),lambda f:Z.top2(f,k,SUIT)); take('Suit',ARMF,sleeve(k,SUIT,True,False)); take('Suit',ARMB,sleeve(k,SUIT,False,False))
for n,k in Z.SHIRTS:
    if k is None: continue
    part('Shirt',n); take('Shirt',one('Torso'),lambda f:Z.shirt_torso(f,k,SHIRT)); take('Shirt',ARMF,sleeve(k,SHIRT,True,True)); take('Shirt',ARMB,sleeve(k,SHIRT,False,True))
for slot,front,s in(('Front_Leg',True,LEGF),('Back_Leg',False,LEGB)):
    for n,k in Z.LEGK: part(slot,n); take('Suit',s,lambda f:Z.leg2(f,front,k,SUIT,SKIN),skip=SKIN)
for n,k in Z.HANDK:
    if k=='none': continue
    part('Hands',n)
    for front,s in((True,ARMF),(False,ARMB)): take('Suit',s,lambda f:Z.hand2(f,front,k,GLOVES))
P.LEG_KEEP=P.LEG_F
for n,k in Z.SHOES:
    if k=='barefoot': continue
    part('Feet',n)
    for front,x,s in((True,2.4,footF),(False,-5.6,footB)):
        P.LEG_F=P.LEG_KEEP if front else P.LEG_B; take('Suit',s,lambda f:Q.shoe(f,x,None,SKIN,k,True,SHOES),skip=SKIN); P.LEG_F=P.LEG_KEEP
# --- accessories
HIDE={'Beanie':(45,58),'Bucket':(41,58),'Bandana':(45,47)}     # canvas rows where hair is hidden
for n,fn,_ in Z.HAIRACC: part('Hair_Accessory',n,HIDE.get(n,(0,0))); take('Accessory',one('Head'),lambda f:fn(f,mark('Hair_Accessory')))
def nosmoke(f): Z.cig(f,mark('Face_Accessory')); [Z.dots(f,[p],(0,0,0)) for p in()]; f.img[P.HT-3-43:P.HT-3-39,:]=0
for n,fn,_ in Z.FACEACC: part('Face_Accessory',n); take('Accessory',one('Head'),nosmoke if n=='Cigarette' else (lambda f:fn(f,mark('Face_Accessory'))))
for n,fn,_ in Z.TORSOACC: part('Torso_Accessory',n); take('Accessory',one('Torso'),lambda f:fn(f,mark('Torso_Accessory')))
for slot,front,s in(('Front_Leg_Accessory',True,'Front'),('Back_Leg_Accessory',False,'Back')):
    for n,fn,_ in Z.LEGACC: part(slot,n); take('Accessory',one(('Shin_' if n=='Knee pad' else 'Thigh_')+s),lambda f:fn(f,mark(slot),front))
for n,fn,_ in Z.HANDACC: part('Hand_Accessory',n); take('Accessory',(lambda x,y:('Hand_Front',) if x>9.9 else('Forearm_Front',)),lambda f:fn(f,mark('Hand_Accessory')))
# --- tattoos: ink on bare skin
for k in Z.T_FACE: part('Face_Tattoo',k.capitalize()); take('Skin',one('Head'),lambda f:Z.ink(f,Z.T_FACE,'face',k,SKIN,INK[1]),base)
for k in Z.T_ARM: part('Arm_Tattoo',k.capitalize()); take('Skin',ARMF,lambda f:Z.ink(f,Z.T_ARM,'arm',k,SKIN,INK[1]),af)
for k in Z.T_CHEST: part('Chest_Tattoo',k.capitalize()); take('Skin',one('Torso'),lambda f:Z.ink(f,Z.T_CHEST,'chest',k,SKIN,INK[1]),lambda f:Z.skin_torso(f,SKIN))
for k in Z.T_LEG:
    part('Leg_Tattoo',k.capitalize())
    for L,s,sh in((P.LEG_F,LEGF,0),(P.LEG_B,LEGB,-7)): take('Skin',s,lambda f:Z.ink(f,Z.T_LEG,'leg',k,SKIN,INK[1],sh),lambda f:f.paint(f.limb(L),SKIN,clip=f.Y>2.4))
lines=[]
for p in out:
    n=0; lines.append(f"PART|{p['slot']}|{p['name']}|{p['hide'][0]}|{p['hide'][1]}")
    for (ly,s),g in p['g'].items():
        ys,xs=np.nonzero(g); x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1; n+=len(xs)
        lines.append(f"PIECE|{LAYER[ly]}|{SEG.index(s)}|{x0}|{y0}|{x1-x0}|{y1-y0}|{g[y0:y1,x0:x1].tobytes().hex()}")
    if n==0: print('EMPTY',p['slot'],p['name'])
lines.append('EMBER|%d'%number(P.H('ff6a1e'))); lines.append('DETAILS|'+'|'.join('%02x%02x%02x'%c for c in details)); open('parts_export.txt','w').write('\n'.join(lines))
nr=len(RAMPS)+(len(details)-1)//4; print(len(out),'parts',len(lines),'lines',len(details),'fixed colors',nr,'ramps',1+nr*4,'numbers'); print({s:sum(p['slot']==s for p in out) for s in dict.fromkeys(p['slot'] for p in out)})
# put one together again to look at it
def show(names,colors):
    img=np.zeros((58,34),int); segs=range(15,-1,-1); order=['Skin','Shirt','Suit','Accessory']
    pal={i:c for i,c in colors.items()}
    pic=np.zeros((58,34,4),np.uint8)
    for s in segs:
        top=np.zeros((58,34),int)
        for ly in order:
            for p in out:
                if p['slot']!='Base' and (p['slot'],p['name']) not in names: continue
                g=p['g'].get((ly,SEG[s]));
                if g is not None:
                    m=g>0
                    if p['slot'].endswith('Tattoo'): m&=((top-1)//4==1)
                    top[m]=g[m]
        for r,c in zip(*np.nonzero(top)):
            q=top[r,c]-1; ramp,t=divmod(q,4); d=None
            if ramp==2 or ramp>=len(RAMPS): col=details[(0 if ramp==2 else (ramp-len(RAMPS)+1)*4)+t]
            else: col=pal[RAMPS[ramp]][t]
            k=.73 if s>=10 else 1; pic[r,c]=(*[int(v*k) for v in col],255)
    return pic[::-1]
if __name__=='__main__':
    from PIL import Image
    H=Q.HAIRS; col=dict(Jumpsuit=P.ORANGE,Skin=Q.SKINS['pale'],Hair=H['green'],Shoes=Z.LEATHER,Shirt=Q.TANK,Gloves=Z.LEATHER,Ink=[Q.INK]*4,Hair_Accessory=H['red'],Face_Accessory=Z.C['white'],Torso_Accessory=Z.C['cloth_black'],Front_Leg_Accessory=Z.C['steel'],Back_Leg_Accessory=Z.C['steel'],Hand_Accessory=Z.C['steel'])
    A=[('Face','Grinner'),('Hair','Mohawk'),('Torso','Rolled down'),('Shirt','Tank top'),('Front_Leg','Ripped'),('Back_Leg','Full'),('Feet','Combat boots'),('Hands','Fingerless'),('Hand_Accessory','Spikes'),('Arm_Tattoo','Bands'),('Front_Leg_Accessory','Chain'),('Torso_Accessory','Spiked collar')]
    B=[('Face','Tongue'),('Torso','Rolled down'),('Front_Leg','Cut off'),('Back_Leg','Cut off'),('Feet','Socks and slides'),('Face_Accessory','Cigarette'),('Arm_Tattoo','Sleeve'),('Chest_Tattoo','Ribs'),('Leg_Tattoo','Band'),('Face_Tattoo','Wire'),('Hair','Hacked off'),('Hands','Rubber')]
    C_=[('Face','Busted'),('Torso','Sleeves ripped off'),('Shirt','Striped, long'),('Front_Leg','Rolled up'),('Back_Leg','Ripped'),('Feet','Dead sneakers'),('Hair','Liberty spikes'),('Torso_Accessory','Patches'),('Hand_Accessory','Broken cuffs'),('Back_Leg_Accessory','Knee pad'),('Front_Leg_Accessory','Knife')]
    ims=[show(x,col) for x in(A,B,C_,[('Face','Stitches')])]; o=Image.new('RGB',(34*12*4,58*12),(52,53,63))
    for i,a in enumerate(ims): q=Image.fromarray(a).resize((34*12,58*12),Image.NEAREST); o.paste(q,(i*34*12,0),q)
    o.save('export_check.png')
