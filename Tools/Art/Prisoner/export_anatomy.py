# His insides, cut into the same segments as export_body.py
import numpy as np, collections, prisoner as P, io, contextlib
with contextlib.redirect_stdout(io.StringIO()): import export_body as B
from PIL import Image
R=P.R; SEG=B.SEG; W,H=34,50
RAMPS=[('Muscle',P.MUS,P.MUS_B),('Bone',P.BONE,P.BONE_B),('Brain',R('8f4a5a','c0707f','e095a0','f0b3ba'),None),('Gut',R('6b2f3a','a3505a','c9737a','dd9296'),None),('Liver',R('3d0f10','5c1815','7a231d','8f3227'),None),('Lung',R('7a3540','a8525c','c4707a','d98d94'),None),('Heart',R('5c0a12','8f111c','c41c28','e84048'),None)]
B.LOOK.clear()
for i,(_,a,b) in enumerate(RAMPS):
    for r in(a,b):
        for t,c in enumerate(r or []): B.LOOK.setdefault(c,1+(8+i)*4+t)
B.LOOK[P.H('f6f6f6')]=1+5*4+3; B.LOOK[P.H('1c1c24')]=1+4*4   # eyeball, pupil
f=B.Seg(); X,Y=f.X,f.Y
armb=B.near(P.ARM_B,('Upper_Arm_Back','Forearm_Back','Hand_Back'),10.4,joint=2.1); armf=B.near(P.ARM_F,('Upper_Arm_Front','Forearm_Front','Hand_Front'),9.9,joint=2.4)
legb=B.near(P.LEG_B,('Thigh_Back','Shin_Back'),joint=2.7); legf=B.near(P.LEG_F,('Thigh_Front','Shin_Front'),joint=2.9)
L=f.limb; p=f.paint
# muscle, a full shape under every segment
f.take('Muscle',armb,lambda:(p(L(P.ARM_B),P.MUS_B,fiber=(.4,1))))
f.take('Muscle',armf,lambda:(p(L(P.ARM_F),P.MUS,fiber=(.5,1)),p(f.ell(11.6,29.9,1.7,1.7),P.MUS)))
f.take('Muscle','Foot_Back',lambda:p(P.boot(f,-5.6),P.MUS_B)); f.take('Muscle','Foot_Front',lambda:p(P.boot(f,2.4),P.MUS))
f.take('Muscle',legb,lambda:p(L(P.LEG_B),P.MUS_B,fiber=(1,.3))); f.take('Muscle',legf,lambda:p(L(P.LEG_F),P.MUS,fiber=(1,-.2)))
f.take('Muscle','Neck',lambda:p(L([(-.1,34.5,2.0),(.3,37.5,1.8)]),P.MUS,edge=False,fiber=(1,0)))
def torso():
    p(f.poly(P.TORSO),P.MUS,fiber=(.45,1))
    for y in(28.2,26,23.8):
        for x in(1.2,2.2,3.2): f.px(x,y,'4d0f14')
f.take('Muscle','Torso',torso); h=P.head(f)
def head():
    p(h,P.MUS,fiber=(.6,1))
    for x,y,c in((2.5,40.5,'f6f6f6'),(3.5,40.5,'1c1c24'),(1.5,37.4,'f3ead0'),(2.5,37.4,'f3ead0'),(3.4,37.4,'f3ead0')): f.px(x,y,c)
f.take('Muscle','Head',head)
# bone and organs
def bones(pts,r,ramp): p(L([(x,y,r) for x,y,_ in pts]),ramp,edge=False,flat=2)
def joints(pts,ramp,r):
    for x,y,_ in pts: p(f.ell(x,y,r,r),ramp,edge=False,flat=3)
f.take('Bone',armb,lambda:(bones(P.ARM_B,.62,P.BONE_B),joints(P.ARM_B[:2],P.BONE_B,1)))
f.take('Bone',armf,lambda:(bones(P.ARM_F,.67,P.BONE),joints(P.ARM_F[:2],P.BONE,1.1),p(f.ell(11.3,30.6,1.3,1.1),P.BONE,edge=False,flat=2)))
f.take('Bone',legb,lambda:(bones(P.LEG_B,.74,P.BONE_B),joints(P.LEG_B,P.BONE_B,1.15))); f.take('Bone',legf,lambda:(bones(P.LEG_F,.74,P.BONE),joints(P.LEG_F,P.BONE,1.15)))
f.take('Bone','Foot_Back',lambda:p(L([(-5.4,3.2,.9),(-5.6,1.6,.9),(-1.6,.7,.6)]),P.BONE_B,edge=False,flat=2)); f.take('Bone','Foot_Front',lambda:p(L([(2.6,3.2,.9),(2.5,1.6,.9),(6.6,.7,.6)]),P.BONE,edge=False,flat=2))
spine=[(-2.6,20,.8),(-2.9,27,.75),(-2.2,33,.75),(-.4,37.5,.75)]
def chest():
    p(f.ell(.4,23.2,3.1,2.4),RAMPS[3][1],fiber=(1,2)); p(f.ell(.9,26.4,2.8,1.5),RAMPS[4][1],edge=False); p(f.ell(.2,30.6,3.4,3.4),RAMPS[5][1],edge=False); p(f.ell(1.5,30.2,1.5,1.7),RAMPS[6][1])
    p(L(spine),P.BONE,edge=False,flat=2)
    for y in(33.4,31.4,29.4,27.4): p(L([(-2.5,y,.5),(1.4,y-.5,.52),(3.7,y-.1,.5)]),P.BONE,edge=False,flat=3)
    p(L([(-2.4,20.6,1.5),(2,20,1.5)]),P.BONE)
f.take('Bone','Torso',chest); f.take('Bone','Neck',lambda:p(L(spine),P.BONE,clip=Y>33.5,edge=False,flat=2))
def skull():
    p(h,P.BONE); p(f.ell(-.1,42,2.7,2.1),RAMPS[2][1],edge=False,fiber=(1,1)); p(f.ell(2.6,40.2,1.15,1.15),P.BONE,edge=False,flat=0)
    for x in(1.5,2.5,3.5): f.px(x,37.4,'7d6f58')
f.take('Bone','Head',skull)
print('unknown colors',f.unknown)
# only keep insides where the segment has an outside
skin={}
for (part,seg),g in B.f.out.items():
    if part!='Pistol': skin[seg]=np.maximum(skin.get(seg,0),g)
out={}
for (layer,seg),g in f.out.items(): out[(layer,seg)]=np.where(skin[seg]>0,g,0).astype(np.uint8)
miss=sum(int(((skin[s]>0)&(out[('Muscle',s)]==0)).sum()) for s in skin); print('skin pixels',sum(int((g>0).sum()) for g in skin.values()),'with no muscle behind',miss)
LINKS=[('Torso','Neck'),('Neck','Head')]+[(a+e,b+e) for e in('_Front','_Back') for a,b in(('Upper_Arm','Forearm'),('Forearm','Hand'),('Thigh','Shin'),('Shin','Foot'))]+[('Torso',a+e) for e in('_Front','_Back') for a in('Upper_Arm','Thigh')]
adj=collections.defaultdict(set)
for a,b in LINKS: adj[a].add(b); adj[b].add(a)
isbone=lambda v:(v>=1+9*4)&(v<1+10*4)
bone={s:isbone(out[('Bone',s)]) for s in skin}; seen=set(); q=collections.deque(('Torso',y,x) for y,x in zip(*np.nonzero(bone['Torso'])) if y>=30 and y<34); seen|=set(q)
while q:
    s,y,x=q.popleft()
    for s2 in {s}|adj[s]:
        for dy in(-1,0,1):
            for dx in(-1,0,1):
                k=(s2,y+dy,x+dx)
                if k not in seen and 0<=y+dy<H and 0<=x+dx<W and bone[s2][y+dy,x+dx]: seen.add(k); q.append(k)
for s in SEG:
    if s in bone: n=int(bone[s].sum()); c=sum(1 for k in seen if k[0]==s); print(f'{s}:{c}/{n}',end='  ')
print()
# thinnest cut: how many bone pixels a segment has per row is what a bullet must break
lines=[]
for (layer,seg),g in out.items():
    ys,xs=np.nonzero(g); x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1; lines.append(f"{1 if layer=='Muscle' else 2} {SEG.index(seg)} {x0} {y0} {x1-x0} {y1-y0} {g[y0:y1,x0:x1].tobytes().hex()}")
open('anatomy_export.txt','w').write('\n'.join(lines)); print(len(lines),'pieces')
pal=np.zeros((64,3),np.uint8)
for i,(_,a,b) in enumerate(B.RAMPS+RAMPS): pal[1+i*4:5+i*4]=a
print([(n,['%02x%02x%02x'%c for c in a]) for n,a,_ in RAMPS]); o=Image.new('RGB',(3*34*12+20,50*12),(58,60,72))
for k in range(3):
    img=np.zeros((H,W,4),np.uint8)
    for i in range(15,-1,-1):
        s=SEG[i]
        if s not in skin: continue
        g=[skin[s],out[('Muscle',s)],out[('Bone',s)]][k]; m=g>0; c=pal[g]*(.73 if s.endswith('_Back') else 1); img[m]=np.concatenate([c,np.full(g.shape+(1,),255)],-1).astype(np.uint8)[m]
    im=Image.fromarray(img[::-1]).resize((34*12,50*12),Image.NEAREST); o.paste(im,(k*(34*12+10),0),im)
o.save('anatomy_check.png')
