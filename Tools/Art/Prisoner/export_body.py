# Cuts the approved drawing into body segments and writes palette numbers instead of colors
import json, numpy as np, prisoner as P
from PIL import Image
RAMPS=[('Jumpsuit',P.ORANGE,P.ORANGE_B),('Skin',P.SKIN,P.SKIN_B),('Skin_Detail',P.R('7d4a35','b57550','d99a6c','d99a6c'),None),('Hair',P.HAIR,None),('Boots',P.BOOT,P.BOOT_B),('Shirt',P.WHITE,None),('Metal',P.STEEL,None),('Grip',P.GRIP,None)]
LOOK={}
for i,(_,a,b) in enumerate(RAMPS):
    for r in(a,b):
        for t,c in enumerate(r or []): LOOK.setdefault(c,1+i*4+t)
LOOK[P.H('1c1c24')]=1+4*4
SEG=['Hand_Front','Forearm_Front','Upper_Arm_Front','Weapon','Head','Torso','Neck','Thigh_Front','Shin_Front','Foot_Front','Thigh_Back','Shin_Back','Foot_Back','Upper_Arm_Back','Forearm_Back','Hand_Back']
class Seg(P.Fig):
    """Same drawing calls, but every call lands on the canvas of the (part, segment) being drawn"""
    def __init__(s): super().__init__(1.0); s.out={}; s.unknown=set()
    def take(s,part,seg,fn):
        s.img[:]=0; fn(); 
        for r,c in zip(*np.nonzero(s.img[...,3])):
            col=tuple(int(v) for v in s.img[r,c,:3]); 
            if col not in LOOK: s.unknown.add(col); continue
            sg=seg(c+.5-P.OX,P.HT-3-(r+.5)) if callable(seg) else seg
            for one in (sg if isinstance(sg,tuple) else (sg,)): s.out.setdefault((part,one),np.zeros((s.h,s.w),np.uint8))[s.h-1-r,c]=LOOK[col]
f=Seg()
def near(L,names,handx=None,joint=0):
    def d(x,y,a,b):
        dx,dy=b[0]-a[0],b[1]-a[1]; t=min(1,max(0,((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy))); return np.hypot(x-a[0]-t*dx,y-a[1]-t*dy)
    def pick(x,y):
        if handx and x>handx: return names[2]
        if joint and np.hypot(x-L[1][0],y-L[1][1])<=joint: return names[:2]
        return names[0] if d(x,y,L[0],L[1])<=d(x,y,L[1],L[2]) else names[1]
    return pick
armb,armf=f.limb(P.ARM_B),f.limb(P.ARM_F)
nb=near(P.ARM_B,('Upper_Arm_Back','Forearm_Back','Hand_Back'),10.4,joint=2.1); nf=near(P.ARM_F,('Upper_Arm_Front','Forearm_Front','Hand_Front'),9.9,joint=2.4)
def arm_b(): f.paint(armb,P.SKIN_B); f.paint(armb,P.ORANGE_B,clip=f.X<5.6)
f.take('Arms',nb,arm_b)
f.take('Shoes','Foot_Back',lambda:f.paint(P.boot(f,-5.6),P.BOOT_B)); f.take('Shoes','Foot_Front',lambda:f.paint(P.boot(f,2.4),P.BOOT))
def leg_b(): f.paint(f.limb(P.LEG_B),P.ORANGE_B,clip=f.Y>3.4); 
def leg_f():
    f.paint(f.limb(P.LEG_F),P.ORANGE,clip=f.Y>3.4)
    for x,y in((3.5,13.1),(4.5,13.1)): f.px(x,y,'7a2f12')
def leg_b2(): leg_b(); f.px(-2.4,12.6,'7a2f12')
f.take('Legs',near(P.LEG_B,('Thigh_Back','Shin_Back'),joint=2.7),leg_b2); f.take('Legs',near(P.LEG_F,('Thigh_Front','Shin_Front'),joint=2.9),leg_f)
f.take('Head','Neck',lambda:f.paint(f.limb([(-.1,34.5,2.0),(.3,37.5,1.8)]),P.SKIN,edge=False,flat=1))
def torso():
    t=f.poly(P.TORSO); f.paint(t,P.ORANGE); f.paint(f.poly([(.2,35.9),(3.6,35),(3,32.4)]),P.WHITE,edge=False,flat=2); f.paint(t&(f.Y<22.6)&(f.Y>21.4),P.ORANGE,edge=False,flat=0)
    for x in(2.2,3.2): f.px(x,18.6,'7a2f12')
    for x in(-3.2,-2.2): f.px(x,26.4,'2a2e38')
f.take('Torso','Torso',torso)
h=P.head(f)
def head():
    f.paint(h,P.SKIN)
    for x,y,c in((4.4,39.6,'d99a6c'),(4.4,38.6,'b57550'),(-.5,40.4,'b57550'),(-.5,39.4,'d99a6c'),(-1.5,39.6,'7d4a35'),(2.5,40.5,'f6f6f6'),(3.5,40.5,'1c1c24'),(2.5,41.5,'4d3325'),(3.5,41.5,'4d3325'),(2.5,37.4,'7d4a35'),(3.4,37.4,'7d4a35'),(1.5,36.4,'b57550'),(2.4,36.4,'b57550'),(.5,37.4,'b57550')): f.px(x,y,c)
hairm=h&((f.Y>42.9)|((f.X<-1.2)&(f.Y>40))|((f.X<.2)&(f.Y>41.8)))
def hair():
    f.paint(hairm,P.HAIR,shape=h)
    for x,y in((-.5,40.4),(-1.5,39.6)): 
        c=int(x+P.OX); r=int(P.HT-3-y); f.img[r,c]=0
f.take('Head','Head',head); f.take('Hair','Head',hair)
f.take('Pistol','Weapon',lambda:P.gun(f))
def arm_f():
    f.paint(armf,P.SKIN); f.paint(armf,P.ORANGE,clip=f.X<4.4); f.paint(armf&(f.X<4.9)&(f.X>4.0)&(f.Y<31),P.ORANGE,edge=False,flat=0)
    f.paint(f.ell(11.6,29.9,1.7,1.7),P.SKIN,edge=False,flat=2); f.px(12.4,28.7,'a8694a'); f.px(12.4,30.7,'a8694a')
f.take('Arms',nf,arm_f)
print('unknown colors',f.unknown)
# put it back together and compare with the approved drawing
BACK=[i for i,n in enumerate(SEG) if n.endswith('_Back')]
pal=np.zeros((64,3),int); 
for i,(_,a,b) in enumerate(RAMPS): pal[1+i*4:5+i*4]=a
img=np.zeros((f.h,f.w,4),np.uint8)
for i in range(len(SEG)-1,-1,-1):
    for part in('Head','Hair','Torso','Arms','Legs','Shoes','Pistol'):
        g=f.out.get((part,SEG[i])); 
        if g is None: continue
        m=g>0; col=pal[g]*(.73 if i in BACK else 1); img[m]=np.concatenate([col,np.full(g.shape+(1,),255)],-1)[m]
img=img[::-1]; ref=P.make(P.outer,1.0); diff=np.abs(img.astype(int)-ref.astype(int)).max(-1)
print('pixels',int((ref[...,3]>0).sum()),'shape mismatches',int(((img[...,3]>0)!=(ref[...,3]>0)).sum()),'color off by >12:',int((diff>12).sum()),[(int(r),int(c)) for r,c in zip(*np.nonzero(diff>12))][:20])
o=Image.new('RGB',(34*16*2+30,50*16),(58,60,72)); 
for k,a in enumerate((ref,img)): i=Image.fromarray(a).resize((34*16,50*16),Image.NEAREST); o.paste(i,(k*(34*16+30),0),i)
o.save('export_check.png')
res={}
for (part,seg),g in f.out.items():
    ys,xs=np.nonzero(g); x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1
    res.setdefault(part,[]).append(dict(segment=SEG.index(seg),x=int(x0),y=int(y0),w=int(x1-x0),h=int(y1-y0),hex=g[y0:y1,x0:x1].tobytes().hex()))
lines=[f"{p} {q['segment']} {q['x']} {q['y']} {q['w']} {q['h']} {q['hex']}" for p,l in res.items() for q in l]; open('body_export.txt','w').write('\n'.join(lines)); print(len(lines),'pieces')
print({n:['#%02x%02x%02x'%c for c in a] for n,a,_ in RAMPS})
