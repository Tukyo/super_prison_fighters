# Writes the approved title drawing for title_assets.cs: three arena pieces, the rubble, and where the blood comes from
import sys, numpy as np, title as T
from scipy.spatial import cKDTree
STONE,METAL=1,0
def piece(name,a,m,reach,amb,order,out):
    a=np.clip(np.round(a),0,255).astype(int); keys=a[m]; cols,ix=np.unique(keys,axis=0,return_inverse=True); print(name,len(cols),'colors')
    if len(cols)>253:
        from scipy.cluster.vq import kmeans2
        cen,ix=kmeans2(keys.astype(float),253,seed=1,minit='++',iter=12); cols=np.clip(np.round(cen),0,255).astype(int)
    p=np.zeros(m.shape,np.uint8); p[m]=ix.reshape(-1)+1
    out.append('|'.join(map(str,('PIECE',name,m.shape[1],m.shape[0],reach,amb,order,''.join('%02x%02x%02x'%tuple(c) for c in cols),p[::-1].tobytes().hex()))))
def export(before,after,rgb,al,ring,share,when,lt,glint,w,gif):
    out=[]; F=T.FLOOR; clean=T.wall(); piece('Title_Wall',clean[:F],np.ones((F,T.W),bool),.62,1.55,-60,out)
    broken=after.copy(); sh=np.roll(np.roll(al,14,0),7,1)&~al; broken[sh]*=.5; m=(np.abs(broken-w).sum(2)>0)&(T.YY<F); piece('Title_Hole',broken,m,.62,1.55,-50,out)
    piece('Title_Plate',rgb*np.array([1.,.82,.56]),al,.62,3.,-20,out)
    # rubble: chunks no farther than 7 pixels from their first one, so they fly as one clump
    R=T.Rubble(w,ring,al,3); n=0; bits=sorted(R.bits,key=lambda b:-len(b[0])); big=0
    for p,c,v,_,_ in bits:
        p=p.astype(int); left=np.arange(len(p)); iron=len(p)<16 and c.std(0).max()==0 and al[np.clip(p[0,0],0,T.H-1),np.clip(p[0,1],0,T.W-1)]
        while len(left):
            q=p[left]; f=np.abs(q-np.median(q,0)).sum(1).argmin(); near=(np.abs(q-q[f])<=7).all(1); g=left[near]; g=np.concatenate([[left[f]],g[g!=left[f]]]); o=p[g]-p[left[f]]; off=((o[:,1]+8)*16+(-o[:,0]+8)).astype(np.uint8)
            col=np.clip(np.round(c[g]),0,255).astype(np.uint8); out.append('|'.join(map(str,('ROCK',p[left[f]][1]-480,269-p[left[f]][0],METAL if iron else STONE,off.tobytes().hex(),col.tobytes().hex())))); n+=len(g); big+=len(g)>14; left=left[~near]
    for x,y,power,k in [(272,398,46,900),(560,204,36,560),(818,206,44,820),(112,446,24,200),(420,318,18,110),(905,70,20,130)]: out.append(f'BLOOD|{x-480}|{269-y}|{power}|{k}')
    bl=(share>0)&al
    for x in(262,281,553,566,806,829,108,422):
        ys=np.flatnonzero(bl[:,x])
        if len(ys): out.append(f'RUN|{x-480}|{269-(int(ys.max())-4)}')
    open('title_export.txt','w').write('\n'.join(out)); print(sum(l.startswith('ROCK') for l in out),'rocks',big,'big',n,'pixels of rubble')
T.show=export; T.concept('D')
