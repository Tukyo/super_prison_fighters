from prison import *
from inmates import inmate,sleeper
import parts2 as Z
from multiprocessing import Pool
FIGHT=[dict(skin='pale',face=0,hair=0,hc='green',top='down',shirt='tank',fl='ripped',shoe='combat',hand='fingerless',ad=0,at=0),dict(skin='tan',face=3,hair=1,hc='pink',top='ripped',suit='blue',shirt='striped',sc='white',fl='cutoff',shoe='combat'),dict(skin='brown',face=3,hair=8,hc='red',top='open',suit='purple',shirt='tank',shoe='sneakers'),dict(skin='olive',face=1,hair=2,hc='bleach',top='zipped',suit='green',af=0,shoe='boots')]
WALK=((156,396,180),(624,396,180),(372,297,216),(336,153,288)); PIL=((138,108),(786,108)); ROWS=((504,396),(396,297),(297,153),(153,36)); POSE=['grip','bed','cross','empty','toilet','grip','cheer','sleep','bed','away','grip','cross','cheer']
FR=16
def solid():
    m=np.zeros((540,960),bool); m[504:]=m[:36]=True; m[:,:36]=m[:,924:]=True
    for x,y,w in WALK: m[y:y+18,x:x+w]=True
    for x,y in PIL: m[y:y+180,x:x+36]=True
    return m
# --- real light: from each lamp in every direction until something solid is in the way, from a few spots along the lamp for soft edges
LAMPS=[(84,46,330,1),(250,46,360,1),(480,46,300,1),(710,46,360,1),(876,46,330,1),(400,174,210,0),(560,174,210,0),(480,318,230,0),(246,417,170,0),(714,417,170,0),(74,310,170,0),(886,310,170,0)]
def lightmap(l):
    lx,ly,R,_=l; S=solid(); yy,xx=np.mgrid[0:540,0:960]; out=np.zeros((540,960),np.float32); N=3000; ang=(np.arange(N)+.5)/N*2*np.pi
    for ox in(-6,-3,0,3,6):
        x0,y0=lx+ox,ly+4; stop=np.full(N,float(R)); live=np.ones(N,bool)
        for r in np.arange(1,R,1.0):
            px=(x0+np.cos(ang)*r).astype(int).clip(0,959); py=(y0+np.sin(ang)*r).astype(int).clip(0,539); hit=live&S[py,px]&(r>4); stop[hit]=r; live&=~hit
        dx,dy=xx-x0,yy-y0; d=np.hypot(dx,dy); i=((np.arctan2(dy,dx)%(2*np.pi))/(2*np.pi)*N).astype(int).clip(0,N-1); past=d-stop[i]
        lit=np.clip(1-np.where(S,past/15,past/1.5),0,1); down=np.clip((dy/np.maximum(d,1)-.12)/.35,0,1); out+=lit*down*np.clip(1-d/R,0,1)**1.5
    return out/5
def fan2(a):
    p=Piece(36,36); yy,xx=np.mgrid[0:36,0:36]-17.5; d=np.hypot(xx,yy); t=np.arctan2(yy,xx)-a; p.a[d<18]=(*IRON[3],255); p.a[d<16]=(*R('07090e')[0],255); s=(t+d*.05)%(2*np.pi/4); b=(d<15)&(d>2)&(s<.72); p.a[b]=(*STEEL[2],255); p.a[b&(s<.2)]=(*STEEL[4],255); p.a[b&(s>.56)]=(*STEEL[1],255); p.a[d<4]=(*STEEL[3],255); p.a[d<2]=(*STEEL[1],255)
    p.rect(17,2,1,11,IRON[2]).rect(17,23,1,11,IRON[2]).rect(2,17,11,1,IRON[2]).rect(23,17,11,1,IRON[2]); return p
def sky():       # one sky behind the whole building, so every window shows its own bit of it
    s=np.zeros((540,960,3)); yy,xx=np.mgrid[0:540,0:960]; s[:]=np.array([20,28,54])+(yy/540)[...,None]*np.array([34,34,38]); r=np.random.default_rng(4)
    for _ in range(420): s[r.integers(540),r.integers(960)]=(170,180,200)
    c=np.sin(xx*.021+yy*.06)+np.sin(xx*.047-yy*.03+2); s[c>1.05]=s[c>1.05]*.8+np.array([22,24,30]); d=np.hypot(xx-746,yy-88); s[d<34]+=np.array([16,18,20]); s[d<6]=(226,230,218); s[(np.hypot(xx-743,yy-86)<2)]=(196,200,190); return s
SKYI=sky()
def windowf(): p=window(); p.cut(2,2,18,14); [p.rect(x,2,1,14,CON[0]) for x in(6,11,16)]; return p
def bunk2(seed,broken):
    p=Piece(44,50,seed); s=IRON; p.rect(1,2,2,48,s[3]).rect(41,2,2,48,s[3]).rect(1,2,42,1,s[4])
    for y,b in((17,broken),(37,False)):
        if b: p.line(2,y-3,41,y+14,CLOTH[2],4); p.line(2,y,41,y+17,s[3],2)
        else: p.rect(2,y,40,2,s[3]).rect(3,y-5,38,5,CLOTH[2]).rect(3,y-5,38,1,CLOTH[3]).rect(4,y-7,8,3,CLOTH[4]).rect(20,y-3,12,1,CLOTH[1])
    return p
def job(a):
    k,v=a
    if k=='light': return lightmap(v)
    if k=='fight': return Z.build(**v)
    if k=='man': return inmate(*v)
    if k=='sleep': return sleeper(v)
def flick(i,t): 
    if i==5: return [1,1,.25,1,.8,.2,1,1,1,1,1,.9,1,1,1,1][t%16]
    if i==10: return [1,.9,1,1,1,1,1,1,.4,1,.3,.9,1,1,1,1][t%16]
    return 1+.02*np.sin(t*2.1+i)
class Scene:
    def __init__(s): s.im=np.zeros((540,960,3),float); s.g=np.zeros((540,960),float); s.am=np.zeros((540,960),float); s.cold=np.zeros((540,960),float)
    def put(s,a,x,y,tint=1.,gain=1.,amb=1.,flip=False):   # gain is how much lamp light gets there, amb how much of everything else
        a=a.a if isinstance(a,Piece) else a; a=a[:,::-1] if flip else a; h,w=a.shape[:2]; x,y=int(round(x)),int(round(y)); x0,y0,x1,y1=max(x,0),max(y,0),min(x+w,960),min(y+h,540)
        if x0>=x1 or y0>=y1: return
        q=a[y0-y:y1-y,x0-x:x1-x]; m=q[...,3]>0; s.im[y0:y1,x0:x1][m]=q[...,:3][m]*tint; s.g[y0:y1,x0:x1][m]=gain; s.am[y0:y1,x0:x1][m]=amb
def frame(t,A,fight,maps):
    c=Scene(); put=c.put; ph=t/FR*2*np.pi; far=(.8,.3,.62); fur=(.8,.32,.62); man=(.86,.42,.74); bar=(.85,.6,.8); wall=(.95,.74,.95)
    for r,(floor,top) in enumerate(ROWS):
        h=78 if r==1 else CH
        for q in range(13):
            x=24+q*72-36; s=r*20+q; cy=floor-h; pose=POSE[(q*5+r*3)%13]; left=s%2==0; bx=x+(8 if left else 20); tx=x+(50 if left else 10)
            put(cell_wall(s,h),x,cy,*far)
            if s%4!=3:
                wx,wy=x+27,cy+9; put(windowf(),wx,wy,1,.4,.8); x0,x1=max(wx+2,0),min(wx+20,960)
                hole=np.zeros((14,x1-x0),bool); hole[:]=True; hole[:,[k-wx-(x0-wx) for k in(wx+6,wx+11,wx+16) if x0<=k<x1]]=False; c.im[wy+2:wy+16,x0:x1][hole]=SKYI[wy+2:wy+16,x0:x1][hole]; c.g[wy+2:wy+16,x0:x1][hole]=0; c.am[wy+2:wy+16,x0:x1][hole]=1.9
                for k in range(52): c.cold[min(wy+16+k,539),max(wx+2-k//5,0):min(wx+20+k//5,960)]+=.3*(1-k/52)
            if (s*5)%11<3: put(graffiti((s*5)%11),x+(46 if left else 8),cy+36,*far)
            put(bunk2(s,s%7==3),bx,floor-50,*fur,flip=not left)
            if pose=='toilet' or s%3==1: put(toilet(),tx,floor-18,*fur,flip=left)
            elif s%3==2: put(sink(),tx,floor-24,*fur)
            hand=None; k=s+7
            if pose=='sleep': put(A['sleep',k],bx+22-17,(floor-19 if s%7==3 else floor-39)+1-59,*man)
            elif pose!='empty':
                px=dict(bed=bx+22,toilet=tx+6,away=tx+6,grip=x+28,cheer=x+26+(s%3)*4,cross=x+(46 if left else 26))[pose]; body,hand=A[pose,k,t%8 if pose=='cheer' else 0]; put(body,px-17,floor-59,*man)
            put(bars(open_=s%9==4 and pose!='grip',bent=s%8==5,seed=s,h=h),x,cy,*bar)
            if pose=='grip': put(hand,px-17,floor-59,.9,.6,.85)
            put(divider(h,s),x-6,cy,*wall); put(beam(CW,16,s,'%d%02d'%(r+1,q)),x,cy-16,*wall)
        gap=floor-h-16-top
        if gap>0: [put(beam(CW,gap+1,q+r,None),-12+q*72,top,.9,.72,.9) for q in range(14)]
        if r==2:
            put(sign('BLOCK C',3),431,top+24,*wall); put(banner(),560,top+26,.72,.6,.85); put(pipes(),44,top+20,*wall); put(pipes(),844,top+20,*wall); put(spray('HELL',4,(70,120,80)),268,top+12,.72,.6,.8); put(spray('RUN',4),644,top+12,.72,.6,.8)
            for x,d in((226,1),(700,-1)): put(fan2(d*ph/4),x,top+5,1,.95,1)
        if r<3: [put(catwalk(),-12+q*72,top,1.05,.85,1) for q in range(14)]; [put(railing(),-12+q*72,top-26,.9,.7,.9) for q in range(14)]
    for a in((stairs(108,12),188,370),(stairs(99,11,True),668,271),(stairs(144,14),186,127)): put(*a,1.05,.8,1)
    bg=c.im.copy(),c.g.copy(),c.am.copy()
    put(slab(960,36,1),0,504,1,1.3,2.0); put(slab(960,36,2,top=False),0,0,1,1.3,1.7)
    for x,w in((0,36),(924,36)): put(slab(w,468,3+x,top=False,sides=False),x,36,1,1.3,1.8)
    c.im[504]=SOLID[4]
    for x,y in PIL: put(pillar(36,180,x),x,y,1,1.2,2.0)
    for x,y,w in WALK: put(platform(w,x),x,y,1.1,1.2,1.9)
    for i,(x,y,_,big) in enumerate(LAMPS): put(lamp(),x-11,y-8,1,0,2.4*(.35+.65*flick(i,t)))
    put(trash(),52,493); put(trash(1),880,493,flip=True)
    for a,x,fl,fp in((0,250,396,False),(1,470,297,True),(2,560,153,True),(3,700,504,True),(2,330,504,False)): put(fight[a],x-(25 if fp else 17),fl-59,1,.85,2.0,flip=fp)
    # light on everything
    light=np.zeros((540,960,3),np.float32)
    for i,m in enumerate(maps): light+=m[...,None]*flick(i,t)*np.array([2.15,1.62,.95] if LAMPS[i][3] else [2.0,1.35,.68])
    c.cold[36:504]*=(c.g[36:504]<.7); amb=np.array([.36,.43,.6]); yy,xx=np.mgrid[0:540,0:960]; step=lambda v:np.floor(v*14+((xx+yy)%2)[...,None]*.5)/14
    out=c.im*(amb*c.am[...,None]+step(light)*c.g[...,None]+step(c.cold[...,None]*np.array([.55,.75,1.25])))
    # in front of everything
    f=Scene(); f.put
    for x,y,w in WALK: f.put(front_rail(w),x,y-11)
    for (x,w,sg,p) in((-20,330,26,0),(690,300,34,2)):
        for k in range(w):
            u=(k-w/2)/(w/2); sag=(sg+2.2*np.sin(ph+p))*(1-u*u); X=x+k+int(round(1.6*np.sin(ph+p)*(1-u*u)))
            if 0<=X<960: Y=int(36+sag); f.im[Y:Y+2,X]=FG[3]; f.g[Y:Y+2,X]=1
    for x,l,p,hk in((66,70,0,1),(892,110,1.4,0),(882,60,2.1,0)):
        a=(hook(l) if hk else chain(l)).a
        for row in range(a.shape[0]): f.put(a[row:row+1],x+3.2*np.sin(ph+p-row*.012)*(row/a.shape[0])**1.3,36+row)
    m=f.g>0; out[m]=f.im[m]*(.75+.8*light[m]); out=np.where(out>170,170+85*(1-np.exp(-(out-170)/85)),out); return np.clip(out,0,255).astype(np.uint8)
def go(a): return frame(*a)
if __name__=='__main__':
    need=[]; 
    for r in range(4):
        for q in range(13):
            s=r*20+q; p=POSE[(q*5+r*3)%13]
            if p=='sleep': need.append(('sleep',s+7))
            elif p!='empty': need+=[(p,s+7,k) for k in(range(8) if p=='cheer' else (0,))]
    asks=[('sleep',n[1]) if n[0]=='sleep' else ('man',(n[0],n[1],max(0.,1.8*np.sin(n[2]/8*2*np.pi+n[1])) if n[0]=='cheer' else 0.)) for n in need]
    with Pool(12) as pool:
        maps=pool.map_async(job,[('light',l) for l in LAMPS]); men=pool.map(job,asks); fight=pool.map(job,[('fight',k) for k in FIGHT]); A=dict(zip(need,men)); maps=maps.get(); fr=pool.map(go,[(t,A,fight,maps) for t in range(FR)])
    a=fr[0]; Image.fromarray(a).resize((1920,1080),0).save('arena_v3.png'); Image.fromarray(a[36:306,330:810]).resize((1920,1080),0).save('zoom3.png'); Image.fromarray(a[290:540,36:480]).resize((1776,1000),0).save('zoom4.png')
    pal=Image.fromarray(np.concatenate(fr[::5])).quantize(255,dither=0); g=[Image.fromarray(x).quantize(palette=pal,dither=0).resize((1920,1080),0) for x in fr]; g[0].save('arena_v3.gif',save_all=True,append_images=g[1:],duration=80,loop=0,optimize=False); import os; print('gif MB',os.path.getsize('arena_v3.gif')/1e6)
