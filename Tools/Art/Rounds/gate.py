# The gate that closes between rounds, with the chalkboard on chains. python Tools/Art/Rounds/gate.py <screenshot of the arena, 1920x1080>
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(__file__),'..','Cell'))
import numpy as np
from PIL import Image
from scipy import ndimage as nd
import hand
W,H=960,540
def stroke(P,pts,w,a):                                                        # hand.stroke, but only around the line, which is much faster
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        l,t=max(0,int(min(x0,x1)-w-2)),max(0,int(min(y0,y1)-w-2)); q=P[t:int(max(y0,y1)+w+3),l:int(max(x0,x1)+w+3)]; yy,xx=np.mgrid[0:q.shape[0],0:q.shape[1]]; xx=xx+l; yy=yy+t; dx,dy=x1-x0,y1-y0
        u=np.clip(((xx-x0)*dx+(yy-y0)*dy)/max(1e-6,dx*dx+dy*dy),0,1); q[:]=np.maximum(q,a*np.clip(w+.5-np.hypot(xx-x0-u*dx,yy-y0-u*dy),0,1))
hand.stroke=stroke
C=lambda t:[np.array([int(h[i:i+2],16) for i in(0,2,4)],float) for h in t.split()]
IRON=C('0f1218 1d222b 313845 4c5564 747f90'); STEEL=C('1b1d24 333742 525866 7c8494 b4bcc8'); RUST=C('3a1e14 6a3520 8f4a28 b5673a')
rng=np.random.default_rng(7)
noise=lambda s,seed:(lambda n:(n-n.min())/np.ptp(n))(nd.gaussian_filter(np.random.default_rng(seed).random((H,W)),s))
im=np.asarray(Image.open(sys.argv[1]).convert('RGB').resize((W,H),0)).astype(float)
grey=im.mean(2,keepdims=True); im=(im*.75+grey*.25)*.34                  # the prison behind it, in the dark
FINE,ROUGH=noise(.7,1),noise(5,2)
def shadow(mask,dx,dy,k): 
    m=nd.shift(mask.astype(float),(dy,dx),order=0); im[:]*=1-k*nd.gaussian_filter(m,1.2)[...,None]
layer=np.zeros((H,W,3)); solid=np.zeros((H,W),bool)
def rect(x,y,w,h,c): layer[max(0,y):y+h,max(0,x):x+w]=c; solid[max(0,y):y+h,max(0,x):x+w]=True
def upright(x,w,ramp):                                                        # a round bar, lit from the front left
    for i in range(w):
        t=(i+.5)/w; k=0 if t>.9 else 1 if t>.68 or t<.07 else 4 if .2<t<.34 else 3 if t<.46 else 2
        rect(x+i,0,1,H,ramp[k])
def rail(y,h,ramp):
    rect(0,y,W,h,ramp[2]); rect(0,y,W,2,ramp[4]); rect(0,y+2,W,2,ramp[3]); rect(0,y+h-3,W,3,ramp[1]); rect(0,y+h-1,W,1,ramp[0])
def bolt(x,y): rect(x-2,y-2,5,5,IRON[0]); rect(x-2,y-2,4,4,STEEL[3]); rect(x-2,y-2,2,2,STEEL[4]); rect(x,y,2,2,STEEL[2])
for side in(-1,1):
    for k in range(12):
        x=480+side*(34+k*40)-6
        if -12<x<W: upright(x,12,IRON)
for y,h in((0,20),(150,14),(376,14),(520,20)): rail(y,h,STEEL)
for x in(458,481): upright(x,21,STEEL)                                        # where the halves meet
rect(479,0,2,H,IRON[0])
for y in(157,383):
    for side in(-1,1):
        for k in range(12): bolt(480+side*(34+k*40),y)
    for x in(468,491): bolt(x,y)
rust=(ROUGH>.63)&(FINE>.46); streak=nd.maximum_filter1d((noise(1.1,5)>.8)&(ROUGH>.55),14,axis=0,origin=-6)&(FINE>.5)
layer[(rust|streak)&solid]=layer[(rust|streak)&solid]*.35+RUST[2]*.55
shadow(solid,5,6,.75)
# light: a lamp above the board
yy,xx=np.mgrid[0:H,0:W]; BX,BY,BW,BH=270,112,420,300
cone=np.clip(1-np.abs(xx-480)/(70+(yy-24)*.95),0,1)*np.clip(1-(yy-24)/560,0,1)*(yy>24); light=.42+1.0*np.sqrt(cone)
light=np.round(light*14+(np.indices((H,W)).sum(0)%2)*.5)/14
warm=np.array([1.05,.98,.86]); cold=np.array([.8,.88,1.1]); tint=cold+(warm-cold)*np.clip(cone*1.6,0,1)[...,None]
im[solid]=(layer*light[...,None]*tint)[solid]; im=np.clip(im,0,255)
def paste(mask,col,k=1.): im[mask]=np.clip(col*light[...,None]*tint*k,0,255)[mask]
# chains
ch=np.zeros((H,W),bool); cc=np.zeros((H,W,3))
def chain(x,y1):                                                              # links seen from the front and from the side, in turn
    for front in(False,True):
        for y in range(-10 if front else 2,y1,24):
            for j in range(16):
                for i in range(-5 if front else -1,6 if front else 2):
                    if not 0<=y+j<y1: continue
                    edge=abs(i)>=3 or j<3 or j>12
                    corner=abs(i)==5 and j in(0,1,14,15) or abs(i)==4 and j in(0,15)
                    if front and (not edge or corner): continue
                    ch[y+j,x+i]=True; cc[y+j,x+i]=(STEEL[4] if i in(-4,-5) or j<1 else STEEL[1] if i in(3,5) or j>13 else STEEL[3]) if front else (STEEL[3],STEEL[2],STEEL[0])[i+1]
for x in(BX+34,BX+BW-35): chain(x,BY+4)
shadow(ch,6,7,.6); paste(ch,cc,1.05)
# the board
bd=np.zeros((H,W),bool); bd[BY:BY+BH,BX:BX+BW]=True
for a in(0,1,2):
    for b in range(3-a): bd[BY+a,[BX+b,BX+BW-1-b]]=False; bd[BY+BH-1-a,[BX+b,BX+BW-1-b]]=False
shadow(bd,9,12,.8); F=13; bc=np.zeros((H,W,3)); bc[bd]=STEEL[2]
e=np.minimum(np.minimum(xx-BX,BX+BW-1-xx),np.minimum(yy-BY,BY+BH-1-yy)); top=(yy-BY==e)|(xx-BX==e)
bc[bd&(e<2)&top]=STEEL[4]; bc[bd&(e<2)&~top]=STEEL[0]; bc[bd&(e>=F-3)&(e<F)&top]=STEEL[0]; bc[bd&(e>=F-3)&(e<F)&~top]=STEEL[3]
fr=bd&(e<F); r2=fr&(noise(4,9)>.6)&(FINE>.45); bc[r2]=bc[r2]*.35+RUST[2]*.55; bc[fr&(FINE>.74)]*=.8
slate=bd&(e>=F); wipe=noise(1.,11); wipe=nd.gaussian_filter(np.random.default_rng(12).random((H,W)),(3,26)); wipe=(wipe-wipe.min())/np.ptp(wipe)
s=np.array([37,46,45.])[None,None]*(.86+.3*FINE[...,None]); haze=np.clip((wipe-.45)*1.4,0,.5)*(.5+FINE*.6); haze=np.round(haze*10)/10
s=s+haze[...,None]*np.array([62,66,64.]); s*=np.where((e>=F)&(e<F+5)&top,.6,1.)[...,None]; bc[slate]=s[slate]
paste(bd,bc,1.); 
B=[(BX+7,BY+7),(BX+BW-8,BY+7),(BX+7,BY+BH-8),(BX+BW-8,BY+BH-8),(BX+34,BY+6),(BX+BW-35,BY+6)]
bm=np.zeros((H,W),bool); solid[:]=False; [bolt(x,y) for x,y in B]; paste(solid,layer,1.1)
# chalk
def chalk(P,col,k=1.):
    grain=.5*FINE+.5*noise(.8,21); v=np.clip(P*1.35-(grain-.3)*.95,0,1)*(P>.05); dust=nd.gaussian_filter(P,2.2)*.2*(FINE>.5); v=np.round(np.maximum(np.minimum(v,.95),dust)*8)[...,None]/8
    im[:]=im*(1-v)+np.array(col,float)*np.clip(light,.5,1.15)[...,None]*k*v
def wr(t,x,y,size,w,col,seed,right=False,k=1.):
    P=np.zeros((H,W)); end=hand.write(P,t,x,y,size=size,w=w,seed=seed)
    if right: P[:]=0; hand.write(P,t,x-(end-x),y,size=size,w=w,seed=seed)
    chalk(P,col,k); return end
WHITE=(236,238,234)
def marks(x,y,n,col,new=False,seed=0):
    r=np.random.default_rng(seed); h=30; J=lambda a:r.uniform(-a,a)
    for k in range(min(n,4)):
        P=np.zeros((H,W)); a=(x+k*13+J(1.5),y+J(2)); b=(x+k*13+J(2.5)-1,y+h+J(2)); m=((a[0]+b[0])/2+J(1),(a[1]+b[1])/2); last=new and k==n-1
        hand.stroke(P,[a,m,b],2.1 if last else 1.6,1.); chalk(P,WHITE if last else col,1.12 if last else .92)
        if last:
            for _ in range(46):
                dx,dy=int(b[0]+r.normal(0,5)),int(b[1]+abs(r.normal(0,16)))
                if dy<BY+BH-F: im[dy,dx]=np.array(WHITE)*r.uniform(.45,.95)
    if n==5: P=np.zeros((H,W)); hand.stroke(P,[(x-9,y+h-6),(x+20,y+h/2),(x+49,y+4)],1.8,1.); chalk(P,col)
wr('ROUND 7',BX+BW/2-41,BY+24,1.25,.75,WHITE,3,k=.72)
P=np.zeros((H,W)); hand.under(P,BX+BW/2-46,BX+BW/2+42,BY+44,.8); chalk(P,WHITE,.6)
rows=[('TUKYO',3,(150,226,120)),('RICO',2,(244,164,92)),('BONES',1,(232,226,212)),('SLIM',0,(240,140,184))]
for i,(n,w,c) in enumerate(rows): y=BY+64+i*52; wr(n,BX+178,y+3,2.35,1.35,c,30+i,True,1. if i==0 else .9); marks(BX+222,y,w,c,i==0,50+i)
# tray with chalk and the eraser
solid[:]=False; rect(BX+24,BY+BH-7,BW-48,4,STEEL[3]); rect(BX+24,BY+BH-3,BW-48,6,STEEL[1]); rect(BX+24,BY+BH+2,BW-48,1,STEEL[0])
rect(BX+300,BY+BH-16,34,5,C('8a5a34')[0]); rect(BX+300,BY+BH-16,34,1,C('b98150')[0]); rect(BX+300,BY+BH-11,34,4,C('4a4a50')[0])
for x,w,c in((252,15,WHITE),(273,9,(240,164,110)),(100,12,(150,200,230))): rect(BX+x,BY+BH-10,w,3,np.array(c,float)); rect(BX+x,BY+BH-8,w,1,np.array(c)*.7)
paste(solid,layer,1.05)
# the lamp
solid[:]=False; rect(478,18,4,8,IRON[2]); [rect(480-w,26+i,2*w,1,STEEL[3] if i<2 else STEEL[2]) for i,w in enumerate((8,11,15,18,21,23))]; rect(459,32,42,3,np.array([255,240,205.])/1.3); im[solid]=np.clip(layer*1.3,0,255)[solid]
g=np.exp(-(((xx-480)/60.)**2+((yy-36)/26.)**2))*(yy>33); im+=g[...,None]*np.array([70,60,40.])
Image.fromarray(np.clip(im,0,255).astype(np.uint8)).resize((1920,1080),0).save('Tools/Output/gate.png')
