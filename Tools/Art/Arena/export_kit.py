# Every arena piece as a small palette and one number per pixel. 255 is glass, where the sky shows
from prison import *; from arena3 import fan2,bunk2
out=[]
def add(name,p,tint=1.,reach=1.,amb=1.,border=(0,0,0,0),order=0,solid=0,frames=1,fps=0,glass=None,sway=(0,0)):   # border: left right bottom top
    a=(p.a if isinstance(p,Piece) else p).copy(); h,w=a.shape[:2]; cols=[]; ix=np.zeros((h,w),np.uint8)
    for y in range(h):
        for x in range(w):
            if a[y,x,3]==0: continue
            c=tuple(int(min(255,round(v*tint))) for v in a[y,x,:3])
            if c not in cols: cols.append(c)
            ix[y,x]=cols.index(c)+1
    assert len(cols)<254,name
    if glass is not None: ix[glass]=255
    out.append('|'.join(map(str,(name,w,h//frames,frames,fps,reach,amb,*border,order,solid,*sway,''.join('%02x%02x%02x'%c for c in cols),ix[::-1].tobytes().hex()))))
FAR=(.8,.3,.62); FUR=(.8,.32,.62); BAR=(.85,.6,.8); WALL=(.95,.74,.95)
add('Back_Wall',cell_wall(4,84),*FAR,border=(0,0,10,0),order=-60)
def win(b): p=window(b); g=np.zeros((18,22),bool); g[2:16,2:20]=True; [g.__setitem__((slice(None),x),False) for x in(6,11,16) if not(b and x==11)]; return p,g
for n,b in(('Window',False),('Window_Broken',True)): p,g=win(b); add(n,p,1,.4,.8,order=-59,glass=g)
for i,n in enumerate(('Tally','Skull','Mark')): add('Graffiti_'+n,graffiti(i),*FAR,order=-58)
add('Bunk',bunk2(2,False),*FUR,order=-56); add('Bunk_Broken',bunk2(3,True),*FUR,order=-56); add('Toilet',toilet(),*FUR,order=-55); add('Sink',sink(),*FUR,order=-55); add('Shelf',shelf(),*FUR,order=-57)
bl=Piece(30,8); b=R('2f3a35','45534b','5c6c60','71827a'); bl.rect(0,2,30,6,b[1]).rect(1,1,28,1,b[2]).rect(0,2,30,1,b[2]).rect(5,3,1,5,b[0]).rect(14,3,1,5,b[0]).rect(22,3,1,4,b[0]); add('Blanket',bl,.86,.42,.74,order=-49)
nw=Piece(15,10); nw.rect(0,0,15,10,R('aaa595')[0]).rect(0,0,15,1,R('c8c3b1')[0]).rect(7,0,1,10,R('8d897b')[0]); [nw.rect(x,y,5,1,R('8d897b')[0]) for x in(1,9) for y in(4,6,8)]; nw.rect(1,2,5,1,R('2a2a2e')[0]); add('Newspaper',nw,.86,.42,.74,order=-48)
for n,o,t in(('Bars',0,0),('Bars_Open',1,0),('Bars_Bent',0,1)): add(n,bars(bool(o),bent=bool(t)),*BAR,border=(0,0,30,48),order=-40)
for n,s in(('Divider',2),('Divider_Cracked',5),('Divider_Rusty',1)): add(n,divider(84,s),*WALL,border=(0,0,38,40),order=-35)
add('Beam',beam(seed=2),*WALL,order=-34); add('Beam_Rusty',beam(seed=3),*WALL,order=-34); add('Band',beam(72,48,4),.9,.72,.9,border=(0,0,3,2),order=-36)
pl=Piece(18,9); pl.rect(0,0,18,9,FRONT[1]); add('Number_Plate',pl,*WALL,order=-33)
for d in '0123456789': add('Digit_'+d,text(Piece(3,5),0,0,d,CLOTH[4]),*WALL,order=-32)
add('Catwalk',catwalk(),1.05,.85,1,order=-30); add('Railing',railing(),.9,.7,.9,order=-29)
for n,a in(('Stairs_108',(108,12)),('Stairs_99_Left',(99,11,True)),('Stairs_144',(144,14))): add(n,stairs(*a),1.05,.8,1,order=-28)
add('Pipes',pipes(),*WALL,order=-31); add('Sign_Block_C',sign('BLOCK C',3),*WALL,order=-31); add('Banner',banner(),.9,.72*.8,.85,order=-27); add('Spray_Hell',spray('HELL',4,(70,120,80)),.72,.6,.8,order=-31); add('Spray_Run',spray('RUN',4),.72,.6,.8,order=-31)
add('Fan',np.concatenate([fan2(i/8*np.pi/2).a for i in range(8)][::-1]),1,.95,1,order=-31,frames=8,fps=14); add('Lamp',lamp(),1,0,2.4,order=1); add('Trash',trash(),1,1,1.2,order=-5)
S=dict(solid=1,order=0)
add('Floor',slab(182,36,1)[0:0] if False else slab(182,36,1),1,1.3,2.0,border=(1,1,1,34),**S); add('Ceiling',slab(180,36,2,top=False,sides=False),1,1.3,1.7,**S); add('Wall',slab(36,180,39,top=False,sides=False),1,1.3,1.8,**S)
add('Pillar',pillar(36,180,138),1,1.2,2.0,border=(0,0,12,72),**S); add('Walkway',platform(180,156),1.1,1.2,1.9,border=(36,36,0,0),**S)
F=dict(order=40); add('Front_Rail',front_rail(74),1,.8,.75/.45,border=(2,2,0,0),**F); add('Chain',chain(110),1,.8,1.6,sway=(3.2,0),**F); add('Hook',hook(70),1,.8,1.6,sway=(3.2,0),**F); add('Cable',cable(330,26),1,.8,1.6,sway=(1.6,2.2),**F)
open('kit_export.txt','w').write('\n'.join(out)); print(len(out),'pieces')
