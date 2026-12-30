import numpy as np, sys
from PIL import Image
from scipy import ndimage as nd
from prison import *
from font import G
W,H=960,540; YY,XX=np.mgrid[0:H,0:W]; ANG=np.radians(20.5); CX,CY=480,258; FLOOR=506
def noise(size,seed,oct=3):
    r=np.random.default_rng(seed); o=np.zeros((H,W)); a=1
    for k in range(oct):
        s=max(1.,size/2**k); g=r.random((int(H/s)+3,int(W/s)+3)); o+=a*nd.map_coordinates(g,[YY/s,XX/s],order=1); a*=.5
    return (o-o.mean())/o.std()
TXT='SUPER PRISON FIGHTERS'
def letters(su=6.05,sv=8.8,jit=1.,seed=3,gap=1.55):
    r=np.random.default_rng(seed); wid=[len(G[c][0]) for c in TXT]; tot=sum(wid)+(len(TXT)-1)*gap; m=np.zeros((H,W),bool); u=-tot/2*su; ident=np.zeros((H,W),int)
    for n,(c,w) in enumerate(zip(TXT,wid)):
        mid=u+w*su/2; u+=(w+gap)*su
        if c==' ': continue
        cx=CX+mid*np.cos(ANG); cy=CY-mid*np.sin(ANG)+r.uniform(-4,4)*jit; a=ANG+np.radians(r.uniform(-3.2,3.2))*jit; z=1+r.uniform(-.04,.06)*jit
        x,y=XX-cx,YY-cy; lu=(x*np.cos(a)-y*np.sin(a))/z; lv=(x*np.sin(a)+y*np.cos(a))/z
        g=np.array([[p=='#' for p in row] for row in G[c][:10]]); i=np.floor(lu/su+w/2).astype(int); j=np.floor(lv/sv+5).astype(int); ok=(i>=0)&(i<w)&(j>=0)&(j<10); q=np.zeros((H,W),bool); q[ok]=g[j[ok],i[ok]]; m|=q; ident[q]=n+1
    return m,ident
def steel(mask,seed=1,depth=7,rust=.9,bright=1.,tone=2.,calm=1.,paint=None):       # lit metal with an edge, scratches and rust; its thickness goes down and right
    rgb=np.zeros((H,W,3)); al=np.zeros((H,W),bool); s=np.array(STEEL,float); inn=nd.distance_transform_edt(mask); gy,gx=np.gradient(nd.gaussian_filter(inn,1.)); n1,n2=noise(26,seed),noise(3,seed+1,1)
    for k in range(depth,0,-1):
        q=np.roll(np.roll(mask,k,0),k//2,1); rgb[q]=s[0]*(1.25-.5*k/depth)+np.array(RUST[0])*.25; al|=q
    lit=-(gx*.45+gy*.9); base=tone+calm*(.35*n1+.22*n2)+((XX*np.sin(ANG)+YY*np.cos(ANG))%5<1)*-.25; edge=inn<4; base=np.where(edge,2.1+2.3*lit,base); base=np.where((inn>4)&(inn<=5),base-.6*calm,base)
    idx=np.clip(np.floor(base+.5+((XX+YY)%2-.5)*.35),0,4).astype(int); f=s[idx]
    if paint is not None:
        P=np.array(paint,float); worn=noise(11,seed+9)+.4*noise(3,seed+10,1); f=np.where((worn<1.25)[...,None]&(inn>1.5)[...,None],P[np.clip(idx,0,4)],f)
    rn=noise(18,seed+5)+.5*noise(4,seed+6,1); f=np.where((rn>rust)[...,None],np.array(RUST,float)[np.clip((rn-rust)*2.2,0,3).astype(int)],f); r=np.random.default_rng(seed)
    scr=np.zeros((H,W),bool)
    for _ in range(int(70*calm)):
        x,y=r.uniform(40,920),r.uniform(40,480); a=r.uniform(-.9,.5); l=int(r.uniform(6,34)); xs=(x+np.cos(a)*np.arange(l)).astype(int).clip(0,W-1); ys=(y+np.sin(a)*np.arange(l)).astype(int).clip(0,H-2); f[ys,xs]=s[4]; f[ys+1,xs]=s[1]
    rgb[mask]=f[mask]*bright; al|=mask; return rgb,al,inn
def chips(mask,seed=2,amount=1.5):
    d=nd.distance_transform_edt(mask); return mask&~((noise(9,seed)>amount)&(d<7))
def holes(rgb,mask,seed,n,inside=5):
    r=np.random.default_rng(seed); pts=np.argwhere(nd.distance_transform_edt(mask)>inside)
    for y,x in pts[r.integers(0,len(pts),n)]:
        d=np.hypot(XX-x,YY-y); rgb[(d<4.6)&mask]=STEEL[4]; rgb[(d<3.8)&(YY>y)&mask]=STEEL[1]; rgb[d<2.7]=(6,6,9)
def splat(cx,cy,power,seed,way=None):       # one hit: a puddle and streaks thrown away from it
    r=np.random.default_rng(seed); b=np.zeros((H,W)); d=np.hypot(XX-cx,(YY-cy)*1.15); b[d<power*(.55+.16*noise(14,seed))]=1
    for _ in range(int(power*4.2)):
        a=r.uniform(0,2*np.pi) if way is None else r.normal(way,.55); far=power*(.5+abs(r.normal(0,1.5))); l=int(r.uniform(1,power*.55)); t=max(1,int(r.integers(1,4)*(1.2-far/power/4)))
        for k in range(l):
            x,y=int(cx+np.cos(a)*(far+k)),int(cy+np.sin(a)*(far+k)); b[max(y,0):max(y+t,0),max(x,0):max(x+t,0)]=1
    return b
def drips(b,seed,n,longest,on=None):
    r=np.random.default_rng(seed); big=nd.binary_opening(b>0,iterations=2); low=np.argwhere(big&(b>0)&(np.roll(b,-1,0)==0)&(YY<FLOOR-30)); out=[]
    if on is not None: low=low[on[low[:,0],low[:,1]]]
    for y,x in low[r.integers(0,len(low),n)]: out.append((x,y,int(r.exponential(longest*.45)+6),int(r.integers(1,3))))
    return out
def bleed(rgb,b,seed=0,thin=.86):
    n=noise(5,seed+40,2); dark,bri=np.array([92,8,15.]),np.array([176,18,26.]); c=np.where((n>.55)[...,None],bri,np.where((n<-.7)[...,None],dark*.72,dark*1.2)); m=(b>0)[...,None]; out=np.where(m,rgb*(1-thin)+c*thin,rgb); top=(b>0)&(np.roll(b,1,0)==0); out[top&(n>0)]=(214,46,48); return out
def light(lamps,amb=(.62,.72,1.0)):
    l=np.zeros((H,W,3))+np.array(amb)*.62
    for x,y,R_,s in lamps:
        dx,dy=XX-x,YY-y; d=np.hypot(dx,dy); v=np.clip(1-d/R_,0,1)**1.4*np.clip((dy/np.maximum(d,1)+.15)/.5,0,1)*s; v=np.floor(v*14+((XX+YY)%2)*.5)/14; l+=v[...,None]*np.array([2.1,1.6,1.0])
    return l
def put(im,p,x,y,g=1.):
    a=p.a; h,w=a.shape[:2]; m=a[...,3]>0; im[y:y+h,x:x+w][m]=a[...,:3][m]*g
def pr(im,t,x,y,s,c):
    for ch in t:
        for j,row in enumerate(G[ch]):
            for i,q in enumerate(row):
                if q=='#': im[y+j*s:y+j*s+s,x+i*s:x+i*s+s]=c
        x+=(len(G[ch][0])+1)*s
def cracks(mask,seed,n,longest,curl=.22):
    r=np.random.default_rng(seed); c=np.zeros((H,W),bool); e=np.argwhere(mask&~nd.binary_erosion(mask)); my,mx=np.argwhere(mask).mean(0)
    def go(x,y,a,l,t):
        for k in range(int(l)):
            a+=r.normal(0,curl); x+=np.cos(a); y+=np.sin(a); i,j=int(y),int(x)
            if not(1<=i<FLOOR-1 and 1<=j<W-2): return
            c[i,j:j+(2 if k<l*t else 1)]=True
            if r.random()<.03 and l-k>10: go(x,y,a+r.choice([-1,1])*r.uniform(.5,1.1),(l-k)*.6,0)
    d,ix=nd.distance_transform_edt(~mask,return_indices=True); o=nd.gaussian_filter(d,6); gy,gx=np.gradient(o)
    for y,x in e[r.integers(0,len(e),n)]: go(x,y,np.arctan2(gy[y,x],gx[y,x])+r.normal(0,.4),r.exponential(longest)+12,.35)
    return c
class Debris:       # every pixel that left, in chunks; they fall and pile up on the floor
    def __init__(s,colors,mask,seed,size=6,gone=0.,force=5.,centre=None):
        r=np.random.default_rng(seed); pts=np.argwhere(mask); n=max(1,len(pts)//(size*size)); sd=pts[r.integers(0,len(pts),n)]+r.random((n,2)); from scipy.spatial import cKDTree
        k=cKDTree(sd).query(pts)[1]; o=np.argsort(k); s.p=pts[o].astype(float); s.k=k[o]; s.c=colors[pts[o][:,0],pts[o][:,1]].copy(); s.front=r.random(n)<gone
        a=r.uniform(0,2*np.pi,n); f=r.exponential(force*.55,n)+.6; s.v=np.stack([np.sin(a)*f*.8-force*.45,np.cos(a)*f],1); s.n=n; s.h=np.zeros(W,int); s.live=np.ones(n,bool); s.floor=np.zeros((H,W,3)); s.fm=np.zeros((H,W),bool); s.r=r
        s.first=np.searchsorted(s.k,np.arange(n)); s.last=np.searchsorted(s.k,np.arange(n),side='right')
    def step(s):
        s.v[:,0]+=.75; s.p+=s.v[s.k]
        for i in np.flatnonzero(s.live):
            q=slice(s.first[i],s.last[i]); P=s.p[q]
            if len(P)==0: s.live[i]=False; continue
            b=P[:,0].max(); x=int(np.clip(P[:,1].mean(),0,W-1))
            if x<=0 or x>=W-1: s.live[i]=False; continue
            if s.front[i]:
                if P[:,0].min()>H: s.live[i]=False
            elif b>=FLOOR-s.h[x]:
                for (yy,xx),c in zip(P[np.argsort(-P[:,0])],s.c[q]): s.drop(int(np.clip(xx,0,W-1)),c)
                s.live[i]=False
    def drop(s,x,c):
        for _ in range(90):
            a,b=max(x-3,0),min(x+4,W); z=a+int(np.argmin(s.h[a:b]+np.abs(np.arange(a,b)-x)*.45+s.r.random(b-a)*.3))
            if s.h[z]>=s.h[x]-1: break
            x=z
        y=FLOOR-1-s.h[x]; s.h[x]+=1
        if y>=0: s.floor[y,x]=c*s.r.uniform(.8,1.5)+12; s.fm[y,x]=True
    def draw(s,im,lt):
        im[s.fm]=(s.floor*lt)[s.fm]; m=s.live[s.k]; y,x=s.p[m,0].astype(int),s.p[m,1].astype(int); ok=(y>=0)&(y<H)&(x>=0)&(x<W); im[y[ok],x[ok]]=s.c[m][ok]*lt[y[ok],x[ok]]*1.05
class Rubble(Debris):       # chunks of every size that keep their shape, dust between them, and scraps of the plate
    def __init__(s,colors,mask,plate,seed):
        from scipy.spatial import cKDTree
        r=np.random.default_rng(seed); s.r=r; s.h=np.zeros(W,int); s.floor=np.zeros((H,W,3)); s.fm=np.zeros((H,W),bool); s.bits=[]; pts=np.argwhere(mask); who=np.full(len(pts),-1)
        cs=pts[r.integers(0,len(pts),190)]; rad=r.choice([4,5,6,8,11],190,p=[.3,.25,.2,.15,.1]); d,i=cKDTree(cs).query(pts); wob=noise(4,seed,1)[pts[:,0],pts[:,1]]; ok=d+wob*1.1<rad[i]; who[ok]=i[ok]; rest=np.flatnonzero(who<0); sd=pts[rest][r.integers(0,len(rest),len(rest)//5)]; who[rest]=190+cKDTree(sd+r.random(sd.shape)).query(pts[rest])[1]
        o=np.argsort(who); cut=np.split(o,np.flatnonzero(np.diff(who[o]))+1); kinds=np.array([SOLID[1],SOLID[2],SOLID[3],SOLID[0],RUST[1]],float)
        for q in cut:
            p=pts[q]; big=len(p)>14; c=colors[p[:,0],p[:,1]].astype(float)
            if r.random()<.75: c=c*.35+kinds[r.choice(5,p=[.27,.33,.16,.14,.10])]*.65
            c=c*r.uniform(.85,1.35); s.add(p,c,big,seed,mask)
        e=np.argwhere(plate&~nd.binary_erosion(plate,iterations=3))
        for y,x in e[r.integers(0,len(e),130)]:
            w_,h_=r.integers(1,6),r.integers(1,3); p=np.array([(y+j,x+i) for j in range(h_) for i in range(w_)]); c=np.tile(np.array([STEEL[3],STEEL[2],RUST[2],RUST[3],(226,211,172)][r.choice(5,p=[.25,.2,.25,.15,.15])],float),(len(p),1)); s.add(p,c,len(p)>3,seed,mask)
    def add(s,p,c,big,seed,mask):
        if big:
            top={}; low={}
            for y,x in p: top[x]=min(top.get(x,9999),y); low[x]=max(low.get(x,-1),y)
            t=np.array([y==top[x] for y,x in p]); b=np.array([y==low[x] for y,x in p]); c[t]=np.minimum(c[t]*1.55+14,235); c[b&~t]*=.5
        f=s.r.exponential(3.6)+.6; a=s.r.uniform(0,2*np.pi); s.bits.append([p.astype(float),c,np.array([np.sin(a)*f*.8-3.6,np.cos(a)*f*1.15]),big,s.r.random()<.12])
    def step(s):
        keep=[]
        for b in s.bits:
            p,c,v,big,front=b; v[0]+=.95; p+=v; x=p[:,1].mean()
            if x<=1 or x>=W-2 or (front and p[:,0].min()>H): continue
            if not front and p[:,0].max()>=FLOOR-s.h[int(x)]: s.stamp(p,c) if big else [s.drop(int(np.clip(xx,0,W-1)),cc) for (yy,xx),cc in zip(p[np.argsort(-p[:,0])],c)]; continue
            keep.append(b)
        s.bits=keep
    def stamp(s,p,c):
        q=np.round(p-p.min(0)).astype(int); w=q[:,1].max()+1; low=np.full(w,-99); np.maximum.at(low,q[:,1],q[:,0]); x0=int(p[:,1].min()); best=None
        for dx in range(-9,10):
            x=x0+dx
            if x<0 or x+w>W: continue
            y=int((FLOOR-1-s.h[x:x+w]-low).min())
            if best is None or y-abs(dx)*.3>best[0]: best=(y-abs(dx)*.3,x,y)
        if best is None: return
        _,x,y=best; yy=q[:,0]+y; xx=q[:,1]+x; s.floor[yy,xx]=c; s.fm[yy,xx]=True
        for i in range(w):
            t=q[q[:,1]==i,0]
            if len(t): gap=slice(y+t.max()+1,FLOOR-s.h[x+i]); m=~s.fm[gap,x+i]; s.floor[gap,x+i][m]=(22,20,25); s.fm[gap,x+i]=True; s.h[x+i]=FLOOR-(y+t.min())
    def draw(s,im,lt):
        im[s.fm]=(s.floor*lt)[s.fm]
        for p,c,v,big,front in s.bits:
            y,x=p[:,0].astype(int),p[:,1].astype(int); ok=(y>=0)&(y<H)&(x>=0)&(x<W); im[y[ok],x[ok]]=c[ok]*lt[y[ok],x[ok]]*1.1
def show(before,after,rgb,al,ring,share,when,lt,glint,w,gif):
    def comp(p):
        im=stain(after,share,when,p)*lt; r2=stain(rgb,share,when,p)*glint; sh=np.roll(np.roll(al,14,0),7,1)&~al; im[sh]*=.5; im[al]=r2[al]; return im
    clean,bloody=comp(-1),comp(8); deb=Rubble(w,ring,al,3); r=np.random.default_rng(5); red=lambda y,x: np.array([92,8,15.])*(1-SHADE[y,x])+np.array([158,15,23.])*SHADE[y,x]
    fr=[(tone(before*lt),350)]; F=np.dstack([np.clip(rgb*glint,0,255),al*255.]).astype(np.uint8)
    for z in(5.,2.8,1.6):
        q=fr[0][0].copy(); yy=((YY-CY)/z+CY).astype(int).clip(0,H-1); xx=((XX-CX)/z+CX).astype(int).clip(0,W-1); g=F[yy,xx]; m=g[...,3]>0; q[m]=g[...,:3][m]*.8; fr.append((q,40))
    fly=[]
    for x,y,n in((272,398,150),(560,204,110),(818,206,150),(905,70,40),(420,318,40)):
        for _ in range(n): a=r.uniform(0,2*np.pi); f=r.exponential(5)+1.5; fly.append([x+0.,y+0.,np.cos(a)*f,np.sin(a)*f-3,int(r.choice([1,2,2,4,4]))])
    # where it runs: down the plate to its edge, then it lets go
    runs=[]; bl=(share>0)&al
    for x in(262,281,553,566,806,829,108,422):
        ys=np.flatnonzero(bl[:,x])
        if len(ys)==0: continue
        y=int(ys.max()); path=[(y,x)]
        while y<FLOOR-1 and al[y+1,x]:
            y+=1; x+=int(r.choice([-1,1])) if r.random()<.1 and al[y,min(x+1,W-1)] and al[y,x-1] else 0; path.append((y,x))
        runs.append(dict(path=path,start=int(r.integers(14,46)),every=int(r.integers(13,30)),speed=r.uniform(.9,1.9)))
    falls=[]; trail=[]
    def frame(t,base,shake=0,flash=0,prompt=None):
        im=base.copy()
        for u in runs:
            n=int((t-u['start'])*u['speed']); L=len(u['path'])
            for k,(y,x) in enumerate(u['path'][:max(0,n)]):
                g=glint[y,x]; im[y,x]=red(y,x)*g
                if k>L-4 or k%3: im[y,min(x+1,W-1)]=red(y,min(x+1,W-1))*g
            if n>=L:
                ey,ex=u['path'][-1]; ph=(t-u['start']-int(L/u['speed']))%u['every']
                for j in range(min(4,1+ph*4//u['every'])): im[ey+1+j//2,ex+j%2]=red(ey,ex+j%2)*glint[ey,ex]*1.1
                if ph==u['every']-1: falls.append([ey+3.,ex,1.])
        deb.draw(im,lt)
        for f in falls[:]:
            f[2]+=.9; f[0]+=f[2]; y,x=int(f[0]),f[1]; ground=FLOOR-deb.h[x]
            if y>=ground-3:
                for _ in range(16):      # soaks into the heap
                    a,b=ground+int(abs(r.normal(0,3.2))),x+int(r.normal(0,2.4))
                    if a<FLOOR and 0<=b<W and deb.fm[a,b]: deb.floor[a,b]=deb.floor[a,b]*.15+red(a,b)*.85
                falls.remove(f)
            else: im[y-int(min(5,f[2])):y+1,x:x+(1 if f[2]>5 else 2)]=red(y,x)*lt[y,x]*1.5
        for f in fly[:]:
            f[3]+=.8; f[0]+=f[2]; f[1]+=f[3]; x,y=int(f[0]),int(f[1])
            if not(0<=x<W-2) or y>=FLOOR-deb.h[min(max(x,0),W-1)]:
                if 0<=x<W-2 and deb.fm[FLOOR-1,x]: a=min(FLOOR-deb.h[x],FLOOR-1); deb.floor[a,x:x+2]=red(a,x)
                fly.remove(f); continue
            if y>=0: k=f[4]; im[y:y+(2 if k==4 else 1),x:x+(1 if k==1 else 2)]=red(y,x)*lt[y,x]*1.5
        im=im*(1-flash)+np.array([255,236,200.])*flash
        if prompt: pr(im,'Press any button',702,432,2,(6,6,9)); pr(im,'Press any button',700,430,2,(232,226,210))
        if shake: im=np.roll(np.roll(im,int(r.integers(-shake,shake+1)),0),int(r.integers(-shake,shake+1)),1)
        return tone(im)
    T=170; still=None
    for t in range(T):
        base=np.where((when<=min(1,(t+1)/40)**.8)[...,None],bloody,clean) if t<42 else bloody
        q=frame(t,base,int(20*np.exp(-t/2.6)),[.85,.4,.12][t] if t<3 else 0,t>46 and (t//13)%2==1); deb.step(); fr.append((q,40)) if gif else None
        if t==T-1: still=q
    Image.fromarray(still).resize((1920,1080),0).save('title_E.png')
    if gif:
        pal=Image.fromarray(np.concatenate([fr[0][0],fr[5][0],fr[14][0],still])).quantize(255,dither=0); g=[Image.fromarray(x).quantize(palette=pal,dither=0) for x,_ in fr]; g[0].save('title_E.gif',save_all=True,append_images=g[1:],duration=[d for _,d in fr],loop=0,optimize=False)
        o=Image.new('RGB',(1920,1080)); [o.paste(Image.fromarray(fr[f][0]),(n%2*960,n//2*540)) for n,f in enumerate((6,12,22,60))]; o.save('strip.png')
def tone(o): o=np.where(o>170,170+85*(1-np.exp(-(o-170)/85)),o); return np.clip(o,0,255).astype(np.uint8)
def wall():
    im=np.zeros((H,W,3)); put(im,slab(W,FLOOR,11,top=False,sides=False),0,0); put(im,slab(W,H-FLOOR,12),0,FLOOR,1.05); return im
def arena(): return np.asarray(Image.open('in_game.png').convert('RGB'))[::2,::2].astype(float)
def dripped(b,dr,p):
    b=b.copy()
    for x,y,l,t in dr: b[y:min(y+int(l*p),FLOOR),x:x+t]=1
    return b
def soak(hits,seed,cap=5):      # the game's own rules: a drop fills the pixel it hit, then pushes on the way it was flying
    r=np.random.default_rng(seed); held=np.zeros((H,W),int); when=np.full((H,W),9.); jobs=[]
    for x,y,power,n in hits:
        for i in range(n):
            a=r.uniform(0,2*np.pi); far=power*abs(r.normal(0,.5)) if r.random()<.72 else power*r.uniform(.6,2.3); sx,sy=np.cos(a)*far,np.sin(a)*far*.9; jobs.append((far/power*.12+(0 if r.random()<.6 else r.random()*.85),int(x+sx),int(y+sy),sx*.5,abs(sy)*.4+power*.75,int(r.choice([1,1,2,2,2,4,4,4]))))
    jobs.sort()
    for t,x,y,vx,vy,size in jobs:
        for q in range(size):
            cx,cy=x+q%2,y+q//2; vol=10; k=0
            while vol>0 and 0<=cx<W and 0<=cy<FLOOR:
                got=min(max(cap-held[cy,cx],0),vol) if k<64 else vol
                if got: held[cy,cx]+=got; vol-=got; when[cy,cx]=min(when[cy,cx],t)
                k+=1; stray=r.random()<.35; side=r.random()<.5 if stray else r.random()*(abs(vx)+abs(vy)+1)<abs(vx); fw=r.random()<.5 if stray else ((vx if side else vy)>0); d_=1 if fw else -1
                if side: cx+=d_
                else: cy+=d_
    return np.minimum(held/cap,1),when
SHADE=np.random.default_rng(77).random((H,W))[...,None]
def stain(rgb,share,when,p):
    c=np.array([92,8,15.])*(1-SHADE)+np.array([158,15,23.])*SHADE; a=np.where((share>0)&(when<=p),.5+.5*share,0)[...,None]; return rgb*(1-a)+c*a
def concept(k):
    if k in 'AB':
        w=wall(); m,_=letters(); LA=[(170,-20,760,1.0),(790,-20,760,.95)]; lt=light(LA)
    if k=='A':      # steel letters slammed into the wall
        m=chips(m,2,1.75); body=m|np.roll(np.roll(m,5,0),2,1); d=nd.distance_transform_edt(~body); rag=6.5+3.6*noise(13,8)+1.2*noise(3,9,1); crater=(d<np.clip(rag,3,17))&(YY<FLOOR); ring=crater&~body; ck=cracks(crater,4,95,46)&~crater
        after=w.copy(); after[ck]=np.array(SOLID[0])*.62; hl=np.roll(np.roll(ck,1,0),1,1)&~ck; after[hl]=np.array(SOLID[3])*.8
        depth=nd.distance_transform_edt(crater); n=noise(5,21,2); after[ring]=(np.array(SOLID[0])*.5+np.array(SOLID[1])*.35*(n[ring][:,None]>.2)); lip=crater&(depth<2.2)&~body; up=np.roll(crater,-2,0)&~crater; after[lip&(np.roll(crater,2,0)==0)]=np.array(SOLID[0])*.35; after[lip&(np.roll(crater,-2,0)==0)]=np.array(SOLID[4])*.85
        rgb,al,_=steel(m,1,5,1.35,1.12,3.0,.55); holes(rgb,m,5,7); B=[(290,360,34,1),(560,212,26,2),(842,196,34,3),(70,430,20,5)]; deb=Debris(w,ring,3,5,.25,6.); fly=(rgb,al); before=w
    if k=='B':      # blown out of the wall; the prison is behind it
        rag=noise(7,31,2); d=nd.distance_transform_edt(~m); inn=nd.distance_transform_edt(m); hole=(m&~((inn<2.2)&(rag>1.1)))|((d<3.2)&(rag>1.25)); ck=cracks(hole,6,80,40)&~hole; after=w.copy(); after[ck]=np.array(SOLID[0])*.6; behind=arena()
        side=hole&~np.roll(np.roll(hole,8,0),5,1); glow=nd.gaussian_filter(behind,(2.2,2.2,0)); a=np.array([255,176,84.]); g2=behind*.75+glow*.5+a*(.55+.25*(1-np.abs(YY-CY)/H))[...,None]; after[hole]=0; rim=(d<2)&~hole; after[rim]=np.minimum(after[rim]*1.5+30,255); B=[(286,366,34,1),(556,232,34,12),(842,170,36,13)]; deb=Debris(w,hole,3,7,.55,8.); fly=None; before=w; al=hole
    if k=='D':      # the plate of C and its light, on the wall of A
        w=wall(); LAMPS=(84,250,480,710,876); [put(w,lamp(),x-11,0,1.) for x in LAMPS]; lt=light([(x,-6,250,.62) for x in LAMPS],(.92,1.0,1.42)); lt[:12]=np.maximum(lt[:12],1.); lt[FLOOR-40:]*=1.12
    if k in 'CD':      # a stamped plate, like the ones prisoners make, through the middle of the block
        bg=arena() if k=='C' else w; c,s_=np.cos(ANG),np.sin(ANG); u=(XX-CX)*c-(YY-CY)*s_; v=(XX-CX)*s_+(YY-CY)*c; dent=5*np.exp(-((u-150)/40)**2)-6*np.exp(-((u+260)/36)**2); hw,hh=474,60; q=np.maximum(np.abs(u)-hw,np.abs(v+dent*.5)-hh); rc=np.maximum(np.abs(u)-hw+7,0)**2+np.maximum(np.abs(v+dent*.5)-hh+7,0)**2; pl=(q<0)&(rc<49); pl&=~((noise(16,51)>1.35)&(q>-13)); m,_=letters(5.75,8.4,.3); m&=pl
        rgb,al,inn=steel(pl,11,8,1.15,.5); lr,_,li=steel(m,1,1,1.7,1.1,3.2,.5,R('3c2f20','8a7450','c2ae84','e2d3ac','fff3d2')); sh=np.roll(np.roll(m,4,0),2,1)&pl&~m; rgb[sh]*=.25; rgb[m]=lr[m]; band=pl&(q<-6)&(q>-9); rgb[band]=np.array(STEEL[3])*.95; rgb[pl&(q<=-9)&(q>-10)]=STEEL[0]
        for a_ in(-1,1):
            for b_ in(-1,1):
                dd=np.hypot(u-a_*(hw-20),v-b_*(hh-17)); rgb[(dd<6)&pl]=STEEL[4]; rgb[(dd<5)&pl]=(8,8,12)
        holes(rgb,pl,5,16,5 if k=='C' else 15); d=nd.distance_transform_edt(~al); solid=bg.mean(2)>16; rag=9+6*noise(15,8)+2*noise(3,9,1); ring=(d>0)&(d<np.clip(rag,2,28))&(YY<FLOOR)&(YY>4); after=bg*.62; after[ring]=np.array([9,10,15.]); e=ring&~nd.binary_erosion(ring); after[e&(d>2)]=np.array(IRON[3])*.8; ck=cracks(ring|al,4,60,34)&~ring; after[ck]=(6,6,10); B=[(276,398,38,1),(560,196,28,2),(806,222,30,3)]; 
        if k=='C': deb=Debris(bg*.9,ring&solid,3,5,.2,6.5); before=bg*.62; lt=np.ones((H,W,3))
        else:
            before=w; after=w.copy(); n=noise(5,21,2); after[ring]=np.array(SOLID[0])*.45; after[ring&(n>.5)]=np.array(SOLID[0])*.95; after[ring&(n>1.3)]=np.array(SOLID[1])*.8; crater=ring|al; top_=crater&~np.roll(crater,2,0); low=~crater&np.roll(crater,1,0); after[top_&ring]=np.array(SOLID[0])*.25; after[low]=np.array(SOLID[4])*.9; ck=cracks(crater,4,34,44,.12)&~crater; after[ck]=np.array(SOLID[0])*.5; hl=np.roll(np.roll(ck,1,0),1,1)&~ck&~crater; after[hl]=np.array(SOLID[2])*1.05; deb=Debris(w,ring,3,5,.1,7.)
            share,when=soak([(272,398,46,900),(560,204,36,560),(818,206,44,820),(112,446,24,200),(420,318,18,110),(905,70,20,130)],5)
        fly=(rgb,al)
    blood=np.zeros((H,W))
    for x,y,p,sd in B: blood=np.maximum(blood,splat(x,y,p,sd))
    dr=drips(blood,9,46,60)
    glint=light([(170,-20,640,.95),(790,-20,640,.95)],(.8,.86,1.05))*1.0 if k!='B' else None
    if k=='D': return show(before,after,rgb,al,ring,share,when,lt,glint,w,len(sys.argv)>2)
    def still(p,shake=(0,0),flash=0.,prompt=False,hot=0.):
        im=after.copy(); b=dripped(blood,dr,p); 
        if k=='A': im=bleed(im,b,1,.7)*lt; r2=bleed(rgb,b,2,.66)*glint; im[al]=r2[al]
        if k=='B': im=bleed(im,b*~hole,1,.85)*lt*.92; im[hole]=(g2*(1+hot))[hole]; im[side]=(w*.34+np.array([70,38,14]))[side]; h2=nd.gaussian_filter(hole.astype(float),14)*~hole; im+=h2[...,None]*np.array([120,72,28])*(1+hot)
        if k=='D': im=stain(im,share,when,p)*lt; r2=stain(rgb,share,when,p)*glint; sh=np.roll(np.roll(al,14,0),7,1)&~al; im[sh]*=.5; im[al]=r2[al]
        if k=='C': im=bleed(im,b,1,.72); r2=bleed(rgb,b,2,.7)*glint; sh=np.roll(np.roll(al,16,0),9,1)&~al; im[sh]*=.45; im[al]=r2[al]
        deb.draw(im,lt); im=im*(1-flash)+np.array([255,236,200.])*flash
        if prompt: x0,y0=700,430; pr(im,'Press any button',x0+2,y0+2,2,(6,6,9)); pr(im,'Press any button',x0,y0,2,(232,226,210))
        return tone(np.roll(np.roll(im,shake[0],0),shake[1],1))
    import copy; fast=copy.deepcopy(deb) if len(sys.argv)<3 else None
    if fast is not None:
        deb=fast
        while deb.live.any(): deb.step()
        Image.fromarray(still(1,prompt=True)).resize((1920,1080),0).save(f'title_{k}.png'); return
    fr=[]; r=np.random.default_rng(7); b0=tone(before*lt); fr+=[(b0,350)]
    if fly:
        F=np.dstack([np.clip(fly[0]*glint,0,255),fly[1]*255.]).astype(np.uint8)
        for z in(5.,3.,1.9,1.3):
            q=b0.copy(); yy=((YY-CY)/z+CY+ (z-1)*0).astype(int).clip(0,H-1); xx=((XX-CX)/z+CX).astype(int).clip(0,W-1); g=F[yy,xx]; mm=g[...,3]>0; q[mm]=g[...,:3][mm]*.8; fr.append((q,40))
    else:
        for z in range(3): q=before.copy(); q[ck]=np.array([255,190,100.])*(.4+.3*z); fr.append((tone(np.roll(q*lt,int(r.integers(-2,3)),1)),70))
    for t in range(46):
        a=int(14*np.exp(-t/3.5)); sh=(int(r.integers(-a,a+1)),int(r.integers(-a,a+1))) if a else (0,0); fr.append((still(min(1,t/45)**.6,sh,[.75,.3,.1][t] if t<3 else 0,hot=max(0,1.4-t*.12)),40)); deb.step()
    while deb.live.any(): deb.step()
    end=still(1,prompt=True); fr.append((end,2600)); Image.fromarray(end).resize((1920,1080),0).save(f'title_{k}.png')
    pal=Image.fromarray(np.concatenate([fr[0][0],fr[8][0],fr[20][0],end])).quantize(255,dither=0); g=[Image.fromarray(x).quantize(palette=pal,dither=0) for x,_ in fr]; g[0].save(f'title_{k}.gif',save_all=True,append_images=g[1:],duration=[d for _,d in fr],loop=0,optimize=False); Image.fromarray(fr[10][0]).save(f'mid_{k}.png'); print(k,len(fr),deb.h.mean())
if __name__=="__main__": concept(sys.argv[1])
