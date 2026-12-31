# Cards the inmates made: notebook paper, tape around the edges, a pen and a few colored pencils. python Tools/run.py Art/Cards/handmade.py
import numpy as np, os
from PIL import Image, ImageDraw
from scipy import ndimage as nd
import hand
C=lambda t:np.array([[int(h[i:i+2],16) for i in(0,2,4)] for h in t.split()],float)
W,H=128,176; yy,xx=np.mgrid[0:H,0:W]; INK=C('23222e')[0]
TAPE=dict(white=C('8e8f96 c9cacf e6e7ea f7f7f8'),green=C('17502a 23793c 2f9a4c 5cc474'),red=C('6d1218 a51d22 cb2c2d ea5c50'),orange=C('8a4208 c9680f ec8a1e ffb95a'),purple=C('3d1a6b 5f2b9e 7f42c6 ad7be8'))
def poly(pts): im=Image.new('1',(W,H)); ImageDraw.Draw(im).polygon([(round(x),round(y)) for x,y in pts],fill=1); return np.asarray(im).copy()
def stroke(P,pts,w,a): # hand.stroke, but only around the line, which is much faster
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        l,t=max(0,int(min(x0,x1)-w-2)),max(0,int(min(y0,y1)-w-2)); q=P[t:max(0,int(max(y0,y1)+w+3)),l:max(0,int(max(x0,x1)+w+3))]
        if not q.size: continue
        v,u=np.mgrid[0:q.shape[0],0:q.shape[1]]; u=u+l; v=v+t; dx,dy=x1-x0,y1-y0; k=np.clip(((u-x0)*dx+(v-y0)*dy)/max(1e-6,dx*dx+dy*dy),0,1); q[:]=np.maximum(q,a*np.clip(w+.5-np.hypot(u-x0-k*dx,v-y0-k*dy),0,1))
hand.stroke=stroke
hand.HAND=dict(hand.HAND,I=[hand.s((1.1,0),(1.3,10))]); wide=hand.width; hand.width=lambda ch:2.5 if ch=='I' else wide(ch)          # or it gets lost between its neighbours
def pen(im,strokes,w=.75,col=INK): # solid pixels, no soft edges
    P=np.zeros((H,W))
    for s in strokes: hand.stroke(P,hand.smooth(s,3) if len(s)>2 else s,w,1.)
    im[P>=.5]=col
def write(im,t,y,size,w,seed,x=None,col=INK,gap=2.4):
    P=np.zeros((H,W)); e=hand.write(np.zeros((H,W)),t,0,0,size=size,w=w,seed=seed,gap=gap); x=(W-e)/2 if x is None else x
    hand.write(P,t,x,y,size=size,w=w,seed=seed,gap=gap); im[P>=.5]=col
def fit(im,t,y,size,w,seed): # smaller when it's too long for the paper
    e=hand.write(np.zeros((H,W)),t,0,0,size=size,w=w,seed=seed,gap=2.4); k=min(1.,99/e); write(im,t,y+(1-k)*5*size,size*k,w*max(k,.86),seed)
def hatch(im,shape,col,step=4,w=.55,seed=1): # colored in with a pencil, not quite inside the lines
    r=np.random.default_rng(seed); m=nd.binary_dilation(poly(shape)); P=np.zeros((H,W))
    for k in range(-H,W+H,step): a=r.uniform(-.7,.7); hand.stroke(P,[(k+a,H),(k+H*.62+a+r.uniform(-2,2),0)],w,1.)
    im[(P>=.5)&m]=col
PAPER=C('ebe6d6')[0]; BROWN,GREY,RED,GOLD,GREEN=C('b07a48 8d97a8 c8393a d9a23a 6f9a4e'); BLOOD=C('b8232c')[0]
FY,FX=np.mgrid[0:H+12,0:W+12]
FACETS=np.argmin(np.stack([(FX-a)**2+(FY-b)**2 for a,b in np.random.default_rng(4).uniform((-4,-4),(W+16,H+16),(260,2))]),0); LUCK=np.random.default_rng(6).random(260)
def foil(tx,ty): # a crumpled wrapper: every fold catches another color, by how the card is turned
    hue=C('ff8fa8 ffc07a f6ee8e 98eaa0 8fdcf2 a3aeff e0a0ff'); k=LUCK[FACETS]; x0=np.array([FX[FACETS==i].mean() if (FACETS==i).any() else 0 for i in range(260)]) if not MIDDLES else MIDDLES[0]; MIDDLES or MIDDLES.append(x0)
    v=(FX*.35+x0[FACETS]*.65)*.0085+FY*.0062+tx*.9+ty*.6+(k-.5)*.10; c=hue[np.floor((v%1)*7).astype(int)]; silver=C('dfe4ee')[0]; b=(k*2.7+tx*1.3+ty*.9)%1
    edge=(FACETS!=np.roll(FACETS,1,0))|(FACETS!=np.roll(FACETS,1,1)); o=np.where((b>.90)[...,None],255.,np.where((b>.62)[...,None],c*.55+silver*.45,np.where((b>.24)[...,None],c*.85+silver*.1,c*.62+C('4c5468')[0]*.25)))
    return np.where((edge&(b>.45))[...,None],o*.45+255*.55,o)
MIDDLES=[]
def circle(x,y,r,r2=None,n=9): t=np.arange(n)*2*np.pi/(n-1); return [(x+r*np.cos(q),y+(r2 or r)*np.sin(q)) for q in t]
def dot(im,x,y,r,col): im[np.hypot(xx-x,yy-y)<=r]=col
def man(im,x,y,limbs,face='dead',r=6.5,w=.85): # his head, then his body, arms and legs as lines
    im[np.hypot(xx-x,yy-y)<r-.5]=PAPER; pen(im,[circle(x,y,r)],.8); X,Y=int(x),int(y)
    if face=='dead':
        for ex in(X-4,X+1):
            for k in range(3): im[Y-3+k,ex+k]=INK; im[Y-3+k,ex+2-k]=INK
    else:
        for ex in(X-2,X+2): im[Y-2:Y,ex]=INK
    if face in('dead','sad'): pen(im,[[(x-2,y+4),(x,y+2.6),(x+2,y+4)]],.4)
    if face=='happy': pen(im,[[(x-3,y+1.5),(x,y+4),(x+3,y+1.5)]],.4)
    if face=='shock': im[Y+2:Y+5,X-1:X+2]=INK; im[Y+3,X]=PAPER
    pen(im,limbs,w)

def card(title,lines,picture,tape,seed=3,tilt=(0,0)):
    if title in DRAWN: im,a=[q.copy() for q in DRAWN[title]]; return finish(im,a,tape,seed,tilt)
    im=np.zeros((H,W,3)); a=np.zeros((H,W),bool); paper=poly([(5,6),(64,4),(122,6),(123,90),(121,170),(60,171),(6,169),(4,88)]); a|=paper; im[paper]=PAPER
    for y in range(20,H-8,11): im[paper&(yy==y)]=C('c3cfdc')[0]                                     # the lines of a notebook
    im[paper&(xx==20)]=C('dfa9a4')[0]
    picture(im); fit(im,title,17,1.,.95,seed)
    for i,l in enumerate(lines): fit(im,l,136+i*13-(len(lines)-1)*2,.78,.55,20+i+seed)
    DRAWN[title]=(im.copy(),a.copy()); return finish(im,a,tape,seed,tilt)
DRAWN={}
PAD=6; TW,TH=W+PAD*2,H+PAD*2
def finish(im,a,tape,seed,tilt):
    r=np.random.default_rng(seed*7+1); A=np.zeros((TH,TW),bool); A[PAD:-PAD,PAD:-PAD]=a; I=np.zeros((TH,TW,3)); I[PAD:-PAD,PAD:-PAD]=im; T=np.zeros((TH,TW),bool); shiny=tape is None; F=foil(*tilt) if shiny else None; tp=TAPE['white'] if shiny else tape; Y,X=np.mgrid[0:TH,0:TW]
    def strip(p,q,w,outer=0): # one piece, from p to q. Its cut ends are ragged, and its outer side is folded around the paper
        p,q=np.array(p,float)+PAD,np.array(q,float)+PAD; d=(q-p)/np.hypot(*(q-p)); n=np.array([-d[1],d[0]]); L=np.hypot(*(q-p)); u=(X-p[0])*d[0]+(Y-p[1])*d[1]; v=(X-p[0])*n[0]+(Y-p[1])*n[1]
        z=np.array([r.uniform(0,2.6) for _ in range(12)]); k=np.clip(((v/w+.5)*6).astype(int),0,5); m=(np.abs(v)<=w/2)&(u>=z[k])&(u<=L-z[k+6]); A[m]=True
        under=m&T; rim=under&~(np.roll(T,1,0)&np.roll(T,-1,0)&np.roll(T,1,1)&np.roll(T,-1,1)); T[m]=True      # the edge of the piece underneath shows through
        sh=np.roll(np.roll(m,1,0),1,1)&~m&A; I[sh]=I[sh]*.80
        if shiny: I[m]=F[m]; I[rim]=I[rim]*.72; I[m&(v>w/2-1)]=I[m&(v>w/2-1)]*.7; return
        mix=lambda a,b,k:a*(1-k)+b*k; I[m]=tp[2]; low=m&(v>w*.24); I[low]=mix(tp[2],tp[1],.45); g=m&(v>-w*.34)&(v<-w*.10); c=r.uniform(0,60); q=(u+c+v*.8)%61; I[g&(q<50)]=mix(tp[2],tp[3],.55); I[g&(q>8)&(q<34)&(v<-w*.2)]=mix(tp[2],tp[3],.95)     # flat, with one long shine
        for _ in range(r.integers(1,3)): # a crease, where it was pulled around
            c=r.uniform(L*.12,L*.88); s_=r.uniform(-1.4,1.4); e=m&(np.abs(u-c-v*s_)<.55); I[e]=mix(tp[2],tp[3],.6); I[np.roll(e,1,1)&m]=mix(tp[2],tp[1],.8)
        I[rim]=mix(tp[2],tp[0],.6); cut=m&((u<z[k]+1)|(u>L-z[k+6]-1)); I[cut]=mix(tp[2],tp[3],.6)
    J=lambda k:r.uniform(-k,k); w=lambda:r.uniform(10.6,12.4)
    sides=[lambda:strip((5+J(1.3),1-r.uniform(0,4)),(5+J(1.3),H-3+r.uniform(0,4)),w()),lambda:strip((W-6+J(1.3),H-3+r.uniform(0,4)),(W-6+J(1.3),1-r.uniform(0,4)),w())]; ends=[lambda:strip((-r.uniform(1,5),7+J(1.4)),(W+r.uniform(0,4),7+J(1.4)),w()),lambda:strip((-r.uniform(1,5),H-9+J(1.4)),(W+r.uniform(0,4),H-9+J(1.4)),w())]
    order=[sides[0],ends[0],sides[1],ends[1]] if seed%2 else [ends[1],sides[1],ends[0],sides[0]]; [f() for f in order]
    c=seed%4; x,y=((8,8),(W-9,8),(W-9,H-10),(8,H-10))[c]; t=np.radians((-45,45,135,225)[c]+J(14)); l=13+r.uniform(0,3); strip((x-l*np.cos(t),y-l*np.sin(t)),(x+l*np.cos(t),y+l*np.sin(t)),11)     # one more piece over the corner that kept coming loose
    return np.dstack([I,A*255.]).astype(np.uint8)

def steel_toes(im):
    boot=[(26,58),(24,90),(23,106),(25,110),(70,110),(74,107),(73,99),(66,94),(54,91),(48,86),(46,58)]; cap=[(58,92),(66,94),(73,99),(74,107),(70,110),(56,110)]
    hatch(im,boot,C('b07a48')[0],4,.75,1); im[poly(cap)]=PAPER; hatch(im,cap,C('8d97a8')[0],3,.75,2)
    im[poly([(22,109),(76,109),(76,115),(55,115),(54,112),(41,112),(40,115),(22,115)])]=INK
    pen(im,[[(26,58),(24,90),(23,107)],[(46,57),(47,84),(52,90),(63,93),(73,98),(75,108)],[(23,57),(36,55),(49,58)],[(24,63),(36,61),(48,63)],[(22,109),(76,109)],[(22,109),(22,115),(40,115)],[(40,115),(41,112)],[(41,112),(54,112)],[(54,112),(55,115)],[(55,115),(76,115)],[(76,109),(76,115)],[(58,92),(56,100),(57,109)]],1.)
    for k in range(4): pen(im,[[(42,68+k*5.4),(50,66+k*5.4+k*.6)]],.8)
    pen(im,[[(81,97),(87,93)],[(83,103),(91,103)],[(81,109),(87,113)]],.9)                                               # ouch
    dx,dy=-1,-10; Q=lambda *p:[(x+dx,y+dy) for x,y in p]; t=np.arange(9)*np.pi/4; pen(im,[Q(*[(101+6.5*np.cos(q),58+6.5*np.sin(q)) for q in t])],.8)      # and whoever was in the way
    for x0,y0 in((97,55),(102,57)):
        for k in range(3): im[y0+k+dy,x0+k+dx]=INK; im[y0+k+dy,x0+2-k+dx]=INK
    pen(im,[Q((98,62),(100,61),(102,62))],.4)
    pen(im,[Q((97,64),(92,72),(87,81)),Q((95,68),(103,73),(110,69)),Q((95,68),(87,66),(80,60)),Q((87,81),(95,84),(99,92)),Q((87,81),(80,82),(73,78))],.85)
    pen(im,[[(84,90),(79,82)],[(91,91),(88,83)],[(98,92),(97,86)]],.45)                                                      # where he came from

def buckshot(im):
    slide=[(13,70),(49,70),(49,81),(13,81)]; grip=[(15,81),(29,81),(27,103),(14,103)]
    hatch(im,slide,GREY,3,.75,3); hatch(im,grip,BROWN,3,.75,4)
    pen(im,[[(13,70),(49,70)],[(49,70),(49,81)],[(49,81),(13,81)],[(13,81),(13,70)],[(15,81),(14,103)],[(14,103),(27,103)],[(27,103),(29,81)],[(29,88),(36,89),(38,82)],[(46,67),(46,70)],[(18,72),(18,79)],[(22,72),(22,79)],[(26,72),(26,79)]],1.)
    fl=[(52,76),(58,66),(60,72),(69,66),(65,74),(74,77),(65,80),(68,88),(60,82),(57,88)]; hatch(im,fl,GOLD,3,.8,5); pen(im,[[a,b] for a,b in zip(fl,fl[1:]+fl[:1])],.7)
    body=[(91,62),(106,62),(109,95),(89,95)]; hatch(im,body,C('e08a3c')[0],4,.75,6); pen(im,[[a,b] for a,b in zip(body,body[1:]+body[:1])],.85)
    man(im,99,50,[[(91,66),(83,58),(80,50)],[(107,66),(113,58),(113,49)],[(93,95),(91,106),(87,116)],[(105,95),(107,106),(112,116)]],'shock',7.5)
    for x,y,q in((95,69,4.4),(104,75,3.6),(96,81,4.),(102,89,4.4)): dot(im,x,y,q,INK); dot(im,x,y,q-1.2,PAPER)
    for x0,y0,x1,y1 in((74,68,84,66),(78,75,86,74),(78,81,86,82),(73,88,84,91)): pen(im,[[(x0,y0),(x1,y1)]],.5)

def hollow_points(im):
    tip=[(14,60),(20,46),(26,41),(36,41),(42,46),(48,60)]; case=[(14,62),(48,62),(48,108),(14,108)]; hatch(im,tip,C('c56a35')[0],3,.8,2); hatch(im,case,GOLD,4,.75,3)
    im[((xx-31)/7.6)**2+((yy-43)/4.2)**2<=1]=INK
    pen(im,[[(14,61),(17,50),(23,43)],[(39,43),(45,50),(48,61)],[(14,61),(48,61)],[(14,61),(14,109)],[(48,61),(48,109)],[(14,109),(48,109)],[(12,113),(50,113)],[(12,113),(12,117),(50,117),(50,113)],[(14,109),(16,113)],[(48,109),(46,113)]],1.)
    pen(im,[circle(89,85,18,20,13)],1.); hatch(im,circle(89,85,18,20,17),C('e08a3c')[0],4,.75,7); pen(im,[circle(89,85,18,20,13)],1.)
    hole=[(77,86),(79,78),(84,79),(87,74),(92,77),(97,76),(99,82),(103,86),(99,91),(98,97),(92,96),(87,99),(83,95),(78,94)]; hatch(im,[(89+(x-89)*1.28,86+(y-86)*1.28) for x,y in hole],BLOOD,2,.75,3); im[poly(hole)]=PAPER
    for y in range(20,H-8,11): im[y][poly(hole)[y]]=C('c3cfdc')[0]
    pen(im,[[a,b] for a,b in zip(hole,hole[1:]+hole[:1])],.75); pen(im,[[(83,98),(83,106)],[(92,99),(92,110)],[(98,97),(98,103)]],.8,BLOOD)
    man(im,89,57,[[(73,78),(66,87),(74,93)],[(105,78),(113,86),(105,92)],[(82,104),(80,116),(75,117)],[(96,104),(98,116),(104,117)]],'shock',7.5)
    for x,y in((110,74),(113,101),(68,70)): dot(im,x,y,1.2,BLOOD)

def vampire(im):
    cape=[(33,62),(45,62),(54,112),(47,108),(40,113),(32,108),(23,113)]; hatch(im,cape,C('3b3846')[0],3,.8,2); pen(im,[[(34,60),(29,86),(23,113)],[(44,60),(49,86),(54,113)],[(23,113),(32,108),(40,113),(47,108),(54,113)]],.9)
    pen(im,[[(34,61),(27,53)],[(27,53),(33,55)],[(45,61),(52,53)],[(52,53),(46,55)]],.9)
    man(im,39,47,[[(35,113),(34,118)],[(43,113),(44,118)],[(47,72),(55,67),(59,60)]],'none',9); im[44:46,36]=INK; im[44:46,42]=INK; pen(im,[[(33,41),(36,43)],[(45,41),(42,43)]],.5); pen(im,[[(30,43),(35,39),(39,42),(43,39),(48,43)]],.8)
    pen(im,[[(33,50),(46,50)]],.4); [im.__setitem__((slice(51,51+n),x+d),INK) for x in(35,42) for d,n in((0,2),(1,3),(2,2))]
    man(im,92,60,[[(92,67),(92,92)],[(92,74),(84,84),(83,94)],[(92,74),(100,84),(101,94)],[(92,92),(86,104),(85,117)],[(92,92),(98,104),(100,117)]],'sad',8)
    pen(im,[[(46,53),(58,58)],[(58,58),(89,71)]],1.7); pen(im,[[(46,53),(58,58)],[(58,58),(89,71)]],.8,BLOOD); pen(im,[[(58,54),(60,63)]],.4)
    pool=circle(93,117,17,3,11); im[poly(pool)&(yy<121)]=BLOOD
    for x,y in((93,76),(95,82),(90,87)): dot(im,x,y,1.2,BLOOD)
    pen(im,[[(63,42),(66,38),(69,42)],[(72,45),(75,41),(78,45)]],.5)

def adamantium(im):
    a,b=(28,103),(84,72); ux,uy=np.array([b[0]-a[0],b[1]-a[1]])/np.hypot(b[0]-a[0],b[1]-a[1]); nx,ny=-uy,ux; A=lambda u,v:(a[0]+u*ux+v*nx,a[1]+u*uy+v*ny); L=64
    bone=[A(4,-5),A(L-4,-5),A(L-2,-12),A(L+6,-13),A(L+10,-6),A(L+6,0),A(L+10,6),A(L+6,13),A(L-2,12),A(L-4,5),A(4,5),A(2,12),A(-6,13),A(-10,6),A(-6,0),A(-10,-6),A(-6,-13),A(2,-12)]
    hatch(im,bone,GREY,3,.8,3); pen(im,[bone[:2],bone[1:6],bone[5:10],bone[9:11],bone[10:15],bone[14:18]+bone[:1]],1.1)
    for u in(14,34,50): pen(im,[[A(u,-2),A(u+6,-2)]],.6,np.array([255,255,255.]))
    pen(im,[[(76,32),(60,62)]],2.6); pen(im,[[(76,32),(60,62)]],1.3,BROWN)
    head=[(58,58),(62,62),(66,61),(68,67),(62,70),(57,77),(50,73),(45,65),(50,61),(53,55)]; head=[(66,46),(60,58),(56,60),(53,57),(50,60),(46,55),(43,56),(42,47),(48,40),(56,39)]; hatch(im,head,C('c8393a')[0],3,.75,4); pen(im,[[p,q] for p,q in zip(head,head[1:]+head[:1])],1.)
    for P in([(33,60),(38,57),(38,64)],[(44,67),(49,66),(47,72)],[(28,72),(33,70),(33,75)],[(61,70),(66,67),(67,72)]): hatch(im,P,GREY,2,.7,1); pen(im,[[p,q] for p,q in zip(P,P[1:]+P[:1])],.6)
    for x0,y0,x1,y1 in((52,64,50,69),(40,68,37,73),(72,62,77,59),(70,56,75,52)): pen(im,[[(x0,y0),(x1,y1)]],.6)
    write(im,'TINK!',42,.95,.7,9,82); 
    for x,y in((100,64),(27,88),(94,96)): pen(im,[[(x-3,y),(x+3,y)],[(x,y-3),(x,y+3)]],.4)

def rat(im): # drawn on nothing first, to put it in the middle
    t=np.full(im.shape,-1.); rat_low(t); t=np.roll(t,(-11,1),(0,1)); m=t[...,0]>=0; im[m]=t[m]
def rat_low(im):
    body=[(30,92),(33,80),(43,72),(56,71),(67,75),(74,79),(84,79),(94,88),(92,92),(80,94),(74,100),(58,103),(40,102)]; hatch(im,body,C('8b8791')[0],3,.8,2)
    pen(im,[[(31,94),(32,81),(43,72),(56,70),(67,75),(74,79)],[(81,77),(89,82),(95,89)],[(95,89),(88,94),(79,95),(73,101),(56,104),(38,103),(31,94)]],1.)
    pen(im,[[(31,94),(22,97),(17,90),(22,82),(17,74)]],1.,C('c97f86')[0])
    im[np.hypot((xx-76),(yy-73))<6]=PAPER; hatch(im,circle(76,73,6),C('dc9aa0')[0],2,.7,3); pen(im,[circle(76,73,6.5)],.9); dot(im,86,84,1.6,INK); dot(im,95,88,1.8,C('c97f86')[0])
    pen(im,[[(92,86),(101,82)],[(92,88),(103,88)],[(38,103),(33,111),(27,111)],[(50,104),(54,112),(49,114)],[(66,103),(63,111),(57,113)],[(76,99),(83,107),(89,107)]],.75)
    mag=[(89,93),(98,92),(101,112),(92,114)]; im[poly(mag)]=PAPER; hatch(im,mag,GREY,3,.8,5); pen(im,[[p,q] for p,q in zip(mag,mag[1:]+mag[:1])],.95); dot(im,93,91,1.5,GOLD); dot(im,96,90.6,1.5,GOLD)
    for x0,y,x1 in((12,64,20),(10,70,16),(14,108,22)): pen(im,[[(x0,y),(x1,y)]],.5)

def turned(c,tx,ty,pad=14): # seen at an angle, in whole pixels
    H,W=c.shape[:2]; w,h=W+pad*2,H+pad*2; y,x=np.mgrid[0:h,0:w]; px=x-w/2+.5; py=y-h/2+.5; D=520.; a,b=tx*.26,ty*.2; ca,sa,cb,sb=np.cos(a),np.sin(a),np.cos(b),np.sin(b)
    M=np.array([[ca,0],[sa*sb,cb],[-sa*cb,sb]]); a11=M[0,0]-px*M[2,0]/D; a12=M[0,1]-px*M[2,1]/D; a21=M[1,0]-py*M[2,0]/D; a22=M[1,1]-py*M[2,1]/D; det=a11*a22-a12*a21; u=(px*a22-a12*py)/det; v=(a11*py-a21*px)/det
    i=np.floor(u+W/2).astype(int); j=np.floor(v+H/2).astype(int); ok=(i>=0)&(i<W)&(j>=0)&(j<H); o=np.zeros((h,w,4),np.uint8); o[ok]=c[j[ok],i[ok]]; return o
BG=(20,22,30)
def over(bg,c,x,y): s=np.zeros(bg.shape[:2]); h,w=c.shape[:2]; s[y+6:y+6+h,x+5:x+5+w]=c[...,3]/255; bg=bg*(1-.6*nd.gaussian_filter(s,2.5)[...,None]); m=c[...,3]>0; bg[y:y+h,x:x+w][m]=c[...,:3][m]; return bg
