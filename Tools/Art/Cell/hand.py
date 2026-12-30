# A handwritten alphabet as chalk strokes: 10 high, y down. 'c' strokes are rounded off
import numpy as np
from PIL import Image
from scipy import ndimage as nd
c=lambda *p:('c',p); s=lambda *p:('s',p)
HAND={
'A':[s((0,10),(2.6,0),(5.4,10)),s((1,6.6),(4.6,6.3))],
'B':[s((.2,0),(.4,10)),c((.2,.2),(3.6,.2),(4.6,2.2),(3.4,4.5),(.4,4.8)),c((.4,4.8),(4,4.8),(5.4,7.2),(4,9.8),(.4,10))],
'C':[c((5.2,1.6),(3.6,-.2),(.6,1),(-.1,5.2),(.9,9.2),(3.6,10.4),(5.4,8.4))],
'D':[s((.4,0),(.2,10)),c((.1,.2),(3.6,.2),(5.6,3.6),(5.2,7.6),(3,9.9),(.2,10))],
'E':[s((4.8,.2),(.3,.4),(.1,9.9),(5,9.6)),s((.3,5),(3.9,4.7))],
'F':[s((4.9,.1),(.3,.4),(.1,10.2)),s((.3,5),(3.8,4.8))],
'G':[c((5.2,1.6),(3.4,-.2),(.6,1.2),(-.1,5.4),(1,9.4),(3.6,10.2),(5.2,8.4),(5.1,5.8)),s((2.9,5.8),(5.6,5.6))],
'H':[s((.2,0),(.4,10)),s((5,-.3),(5.2,10)),s((.3,5.2),(5.1,4.7))],
'I':[s((.6,0),(.8,10))],
'J':[c((3.9,0),(4,6),(3.4,9.6),(1.4,10.4),(0,8.2)),s((1.7,.2),(5.4,0))],
'K':[s((.3,0),(.3,10)),s((4.8,.1),(.5,5.4)),s((1.6,4.6),(5.2,10.2))],
'L':[s((.3,0),(.1,9.8),(4.8,9.7))],
'M':[s((0,10),(.5,0),(3.2,6.2),(6,0),(6.6,10))],
'N':[s((.1,10),(.3,.1),(4.7,9.9),(4.9,-.2))],
'O':[c((3.2,-.1),(.8,.8),(-.1,5),(.9,9.4),(3.4,10.2),(5.4,8),(5.5,3),(4,.1),(2.4,.2))],
'P':[s((.4,0),(.2,10.2)),c((.2,.3),(3.8,0),(5.2,2.6),(3.8,5.2),(.4,5.6))],
'Q':[c((3.2,-.1),(.8,.8),(-.1,5),(.9,9.2),(3.4,9.8),(5.4,7.8),(5.5,3),(4,.1),(2.4,.2)),s((3.2,7.2),(6,10.8))],
'R':[s((.4,0),(.2,10.2)),c((.2,.3),(3.8,0),(5,2.4),(3.6,4.8),(.4,5.2)),s((1.8,5.2),(5.2,10.1))],
'S':[c((5,1.4),(3.4,-.2),(.8,.8),(.4,3.4),(2.6,4.9),(5,6.4),(5,9),(2.6,10.4),(0,8.8))],
'T':[s((0,.4),(5.8,0)),s((3,.2),(2.9,10.1))],
'U':[c((.1,0),(.1,6.6),(.8,9.8),(3,10.4),(4.9,8.8),(5.1,3),(5.1,-.2))],
'V':[s((0,0),(2.7,10),(5.3,-.2))],
'W':[s((0,0),(1.6,10),(3.4,3.4),(5.2,10),(6.8,-.2))],
'X':[s((.2,0),(5,10)),s((4.9,-.1),(0,10.1))],
'Y':[s((0,0),(2.6,4.9)),s((5.1,-.2),(2.6,4.9),(2.4,10.1))],
'Z':[s((.2,.3),(5,0),(.1,9.9),(5.3,9.6))],
'0':[c((3,-.1),(.7,.9),(0,5),(.8,9.2),(2.8,10.2),(4.8,8.4),(5,3),(3.8,.1),(2.4,.1)),s((3.6,3),(1.5,7.2))],
'1':[s((.2,2.2),(2.2,0),(2.2,10)),s((.4,10),(4.1,9.8))],
'2':[c((.2,2.2),(1.6,-.2),(4.2,.2),(4.7,2.8),(2.8,6.4),(.1,9.8)),s((.1,9.8),(5.1,9.6))],
'3':[c((.3,.8),(2.6,-.4),(4.7,1.6),(3.8,4.2),(1.6,4.8)),c((1.6,4.8),(4.4,5),(5.1,7.8),(3.2,10.3),(.1,9.2))],
'4':[s((3.6,0),(0,6.7),(5.3,6.4)),s((3.9,3.4),(3.8,10.2))],
'5':[s((4.7,.1),(.8,.3),(.5,4.4)),c((.5,4.4),(3,3.7),(5,5.8),(4.4,9.2),(2,10.4),(0,8.9))],
'6':[c((4.3,.1),(1.6,2),(.1,6),(.8,9.6),(3,10.2),(4.9,8),(4,5.4),(1.8,5.3),(.4,7))],
'7':[s((0,.3),(5,0),(1.9,10.2)),s((1.6,5.2),(4.5,5))],
'8':[c((4.4,1.4),(2.6,-.3),(.6,1.2),(1.2,3.8),(4.2,5.8),(5,8.2),(2.8,10.4),(.2,8.6),(.8,5.9),(3.8,3.8),(4.5,1.6))],
'9':[c((4.7,2.6),(3.2,-.1),(.8,.6),(.1,3.2),(1.6,5.4),(4,4.6),(4.8,2.4)),s((4.7,2.4),(4,10.1))],
'.':[s((.5,9.6),(.7,10))],',':[s((.9,9.2),(.3,11.6))],':':[s((.5,3.2),(.7,3.6)),s((.5,8.6),(.7,9))],"'":[s((.6,-.2),(.4,2.4))],
'!':[s((.6,-.3),(.8,6.8)),s((.7,9.6),(.8,10))],'?':[c((.2,1.8),(1.8,-.4),(4.4,.8),(4.1,3.4),(2.2,5),(2.1,7)),s((2,9.6),(2.2,10))],
'-':[s((.2,5.4),(3.6,5.1))],'_':[s((0,10.3),(4.6,10.1))],'/':[s((4.2,-.4),(0,10.6))],'+':[s((.1,5.4),(4.5,5.2)),s((2.3,3),(2.3,7.6))],
'&':[c((5,10.2),(1.2,3.4),(1.4,.4),(3.2,.2),(3.4,2.4),(.4,6.2),(.6,9.4),(2.8,10.1),(5,6.4))],'#':[s((1.8,1),(1,9.4)),s((4.2,.8),(3.4,9.2)),s((.2,3.8),(5.4,3.4)),s((0,7),(5.2,6.6))],
'(':[c((2.4,-.6),(.4,2.4),(.3,7.4),(2.2,10.8))],')':[c((.2,-.6),(2.2,2.4),(2.3,7.4),(.4,10.8))]}
def smooth(p,n=3):
    p=[np.array(q,float) for q in p]
    for _ in range(n): p=[p[0]]+[r for a,b in zip(p,p[1:]) for r in(a*.75+b*.25,a*.25+b*.75)]+[p[-1]]
    return p
def lines(ch): return [smooth(p) if k=='c' else [np.array(q,float) for q in p] for k,p in HAND[ch]]
def width(ch): return 3. if ch==' ' else max(q[0] for l in lines(ch) for q in l)
def stroke(P,pts,w,a):
    yy,xx=np.mgrid[0:P.shape[0],0:P.shape[1]]
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        dx,dy=x1-x0,y1-y0; t=np.clip(((xx-x0)*dx+(yy-y0)*dy)/max(1e-6,dx*dx+dy*dy),0,1); P[:]=np.maximum(P,a*np.clip(w+.5-np.hypot(xx-x0-t*dx,yy-y0-t*dy),0,1))
def write(P,t,x,y,a=1.,k=1.,gap=2.2,size=1.,w=.62,seed=2,rise=0.):
    r=np.random.default_rng(seed); x0=x
    for i,ch in enumerate(t.upper()):
        if ch!=' ':
            oy,sl=r.uniform(-.5,.5)-rise*i,r.uniform(-.05,.05)
            for l in lines(ch):
                j=r.uniform(-.2,.2,2); stroke(P,[(x+(q[0]*k+sl*(5-q[1]))*size+j[0],y+q[1]*size+oy+j[1]) for q in l],w,a)
        x+=(width(ch)*k+gap)*size
    return x-gap*size
def write_small(P,t,x,y,a=1.,k=.82,gap=2,size=.8,w=.5,seed=2):      # strokes sit on whole pixels, so small letters stay sharp
    r=np.random.default_rng(seed)
    for ch in t.upper():
        if ch==' ': x+=3; continue
        oy=int(r.integers(0,2)); right=0
        for kind,p in HAND[ch]:
            q=[(float(round(px*k*size)),float(round(py*size))) for px,py in p]; right=max(right,max(v[0] for v in q))
            q=smooth(q,2) if kind=='c' else q; stroke(P,[(x+v[0],y+oy+v[1]) for v in q],w,a)
        x+=int(right)+gap
    return x-gap
def under(P,x0,x1,y,a=1.):
    n=40; xs=np.linspace(x0,x1,n); stroke(P,[(x,y-1.6*(i/n)+.5*np.sin(i*.35)) for i,x in enumerate(xs)],.55,a); xs=np.linspace(x1,x0+6,n); stroke(P,[(x,y-1+2.6*(i/n)+.5*np.sin(i*.3+1)) for i,x in enumerate(xs)],.4,a*.85)
def chalk(im,P,small=None):
    H,W=im.shape[:2]; lum=im@np.array([.3,.59,.11]); light=nd.gaussian_filter(nd.median_filter(lum,9),4); light=light/38.; joint=lum<nd.median_filter(lum,7)*.88
    rng=np.random.default_rng(4); rough=nd.gaussian_filter(rng.random((H,W)),.8); rough=(rough-rough.min())/np.ptp(rough); grain=.45*rng.random((H,W))+.55*rough
    cv=np.clip(P*1.3-(grain-.35)*.7,0,1)*(P>.05); cv[joint]*=.35; dust=nd.gaussian_filter(P,1.5)*.16*(grain>.45); v=np.round(np.maximum(np.minimum(cv,.94),dust)*8)[...,None]/8
    return im*(1-v)+np.array([226,228,226.])*np.clip(np.clip(light,.35,1.25)[...,None]*.82,0,1)*v
save=lambda a,n,z:Image.fromarray(np.clip(a,0,255).astype(np.uint8)).resize((a.shape[1]*z,a.shape[0]*z),0).save(n)
if __name__=='__main__':
    import sys
    if 'sheet' in sys.argv:
        W,H=136,112; r=np.random.default_rng(1); im=np.full((H,W,3),(39,39,42.)); im+=nd.gaussian_filter(r.normal(0,1,(H,W)),2)[...,None]*8
        for y in range(6,H,14*2): im[y]*=.7
        for n,y in enumerate(range(6,H,28)): im[y:y+28,(20+n%2*28)::56]*=.7
        P=np.zeros((H,W))
        for t,y in(('ABCDEFGHIJKLM',6),('NOPQRSTUVWXYZ',24),('0123456789',42),(".,:'!?-_/+&#()",60),('Code: K7WQ2M_',78),('Wrong code!',95)): e=write_small(P,t,8,y+1,k=1.,gap=4 if y<78 else 2,seed=y); print(t,round(e))
        save(chalk(im,P),'hand_sheet.png',8)
    else:
        im=np.asarray(Image.open('bare.png').convert('RGB')).astype(float)[6::12,6::12]; P=np.zeros(im.shape[:2]); Z=.8
        other=np.asarray(Image.open('bare2.png').convert('RGB')).astype(float)[6::12,6::12]; M=3      # him, moved to the left
        him=np.zeros(im.shape[:2],bool); him[38:86,91:111]=np.abs(im-other).sum(2)[38:86,91:111]>14; him=nd.binary_fill_holes(him); n,_=nd.label(him,np.ones((3,3))); him=n==np.bincount(n[n>0]).argmax()
        man=im.copy(); im[38:86,91:111]=np.where(him[38:86,91:111,None],other[38:86,91:111],im[38:86,91:111]); yy,xx=np.nonzero(him); im[yy,xx-M]=man[yy,xx]
        t=im[14:28,2:25]; red=nd.binary_dilation((t[...,0]>t[...,2]*1.15)&(t[...,0]>38)); fill=im[14:28,26:49]; t[red]=fill[red]      # no tally marks
        mid=lambda t:65-round((write_small(np.zeros_like(P),t,0,0,k=1.)-1)/2)      # centred on the radio
        x=mid('Host'); e=write_small(P,'Host',x,10,k=1.,seed=5); under(P,x-2,e+3,21.5); write_small(P,'Join',mid('Join'),32,.82,k=1.,seed=6); write_small(P,'Customize',112,49,.82,seed=8); write_small(P,'Back',6,22,.82,size=.62,k=1.,seed=3)
        save(chalk(im,P),'layout.png',12)
