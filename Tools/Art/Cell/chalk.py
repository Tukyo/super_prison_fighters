import numpy as np
from PIL import Image
from scipy import ndimage as nd
S=''
im=np.asarray(Image.open(S+'bare.png').convert('RGB')).astype(float)[6::12,6::12]; H,W=im.shape[:2]
lum=im@np.array([.3,.59,.11]); light=nd.median_filter(lum,9); light=nd.gaussian_filter(light,4); light=light/np.percentile(light[8:50,20:95],80)
joint=lum<nd.median_filter(lum,7)*.88
rng=np.random.default_rng(4); fine=rng.random((H,W)); rough=nd.gaussian_filter(rng.random((H,W)),.8); rough=(rough-rough.min())/np.ptp(rough); grain=.45*fine+.55*rough
G={}
for l in open(S+'glyphs.txt'):
    p=l.rstrip('\n').split('|'); G[p[0]]=(int(p[1]),[[tuple(map(int,q.split(','))) for q in g.split()] for g in p[2:]])
POS=dict(Host=(30,8),Join=(30,29),Customize=(29,50),BACK=(7,30))
def pressure_font(on):
    P=np.zeros((H,W))
    for t,(x0,y0) in POS.items():
        h,gl=G[t]; r=np.random.default_rng(len(t)*7)
        for i,g in enumerate(gl):
            dy=0 if h<7 else r.integers(-1,2)
            for x,y in g: P[y0+h-1-y+dy,x0+x]=max(P[y0+h-1-y+dy,x0+x],(1. if t==on else .72))
    return P
# by hand: strokes of a real stick of chalk
L={'H':[[(0,0),(.3,10)],[(5,-.5),(5.4,10)],[(0,5.2),(5.4,4.6)]],'O':[[(3,0),(.6,2),(0,5.5),(1.6,9.4),(4.4,9.6),(6,6),(5.6,2),(3.6,.1),(2.4,.3)]],'S':[[(5.2,1),(3,0),(.7,1.6),(1.2,4),(4.4,5.4),(5.2,8),(3,10),(0,9)]],'T':[[(0,.4),(6.2,0)],[(3.2,.2),(3,10)]],'J':[[(1.6,.2),(5.6,0)],[(4,0),(4,8),(2.4,10),(.2,8.4)]],'I':[[(1,0),(1.2,10)]],'N':[[(0,10),(.2,0),(5,10),(5.3,-.2)]],'C':[[(5.4,1.6),(3.4,0),(.8,2),(0,5.4),(1.2,9),(3.6,10),(5.6,8.6)]],'U':[[(0,0),(.2,7.6),(2,10),(4.6,9),(5.2,0)]],'M':[[(0,10),(.6,0),(3.4,6),(6.2,0),(6.8,10)]],'Z':[[(0,.3),(5.2,0),(.2,9.8),(5.6,9.6)]],'E':[[(5,.2),(.2,.4),(0,9.8),(5.2,9.6)],[(.1,5),(4,4.8)]]}
def stroke(P,pts,w,a):
    yy,xx=np.mgrid[0:H,0:W]; 
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        dx,dy=x1-x0,y1-y0; t=np.clip(((xx-x0)*dx+(yy-y0)*dy)/max(1e-6,dx*dx+dy*dy),0,1); d=np.hypot(xx-x0-t*dx,yy-y0-t*dy); P[:]=np.maximum(P,a*np.clip(w+.5-d,0,1))
def pressure_hand(on):
    P=np.zeros((H,W)); r=np.random.default_rng(2)
    for t in('Host','Join','Customize'):
        x,y=POS[t]; x+=0; a=1. if t==on else .74
        for i,ch in enumerate(t.upper()):
            q=L[ch]; oy=r.uniform(-.7,.7)+(-.25*i if t!='Customize' else -.1*i); sl=r.uniform(-.06,.06)
            k=.86 if t=='Customize' else 1.
            for s in q: stroke(P,[(x+px*k+sl*(5-py)+r.uniform(-.25,.25),y+1+py+oy+r.uniform(-.25,.25)) for px,py in s],.62,a)
            x+=max(px for s in q for px,_ in s)*k+(1.9 if t=='Customize' else 2.6)
    B=pressure_font(on); m=np.zeros_like(P); m[28:37,5:24]=1; return np.maximum(P,B*m)
def underline(P,x0,x1,y,a=1.):
    n=40; xs=np.linspace(x0,x1,n); stroke(P,[(x,y-1.6*(i/n)+.5*np.sin(i*.35)) for i,x in enumerate(xs)],.55,a); xs=np.linspace(x1,x0+6,n); stroke(P,[(x,y-1+2.6*(i/n)+.5*np.sin(i*.3+1)) for i,x in enumerate(xs)],.4,a*.85)
def draw(P):
    o=im.copy(); chalk=np.array([226,228,226.])
    lit=np.clip(light,.35,1.25)[...,None]
    cover=np.clip(P*1.25-(grain-.35)*.75,0,1)*(P>.05); small=np.zeros_like(joint); small[27:38,4:25]=1; cover[joint&~small]*=.22; cover[small&(P>.05)]=np.maximum(cover[small&(P>.05)],.5)
    dust=nd.gaussian_filter(P,1.5)*.16*(grain>.45)         # rubbed off around it
    c=np.maximum(np.minimum(cover,.94),dust)[...,None]
    c=np.round(c*8)/8
    return o*(1-c)+(chalk*np.clip(lit*.82,0,1))*c
A=pressure_font('Host'); underline(A,27,62,22)
B=pressure_hand('Host'); underline(B,27,62,22.5)
for n,P in(('A',A),('B',B)): Image.fromarray(np.clip(draw(P),0,255).astype(np.uint8)).resize((W*12,H*12),0).save(S+f'chalk_{n}.png')
a,b=(Image.open(S+f'chalk_{n}.png').resize((960,540),0) for n in 'AB'); c=Image.new('RGB',(960,1090)); c.paste(a,(0,0)); c.paste(b,(0,550)); c.save(S+'nn.png')
