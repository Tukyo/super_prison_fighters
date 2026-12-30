import numpy as np
from PIL import Image
from prison import *
from inmates import inmate
from font import G as GL
from scipy import ndimage as nd
IW,IH,DV=108,90,12          # a cell inside, and the wall between two
AMB=np.array([.36,.43,.6]); WARML=np.array([2.0,1.5,.92]); MOON=np.array([.55,.75,1.25])
def tw(t): return sum(len(GL[c][0])+1 for c in t)-1
class View:
    def __init__(s,w,h): s.w,s.h=w,h; s.im=np.zeros((h,w,3)); s.g=np.zeros((h,w)); s.am=np.ones((h,w)); s.lit=np.zeros((h,w,3)); s.inside=np.zeros((h,w),bool); s.add=np.zeros((h,w,3)); s.Y,s.X=np.mgrid[0:h,0:w]
    def put(s,a,x,y,tint=1.,g=1.,am=1.,flip=False):
        a=a.a if isinstance(a,Piece) else a; a=a[:,::-1] if flip else a; h,w=a.shape[:2]; x,y=int(round(x)),int(round(y)); x0,y0,x1,y1=max(x,0),max(y,0),min(x+w,s.w),min(y+h,s.h)
        if x0>=x1 or y0>=y1: return
        q=a[y0-y:y1-y,x0-x:x1-x]; m=q[...,3]>0; s.im[y0:y1,x0:x1][m]=q[...,:3][m]*tint; s.g[y0:y1,x0:x1][m]=g; s.am[y0:y1,x0:x1][m]=am
    def text(s,t,x,y,c,g=1.,am=1.,worn=0,seed=1):
        r=np.random.default_rng(seed)
        for ch in t:
            for j,row in enumerate(GL[ch]):
                for i,p in enumerate(row):
                    if p=='#' and r.random()>=worn and 0<=y+j<s.h and 0<=x+i<s.w: s.im[y+j,x+i]=c; s.g[y+j,x+i]=g; s.am[y+j,x+i]=am
            x+=len(GL[ch][0])+1
    def lamp(s,x,y,R_,c,area=None,down=True,k=1.):
        dx,dy=s.X-x,s.Y-y; d=np.hypot(dx,dy); v=np.clip(1-d/R_,0,1)**1.3
        if down: v=v*np.clip((dy/np.maximum(d,1)-.02)/.4,0,1)
        if area is not None: v=v*area
        v=np.floor(v*k*14+((s.X+s.Y)%2)*.5)/14; s.lit+=v[...,None]*c
    def out(s,z,dark=1.):
        o=s.im*(AMB*s.am[...,None]*dark+s.lit*s.g[...,None])+s.add; o=np.where(o>170,170+85*(1-np.exp(-(o-170)/85)),o); return Image.fromarray(np.clip(o,0,255).astype(np.uint8)).resize((s.w*z,s.h*z),0)
def back(w,h,seed):
    p=Piece(w,h,seed); c=CON; line=R('1f2632')[0]; p.rect(0,0,w,h,c[1])
    for y in range(h%14,h,14):
        p.rect(0,y,w,1,line)
        for x in range(((y//14)%2)*14+7,w,28): p.rect(x,y,1,14,line)
    p.blot(0,0,w,h,R('222936')[0],4,6); p.rect(0,h-9,w,9,c[0]); return p
def bed(seed=0):
    p=Piece(46,24,seed); s=IRON; p.rect(1,0,2,24,s[3]).rect(43,6,2,18,s[3]).rect(1,14,44,2,s[3]).rect(3,9,40,5,CLOTH[2]).rect(3,9,40,1,CLOTH[3]).rect(4,6,9,4,CLOTH[4]).rect(24,11,15,1,CLOTH[1]).rect(30,14,8,4,CLOTH[1]); return p
def poster(k):
    p=Piece(15,20,k); c=[(150,60,66),(66,112,136),(178,140,66)][k%3]; p.rect(0,0,15,20,CLOTH[3]).rect(1,1,13,18,c)
    if k%3==0: p.rect(4,5,7,6,CLOTH[4]).rect(5,7,2,2,c).rect(8,7,2,2,c).rect(5,11,5,2,CLOTH[4])
    if k%3==1: p.rect(3,12,9,2,CLOTH[4]).rect(6,5,3,7,CLOTH[4])
    if k%3==2: p.line(3,15,7,5,CLOTH[4],2); p.line(11,15,7,5,CLOTH[4],2)
    return p
def moon(v,x0,y0,floor,flip=1):      # through the window, down to the floor
    for k in range(floor-y0):
        a=x0+int(k*.42)*flip; v.lit[y0+k,max(a,0):min(a+18,v.w)]+=MOON*.42*(1-k/110)
CIG=lambda v,x,y,am=1.: ([v.add.__setitem__((y,x+i),np.array([200,196,184.])*(.75)) for i in range(3)],v.add.__setitem__((y,x+3),np.array([255,120,30.])),[v.add.__setitem__((y-2-k,x+4+int(round(1.6*np.sin(k*.55)))),np.array([64,66,74.])*(1-k/16)) for k in range(0,15)])
def plate(v,x,y,w,t,state,h=14,seed=1,dim=1.35,am=1.45):      # part of the door: steel between the bars, its own little lamp above
    s=STEEL; on=state in('hover','press'); dy=1 if state=='press' else 0; p=Piece(w,h,seed); face=(24,22,24) if state is None else s[1]; p.rect(0,0,w,h,face).rect(0,0,w,1,s[3]).rect(0,h-1,w,1,s[0]).rect(0,0,1,h,s[2]).rect(w-1,0,1,h,s[0]).blot(1,1,w-2,h-2,R('2b2e39')[0],3,4).speck(1,1,w-2,h-2,RUST[1],.035)
    for a in(1,w-2): p.rect(a,1,1,1,s[4]).rect(a,h-2,1,1,s[4])
    if state=='press': p.rect(0,0,w,2,s[0])
    v.put(p,x,y+dy,1,.95,am)
    v.text(t,x+(w-tw(t))//2,y+2+dy,(226,211,172) if on else (168,158,132),.8,1.5 if on else dim,.03,seed)
    v.lit[y-1:y+h+2,x:x+w]=0
    c=x+w//2; v.put(Piece(11,4).rect(4,0,3,1,IRON[3]).rect(1,1,9,2,IRON[4]).rect(0,2,11,1,IRON[3]).rect(2,3,7,1,WARM[4] if on else CLOTH[1]),c-5,y-5,1,.3 if on else 0,2.6 if on else 1.5)
    if on: own=(v.Y>=y-6)&(v.Y<y+h+2)&(v.X>=x-4)&(v.X<x+w+4); v.lamp(c,y-9,52,WARML*np.array([1.,.9,.72]),own*1.,down=False,k=1.35 if state=='hover' else 1.9)
    if state=='press':
        r=np.random.default_rng(4)
        for side in(0,1):
            for _ in range(9): a=r.uniform(-.9,.9); f=r.uniform(3,12); X=int((x+w if side else x)+(1 if side else -1)*np.cos(a)*f); Y=int(y+8+np.sin(a)*f+f*.2); (0<=X<v.w and 0<=Y<v.h) and v.add.__setitem__((Y,X),np.array([255,190,90.]))
DOORW=72
def bars(v,x0,y0,open_=0,plates=None):
    s=IRON; fix=[x for x in range(DOORW+9,IW-2,9)]
    p=Piece(IW,IH); p.rect(0,0,IW,3,s[2]).rect(0,IH-3,IW,3,s[2]); [p.rect(x,3,1,IH-6,s[3]).rect(x+1,3,1,IH-6,s[1]) for x in fix]; p.rect(DOORW,0,2,IH,s[3]).rect(DOORW,IH//2,IW-DOORW,1,s[2]); v.put(p,x0,y0,1,.7,.95)
    d=Piece(DOORW,IH-6); d.rect(0,0,DOORW,2,s[3]).rect(0,IH-8,DOORW,2,s[3]).rect(0,0,3,IH-6,s[3]).rect(DOORW-3,0,3,IH-6,s[3]); [d.rect(x,2,1,IH-10,s[3]).rect(x+1,2,1,IH-10,s[1]) for x in range(8,DOORW-6,8)]
    if not plates: d.rect(3,IH//2-4,DOORW-6,2,s[2]).rect(DOORW-9,IH//2-7,6,8,s[2]); d.px(DOORW-6,IH//2-3,WARM[2])
    v.put(d,x0-open_,y0+3,1,.75,1.)
    if plates:
        for i,(t,st) in enumerate(plates): plate(v,x0+8-open_,y0+13+i*24,57,t,st,seed=i+2)
def cell(v,x0,y0,k,lampon,man=None,cig=False,extras=True,flick=1.):
    v.put(back(IW,IH,k+3),x0,y0,.8,.55,.62); f=y0+IH; wx=x0+IW-34; w=Piece(22,18); w=window(); v.put(w,wx,y0+9,1,.4,.95); moon(v,wx+2,y0+25,f,-1)
    if extras: v.put(poster(k),x0+(10 if k%2 else 40),y0+16,.85,.6,.7); (k%3==0) and v.put(shelf(),x0+8,y0+36,.85,.6,.7); (k%3==1) and v.put(graffiti(k),x0+30,y0+42,.85,.5,.65); v.put(sink() if k%2 else toilet(),x0+4,f-(24 if k%2 else 18),.85,.6,.7)
    v.put(bed(k),x0+IW-49,f-24,.92,.7,.75)
    area=np.zeros((v.h,v.w)); area[y0:f,max(x0,0):x0+IW]=1
    if man: 
        body,hand=inmate(*man[:2],*(man[3:] or (0.,))); cx=x0+man[2]; v.put(body,cx-17,f-59,1.,.95,1.0); 
        if cig: CIG(v,cx+3,f-59+59-38+9-1)
    v.put(Piece(16,6).rect(7,0,2,2,IRON[2]).rect(2,2,12,2,IRON[3]).rect(3,4,10,2,WARM[4] if lampon else IRON[1]),x0+IW//2-8,y0,1,.2,3. if lampon else .8)
    if lampon: v.lamp(x0+IW//2,y0+3,128,WARML,area,k=1.55*flick)
    return (hand if man and man[0]=='grip' else None),(x0+(man[2] if man else 0)-17,f-59)
def front(v,x0,y0,k,name=None,mine=False,on=False):     # the walls between, the beam above with a name on it
    for x in(x0-DV,x0+IW): v.put(divider(IH,k*2+(x>x0)+2),x+1,y0,.95,.45,.9); v.put(Piece(2,IH).rect(0,0,2,IH,FRONT[0]),x+DV-1 if x<x0 else x,y0,.9,.4,.8)
    b=Piece(IW+DV,17,k); c=FRONT; b.rect(0,0,b.w,17,c[2]).rect(0,0,b.w,1,c[3]).rect(0,15,b.w,2,c[0]).blot(0,1,b.w,13,R('3a4353')[0],3,4); v.put(b,x0-DV//2,y0-17,.95,.45,.95)
def catwalk2(v,y): v.put(np.tile(catwalk(72).a,(1,v.w//72+1,1))[:,:v.w],0,y,1.,.8,1.)
def outside(states,poses=('bed',),z=4):
    v=View(240,135); x0,y0=66,22
    for j,on in((-1,0),(1,0)): X=x0+j*(IW+DV); cell(v,X,y0,5+j,False); bars(v,X,y0)
    cell(v,x0,y0,3,True,('bed',MAN,IW-24),cig=True); bars(v,x0,y0,plates=list(zip(('PLAY','SETTINGS','QUIT'),states)))
    [front(v,x0+j*(IW+DV),y0,5+j) for j in(-1,1)]; front(v,x0,y0,3,'YOU',True,True); v.put(np.tile(beam(72,8,4).a,(1,4,1))[:,:240],0,0,.8,.3,.7); catwalk2(v,y0+IH); v.put(slab(240,20,5,top=False),0,y0+IH+7,.8,.5,1.1); 
    # light falls out between the bars
    for k in range(18):
        y=y0+IH+k; 
        for x in range(x0-k,x0+IW+k): 
            if 0<=x<240 and int((x-x0-54)/(1+k*.02)+54)%9>1: v.lit[y,x]+=WARML*.5*(1-k/18)
    return v.out(z)
def scratch(v,t,x,y,on,seed=1):       # cut into the wall by hand
    r=np.random.default_rng(seed); c=np.array([206,212,214.]) if on else np.array([116,126,140.]); w0=x
    for ch in t:
        jy=int(r.integers(-1,2)) if r.random()<.5 else 0
        for j,row in enumerate(GL[ch]):
            for i,p in enumerate(row):
                if p!='#': continue
                Y,X=y+j+jy,x+i; q=c*r.uniform(.72,1.1); 
                if r.random()<.07: continue
                v.im[Y,X]=q; v.g[Y,X]=.8 if on else .5; v.am[Y,X]=1.9 if on else 1.1; v.im[Y+1,X+1]=v.im[Y+1,X+1] if GL[ch][min(j+1,12)][min(i+1,len(row)-1)]=='#' else np.array(CON[0])*.8
        x+=len(GL[ch][0])+1
    if on:
        for n in range(2):
            for X in range(w0-3+n*3,x+3-n*5): Y=y+13+n*2+int(round(.6*np.sin(X*.3+n))); (r.random()<.92) and (v.im.__setitem__((Y,X),c*r.uniform(.7,1.)),v.g.__setitem__((Y,X),.8),v.am.__setitem__((Y,X),1.7))
        for _ in range(9): X,Y=int(r.integers(w0,x)),int(y+17+r.exponential(7)); v.add[min(Y,v.h-1),X]+=np.array([52,54,58.])
def inside(lines,z=6,cigfloor=True):
    v=View(160,90); IWs=150; x0,y0=5,-6; H_=IH; f=y0+H_-0
    v.put(back(160,96,4),0,y0,.92,.6,.78); f=84; v.put(Piece(160,8).rect(0,0,160,1,CON[3]).rect(0,1,160,7,CON[1]),0,f,1,.8,1.)
    v.put(window(),122,8,1,.4,1.); moon(v,124,24,f,-1); v.put(poster(0),97,10,.9,.65,.8); v.put(bed(3),108,f-24,1,.8,.85)
    v.put(sink(),7,f-24,1,.75,.85); m=Piece(15,17); m.rect(0,0,15,17,IRON[3]).rect(1,1,13,15,(86,104,122)).line(3,11,10,3,(150,170,186)).line(5,13,12,5,(120,140,158)); m.line(9,15,13,9,IRON[1]); v.put(m,6,f-46,1,.7,1.1)
    v.put(np.concatenate([pipes(72,1).a]*3,1)[2:9,:160],0,0,.9,.5,.8); v.put(toilet(),28,f-18,1,.75,.85,flip=True)
    tp=Piece(6,9).rect(0,0,6,1,IRON[3]).rect(1,1,4,4,WHITE[3]).rect(1,5,2,4,WHITE[2]); v.put(tp,43,f-25,1,.8,.9)
    cr=Piece(22,12,3).rect(0,0,22,12,RUST[1]).rect(0,0,22,1,RUST[2]).rect(0,5,22,1,RUST[0]).rect(1,0,1,12,RUST[0]).rect(20,0,1,12,RUST[0]); v.put(cr,54,f-12,.8,.75,.9)
    q=Piece(16,12); q.line(12,0,9,4,IRON[4]); q.rect(0,4,16,8,(64,70,78)).rect(0,4,16,1,(98,106,116)).rect(2,6,5,5,IRON[1]).rect(3,7,3,3,IRON[3]).rect(9,6,5,2,WARM[2]).rect(9,9,1,1,WARM[1]).rect(12,9,1,1,WARM[1]); v.put(q,57,f-24,1,.85,1.)
    v.put(graffiti(0),4,14,.8,.55,.75); sh=shelf(); v.put(sh,137,34,1,.75,.85)
    for a,b,k in((119,31,0),(126,32,1)): v.put(Piece(6,7).rect(0,0,6,7,WHITE[3]).rect(1,1,4,4,[(90,120,96),(150,96,80)][k]).rect(2,2,2,2,[(214,170,130),(60,60,74)][k]),a,b,1,.7,.85)
    bl=Piece(20,13); bl.rect(0,0,20,9,R('45534b')[0]).rect(0,0,20,1,R('71827a')[0]).rect(4,0,1,9,R('2f3a35')[0]).rect(12,0,1,9,R('2f3a35')[0]); [bl.rect(x,9,2,1+x%3,R('45534b')[0]) for x in range(0,20,3)]; v.put(bl,132,f-16,1,.8,.85)
    [v.put(Piece(6,5).rect(1,0,3,3,(46,40,40)).rect(1,3,5,2,(30,27,30)),a,f-5,1,.8,1.2) for a in(121,128)]
    ck=Piece(20,30,5); ck.crack(8,0,24,CON[0]); v.put(ck,78,60,1,.5,.6)
    for i,(t,on) in enumerate(lines): scratch(v,t,30,8+i*21,on,seed=i+3)
    body,_=inmate('cross' if cigfloor else 'cross',MAN); v.put(body,105-17,f-59+1,.92,.78,1.1)
    if cigfloor: v.add[f+3,84:87]+=np.array([170,166,156.]); v.add[f+3,87]=(255,120,30); [v.add.__setitem__((f+1-k,88+int(round(1.8*np.sin(k*.4)))),np.array([52,54,62.])*(1-k/20)) for k in range(18)]
    v.lamp(76,-16,175,WARML,k=1.75); return v.out(z)
SM=dict(FONT); SM.update({'Y':['101','101','010','010','010'],'M':['10001','11011','10101','10001','10001'],'W':['10001','10001','10101','11011','10001'],'P':['111','101','111','100','100'],'X':['101','101','010','101','101'],'Z':['111','001','010','100','111'],'V':['101','101','101','101','010'],'J':['001','001','001','101','111'],'Q':['111','101','101','111','001'],'N':['1001','1101','1011','1001','1001'],'D':['110','101','101','101','110'],'O':['111','101','101','101','111']})
def tag(v,x0,y0,t,mine):       # a name on four bars of the door
    w=25; x=x0+24; y=y0+7; s_=STEEL; p=Piece(w,9,len(t)); p.rect(0,0,w,9,(34,36,46)).rect(0,0,w,1,s_[3]).rect(0,8,w,1,s_[0]); v.lit[y:y+9,x:x+w]=0; v.put(p,x,y,1,0,1.7)
    c=(255,146,56) if mine else (240,226,190); X=x+(w-sum(len(SM[ch][0])+1 for ch in t)+1)//2
    for ch in t:
        for b,row in enumerate(SM[ch]):
            for a,q in enumerate(row):
                if q=='1': v.im[y+2+b,X+a]=c; v.g[y+2+b,X+a]=0; v.am[y+2+b,X+a]=2.4
        X+=len(SM[ch][0])+1
def lobby(code,z=2,sel='Start'):
    v=View(480,270); names=['TUKYO','REX','MOOSE','DANI','GRIM',None,None,None]; ps=[('stand',MAN,50),('grip',12,30),('cheer',31,66,1.2),('bed',9,IW-24),('cross',25,44)]; hands=[]
    v.put(np.tile(beam(72,6,4).a,(1,8,1))[:,:480],0,-4,.9,.4,.8); X=[6+i*(IW+DV) for i in range(4)]; v.put(Piece(480,270).rect(0,0,480,270,FRONT[1]),0,0,.8,.4,.8)
    for i in range(8):
        x0,y0=X[i%4],18+144*(i//4); on=i<5; man=list(ps[i]) if on else None
        if man and man[0]=='stand': man[0]='cross'
        hand,at=cell(v,x0,y0,i+2,on,man); bars(v,x0,y0)
        if hand is not None: v.put(hand,*at,1,.8,1.)
    for i in range(8): front(v,X[i%4],18+144*(i//4),i+1,names[i],i==0,i<5)
    v.put(np.tile(beam(72,52,4).a,(1,8,1))[:,:480],0,110,1.,.5,1.05); catwalk2(v,108); catwalk2(v,252); v.put(slab(480,18,5,top=False),0,258,1,.5,1.3)
    for i,t in enumerate(('START','INVITE','CUSTOMIZE','LEAVE')):
        on=t==sel.upper(); word=code if on and t=='INVITE' else t; plate(v,X[i]+IW//2-39,133,78,word,'hover' if on else 'idle',seed=i+3,dim=2.0,am=1.7)
    for i in range(5): tag(v,X[i%4],18+144*(i//4),names[i],i==0)
    return v.out(z)
MAN=22
if __name__=='__main__':
    outside(('hover','idle','idle')).save('cell_1_outside.png')
    o=Image.new('RGB',(960,300),(14,16,22))
    for n,st in enumerate(('idle','hover','press')): o.paste(outside((st,'idle','idle')).crop((276,100,580,220)),(12+n*316,60)); 
    lab=View(320,16); lab.im[:]=(38,38,38); [lab.text(t,4+n*105,2,(255,255,255),0,2.) for n,t in enumerate(('Not on it','On it','Pressed'))]; o.paste(lab.out(3),(0,2)); o=o.crop((0,0,960,196)); o.save('cell_1_buttons.png')
    inside([('Host',True),('Join',False),('Customize',False)]).save('cell_2_inside.png'); inside([('Code:',False),('7KQ4',True)]).save('cell_2_join.png'); lobby('7KQ4XB').save('cell_3_lobby.png'); a=lobby('7KQ4XB',sel='INVITE'); b=lobby('7KQ4XB'); o=Image.new('RGB',(1000,88),(14,16,22)); box=(250,250,470,300); o.paste(b.crop(box).resize((440,100),0).crop((0,6,440,94)),(20,0)); o.paste(a.crop(box).resize((440,100),0).crop((0,6,440,94)),(520,0)); o.save('cell_3_invite.png')
