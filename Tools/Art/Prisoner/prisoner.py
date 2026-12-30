import numpy as np, math
from PIL import Image, ImageDraw, ImageFont
import nd_small as nd
OUT=""
H=lambda s: tuple(int(s[i:i+2],16) for i in(0,2,4))
R=lambda *a:[H(x) for x in a]            # dark -> light
ORANGE=R('7a2f12','b04a17','d9661f','ee8a3a'); ORANGE_B=R('56200f','7d3312','9c4617','b35a24')
SKIN=R('a8694a','c98a62','dfa577','efbd8e'); SKIN_B=R('7a4a37','94603f','a87150','bd8762')
BOOT=R('15151c','23232d','34343f','4a4a57'); BOOT_B=R('101016','1a1a22','26262f','33333e')
HAIR=R('2a1a14','3b261c','4d3325','5f4231'); WHITE=R('8f8f96','c4c4c8','e4e4e6','f6f6f6')
MUS=R('4d0f14','7c181d','a82a2a','c94a42'); MUS_B=R('380b10','591216','781d20','923331')
BONE=R('7d6f58','b5a686','dccfae','f3ead0'); BONE_B=R('5c5140','85795f','a3977a','b8ad90')
STEEL=R('14161c','2a2e38','474d5b','7f8899'); GRIP=R('1a1512','2b231d','3f342b','544639')
W,HT=34,50   # canvas in design units (45 = full height), origin x=13
OX=13
class Fig:
    def __init__(s,scale):
        s.k=scale; s.w=int(round(W*scale)); s.h=int(round(HT*scale)); s.img=np.zeros((s.h,s.w,4),np.uint8); s.n=8
        g=(np.arange(s.w*s.n)+.5)/(s.n*scale)-OX; v=HT-3-(np.arange(s.h*s.n)+.5)/(s.n*scale); s.X,s.Y=np.meshgrid(g,v)
    def cover(s,m): return m.reshape(s.h,s.n,s.w,s.n).mean((1,3))>=.5
    def limb(s,pts):
        m=np.zeros(s.X.shape,bool)
        for (x0,y0,r0),(x1,y1,r1) in zip(pts,pts[1:]):
            dx,dy=x1-x0,y1-y0; t=np.clip(((s.X-x0)*dx+(s.Y-y0)*dy)/(dx*dx+dy*dy+1e-9),0,1); m|=(s.X-x0-t*dx)**2+(s.Y-y0-t*dy)**2<=(r0+(r1-r0)*t)**2
        return m
    def ell(s,x,y,rx,ry): return ((s.X-x)/rx)**2+((s.Y-y)/ry)**2<=1
    def poly(s,pts):
        im=Image.new('1',(s.w*s.n,s.h*s.n)); ImageDraw.Draw(im).polygon([((x+OX)*s.n*s.k,(HT-3-y)*s.n*s.k) for x,y in pts],fill=1); return np.asarray(im)
    def paint(s,m,ramp,edge=True,clip=None,shape=None,fiber=None,flat=None):
        """soft rounded tone from depth inside the shape, no light direction"""
        base=shape if shape is not None else m
        d=nd.distance_transform_edt(base)/(s.n*s.k); r=max(d.max(),1e-6); z=np.sqrt(np.clip(1-(1-np.clip(d/min(r,3.2),0,1))**2,0,1))
        z=z.reshape(s.h,s.n,s.w,s.n).mean((1,3)); c=s.cover(m if clip is None else m&clip)
        t=np.where(z>.93,3,np.where(z>.7,2,1)); 
        if flat is not None: t[:]=flat
        if fiber is not None:
            yy,xx=np.mgrid[0:s.h,0:s.w]; f=((xx*fiber[0]+yy*fiber[1]).round().astype(int)%3==0); t=np.where(f&(t>1),t-1,t)
        if edge:
            full=s.cover(base); inner=nd.binary_erosion(full); t=np.where(full&~inner,0 if s.k>.9 else 1,t)
        s.img[c]=np.concatenate([np.array(ramp)[t],np.full(t.shape+(1,),255)],-1)[c]; return c
    def px(s,x,y,col): # design coords
        c=int((x+OX)*s.k); r=int((HT-3-y)*s.k)
        if 0<=r<s.h and 0<=c<s.w: s.img[r,c]=(*(H(col) if isinstance(col,str) else col),255)
# --- shared pose, facing right, two hands on the pistol
ARM_B=[(1.8,32.6,2.0),(6.4,29.3,1.7),(12.2,31.2,1.25)]; ARM_F=[(-.6,32.4,2.35),(3.2,27.2,1.95),(11.0,30.6,1.35)]
LEG_B=[(-1.2,20.5,3.1),(-2.6,11.8,2.45),(-5.4,3.2,1.75)]; LEG_F=[(.9,20.5,3.3),(3.6,12.2,2.6),(2.6,3.2,1.85)]
TORSO=[(-3.6,34.2),(-1.2,35.6),(1.8,35.4),(3.6,34),(4.7,31.2),(4.5,28.2),(3.9,25),(3.7,21.5),(3.6,18.6),(-3.8,18.6),(-3.9,21.5),(-3.7,25),(-4.4,29),(-4.6,32.2)]
def head(f): return f.ell(.3,41,3.75,3.9)|f.poly([(-1.8,40),(4,41),(4.1,38.6),(3.7,36.5),(2.2,35.7),(-.2,36.6)])
def boot(f,x): return f.poly([(x-2.2,3.8),(x+1.7,3.8),(x+2.2,2.2),(x+4.6,1.5),(x+4.9,0),(x-2.4,0)])
def gun(f):
    D=1.5
    P=lambda pts: f.poly([(x+.4,y-D) for x,y in pts])
    slide=P([(10.6,34.6),(20.2,34.6),(20.2,32.5),(10.6,32.5)]); frame=P([(11.2,32.6),(18.6,32.6),(18.4,31.5),(11,31.5)]); grip=P([(10.9,32),(13.9,32),(12.9,27.6),(9.7,27.6)])
    f.paint(grip,GRIP); f.paint(frame,STEEL,edge=False,flat=1); f.paint(slide,STEEL,edge=False,flat=2)
    top=P([(10.6,34.6),(20.2,34.6),(20.2,33.75),(10.6,33.75)]); f.paint(top,STEEL,edge=False,flat=3)
    for x in(11.6,13.2): f.px(x+.4,33.1-D,'2a2e38')
    f.px(20.2,35.1-D,'2a2e38'); f.px(11.6,35.1-D,'2a2e38'); f.px(20.4,33.9-D,'14161c')
def outer(f):
    f.paint(f.limb(ARM_B),SKIN_B); a=f.limb(ARM_B); f.paint(a,ORANGE_B,clip=f.X<5.6)
    f.paint(boot(f,-5.6),BOOT_B); f.paint(f.limb(LEG_B),ORANGE_B,clip=f.Y>3.4)
    f.paint(boot(f,2.4),BOOT); f.paint(f.limb(LEG_F),ORANGE,clip=f.Y>3.4)
    f.paint(f.limb([(-.1,34.5,2.0),(.3,37.5,1.8)]),SKIN,edge=False,flat=1)
    f.paint(f.poly(TORSO),ORANGE)
    f.paint(f.poly([(.2,35.9),(3.6,35),(3,32.4)]),WHITE,edge=False,flat=2)
    b=f.poly(TORSO)&(f.Y<22.6)&(f.Y>21.4); f.paint(b,ORANGE,edge=False,flat=0)
    h=head(f); f.paint(h,SKIN)
    hair=h&((f.Y>42.9)|((f.X<-1.2)&(f.Y>40))|((f.X<.2)&(f.Y>41.8))); f.paint(hair,HAIR,shape=h)
    if f.k>.9:
        for x,y,c in((4.4,39.6,'d99a6c'),(4.4,38.6,'b57550'),(-.5,40.4,'b57550'),(-.5,39.4,'d99a6c'),(-1.5,39.6,'7d4a35'),(2.5,40.5,'f6f6f6'),(3.5,40.5,'1c1c24'),(2.5,41.5,'4d3325'),(3.5,41.5,'4d3325'),(2.5,37.4,'7d4a35'),(3.4,37.4,'7d4a35'),(1.5,36.4,'b57550'),(2.4,36.4,'b57550'),(.5,37.4,'b57550')): f.px(x,y,c)
    else:
        for x,y,c in((3.0,40.6,'1c1c24'),(-.6,39.8,'b57550'),(4.6,39.4,'d99a6c'),(2.9,37.6,'7d4a35')): f.px(x,y,c)
    gun(f)
    a=f.limb(ARM_F); f.paint(a,SKIN); sl=(f.X<4.6)|(f.Y<0); f.paint(a,ORANGE,clip=f.X<4.4)
    f.paint(a&(f.X<4.9)&(f.X>4.0)&(f.Y<31),ORANGE,edge=False,flat=0)
    f.paint(f.ell(11.6,29.9,1.7,1.7),SKIN,edge=False,flat=2); f.px(12.4,28.7,'a8694a'); f.px(12.4,30.7,'a8694a')
    for x in(2.2,3.2) if f.k>.9 else (2.6,): f.px(x,18.6,'7a2f12')
    if f.k>.9:
        for x in(-3.2,-2.2): f.px(x,26.4,'2a2e38')
        for x,y in((3.5,13.1),(4.5,13.1),(-2.4,12.6)): f.px(x,y,'7a2f12')
def muscle(f):
    f.paint(f.limb(ARM_B),MUS_B,fiber=(.4,1)); f.paint(f.limb([(-5.9,2,1.6),(-2,1,.9)]),MUS_B); f.paint(f.limb(LEG_B),MUS_B,fiber=(1,.3))
    f.paint(f.limb([(2.3,2,1.7),(6.2,1,.9)]),MUS); f.paint(f.limb(LEG_F),MUS,fiber=(1,-.2))
    f.paint(f.limb([(-.1,34.5,1.9),(.3,37.5,1.7)]),MUS,edge=False,fiber=(1,0)); f.paint(f.poly(TORSO),MUS,fiber=(.45,1))
    for y in(28.2,26,23.8): 
        for x in(1.2,2.2,3.2): f.px(x,y,'4d0f14')
    h=head(f); f.paint(h,MUS,fiber=(.6,1))
    for x,y,c in((2.5,40.5,'f6f6f6'),(3.5,40.5,'1c1c24'),(1.5,37.4,'f3ead0'),(2.5,37.4,'f3ead0'),(3.4,37.4,'f3ead0')) if f.k>.9 else((3,40.6,'f6f6f6'),(2.9,37.6,'f3ead0'),(1.4,37.6,'f3ead0')): f.px(x,y,c)
    a=f.limb(ARM_F); f.paint(a,MUS,fiber=(.5,1)); f.paint(f.ell(11.3,30.6,1.8,1.6),MUS)
def bones(f,organs=True):
    b=lambda L,r,ramp: f.paint(f.limb([(x,y,r) for x,y,_ in L]),ramp,edge=False,flat=2)
    def j(L,ramp,r=1.15):
        for x,y,_ in L: f.paint(f.ell(x,y,r,r),ramp,edge=False,flat=3)
    t=.62
    b(ARM_B,t,BONE_B); j(ARM_B[:2],BONE_B,1); b(LEG_B,t+.12,BONE_B); j(LEG_B,BONE_B); f.paint(f.limb([(-5.6,1.6,.9),(-1.6,.7,.6)]),BONE_B,edge=False,flat=2)
    b(LEG_F,t+.12,BONE); j(LEG_F,BONE); f.paint(f.limb([(2.5,1.6,.9),(6.6,.7,.6)]),BONE,edge=False,flat=2)
    if organs:
        f.paint(f.ell(.4,23.2,3.1,2.4),R('6b2f3a','a3505a','c9737a','dd9296'),fiber=(1,2)); f.paint(f.ell(.9,26.4,2.8,1.5),R('3d0f10','5c1815','7a231d','8f3227'),edge=False)
        f.paint(f.ell(.2,30.6,3.4,3.4),R('7a3540','a8525c','c4707a','d98d94'),edge=False); f.paint(f.ell(1.5,30.2,1.5,1.7),R('5c0a12','8f111c','c41c28','e84048'))
    f.paint(f.limb([(-2.6,20,.8),(-2.9,27,.75),(-2.2,33,.75),(-.4,37.5,.75)]),BONE,edge=False,flat=2)
    for y in(33.4,31.4,29.4,27.4) if f.k>.9 else(33.3,30.4,27.5): f.paint(f.limb([(-2.5,y,.5),(1.4,y-.5,.52),(3.7,y-.1,.5)]),BONE,edge=False,flat=3)
    f.paint(f.limb([(-2.4,20.6,1.5),(2,20,1.5)]),BONE)
    h=head(f); f.paint(h,BONE); 
    if organs: f.paint(f.ell(-.1,42,2.7,2.1),R('8f4a5a','c0707f','e095a0','f0b3ba'),edge=False,fiber=(1,1))
    f.paint(f.ell(2.6,40.2,1.15,1.15),BONE,edge=False,flat=0)
    for x in((1.5,2.5,3.5) if f.k>.9 else(1.6,3.0)): f.px(x,37.4,'5c5140')
    b(ARM_F,t+.05,BONE); j(ARM_F[:2],BONE,1.1); f.paint(f.ell(11.3,30.6,1.3,1.1),BONE,edge=False,flat=2)
def make(fn,k): f=Fig(k); fn(f); return f.img
def damaged(k):
    o,m,b=(make(x,k) for x in(outer,muscle,bones)); full=Fig(k); r=o.copy(); rng=np.random.default_rng(4); yy,xx=np.mgrid[0:o.shape[0],0:o.shape[1]]; X=(xx+.5)/k-OX; Y=HT-3-(yy+.5)/k
    noise=rng.random(o.shape[:2])*1.1
    def hit(x,y,ra,rb):
        d=np.hypot(X-x,Y-y)+noise; body=o[...,3]>0; mm=(d<ra)&body&(m[...,3]>0); r[mm]=m[mm]; bb=(d<rb)&body; 
        on=bb&(b[...,3]>0); r[on]=b[on]; off=bb&(b[...,3]==0)&(m[...,3]>0); r[off]=(*MUS[0],255)
    hit(.8,29.6,4.6,3.1); hit(3.4,14,3.6,2.1); hit(-.6,42.6,3.0,2.0); hit(5.4,28.4,2.4,1.2)
    cut=(Y<9.6+noise*1.2)&(X<-.6)&(o[...,3]>0); r[cut]=0; stump=(Y<11.4)&(Y>=9.4)&(X<-.6)&(r[...,3]>0); r[stump]=(*MUS[2],255); 
    c=stump&(np.abs(X+3.2)<.8); r[c]=(*BONE[3],255); return r
if __name__=='__main__':
    BG=(58,60,72); F=ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf",24); FB=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",30)
    up=lambda a,z: Image.fromarray(a).resize((a.shape[1]*z,a.shape[0]*z),Image.NEAREST)
    cw=34*12+18; sheet=Image.new('RGB',(cw*4+40,1590),BG); d=ImageDraw.Draw(sheet)
    for row,(k,z,name) in enumerate(((1.0,12,'45 pixels tall  (960x540)'),(2/3,18,'30 pixels tall  (640x360)'))):
        y=20+row*660; d.text((24,y),name,font=FB,fill=(255,255,255))
        for i,(lab,a) in enumerate((('Jumpsuit and skin',make(outer,k)),('Muscle',make(muscle,k)),('Bone and organs',make(bones,k)),('Shot up',damaged(k)))):
            im=up(a,z); sheet.paste(im,(20+i*cw,y+40),im); d.text((30+i*cw,y+615),lab,font=F,fill=(210,210,220))
    y=1350; d.rectangle((0,y,sheet.width,1590),fill=(5,4,10)); d.text((24,y+8),'Real size on a 1080p screen',font=FB,fill=(255,255,255)); d.rectangle((0,1550,sheet.width,1590),fill=(24,18,41)); d.rectangle((0,1550,sheet.width,1551),fill=(115,51,191))
    for i,(k,z) in enumerate(((1.0,2),(2/3,3))):
        for q,fn in enumerate((lambda k:make(outer,k),damaged)):
            im=up(fn(k),z); sheet.paste(im,(120+i*780+q*190,1550-int((HT-3)*k*z)),im)
        d.text((520+i*780,y+110),('45' if i==0 else '30')+' pixels',font=F,fill=(200,200,210))
    sheet.save(OUT+'prisoner_v3.png'); print(sheet.size)
