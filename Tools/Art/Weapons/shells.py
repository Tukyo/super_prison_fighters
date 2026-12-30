import numpy as np
from PIL import Image,ImageDraw,ImageFont
H=lambda s:tuple(int(s[i:i+2],16) for i in(0,2,4)); BR,BM,BD='F2C75C','C08A30','6E4716'      # brass
A=[[BR,BM]]; B=[[BR,BR,BD]]                                                    # two shells: 2 and 3 pixels
def turn(p,n):
    a=np.array(p,object)
    return np.rot90(a,n).tolist()
def mag(n):       # 3 wide, 6 high: a hole in its side for every 3 bullets
    f,m,d,k='7F8899','474D5B','2A2E38','14161C'; rows=[[BR if n else None,BR if n else None,None]]
    for i in range(4): rows.append([f if i==0 else m,BM if n>i*3 else k,d])
    return rows+[['5A6273','5A6273',d]]
GUN=[l.split() for l in open('gun.txt').read().split('\n')[1:9]]; GUN=[[None if c=='......' else c for c in r] for r in GUN]
def gun(state):
    g=[[None]*13 for _ in range(12)]
    for y,r in enumerate(GUN):
        for x,c in enumerate(r):
            if not c: continue
            back=2 if state=='empty' and y<2 else 0
            g[y+1][x+2-back]=c
    if state=='empty': g[2][10]=g[2][11]='474D5B'; g[2][12]=None       # the barrel shows
    if state=='out': g[8][2]=g[8][3]=g[8][4]='0C0A09'
    return g
def put(im,p,x,y,k=1.):
    for j,r in enumerate(p):
        for i,c in enumerate(r):
            if c and 0<=y+j<im.shape[0] and 0<=x+i<im.shape[1]: im[y+j,x+i]=np.clip(np.array(H(c))*k,0,255)
# ---- big, on the wall's color
W1,H1=150,34; top=np.full((H1,W1,3),(38,40,48.)); X=5
for n in range(2): put(top,turn(A,n),6+n*7,8)
for n in range(2): put(top,turn(B,n),6+n*7,20)
for i,n in enumerate((12,5,0)): put(top,mag(n),33+i*10,9)
for n in (0,1): put(top,turn(mag(12),n),33+n*12,20) if n else None
for i,s in enumerate(('ready','empty','out')): put(top,gun(s),70+i*26,10)
put(top,mag(5),70+2*26+4,23)
# ---- in the arena, real pixels
im=np.asarray(Image.open('arena_px.png').convert('RGB')).astype(float)[438:516,415:605].copy(); fl=504-438; rng=np.random.default_rng(9)
def scene(gx,gy,S,seed):      # the ejection port, chaotic arcs, and a floor full of them
    r=np.random.default_rng(seed); pile=np.zeros(im.shape[1],int)
    for _ in range(34):
        x=int(gx-10+r.normal(0,13)); n=r.integers(0,2) if r.random()<.35 else 0; p=turn(S,n); w=len(p[0]); h=len(p)
        if x<1 or x+w>=im.shape[1]: continue
        y=fl-pile[x:x+w].max()-h; put(im,p,x,y,r.uniform(.7,1.)); pile[x:x+w]=pile[x:x+w].max()+h
    for t,(vx,vy) in zip((2,5,8,11,14),((-1.6,-3.6),(-2.4,-2.8),(-.7,-4.3),(-1.9,-3.1),(-1.2,-2.3))): put(im,turn(S,t%2),int(gx+vx*t),min(fl-3,int(gy+vy*t+.21*t*t)),1.05)
    return pile
def show(x,y): return x-415,y-438
gx,gy=show(380+76,472); p1=scene(gx,gy,A,3); gx2,gy2=show(380+205,472); p2=scene(gx2,gy2,B,5)
for x,n,t in((gx+14,5,1),(gx2-34,0,0),(gx2+9,8,1)): m=turn(mag(n),t); put(im,m,x,fl-len(m),.92)
put(im,mag(7),gx+1,gy+13,1.)
z1,z2=10,8; a=Image.fromarray(top.astype(np.uint8)).resize((W1*z1,H1*z1),0); b=Image.fromarray(np.clip(im,0,255).astype(np.uint8)).resize((im.shape[1]*z2,im.shape[0]*z2),0)
o=Image.new('RGB',(max(a.width,b.width),a.height+b.height+40),(20,21,26)); o.paste(a,(0,0)); o.paste(b,(0,a.height+40)); d=ImageDraw.Draw(o)
try: f=ImageFont.truetype('arial.ttf',19)
except OSError: f=ImageFont.load_default()
for x,y,t in((60,50,'Shell A: 2 pixels'),(60,172,'Shell B: 3 pixels'),(320,50,'Magazine: 12, 5 and 0 bullets left'),(700,50,'Pistol: ready'),(950,50,'Empty: slide back'),(1200,50,'Reloading'),(20,a.height+8,'In the arena, 4x: shell A on the left, shell B on the right')): d.text((x,y-20 if y<200 else y),t,font=f,fill=(225,225,220))
o.save('shells.png')
