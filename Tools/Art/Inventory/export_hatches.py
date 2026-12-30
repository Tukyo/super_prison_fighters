# The hatch as arena pieces, with the dark gap and dirt around it as shade (250 to 253, see ArenaPieceData)
import numpy as np
from hatches import swinging,SWING,D,SW,W,AMBER,ALARM
out=[]; R=4
def add(name,rgba,shade,reach,amb,order,solid):
    h,w=rgba.shape[:2]; cols=[]; ix=np.zeros((h,w),np.uint8)
    for y in range(h):
        for x in range(w):
            if rgba[y,x,3]:
                c=tuple(int(v) for v in rgba[y,x,:3])
                if c not in cols: cols.append(c)
                ix[y,x]=cols.index(c)+1
            elif shade[y,x]: ix[y,x]=249+shade[y,x]
    assert len(cols)<249
    out.append('|'.join(map(str,(name,w,h,reach,amb,order,solid,''.join('%02x%02x%02x'%c for c in cols),ix[::-1].tobytes().hex()))))
def seat(k,sides):          # the ring around it, only where there is stone
    a=swinging(k); r=R if sides else 0
    big=np.zeros((a.shape[0]+R,W+2*r,4),np.uint8); big[R:,r:r+W]=a; sh=np.zeros(big.shape[:2],int); rng=np.random.default_rng(3)
    for y in range(R+D):
        for x in range(big.shape[1]):
            if big[y,x,3]: continue
            d=max(r-x,x-(r+W-1),R-y,1); level=min(4,d); 
            if d>1 and rng.random()<.3: level=min(4,max(2,level+rng.choice((-1,1))))
            sh[y,x]=level if d<=4 else 0
    return big,sh
for k in range(len(SWING)):
    n=str(k)
    a,s=seat(k,True); add('Hatch_Ceiling_'+n,a,s,1,1.75,2,1); a2,s2=np.rot90(a,1),np.rot90(s,1).copy()
    if 1:    # water and rust run down the wall below it
        pad=14; h,w=s2.shape; a3=np.zeros((h+pad,w,4),np.uint8); a3[:h]=a2; s3=np.zeros((h+pad,w),int); s3[:h]=s2; rng=np.random.default_rng(7)
        for x in range(R,R+D-1):
            l=int(rng.integers(3,pad)) if rng.random()<.6 else 0
            for j in range(l): y=h-R+j; s3[y,x]=max(2,min(4,2+j*3//l)) if s3[y,x]==0 or s3[y,x]>2 else s3[y,x]
        add('Hatch_Wall_'+n,a3,s3,1,1.8,2,1)
    a,s=seat(k,False); add('Hatch_Pillar_'+n,a,s,1,2,2,1)
for n,c in (('Yellow',AMBER),('Red',ALARM)):
    a=np.zeros((3,3,4),np.uint8); a[:]=(*c,255); a[1,1]=(255,240,210,255); add('Hatch_Light_'+n,a,np.zeros((3,3),int),0,4,3,0)
open('hatch_export.txt','w').write('\n'.join(out)); print([l.split('|')[:3] for l in out])
