# The approved cell drawings as arena pieces, and where each one goes. World pixels, bottom left corner
import numpy as np, cell as C
from cell import *
out=[]; made={}
def data(name,a,tint,g,am,order,border=(0,0,0,0)):
    if name in made: return
    a=(a.a if isinstance(a,Piece) else a); made[name]=a.shape; m=a[...,3]>0; c=np.clip(np.round(a[...,:3]*tint),0,255).astype(int); cols,ix=np.unique(c[m],axis=0,return_inverse=True); p=np.zeros(m.shape,np.uint8); p[m]=ix.reshape(-1)+1; assert len(cols)<254,name
    out.append('|'.join(map(str,('PIECE',name,m.shape[1],m.shape[0],g,am,order,*border,''.join('%02x%02x%02x'%tuple(k) for k in cols),p[::-1].tobytes().hex()))))
def at(group,obj,name,x,y,w=0,h=0,flip=0): out.append(f'AT|{group}|{obj}|{name}|{x}|{y}|{w}|{h}|{flip}')
lam=lambda on: Piece(16,6).rect(7,0,2,2,IRON[2]).rect(2,2,12,2,IRON[3]).rect(3,4,10,2,WARM[4] if on else IRON[1])
for s in(3,4): data(f'Cell_Wall_{s-2}',back(IW,IH,s),.8,.55,.62,-60)
for k,n in enumerate(('Skull','Lamp','Mark')): data('Poster_'+n,poster(k),.85,.6,.7,-58)
data('Cell_Bed',bed(3),.92,.7,.75,-56); data('Cell_Lamp_Off',lam(False),1,.2,.8,-45); data('Cell_Lamp_On',lam(True),1,.2,3.,-44)
s=IRON; p=Piece(IW,IH); p.rect(0,0,IW,3,s[2]).rect(0,IH-3,IW,3,s[2]); [p.rect(x,3,1,IH-6,s[3]).rect(x+1,3,1,IH-6,s[1]) for x in range(DOORW+9,IW-2,9)]; p.rect(DOORW,0,2,IH,s[3]).rect(DOORW,IH//2,IW-DOORW,1,s[2]); data('Cell_Bars',p,1,.7,.95,-41)
for lock in(0,1):
    d=Piece(DOORW,IH-6); d.rect(0,0,DOORW,2,s[3]).rect(0,IH-8,DOORW,2,s[3]).rect(0,0,3,IH-6,s[3]).rect(DOORW-3,0,3,IH-6,s[3]); [d.rect(x,2,1,IH-10,s[3]).rect(x+1,2,1,IH-10,s[1]) for x in range(8,DOORW-6,8)]
    if lock: d.rect(3,IH//2-4,DOORW-6,2,s[2]).rect(DOORW-9,IH//2-7,6,8,s[2]); d.px(DOORW-6,IH//2-3,WARM[2])
    data('Cell_Door' if lock else 'Cell_Door_Menu',d,1,.75,1.,-40)
data('Cell_Divider',divider(IH,2),.95,.45,.9,-35)
c=FRONT; b=Piece(IW+DV,17,3); b.rect(0,0,b.w,17,c[2]).rect(0,0,b.w,1,c[3]).rect(0,15,b.w,2,c[0]).blot(0,1,b.w,13,R('3a4353')[0],3,4); data('Cell_Beam',b,.95,.45,.95,-34)
data('Cell_Band',beam(72,52,4),1.,.5,1.05,-33,(0,0,3,2)); data('Cell_Ground',slab(720,60,5,top=False),1,.5,1.3,-31); data('Cell_Catwalk',catwalk(72),1.,.8,1.,-30)
# plates: only the steel; the words and the light are drawn by the game
def steel(w,seed): q=STEEL; p=Piece(w,14,seed); p.rect(0,0,w,14,q[1]).rect(0,0,w,1,q[3]).rect(0,13,w,1,q[0]).rect(0,0,1,14,q[2]).rect(w-1,0,1,14,q[0]).blot(1,1,w-2,12,R('2b2e39')[0],3,4).speck(1,1,w-2,12,RUST[1],.035); [p.rect(a,1,1,1,q[4]).rect(a,12,1,1,q[4]) for a in(1,w-2)]; return p
for i in range(3): data(f'Menu_Plate_{i+1}',steel(57,i+2),1,0,1.45,-38)
for i in range(4): data(f'Menu_Plate_Wide_{i+1}',steel(78,i+3),1,0,1.6,-28)
data('Menu_Lamp_Off',Piece(11,4).rect(4,0,3,1,IRON[3]).rect(1,1,9,2,IRON[4]).rect(0,2,11,1,IRON[3]).rect(2,3,7,1,CLOTH[1]),1,0,1.5,-37); data('Menu_Lamp_On',Piece(11,4).rect(4,0,3,1,IRON[3]).rect(1,1,9,2,IRON[4]).rect(0,2,11,1,IRON[3]).rect(2,3,7,1,WARM[4]),1,0,2.6,-37)
q=STEEL; data('Menu_Tag',Piece(25,9,3).rect(0,0,25,9,(34,36,46)).rect(0,0,25,1,q[3]).rect(0,8,25,1,q[0]),1,0,1.7,-38)
# the block: 4 by 2 cells, and a dark one more on each side for the close view
wx=lambda x:x-240; wy=lambda y,h:135-(y+h)
for row in range(2):
    for col in range(-1,5):
        x0,y0=6+col*(IW+DV),18+144*row; i=row*4+col; k=i+2 if 0<=col<4 else 5+row+col; g=f'Seat_{i}' if 0<=col<4 else f'Side_{row}_{0 if col<0 else 1}'; f=y0+IH; X=wx(x0); F=wy(f,0)
        at(g,'Wall',f'Cell_Wall_{k%2+1}',X,F); at(g,'Window','Window',X+IW-34,wy(y0+9,18)); at(g,'Poster','Poster_'+('Skull','Lamp','Mark')[k%3],X+(10 if k%2 else 40),wy(y0+16,20))
        if k%3==0: at(g,'Shelf','Shelf',X+8,wy(y0+36,12))
        if k%3==1: at(g,'Graffiti','Graffiti_'+('Tally','Skull','Mark')[k%3],X+30,wy(y0+42,14))
        at(g,'Sink' if k%2 else 'Toilet','Sink' if k%2 else 'Toilet',X+4,F); at(g,'Bed','Cell_Bed',X+IW-49,F); at(g,'Lamp_Off','Cell_Lamp_Off',X+IW//2-8,wy(y0,6))
        if 0<=col<4: at(g,'Lamp_On','Cell_Lamp_On',X+IW//2-8,wy(y0,6)); 
        at(g,'Bars','Cell_Bars',X,F); at(g,'Door','Cell_Door',X,F+3)
        if i==0: at(g,'Door_Menu','Cell_Door_Menu',X,F+3)
        if 0<=col<4: at(g,'Tag','Menu_Tag',X+24,wy(y0+7,9))
        at('Frame',f'Divider_{row}_{col+1}','Cell_Divider',X-DV,F); at('Frame',f'Beam_{row}_{col+1}','Cell_Beam',X-DV//2,wy(y0-17,17))
at('Frame','Wall_Top','Cell_Band',wx(-120),wy(-50,52),720,52); at('Frame','Wall_Middle','Cell_Band',wx(-120),wy(110,52),720,52); at('Frame','Ground','Cell_Ground',wx(-120),wy(258,60)); 
for y in(108,252): at('Frame',f'Catwalk_{y}','Cell_Catwalk',wx(-120),wy(y,7),720,7)
# the room, straight from the drawing
names=['Back','Floor','Window','Poster','Bed','Sink','Mirror','Pipes','Toilet','Paper','Crate','Radio','Tally','Shelf','Photo_1','Photo_2','Blanket','Boot_1','Boot_2','Crack']; ords=dict(Back=-60,Floor=-59,Window=-59,Sink=-56,Toilet=-56,Crate=-56,Bed=-56,Paper=-55,Radio=-55,Blanket=-55,Boot_1=-55,Boot_2=-55)
class Rec(View):
    n=0
    def put(s,a,x,y,tint=1.,g=1.,am=1.,flip=False):
        if s.n<len(names):
            nm=names[s.n]; s.n+=1; q=(a.a if isinstance(a,Piece) else a); h=q.shape[0]; w=q.shape[1]
            if nm!='Window': key='Room_'+nm.replace('Boot_2','Boot_1'); data(key,q[:,::-1].copy() if flip else q,tint,g,am,ords.get(nm,-58))
            at('Room',nm,'Window' if nm=='Window' else key,int(x)-80,270-(int(y)+h))
        View.put(s,a,x,y,tint,g,am,flip)
C.View=Rec; C.inside([])
# tiny letters for names, five pixels high
sm={k:v for k,v in SM.items() if len(k)==1 and k!=' '}; sm.update({'-':['000','000','111','000','000'],'.':['0','0','0','0','1'],"'":['1','1','0','0','0'],'?':['111','001','011','000','010'],'!':['1','1','1','0','1'],'<':['001','010','100','010','001'],'>':['100','010','001','010','100'],':':['0','1','0','1','0'],',':['00','00','00','01','10'],'_':['000','000','000','000','111'],' ':['00']*5,'K':['101','110','100','110','101'],'A':['010','101','111','101','101'],'H':['101','101','111','101','101'],'U':['101','101','101','101','111']})
ch=sorted(sm); rows=[''.join(sm[c][r] for c in ch) for r in range(5)][::-1]
out.append('FONT|'+','.join(str(ord(c)) for c in ch)+'|'+','.join(str(len(sm[c][0])) for c in ch)+'|'+''.join(rows))
print(len(made),'pieces',sum(l.startswith('AT') for l in out),'places','missing letters',[c for c in 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789' if c not in sm]); open('cells_export.txt','w').write('\n'.join(out))
