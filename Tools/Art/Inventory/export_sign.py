# Everything for the sign, the belt and the magazines on the floor
import numpy as np
from prison import Piece
from inventory import pistol,fist,mag9,magak,PLATE,ST,BRASS,SH
from hatches import MAG_L,MAG_H
import status as S
out=[]
def add(name,a):
    h,w=a.shape[:2]; cols=[]; ix=np.zeros((h,w),np.uint8)
    for y in range(h):
        for x in range(w):
            if a[y,x,3]==0: continue
            c=tuple(int(np.clip(v,0,255)) for v in a[y,x,:3]); 
            if c not in cols: cols.append(c)
            ix[y,x]=cols.index(c)+1
    assert len(cols)<249; out.append('PIECE|%s|%d|%d|%s|%s'%(name,w,h,''.join('%02x%02x%02x'%c for c in cols),ix[::-1].tobytes().hex()))
def solid(im): return np.dstack([im,np.full(im.shape[:2],255.)])
def cut(fn,w,h):         # what it draws, without what was there before
    im=np.full((40,90,3),-1.); fn(im); m=im[...,0]>=0; ys,xs=np.where(m); a=np.dstack([im,m*255.])[ys.min():ys.max()+1,xs.min():xs.max()+1]; assert a.shape[:2]==(h,w),a.shape; return a
W=S.WIDE; p=Piece(W,SH,9); p.rect(0,0,W,SH,PLATE[2]).rect(0,0,W,1,PLATE[4]).rect(0,SH-1,W,1,PLATE[0]).rect(0,0,1,SH,PLATE[3]).rect(W-1,0,1,SH,PLATE[1]).speck(1,1,W-2,SH-2,PLATE[3],.03).speck(1,1,W-2,SH-2,(106,53,32),.02)
for x,w in ((6,72),(81,58),(142,34),(S.X1,S.WIN),(S.X2,S.WIN)): p.rect(x,3,w,SH-6,PLATE[0]).rect(x,SH-4,w,1,PLATE[3])
for x in (2,W-4):
    for y in (3,SH-5): p.rect(x,y,2,2,PLATE[4]).px(x+1,y+1,PLATE[0])
add('Sign_Plate',p.a); add('Sign_Tube',cut(lambda im:S.blood_tube(im,2,2,0),62,13)); add('Sign_Battery',cut(lambda im:S.cell(im,2,2,0,0.),60,13))
for n,f in (('Fists',fist),('Pistol',pistol),('Magazine_Light',mag9),('Magazine_Heavy',magak)): add('Icon_'+n,f().a)
def loose(name,rows):
    h,w=len(rows),len(rows[0]); out.append('BELT|%s|%d|%d|%s'%(name,w,h,''.join('00000000' if c is None else '%02x%02x%02xff'%tuple(c) for r in rows[::-1] for c in r)))
l=[[BRASS[2],BRASS[1]]]+[[ST[3],ST[1]]]*3; loose('Light',l); loose('Heavy',[[BRASS[2],BRASS[1],None]]+[[ST[3],ST[1],None]]*2+[[None,ST[3],ST[1]]]*2)
def body(name,a):        # s: a shade of the metal, b: a shade of the brass, for the importer to look up
    h,w=a.shape[:2]; r=[]
    for y in range(h)[::-1]:
        for x in range(w):
            c=tuple(a[y,x,:3]); r.append('00' if a[y,x,3]==0 else 'm%d'%[tuple(q) for q in ST[:4]].index(c) if c in [tuple(q) for q in ST[:4]] else 'b%d'%[tuple(q) for q in BRASS].index(c))
    out.append('BODY|%s|%d|%d|%s'%(name,w,h,','.join(r)))
body('Magazine_Light',MAG_L); body('Magazine_Heavy',MAG_H)
open('sign_export.txt','w').write('\n'.join(out)); print([o[:40] for o in out])
