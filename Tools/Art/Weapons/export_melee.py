# Melee weapons as parts with their own colors, pointing up, and their icons for the sign
import sys, numpy as np
from prison import Piece
from inventory import ST, BRASS
import melee as M
C=lambda *a:[tuple(int(v) for v in c) for c in a]
# parts: (name, from x, to x) in the drawing; colors: four shades each, dark to light
EDGE=(226,232,240); WD=C(M.WOOD[0],M.WOOD[0],M.WOOD[1],M.WOOD[2]); TAPE=C(M.DARK[0],M.DARK[1],M.DARK[2],M.DARK[3]); STEEL=C(ST[2],ST[3],ST[4],EDGE); RUSTY=C(M.RUST[0],M.RUST[0],M.RUST[1],M.RUST[2]); PLAIN=C(M.STEEL[0],M.STEEL[0],M.STEEL[1],M.STEEL[2])
def flat():
    p=M.knuckles_flat(); p.a[(p.a[...,:3]==(12,12,16)).all(-1)]=0; return p,(4,2)
SPEC=dict(Shiv=(M.shiv,[('Handle',0,5),('Blade',5,99)],[C(M.RAGS[0],M.RAGS[0],M.RAGS[1],M.RAGS[2]),C(M.RUST[1],ST[2],ST[3],ST[4])]),
          Pipe=(M.pipe,[('Handle',0,4),('Frame',4,15),('Head',15,99)],[TAPE,C(ST[0],ST[1],ST[2],ST[4]),RUSTY]),
          Brass_Knuckles=(M.knuckles,[('Frame',0,99)],[PLAIN]), Brass_Knuckles_Floor=(flat,[('Frame',0,99)],[PLAIN]),
          Baseball_Bat=(M.bat,[('Handle',0,8),('Head',8,99)],[C(*M.BAT),TAPE,STEEL]),
          Machete=(M.machete,[('Handle',0,6),('Blade',6,99)],[WD,STEEL,RUSTY]),
          Fire_Axe=(M.axe,[('Handle',0,17),('Head',17,99)],[WD,C(*M.RED),STEEL]),
          Katana=(M.katana,[('Handle',0,9),('Frame',9,10),('Blade',10,99)],[TAPE,C(M.RAGS[0],M.RAGS[0],M.RAGS[1],M.RAGS[2]),C(BRASS[0],BRASS[0],BRASS[1],BRASS[2]),STEEL]))
def knuckles_icon():
    p=Piece(28,15); q=M.STEEL
    for x in (0,7,14,21): p.rect(x,0,7,9,q[1]).rect(x,0,7,2,q[2]).rect(x+2,3,3,4,(12,13,18)).rect(x,8,7,1,q[0])
    p.rect(3,9,22,2,q[1]).rect(5,11,18,3,q[1]).rect(5,13,18,1,q[0]).rect(7,9,14,1,q[0]); [p.cut(x,0,1,2) for x in (0,6,7,13,14,20,21,27)]; return p
def bat_icon():
    p=Piece(56,13); b=M.BAT; d=M.DARK; p.rect(0,3,3,7,b[1]).rect(0,3,3,1,b[3]); p.rect(3,4,17,5,d[2]).rect(3,4,17,1,d[3]).rect(3,8,17,1,d[1]); [p.line(x,8,x+2,4,d[1]) for x in range(4,18,4)]
    for x in range(20,56):
        t=5+min(8,(x-20)//3); t-=(2 if x==55 else 0); y=6-t//2; p.rect(x,y,1,t,b[1]).rect(x,y,1,max(1,t//5),b[3]).rect(x,y+max(1,t//5),1,t//4,b[2]).rect(x,y+t-max(1,t//4),1,max(1,t//4),b[0])
    M.plate(p,27,0,4,13,[(28,5)],2); M.plate(p,39,0,10,10,[(40,3),(46,3),(40,7),(46,7)],2); return p
def machete_icon():
    p=Piece(56,12); w=M.WOOD; p.rect(0,2,16,7,w[0]).rect(0,2,16,2,w[1]).rect(0,8,5,2,w[0]); [p.rect(x,5,2,2,ST[4]) for x in (3,11)]
    for x in range(16,56):
        top=1 if x<46 else 1+(x-45); bot=9 if x<26 else 11; bot<=top or p.rect(x,top,1,bot-top,ST[3]).rect(x,top,1,1,ST[2]).rect(x,bot-1,1,1,EDGE).rect(x,max(top,bot-3),1,2 if bot-3>=top else 1,ST[4]).rect(x,bot-1,1,1,EDGE)
    [p.px(x,y,M.RUST[1+(x%2)]) for x,y in ((21,4),(22,4),(29,6),(30,6),(30,7),(37,3),(38,3))]; return p
def axe_icon():
    p=Piece(56,19); w=M.WOOD; r=M.RED; p.rect(0,5,54,4,w[1]).rect(0,5,54,1,w[2]).rect(0,8,54,1,w[0]).rect(0,5,4,4,w[0]); p.rect(42,3,9,8,r[1]).rect(42,3,9,2,r[2]).rect(45,1,3,2,ST[3]).rect(46,0,1,1,ST[4])
    for j in range(7): x=42-min(5,j); e=51+min(5,j); p.rect(x,11+j,e-x,1,r[1] if j<3 else ST[3] if j<5 else ST[4]).px(e-1,11+j,r[2] if j<3 else EDGE)
    p.rect(37,17,19,1,EDGE); return p
def katana_icon():
    p=Piece(66,9); d=M.DARK; p.rect(0,4,17,4,d[1]).rect(0,4,17,1,d[2]); [p.rect(x,5,2,2,M.RAGS[2]) for x in (2,6,10,14)]; p.rect(17,2,2,7,BRASS[1]).rect(17,2,2,2,BRASS[2])
    for x in range(19,66): y=4 if x<35 else 3 if x<50 else 2 if x<60 else 1; t=4 if x<62 else 65-x+1; p.rect(x,y,1,t,ST[3]).rect(x,y,1,1,ST[2]).rect(x,y+t-1,1,1,EDGE); t>2 and p.px(x,y+t-2,ST[4])
    return p
def shiv_icon():
    p=Piece(34,9); r=M.RAGS; p.rect(0,1,13,7,r[1]).rect(0,1,13,2,r[2]).rect(0,7,13,1,r[0]); [p.line(x,7,x+4,1,r[0],1) for x in (0,4,8)]; p.rect(12,0,2,9,r[0])
    for x in range(14,34):
        t=6 if x<27 else 6-(x-26); y=1+(x-26 if x>26 else 0)//3; t>0 and p.rect(x,y,1,t,ST[3]).rect(x,y,1,1,ST[4]).rect(x,y+t-1,1,1,ST[2])
    for x,y in ((17,4),(18,4),(22,3),(23,5)): p.px(x,y,M.RUST[1])
    p.rect(16,2,8,1,(226,232,240)); return p
def pipe_icon():
    p=Piece(40,13); d=M.DARK; p.rect(0,3,31,7,ST[2]).rect(0,3,31,1,ST[4]).rect(0,4,31,1,ST[3]).rect(0,8,31,2,ST[1]); p.rect(0,3,11,7,d[2]).rect(0,3,11,1,d[3]).rect(0,9,11,1,d[1]); [p.line(x,9,x+3,3,d[1]) for x in (1,5)]
    p.rect(30,0,10,13,ST[2]).rect(30,0,10,2,ST[4]).rect(30,10,10,3,ST[1]).rect(33,0,1,13,ST[1]).rect(38,1,2,11,ST[0]); 
    for x,y in ((14,5),(15,5),(16,6),(22,7),(23,7),(27,4),(32,5),(35,8),(36,8),(36,9)): p.px(x,y,M.RUST[1+(x+y)%2])
    return p
ICON=dict(Shiv=shiv_icon,Pipe=pipe_icon,Brass_Knuckles=knuckles_icon,Baseball_Bat=bat_icon,Machete=machete_icon,Fire_Axe=axe_icon,Katana=katana_icon); out=[]
for name,(fn,parts,colors) in SPEC.items():
    p,(gx,gy)=fn(); a=p.a; out.append('COLORS|%s|%s'%(name,'|'.join(','.join('%02x%02x%02x'%c for c in ramp) for ramp in colors)))
    for part,x0,x1 in parts:
        up=np.rot90(a[:,x0:min(x1,p.w)],1); h,w=up.shape[:2]; nums=[]
        for y in range(h)[::-1]:
            for x in range(w):
                if up[y,x,3]==0: nums.append(0); continue
                c=tuple(int(v) for v in up[y,x,:3]); best=min((sum(abs(c[k]-q[k]) for k in range(3)),i*4+j) for i,ramp in enumerate(colors) for j,q in enumerate(ramp)); assert best[0]<22,(name,c); nums.append(1+best[1])
        out.append('PART|%s|%s|%d|%d|%d|%d|%s'%(name,part,17-gy,10-gx+x0,w,h,bytes(nums).hex()))
    if name not in ICON: continue
    q=ICON[name]().a; cols=[]; ix=np.zeros(q.shape[:2],np.uint8)
    for y in range(q.shape[0]):
        for x in range(q.shape[1]):
            if q[y,x,3]:
                c=tuple(int(v) for v in q[y,x,:3]); c in cols or cols.append(c); ix[y,x]=cols.index(c)+1
    out.append('ICON|%s|%d|%d|%s|%s'%(name,q.shape[1],q.shape[0],''.join('%02x%02x%02x'%c for c in cols),ix[::-1].tobytes().hex()))
open('melee_export.txt','w').write('\n'.join(out)); print([o[:34] for o in out])
