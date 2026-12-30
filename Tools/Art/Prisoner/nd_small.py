import numpy as np
def _full(b,R):
    h,w=b.shape; g=np.full((h,w),1e4); run=np.full(h,1e4)
    for x in range(w): run=np.where(b[:,x],run+1,0); g[:,x]=run
    run=np.full(h,1e4)
    for x in range(w-1,-1,-1): run=np.where(b[:,x],run+1,0); g[:,x]=np.minimum(g[:,x],run)
    g=np.minimum(g,1e4)**2; out=g.copy()
    for d in range(1,R+1):
        out[d:]=np.minimum(out[d:],g[:-d]+d*d); out[:-d]=np.minimum(out[:-d],g[d:]+d*d)
    return np.sqrt(np.minimum(out,R*R))
def binary_erosion(m):
    p=np.pad(m,1); return m&p[:-2,1:-1]&p[2:,1:-1]&p[1:-1,:-2]&p[1:-1,2:]

def distance_transform_edt(b,R=26):     # only around the shape; paint() stops caring past 3.2 pixels of 8
    ys,xs=np.nonzero(b.any(1))[0],np.nonzero(b.any(0))[0]
    out=np.zeros(b.shape)
    if len(ys)==0: return out
    y0,y1,x0,x1=max(ys[0]-1,0),ys[-1]+2,max(xs[0]-1,0),xs[-1]+2
    out[y0:y1,x0:x1]=_full(b[y0:y1,x0:x1],R); return out
