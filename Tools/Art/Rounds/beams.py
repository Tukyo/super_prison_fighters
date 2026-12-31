"""Cleaning up between rounds: a ray of light melts a weapon and everything around it. Every pixel becomes slag."""
import numpy as np
from PIL import Image, ImageDraw
import melee as M, parts2 as Q
from hatches import BASE, turned
from inventory import F
FL=504; CX=340; R=15; BOX=(CX-60,FL-118,CX+60,FL+8); FPS=25; WARN,HOT,END=.7,.75,3.4   # floor, middle, radius, seconds
HEAT=[(0,(46,42,46)),(.18,(74,40,36)),(.35,(150,44,18)),(.55,(236,98,20)),(.75,(255,186,70)),(1,(255,250,226))]
ORANGE=np.array((255,132,36.)); WHITE=np.array((255,248,224.)); RED=np.array((255,70,30.))
def hot(t):
    for (a,p),(b,q) in zip(HEAT,HEAT[1:]):
        if t<=b: k=(t-a)/(b-a); return np.array(p)*(1-k)+np.array(q)*k
    return np.array(HEAT[-1][1])
def things(rng):
    """the katana, a man lying next to it, and some bits"""
    out={}
    def lay(a,x,y):
        for j,i in zip(*np.nonzero(a[...,3])): out[(x+i,y+j)]=a[j,i,:3].astype(float)
    man=Q.build(shirt='tank',shoe='combat',gun=False,hair=0,hc='green',top='zipped',suit='orange',skin='tan'); m=turned(man,90); ys=np.nonzero(m[...,3].any(1))[0]; xs=np.nonzero(m[...,3].any(0))[0]; m=m[ys[0]:ys[-1]+1,xs[0]:xs[-1]+1]; lay(m,CX+3,FL-m.shape[0])
    k=M.katana()[0].a; lay(k,CX-22,FL-k.shape[0])
    for _ in range(26): out[(int(CX+rng.integers(-45,8)),FL-1)]=np.array(((140,28,30),(170,40,40),(206,190,160))[rng.integers(3)],float)
    return out
class Melt:
    def __init__(s): s.r=np.random.default_rng(4); s.px=things(s.r); s.fall=[]; s.slag={}; s.h=np.zeros(960,int); s.sparks=[]; s.scorch=np.zeros((14,960))
    def step(s,t):
        dt=1/FPS
        if WARN<=t<WARN+HOT:
            k=(t-WARN)/HOT
            for x in range(CX-R-7,CX+R+8):
                e=np.clip(1.25-abs(x-CX)/R,0,1); s.scorch[:,x]=np.maximum(s.scorch[:,x],[e*k*(1-j/ (4+7*e)) if j<4+7*e else 0 for j in range(14)])
            for p in [p for p in s.px if abs(p[0]-CX)<=R+s.r.integers(-1,2)]:
                if s.r.random()<.05+k*.3: s.fall.append([p[0],float(p[1]),0.]); del s.px[p]
            for _ in range(3): s.sparks.append([CX+s.r.uniform(-R,R),FL-2.,s.r.uniform(-60,60),s.r.uniform(-150,-50),1.])
        for f in s.fall: f[2]+=300*dt; f[1]+=f[2]*dt
        for f in [f for f in s.fall if f[1]>=FL-1-s.h[f[0]]]:
            s.fall.remove(f); x=f[0]
            for _ in range(30):     # runs off to where it's lower
                a,b=s.h[x-1],s.h[x+1]
                if min(a,b)<s.h[x]: x+=-1 if a<b or (a==b and s.r.random()<.5) else 1
                else: break
            s.slag[(x,FL-1-s.h[x])]=1.; s.h[x]+=1
        for q in s.slag: s.slag[q]=max(0,s.slag[q]-dt*(.34+.12*((q[0]*7+q[1]*13)%5)/5))
        for q in s.sparks: q[3]+=260*dt; q[0]+=q[2]*dt; q[1]+=q[3]*dt; q[4]-=dt*1.7
        s.sparks=[q for q in s.sparks if q[4]>0 and q[1]<FL]
    def draw(s,t,style):
        im=BASE.copy(); X,Y=np.meshgrid(np.arange(960),np.arange(540)); H=WARN+HOT; on=1. if WARN<=t<H else max(0,1-(t-H)*7) if t>=H else 0.
        for j in range(14): im[FL+j,:]*=(1-.86*s.scorch[j])[:,None]
        for (x,y),c in s.px.items(): im[y,x]=c
        for f in s.fall: im[int(min(f[1],FL-1)),f[0]]=hot(1.)
        for (x,y),v in s.slag.items(): im[y,x]=hot(v)*(1 if v>.02 else .8+.4*((x*5+y*3)%4)/4)
        warm=max(s.slag.values(),default=0)*.35+on*.95; d=np.hypot((X-CX)/70,(Y-FL)/52); g=np.clip(1-d,0,1)**2*warm; im=im*(1+g[...,None]*1.6)+ORANGE*(g*.35)[...,None]
        def add(mask,c,k): im[mask]=im[mask]*(1-k)+c*k
        floor=Y<FL; top=FL-104
        if t<WARN:      # stay away
            n=t*(3+7*t/WARN); blink=.45+.55*(n%1<.55); w=int(R*(1.7-.7*min(1,t/WARN*1.4)))
            for x in (CX-w,CX+w): add((X==x)&floor&(Y>top+20)&((Y+int(t*90))%6<3),RED,.75*blink)
            add((abs(X-CX)<=w)&(Y>=FL-1)&(Y<=FL),RED,.9*blink); add((X==CX)&floor&(Y>top),ORANGE,.5*t/WARN)
        if on>0:
            fl=.9+.1*np.sin(t*90); fade=np.clip((Y-top)/38,0,1)
            if style==0: a=abs(X-CX); add_=np.clip((R+4-a)/5,0,1)*fade*floor*on; core=np.clip((R-3-a)/4,0,1)*fade*floor*on*fl
            elif style==1:
                x=CX+np.sin((t-WARN)*17)*R*.95; a=abs(X-x); add_=np.clip((7-a)/6,0,1)*.7*fade*floor*on; core=np.clip((2.2-a)/1.2,0,1)*fade*floor*on
            else: w=2+(R+1)*np.clip((Y-top-6)/98,0,1); a=abs(X-CX); add_=np.clip((w+4-a)/5,0,1)*(Y>top+6)*floor*on; core=np.clip((w-2-a)/4,0,1)*(Y>top+6)*floor*on*fl; e=np.hypot((X-CX)/9,(Y-top-5)/3.2); add_=np.maximum(add_,(e<1.35)*on); core=np.maximum(core,(e<1)*on)
            im=im*(1-add_[...,None]*.8)+ORANGE*(add_*.8)[...,None]; im=im*(1-core[...,None])+WHITE*core[...,None]
        for x,y,_,_,l in s.sparks: 0<=int(x)<960 and im.__setitem__((int(y),int(x)),hot(min(1,l+.2)))
        return Image.fromarray(np.clip(im,0,255).astype(np.uint8)).crop(BOX)
if __name__=='__main__':
    NAMES=('A  Pillar','B  Needle, sweeping','C  Spotlight'); SHOW=((.45,'Warning'),(.85,'Hits'),(1.3,'Melts'),(1.8,'Drips'),(3.35,'Slag and scorch marks')); W,H=BOX[2]-BOX[0],BOX[3]-BOX[1]; Z=3
    sheet=Image.new('RGB',(5*(W*Z+12)+12,3*(H*Z+44)+40),(24,25,31)); d=ImageDraw.Draw(sheet); runs=[]
    for r in range(3):
        m=Melt(); fr=[]; want=[round(a*FPS) for a,_ in SHOW]
        for n in range(int(END*FPS)):
            m.step(n/FPS); p=m.draw(n/FPS,r); fr.append(p)
            if n in want: c=want.index(n); x,y=12+c*(W*Z+12),68+r*(H*Z+44); sheet.paste(p.resize((W*Z,H*Z),0),(x,y))
        runs.append(fr); d.text((12,40+r*(H*Z+44)),NAMES[r],font=F(20,True),fill=(255,190,110))
    for c,(_,n) in enumerate(SHOW): d.text((12+c*(W*Z+12),8),n,font=F(20,True),fill=(240,236,225))
    sheet.save('beams.png'); G=3; out=[]
    for n in range(len(runs[0])):
        o=Image.new('RGB',(3*(W*G+8)+8,H*G+40),(24,25,31)); dd=ImageDraw.Draw(o)
        for r in range(3): o.paste(runs[r][n].resize((W*G,H*G),0),(8+r*(W*G+8),32)); dd.text((10+r*(W*G+8),6),NAMES[r],font=F(18,True),fill=(255,190,110))
        out.append(o)
    out[0].save('beams.gif',save_all=True,append_images=out[1:],duration=40,loop=0)
