import numpy as np, sys
from PIL import Image
from scipy import ndimage as nd
import title as T
from font import G
S=''
import os; os.makedirs('out',exist_ok=True)
def size(w,h,deg):
    T.W,T.H=w,h; T.YY,T.XX=np.mgrid[0:h,0:w]; T.FLOOR=h; T.ANG=np.radians(deg); T.SHADE=np.random.default_rng(77).random((h,w))[...,None]
def cells(t,gap=1.5): return sum(len(G[c][0]) for c in t)+(len(t)-1)*gap
def plate(w,h,lines,width,deg,cy=None,cx=None,ratio=1.42,seed=5,blood=1.,maxsv=99):   # -> rgba of the stamped plate, every line as wide as the plate
    size(w,h,deg); cx=w/2 if cx is None else cx; cy=h/2 if cy is None else cy; c,s=np.cos(T.ANG),np.sin(T.ANG); XX,YY=T.XX,T.YY
    u=(XX-cx)*c-(YY-cy)*s; v=(XX-cx)*s+(YY-cy)*c; su=[width/cells(t) for t in lines]; sv=[min(a*ratio,maxsv) for a in su]; lead=min(sv)*1.9; hh=(sum(10*a for a in sv)+lead*(len(lines)-1))/2; pad=max(6,min(sv)*2.0); r=np.random.default_rng(seed); m=np.zeros((h,w),bool); top=-hh
    for t,a,b in zip(lines,su,sv):
        x=-width/2; mid=top+5*b
        for ch in t:
            n=len(G[ch][0]); g=np.array([[q=='#' for q in row] for row in G[ch][:10]]); jy=r.uniform(-.25,.25)*b; an=np.radians(r.uniform(-1.6,1.6)); du,dv=u-(x+n*a/2),v-mid-jy; lu=du*np.cos(an)-dv*np.sin(an); lv=du*np.sin(an)+dv*np.cos(an); i=np.floor(lu/a+n/2).astype(int); j=np.floor(lv/b+5).astype(int); ok=(i>=0)&(i<n)&(j>=0)&(j<10); m[ok]|=g[j[ok],i[ok]]; x+=(n+1.5)*a
        top+=10*b+lead
    hw,hh=width/2+pad*1.5,hh+pad; k=min(hw,hh*2)/90; dent=3*k*np.exp(-((u-hw*.35)/(20*k))**2)-3*k*np.exp(-((u+hw*.5)/(18*k))**2); vv=v+dent*.5; q=np.maximum(np.abs(u)-hw,np.abs(vv)-hh); rr=4*k; rc=np.maximum(np.abs(u)-hw+rr,0)**2+np.maximum(np.abs(vv)-hh+rr,0)**2
    pl=(q<0)&(rc<rr*rr); pl&=~((T.noise(12*k,51)>1.7)&(q>-4*k)); m&=pl; dep=max(3,int(5*k))
    rgb,al,inn=T.steel(pl,11,dep,1.15,.5); lr,_,_=T.steel(m,1,1,2.05,1.1,3.2,.5,T.R('3c2f20','8a7450','c2ae84','e2d3ac','fff3d2')); d=max(1,int(round(min(sv)*.35))); sh=np.roll(np.roll(m,d,0),max(1,d//2),1)&pl&~m; rgb[sh]*=.25; rgb[m]=lr[m]
    e=max(2,pad*.42); band=pl&(q<-e)&(q>-e-max(1,1.6*k)); rgb[band&~m]=np.array(T.STEEL[3])*.95
    for a_ in(-1,1):
        for b_ in(-1,1):
            dd=np.hypot(u-a_*(hw-pad*.95),vv-b_*(hh-pad*.95)); z=max(1.2,2.4*k); rgb[(dd<z+1)&pl]=T.STEEL[4]; rgb[(dd<z)&pl]=(8,8,12)
    P=lambda a,b: (int(cx+a*hw*c+b*hh*s),int(cy-a*hw*s+b*hh*c))
    z=min(hh,60)*blood; hits=[(*P(-.8,1.0),z*.34,int(z*z*.13)),(*P(.47,.98),z*.4,int(z*z*.17)),(*P(-.99,-.55),z*.2,int(z*z*.05))]
    if blood>0: share,when=T.soak(hits,seed); rgb=T.stain(rgb,share,when,8)
    # runs off the bottom edge
    out=np.dstack([rgb,al*255.]); run=np.random.default_rng(seed+1)
    if blood>0:
        for X in run.integers(int(max(0,cx-hw*.9)),int(min(w-2,cx+hw*.9)),46):
            ys=np.flatnonzero(al[:,X])
            if len(ys)==0 or share[ys.max()-2 if ys.max()>2 else 0,X]<=0: continue
            y=ys.max(); l=int(run.exponential(hh*.12)+3); t=int(run.integers(1,3))
            for yy in range(y-3,min(h,y+l)): cc=np.array([92,8,15])*(1-T.SHADE[yy,X])+np.array([168,16,24])*T.SHADE[yy,X]; out[yy,X:X+t,:3]=cc; out[yy,X:X+t,3]=255
    glow=np.clip(1.12-.32*(YY-(cy-hh))/(2*hh),.7,1.15); out[...,:3]*=glow[...,None]; out[...,:3]=T.tone(out[...,:3]); return np.clip(out,0,255).astype(np.uint8),P
def up(a,s): return np.asarray(Image.fromarray(a.astype(np.uint8)).resize((a.shape[1]*s,a.shape[0]*s),0))
def scene(f,W,H,s,cx=240,feet=117,below=6,dx=0):  # real pixels of a filmed frame, s times bigger
    im=np.asarray(Image.open(S+f).convert('RGB')).astype(float); w,h=-(-W//s),-(-H//s); x=int(round(cx-w/2)); b=feet+below; y=b-h
    ys=np.clip(np.arange(y,b),0,179); xs=np.clip(np.arange(x,x+w),0,479); a=im[np.ix_(ys,xs)]
    k=np.arange(y,b)>=feet; a[k]=a[k]*np.array([.5,.5,.58])
    if y<0: a[:-y]*=np.linspace(.35,1,-y)[:,None,None]
    return np.kron(a,np.ones((s,s,1)))[H*0:][-H:,:W]
def shade(im,start,end,dark):       # darker toward the top, behind the name
    H=im.shape[0]; t=np.clip((np.arange(H)-start*H)/((end-start)*H),0,1); t=t*t*(3-2*t); return im*(dark+(1-dark)*t)[:,None,None]
def vignette(im,k=.45):
    H,W=im.shape[:2]; y,x=np.mgrid[0:H,0:W]; d=np.hypot((x-W/2)/(W/2),(y-H*.55)/(H/2)); return im*(1-k*np.clip(d-.55,0,1))[...,None]
def chains(im,P,s,ends):
    for a in ends:
        x,y=[q*s for q in P(a,-.86)]
        for i,yy in enumerate(range(y,-8*s,-5*s)):
            for (dx,dy) in (((0,0),(0,1),(0,2),(0,3)) if i%2 else ((-1,0),(1,0),(-1,1),(1,1),(-1,2),(1,2),(0,-1),(0,3))):
                xx,y2=x+dx*s,yy+dy*s
                if 0<=y2<im.shape[0]-s and 0<=xx<im.shape[1]-s: im[y2:y2+s,xx:xx+s]=(96,102,118) if dx<=0 else (52,56,70)
def paste(im,p,s,shadow=True):
    q=up(p,s)[:im.shape[0],:im.shape[1]]; a=q[...,3]>0
    if shadow: sh=np.roll(np.roll(a,7*s,0),4*s,1)&~a; im[sh]*=.4
    im[a]=q[...,:3][a]; return im
def save(im,name): Image.fromarray(np.clip(im,0,255).astype(np.uint8)).save(S+'out/'+name+'.png'); print(name,im.shape[1],im.shape[0])
TWO=['SUPER PRISON','FIGHTERS']; THREE=['SUPER','PRISON','FIGHTERS']
def capsule(name,W,H,f,s,lines,width,deg,cy,ps=2,cx=240,below=6,dark=.35,fade=(.3,.75),ratio=1.42,maxsv=99,px=None,ch=(-.75,.75)):
    im=vignette(shade(scene(f,W,H,s,cx,below=below),*fade,dark)); p,P=plate(-(-W//ps),-(-H//ps),lines,width/ps,deg,cy*H/ps,None if px is None else px/ps,ratio,maxsv=maxsv); 
    if ch: chains(im,P,ps,ch)
    save(paste(im,p,ps),name)
def hero():
    im=np.asarray(Image.open(S+'duel2/06_096.png').convert('RGB')).astype(float)[0:155]; im[117:121]*=np.array([.55,.55,.62]); im=np.kron(im,np.ones((8,8,1))); save(vignette(im,.35),'Library_Hero')
def logo():
    p,P=plate(640,360,TWO,540,4,ratio=1.25,maxsv=11); save(up(p,2),'Library_Logo')
def back():
    im=np.asarray(Image.open(S+'in_game.png').convert('RGB')).astype(float)[::2,::2]; e=np.asarray(Image.open(S+'fight/0060.png').convert('RGB')).astype(float); im=np.kron(e,np.ones((2,2,1)))[135:945,241:1679]; g=im.mean(2,keepdims=True); im=(g*.5+im*.5)*np.array([.42,.43,.54]); save(vignette(im,.5),'Page_Background')
def avatar():
    im=np.asarray(Image.open(S+'duel2/04_058.png').convert('RGB')).astype(float); x,y=258,60; save(vignette(np.kron(im[y:y+40,x:x+40],np.ones((26,26,1)))[:1024,:1024],.3),'Avatar')
def icon():
    im=np.asarray(Image.open(S+'in_game.png').convert('RGB')).astype(float)[::2,::2][100:228,400:528]*.35; im=np.kron(im,np.ones((8,8,1))); p,P=plate(256,256,['SPF'],140,5,ratio=1.35,maxsv=12); save(paste(im,p,4),'Avatar_Plate')
def shortcut():      # drawn for 16 to 32 pixels: as big and plain as it gets
    p,P=plate(128,128,['SPF'],68,0,cy=59,ratio=2.0,maxsv=6.7,blood=.55); save(up(p,4),'Icon_Plate')
    im=np.asarray(Image.open(S+'duel2/04_008.png').convert('RGB')).astype(float)[62:94,178:210]; save(np.kron(im,np.ones((16,16,1))),'Icon_Prisoner')
def border():
    p,P=plate(780,128,['SPF'],78,0,ratio=1.2,blood=.7); al=p[...,3]>0; xs=np.flatnonzero(al.any(0)); o=p.copy(); y=64
    for i,x in enumerate(list(range(xs.min()-5,20,-5))+list(range(xs.max()+3,756,5))):
        for dx,dy in (((0,0),(1,0),(2,0),(3,0)) if i%2 else ((0,-1),(1,-1),(2,-1),(0,1),(1,1),(2,1),(-1,0),(3,0))): o[y+dy,x+dx]=(120,126,142,255) if dy<=0 else (66,70,86,255)
    save(up(o,2),'Description_Border')
def gif():
    F=[]
    for f in range(8,110,2):
        im=np.asarray(Image.open(S+f'duel2/04_{f:03}.png').convert('RGB')).copy(); im[117:121]=(im[117:121]*np.array([.6,.6,.68])).astype(np.uint8); F.append(Image.fromarray(im[45:131,163:317]).resize((616,344),0))
    pal=Image.new('RGB',(616,344*4)); [pal.paste(F[i],(0,n*344)) for n,i in enumerate((2,15,30,45))]; pal=pal.quantize(255,dither=0); q=[i.quantize(palette=pal,dither=0) for i in F]; q[0].save(S+'out/Description_Gore.gif',save_all=True,append_images=q[1:],duration=40,loop=0); print('gif')
if __name__=='__main__':
    A='duel2/04_058.png'; B='duel2/01_058.png'; C='duel2/10_054.png'; which=sys.argv[1:]; J=dict(
    header=lambda:capsule('Header_Capsule',920,430,A,4,TWO,600,1.6,.25,2,below=3,ratio=1.0,maxsv=4.1,fade=(.3,.7)),
    small=lambda:capsule('Small_Capsule',462,174,A,5,TWO,400,1.6,.485,1,below=-16,dark=.4,fade=(0,3),maxsv=5.1,ch=None),
    main=lambda:capsule('Main_Capsule',1232,706,A,6,TWO,840,2.2,.25,2,cx=232,below=5,ratio=1.05,maxsv=6.2),
    vert=lambda:capsule('Vertical_Capsule',748,896,B,8,THREE,500,2.5,.238,2,below=5,ratio=1.0,maxsv=5.2),
    lib=lambda:capsule('Library_Capsule',600,900,B,7,THREE,440,3,.285,2,below=6,ratio=1.15,maxsv=7.0),
    git=lambda:capsule('Github_Preview',1280,640,A,6,TWO,780,2.2,.225,2,cx=236,below=3,ratio=.98,maxsv=5.1),
    banner=lambda:capsule('Social_Banner',1500,500,C,5,TWO,640,1.6,.22,2,cx=243,below=3,ratio=.95,maxsv=4.2),
    cover=lambda:capsule('Event_Cover',800,450,A,4,TWO,580,1.6,.255,2,below=4,ratio=1.05,maxsv=4.4,fade=(.3,.7)),
    hero=hero,logo=logo,back=back,avatar=avatar,border=border,gif=gif,icon=icon,shortcut=shortcut
    )
    for k in (which or J): J[k]()
