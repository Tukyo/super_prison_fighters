import numpy as np
from PIL import Image, ImageDraw, ImageFont
R=lambda *a:[tuple(int(x[i:i+2],16) for i in(0,2,4)) for x in a]
CON=R('1a2029','262e3a','343e4c','445060','566375'); FRONT=R('1f2531','2e3645','3f495a','515d70','677488'); RUST=R('3a1e14','6a3520','8f4a28','b5673a','d08a52')
IRON=R('0f1218','1d222b','313845','4c5564','747f90'); SOLID=R('29262b','454047','635c62','857c7e','b3a899'); STEEL=R('1b1d24','333742','525866','7c8494','b4bcc8')
WARM=R('5a3a14','a8701e','e0a83a','ffe08a','fff6cf'); CLOTH=R('3a3a34','5c5a4e','7e7a68','a09a84','c4bca2'); SKY=R('0b1020','16203a','2c3c5e','55688c','9fb0c8'); WHITE=R('4a4f55','71777d','989ea3','bcc1c4','dfe2e2')
class Piece:
    def __init__(s,w,h,seed=0): s.w,s.h=w,h; s.a=np.zeros((h,w,4),np.uint8); s.r=np.random.default_rng(seed)
    def rect(s,x,y,w,h,c): x0,y0=max(x,0),max(y,0); s.a[y0:max(y+h,0),x0:max(x+w,0)]=(*c,255); return s
    def cut(s,x,y,w,h): s.a[max(y,0):y+h,max(x,0):x+w]=0; return s
    def px(s,x,y,c):
        if 0<=x<s.w and 0<=y<s.h: s.a[y,x]=(*c,255)
    def line(s,x0,y0,x1,y1,c,t=1):
        n=max(abs(x1-x0),abs(y1-y0),1)
        for i in range(n+1):
            x,y=round(x0+(x1-x0)*i/n),round(y0+(y1-y0)*i/n)
            for k in range(t): s.px(x+(k if abs(y1-y0)>=abs(x1-x0) else 0),y+(0 if abs(y1-y0)>=abs(x1-x0) else k),c)
        return s
    def speck(s,x,y,w,h,c,share):
        m=s.r.random((h,w))<share; reg=s.a[y:y+h,x:x+w]; m=m[:reg.shape[0],:reg.shape[1]]&(reg[...,3]>0); reg[m]=(*c,255); return s
    def drip(s,x,y,l,c):
        for i in range(l):
            if s.r.random()<.86: s.px(x,y+i,c)
        return s
    def blot(s,x,y,w,h,c,n,size=5):     # soft patches instead of noise
        yy,xx=np.mgrid[0:s.h,0:s.w]
        for _ in range(n):
            a,b=s.r.integers(x,x+w),s.r.integers(y,y+h); rx,ry=s.r.uniform(size*.6,size*2.2),s.r.uniform(size*.3,size); m=((xx-a)/rx)**2+((yy-b)/ry)**2+s.r.random((s.h,s.w))*.5<1; m&=(s.a[...,3]>0)&(xx>=x)&(xx<x+w)&(yy>=y)&(yy<y+h); s.a[m]=(*c,255)
        return s
    def crack(s,x,y,l,c):
        for i in range(l): s.px(x,y,c); x+=int(s.r.integers(-1,2)); y+=int(s.r.integers(0,2)) or (1 if s.r.random()<.4 else 0)
        return s
    def frame(s,x,y,w,h,c): return s.rect(x,y,w,1,c).rect(x,y+h-1,w,1,c).rect(x,y,1,h,c).rect(x+w-1,y,1,h,c)
# =============== background, from the back to the front of a cell. A cell is 72 wide
CW,CH=72,84
def cell_wall(seed=0,h=CH):       # calm and dark, it is the farthest thing you see
    p=Piece(CW,h,seed); c=CON; p.rect(0,0,CW,h,c[1])
    for y in range(0,h,14):
        p.rect(0,y,CW,1,R('20273a' if False else '1f2632')[0])
        for x in range((y//14%2)*14,CW,28): p.rect(x,y,1,14,R('1f2632')[0])
    p.blot(0,0,CW,h,R('222936')[0],3,6); p.rect(0,h-10,CW,10,c[0]); return p
def window(broken=False):
    p=Piece(22,18); c=CON; p.rect(0,0,22,18,c[4]).rect(1,1,20,16,c[2]).rect(2,2,18,14,SKY[3]).rect(2,9,18,7,SKY[2]); p.rect(15,4,3,3,(214,220,214)); [p.rect(x,2,1,14,c[0]) for x in(6,11,16) if not(broken and x==11)]; return p
def graffiti(kind=0):
    p=Piece(22,14); c=[(150,60,70),(90,140,80),(190,170,90)][kind%3]
    if kind%3==0:
        for i in range(5): p.line(1+i*4,2,1+i*4,11,c)
        p.line(0,10,18,3,c)
    if kind%3==1: p.frame(3,1,12,8,c); p.rect(5,3,3,3,c).rect(10,3,3,3,c).rect(6,9,1,3,c).rect(8,9,1,3,c).rect(10,9,1,3,c).rect(12,9,1,3,c)
    if kind%3==2: p.line(4,1,4,12,c); p.line(4,1,10,7,c); p.line(16,1,10,7,c); p.line(16,1,16,12,c)
    return p
def bunk(seed=0,broken=False):
    p=Piece(30,50,seed); s=IRON; p.rect(1,2,2,48,s[3]).rect(27,2,2,48,s[3]).rect(1,2,28,1,s[4])
    for y,b in((15,broken),(36,False)):
        if b: p.line(2,y,27,y+13,s[3],2); p.line(2,y-3,27,y+10,CLOTH[2],3)
        else: p.rect(2,y,26,2,s[3]).rect(3,y-5,24,5,CLOTH[2]).rect(3,y-5,24,1,CLOTH[3]).rect(4,y-7,7,3,CLOTH[4]).rect(14,y-4,8,1,CLOTH[1]); p.rect(20,y-1,5,4,CLOTH[1])
    return p
def toilet(): p=Piece(13,18); w=WHITE; p.rect(0,0,5,10,w[2]).rect(0,0,5,1,w[3]).rect(3,8,10,3,w[3]).rect(4,11,8,3,w[2]).rect(5,14,5,4,w[1]); p.drip(8,11,5,RUST[2]); return p
def sink(): p=Piece(13,24); w=WHITE; p.rect(0,8,13,2,w[3]).rect(1,10,11,4,w[2]).rect(5,14,2,10,w[0]).rect(5,3,2,5,IRON[4]).rect(7,3,3,1,IRON[4]); p.drip(3,10,8,RUST[1]); return p
def shelf(): p=Piece(18,12); p.rect(0,8,18,2,RUST[1]).rect(2,3,3,5,CLOTH[3]).rect(6,2,2,6,(140,60,60)).rect(8,3,2,5,(70,100,120)).rect(12,5,4,3,WHITE[2]); return p
def bars(open_=False,h=CH,bent=False,seed=0):    # few and thin, so you see who is behind them
    p=Piece(CW,h,seed); s=IRON; p.rect(0,0,CW,3,s[2]).rect(0,h-3,CW,3,s[2]); d0,d1=40,64
    for x in(8,16,24,32,48,56):
        if open_ and x>d0: continue
        if bent and x in(16,24): k=-3 if x==16 else 3; p.line(x,3,x+k,h//2,s[3],1); p.line(x+k,h//2,x,h-3,s[3],1); continue
        p.rect(x,3,1,h-6,s[3])
    p.rect(d0,0,2,h,s[3]).rect(d1,0,2,h,s[3]); w=d0 if open_ else CW; p.rect(0,h//2,w,1,s[2])
    if open_: [p.rect(x,4,1,h-8,s[3]) for x in(d1+2,d1+4,d1+6)]
    else: p.rect(d0+2,h//2-4,5,7,s[2]); p.px(d0+4,h//2,WARM[2])
    return p
def divider(h=CH,seed=0,number=None):     # the wall between two cells, closest to you
    p=Piece(12,h,seed); c=FRONT; p.rect(0,0,12,h,c[2]).rect(0,0,1,h,c[3]).rect(11,0,1,h,c[0]).blot(1,0,10,h,c[1],3,3).rect(0,h-10,12,10,c[1]); 
    p.rect(9,0,2,h,c[1])
    if seed%5==0: p.crack(4,14,16,c[0])
    if seed%4==1: p.drip(7,0,22,RUST[1])
    return p
DIG={'0':'757','1':'262','2':'','A':''}
FONT={'0':['111','101','101','101','111'],'1':['010','110','010','010','111'],'2':['111','001','111','100','111'],'3':['111','001','011','001','111'],'4':['101','101','111','001','001'],'5':['111','100','111','001','111'],'6':['111','100','111','101','111'],'7':['111','001','010','010','010'],'8':['111','101','111','101','111'],'9':['111','101','111','001','111'],'C':['111','100','100','100','111'],'B':['110','101','110','101','110'],'L':['100','100','100','100','111'],'O':['111','101','101','101','111'],'K':['101','110','100','110','101'],'-':['000','000','111','000','000'],' ':['000']*5,'N':['111','101','101','101','101'],'U':['101','101','101','101','111'],'T':['111','010','010','010','010'],'F':['111','100','110','100','100'],'E':['111','100','110','100','111'],'D':['110','101','101','101','110'],'A':['111','101','111','101','101'],'H':['101','101','111','101','101'],'S':['111','100','111','001','111'],'G':['111','100','101','101','111'],'I':['111','010','010','010','111'],'R':['111','101','110','101','101']}
def text(p,x,y,t,c,z=1):
    for ch in t:
        for j,row in enumerate(FONT[ch]):
            for i,b in enumerate(row):
                if b=='1': p.rect(x+i*z,y+j*z,z,z,c)
        x+=4*z
    return p
def beam(w=CW,h=16,seed=0,label=None):    # the band above a row of cells
    p=Piece(w,h,seed); c=FRONT; p.rect(0,0,w,h,c[2]).rect(0,0,w,1,c[3]).rect(0,h-2,w,2,c[0]).blot(0,1,w,h-3,R('3a4353')[0],3,4)
    if label: p.rect(w//2-9,3,18,9,c[1]); text(p,w//2-7+(0 if len(label)>3 else 2),5,label,CLOTH[4])
    if seed%3==0: p.drip(9,h-6,6,RUST[1])
    return p
def catwalk(w=CW): p=Piece(w,7); s=IRON; p.rect(0,0,w,2,s[4]).rect(0,2,w,3,s[2]); [p.rect(x,2,1,3,s[1]) for x in range(0,w,4)]; p.rect(0,5,w,2,s[1]); return p
def railing(w=CW,h=26):
    p=Piece(w,h); s=IRON; p.rect(0,0,w,2,s[4]).rect(0,12,w,1,s[3]); [p.rect(x,0,2,h,s[3]) for x in range(0,w,24)]; return p
def stairs(h=99,steps=11,flip=False):
    w=steps*9+10; p=Piece(w,h+26); s=IRON
    p.line(1,25+h,w-9,28,s[1],7); p.line(1,25+h,w-9,28,s[3],1)
    for i in range(steps):
        x,y=i*9,26+h-round((i+1)*h/steps); p.rect(x,y,13,2,s[4]).rect(x,y+2,13,1,s[1])
    p.line(1,h-1,w-9,2,s[4],2)
    for i in range(0,steps,2): x=5+i*9; y=h-1-round((x-1)*(h-3)/(w-10)); p.rect(x,y,2,27,s[3])
    if flip: p.a=p.a[:,::-1].copy()
    return p
def bedsheet(seed=0,word=0):      # hung over a railing
    p=Piece(34,34,seed); c=CLOTH; p.rect(0,0,34,30,c[3]).rect(0,0,34,2,c[4]); [p.rect(x,2,2,28,c[2]) for x in(6,15,27)]; [p.cut(x,30-(x*7+seed)%6,3,8) for x in range(0,34,3)]; r=(140,34,40)
    if word==0: p.line(8,8,24,22,r,2); p.line(24,8,8,22,r,2)
    if word==1: text(p,5,9,'DIE',r,2)
    if word==2: p.rect(9,7,15,11,r).rect(12,18,9,4,r).rect(11,11,4,4,c[3]).rect(18,11,4,4,c[3])
    return p
def paper(l=40,seed=0):           # toilet paper thrown from above
    p=Piece(12,l,seed); x=5
    for y in range(l): x=5+int(round(3*np.sin(y*.16+seed))); p.rect(x,y,3,1,WHITE[3] if y%9 else WHITE[1])
    return p
def trash(seed=0): p=Piece(24,11,seed); yy,xx=np.mgrid[0:11,0:24]; m=((xx-9)/9)**2+((yy-8)/7.5)**2<1; p.a[m]=(*IRON[1],255); p.line(5,5,9,3,IRON[3]); p.rect(8,0,3,3,IRON[2]).rect(18,8,5,3,WHITE[2]).rect(19,7,2,1,(150,50,50)).rect(1,9,3,2,CLOTH[2]); return p
def spray(word,z=3,c=(150,44,52),seed=0):  # painted straight on a wall
    p=Piece(len(word)*4*z+4,5*z+16,seed); text(p,2,2,word,c,z); [p.drip(int(x),5*z-1,int(p.r.integers(3,14)),c) for x in p.r.integers(2,p.w-3,len(word)*2)]; m=p.r.random((p.h,p.w))<.1; p.a[m]=0; return p
def lamp(): p=Piece(22,12); p.rect(10,0,2,4,IRON[2]).rect(4,4,14,3,IRON[3]).rect(2,7,18,2,IRON[2]).rect(5,9,12,2,WARM[3]).rect(7,9,8,1,WARM[4]); return p
def pipes(w=CW,seed=0): p=Piece(w,11,seed); [p.rect(0,y,w,t,RUST[1] if k else IRON[2]).rect(0,y,w,1,RUST[2] if k else IRON[3]) for y,t,k in((0,4,1),(6,3,0))]; p.rect(20,0,4,10,IRON[1]).rect(54,0,4,10,IRON[1]).drip(38,4,7,RUST[0]); return p
def fan(): 
    p=Piece(34,34); yy,xx=np.mgrid[0:34,0:34]; d=np.hypot(xx-16.5,yy-16.5); a=np.arctan2(yy-16.5,xx-16.5); p.a[d<17]=(*IRON[3],255); p.a[d<15]=(*SKY[1],255); p.a[(d<14)&(np.sin(a*4+.5)>.1)]=(*IRON[1],255); p.a[d<3]=(*IRON[4],255); return p
def sign(t,z=2,c=None): p=Piece(len(t)*4*z+8,5*z+8); p.rect(0,0,p.w,p.h,FRONT[1]).frame(0,0,p.w,p.h,FRONT[3]); text(p,5,4,t,c or CLOTH[4],z); p.speck(0,0,p.w,p.h,FRONT[1],.12); return p
def banner(): p=Piece(26,40,5); p.rect(0,0,26,36,CLOTH[2]).speck(0,0,26,36,CLOTH[1],.1); text(p,3,6,'FUCK' if 'F' in FONT else '',(150,40,45)) if False else None; c=(150,40,45); p.rect(6,8,14,10,c).rect(8,18,10,4,c).rect(8,11,4,4,CLOTH[2]).rect(14,11,4,4,CLOTH[2]).rect(10,20,1,2,CLOTH[2]).rect(13,20,1,2,CLOTH[2]).line(3,26,22,33,c,2); p.line(22,26,3,33,c,2); [p.cut(x,34-(x%5),2,6) for x in range(0,26,3)]; return p
# =============== solid: brighter and warmer, with a light edge you can stand on
def slab(w,h,seed=0,top=True,sides=True):
    p=Piece(w,h,seed); c=SOLID; area=max(1,w*h//1500); p.rect(0,0,w,h,c[1]).blot(0,0,w,h,R('4c464e')[0],area,6).blot(0,0,w,h,R('3d383f')[0],area,5)
    for y in range(0,h,18):
        p.rect(0,y,w,1,c[0])
        for x in range((y//18%2)*18,w,36): p.rect(x,y,1,18,c[0]); p.rect(x+1,y+1,1,17,R('524b54')[0])
    for _ in range(area//2+1): x,y=int(p.r.integers(2,max(3,w-9))),int(p.r.integers(0,max(1,h//18)))*18; p.rect(x,y+2,int(p.r.integers(4,9)),int(p.r.integers(3,8)),RUST[0] if p.r.random()<.3 else c[0])
    if top: p.rect(0,0,w,1,c[4]).rect(0,1,w,2,c[3]).rect(0,3,w,1,c[0]); [p.cut(int(x),0,int(p.r.integers(1,3)),1) for x in p.r.integers(2,max(3,w-3),w//40)]; [p.drip(int(x),3,int(p.r.integers(4,12)),c[0]) for x in p.r.integers(1,w-1,w//22)]
    if sides: p.rect(0,0,1,h,c[3]).rect(w-1,0,1,h,c[3])
    p.rect(0,h-1,w,1,c[2])
    for _ in range(max(1,w//90)): p.crack(int(p.r.integers(4,max(5,w-8))),4,int(p.r.integers(8,16)),c[0])
    return p
def platform(w,seed=0):   # a walkway you can stand on
    p=Piece(w,18,seed); s=STEEL; p.rect(0,0,w,1,s[4]).rect(0,1,w,3,s[3]).rect(0,4,w,9,s[1]).rect(0,13,w,2,s[2]).rect(0,15,w,3,s[0])
    for x in range(0,w,6): p.line(x,4,x+5,12,s[2]); 
    for x in range(0,w,36): p.rect(x,1,2,16,s[2]).px(x,2,s[4])
    for x in range(0,w,8): p.rect(x,1,4,2,WARM[1]) if (x<24 or x>w-28) else None
    p.speck(0,1,w,16,RUST[1],.08); p.rect(0,0,1,18,s[3]).rect(w-1,0,1,18,s[3]); return p
def pillar(w,h,seed=0):
    p=slab(w,h,seed); c=SOLID; 
    for y in range(24,h,48): p.rect(0,y,w,3,STEEL[2]).rect(0,y,w,1,STEEL[4]); p.px(3,y+1,STEEL[0]); p.px(w-4,y+1,STEEL[0])
    p.rect(0,h-8,w,1,c[0]); [p.rect(x,h-8,4,7,WARM[1]) for x in range(1,w,8)]; return p
# =============== foreground: nearly black, thin, below the knees
FG=R('050608','090b0f','0e1117','151922','222836')
def front_rail(w): p=Piece(w,13); p.rect(0,3,w,2,FG[3]).rect(0,3,w,1,FG[4]); [p.rect(x,0,2,13,FG[2]) for x in range(0,w,36)]; p.rect(w-2,0,2,13,FG[2]); return p
def chain(l): 
    p=Piece(5,l); 
    for y in range(0,l,5): p.frame(1,y,3,4,FG[4]) if y%10 else p.rect(2,y,1,5,FG[3])
    return p
def hook(l): p=chain(l); q=Piece(9,l+9); q.a[:l,2:7]=p.a; q.rect(4,l,2,3,FG[4]).line(6,l+3,6,l+6,FG[4],2); q.rect(2,l+7,5,2,FG[4]).rect(1,l+4,2,3,FG[4]); return q
def cable(w,sag): p=Piece(w,sag+4); [p.px(x,int(sag*(1-((x-w/2)/(w/2))**2)),FG[3]) or p.px(x,int(sag*(1-((x-w/2)/(w/2))**2))+1,FG[2]) for x in range(w)]; return p
def mesh(w,h): p=Piece(w,h); [p.px(x,y,FG[4]) for y in range(h) for x in range(w) if (x+y)%8==0 or (x-y)%8==0]; p.frame(0,0,w,h,FG[4]); return p
