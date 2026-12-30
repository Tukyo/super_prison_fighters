"""The whole sign: the inventory, then blood and breath on its right. Everything is a fill from left to right."""
import numpy as np
from PIL import Image, ImageDraw
from prison import Piece
from inventory import sign, put, pistol, ak, fist, mag9, magak, grenade, molotov, PLATE, F, SH
WIN=66; X1,X2=180,249; WIDE=X2+WIN+6
def h(s): return np.array([int(s[i:i+2],16) for i in (0,2,4)],float)
def blood_tube(im,x,y,share,t=0.,slosh=0.,bleeding=False):
    """a glass tube lying down; the liquid leans when he moves"""
    W,H=WIN-4,13; x+=2; y+=3
    for i in range(W):
        for j in range(H):
            if (i in (0,W-1) and j in (0,1,H-2,H-1)) or (i in (1,W-2) and j in (0,H-1)): continue
            c=h('1a1a22') if j>2 else h('24242e')
            if j in (0,H-1): c=h('66788a') if j==0 else h('36424f')
            im[y+j,x+i]=c
    n=W-8; front=share*n
    for j in range(1,H-1):
        lean=slosh*(j-6)*.8+np.sin(t*7+j*.9)*(.35+abs(slosh)*.5)
        for i in range(n):
            px=x+4+i
            if i<front+lean and share>0:
                c=h('8f111c'); 
                if j<=2: c=h('c41c28')
                if j==3: c=h('a81722')
                if j>=9: c=h('5c0a12')
                if i>front+lean-1.5: c=h('d8323a')
                im[y+j,px]=c
            elif j==H-2: im[y+j,px]=h('3d0a10')                              # what is left on the glass
            elif (i*7+j*5)%23==0 and j>5: im[y+j,px]=h('35101a')
    for k in range(5):                                                       # bubbles drift toward the front
        bx=((k*13+t*(5+k))%max(front,1)); by=4+(k*3+int(t*3+k))%5
        if bx<front-3: im[y+by,x+4+int(bx)]=h('e0605c')
    for i in range(6,W-22): im[y+2,x+i]=im[y+2,x+i]*.6+255*.4*(1 if i<W-34 else .5) # light on the glass
    for a in (0,W-4):                                                        # metal ends
        for j in range(H):
            if j in (0,H-1) and a in (0,): pass
            for i in range(4): im[y+j,x+a+i]=(h('aab4c4') if j<2 else h('5a6472') if j<9 else h('2a2e38')) if i not in (1,) else h('3a4250')
    if bleeding:                                                             # drops out of the open end
        for k in range(2):
            d=(t*1.7+k*.5)%1; yy=y+H-2+int(d*d*9)
            if yy<im.shape[0]: im[yy,x+W-3+k]=h('c41c28')
def cigarette(im,x,y,share,t=0.,hard=False):
    """burns down while he works, grows back while he rests"""
    y0=y+7; x+=3; L=WIN-6-14-5; end=14+int(round(share*L)); P=['fffaf0','eeeade','eeeade','ddd6c8','cfc8ba','a39c94']; T=['e8b070','c98a4a','c98a4a','c98a4a','a86c34','7c4a22']
    for i in range(end):
        for j in range(6):
            c=T[j] if i<13 else 'd8a030' if i==13 else P[j]
            if i<12 and (i*7+j*5)%11==0: c='a86c34'
            im[y0+j,x+i]=h(c)
    glow=.75+.25*np.sin(t*(14 if hard else 4)); E=['ffd23c','ff9a2a','ff6a1e','ff6a1e','e0401a','a02414']; A=['b4b2b8','8c8c97','8c8c97','8c8c97','6c6a76','4c4a56']
    for j in range(6):
        for i in range(2): im[y0+j,x+end+i]=h(E[j])*(glow if hard else glow*.72)
        for i in range(3): 
            if not(i==2 and j in (0,5)): im[y0+j,x+end+2+i]=h('ff6a1e')*glow if hard and (i*3+j*5+int(t*9))%7==0 else h(A[j])
    for i in range(end+7,WIN-6): 
        if (i*11)%7==0: im[y0+11,x+i]=h('6c6a76')                             # ash on the ledge
        if (i*5)%17==0: im[y0+10,x+i]=h('4c4a56')
    for a in range(1,8):                                                     # its smoke, by the same rule as in the game
        rise=a-t*9; sx=x+end+3+round(np.sin(rise*.55)*a*.3); r=(np.sin(np.floor(rise)*12.9898)*43758.5453)%1
        if r>(.15 if hard else .5)+a*.03 and 0<=y0-a: im[y0-a,sx]=(124,124,132)
CHARGE=((.25,('ff7a1e','c24a10','7a2c0a','ffb060')),(.5,('f0b02a','b8761a','6e4410','ffe08a')),(2,('8fd63c','5a9a26','34601a','d2f58a')))   # orange when low, never red: that's blood
def shell(im,x,y,W,H,c0,c1,c2):
    """a battery lying down, its plus side to the right"""
    for i in range(W):
        for j in range(H):
            if i in (0,W-1) and j in (0,H-1): continue
            im[y+j,x+i]=h(c0) if j==0 else h(c2) if j==H-1 else h(c1)
    for i in range(3):
        for j in range(5): im[y+H//2-2+j,x+W+i]=h('aab4c4') if j==0 else h('7f8899') if j<3 else h('474d5b')
def spark(im,x,y,t):
    r=np.random.default_rng(int(t*14))
    for _ in range(3):
        a=int(r.integers(0,4)); b=int(r.integers(-5,6)); im[y+b,x+a]=h('fff6cf') if r.random()<.5 else h('ffd23c')
def battery(im,x,y,share,t=0.,hard=False):
    """bars behind a window in its side"""
    x+=2; y+=3; W,H=WIN-9,13; shell(im,x,y,W,H,'7f8899','474d5b','2a2e38'); n=8; low=share<.25
    im[y+3:y+H-2,x+3:x+W-3]=h('0c0d12'); full=share*n; col=next(c for k,c in CHARGE if share<=k)
    for k in range(n):
        left=min(1,max(0,full-k)); 
        if left<=0: continue
        if low and int(t*5)%2 and k==int(np.ceil(full))-1: continue          # the last bar blinks
        for i in range(5):
            if i>=np.ceil(left*5): continue
            for j in range(7): im[y+3+j,x+5+k*6+i]=h(col[3] if j==0 else col[0] if j<4 else col[1] if j<6 else col[2])
    if hard: spark(im,x+W+3,y+H//2,t)
def cell(im,x,y,share,t=0.,hard=False):
    """an old battery with its wrapper; the charge is the wrapper's own color"""
    x+=2; y+=3; W,H=WIN-9,13; shell(im,x,y,W,H,'7f8899','474d5b','2a2e38'); col=next(c for k,c in CHARGE if share<=k); L=W-6; end=3+int(round(share*L)); low=share<.25 and int(t*5)%2
    ramp=[None,3,0,0,0,0,0,1,1,1,2,2]
    for i in range(3,W-3):
        for j in range(1,H-1):
            on=i<end and not low; edge=i==end-1
            im[y+j,x+i]=h(col[3] if edge else col[ramp[j]]) if on else h('24242e' if j<4 else '17181f')
    for i in range(3,W-3):                                                   # worn: scratches and rust, and its plus and minus
        if (i*13)%17==0: im[y+3+(i*7)%7,x+i]*=.6
        if (i*5)%19==0: im[y+H-2,x+i]=h('6a3520')
    for i in range(5): im[y+6,x+6+i]=h('14161c') if share>.2 else h('474d5b'); im[y+6,x+W-12+i]=h('14161c') if share>.8 else h('474d5b'); im[y+4+i,x+W-10]=h('14161c') if share>.8 else h('474d5b')
    if hard: spark(im,x+W+3,y+H//2,t)
def tally(im,x,y,share,t=0.,hard=False):
    n=int(np.ceil(share*20)); r=np.random.default_rng(2)
    for k in range(20):
        g,i=divmod(k,5); gx=x+4+g*15; c=(196,190,172) if k<n else (44,46,54)
        if i<4:
            for j in range(12): im[y+4+j,gx+i*3+int(r.random()<.12)]=c
        else:
            for a in range(13): im[y+14-a*8//12,gx-1+a]=c
def muscle(im,x,y,share,t=0.,hard=False):
    x+=3; L=WIN-6; end=share*L
    for i in range(L):
        th=4.6+1.6*np.sin(i/L*np.pi)*(1.15 if hard else 1)
        for j in range(15):
            d=abs(j-7); 
            if d>th: continue
            line=(j*2+i//5)%4==0; on=i<end-(1 if (j*3)%4==0 else 0)*2
            c=h('c98a80') if on else h('30262c'); c=c*(.72 if line else 1.05)*(1-.05*d); im[y+2+j,x+i]=np.clip(c,0,255)
    for i in list(range(4))+list(range(L-4,L)):
        for j in range(5): im[y+7+j,x+i]=h('dccfae') if j<3 else h('b5a686')
def whole(state,blood,breath,look=battery,t=0.,slosh=0.,bleeding=False,hard=False):
    left=sign(*state); p=Piece(WIDE,SH,9); p.rect(0,0,WIDE,SH,PLATE[2]).rect(0,0,WIDE,1,PLATE[4]).rect(0,SH-1,WIDE,1,PLATE[0]).rect(WIDE-1,0,1,SH,PLATE[1]).speck(1,1,WIDE-2,SH-2,PLATE[3],.03).speck(1,1,WIDE-2,SH-2,(106,53,32),.02)
    for x in (X1,X2): p.rect(x,3,WIN,SH-6,PLATE[0]).rect(x,SH-4,WIN,1,PLATE[3])
    for yy in (3,SH-5): p.rect(WIDE-4,yy,2,2,PLATE[4]).px(WIDE-3,yy+1,PLATE[0])
    im=p.a[...,:3].astype(float); im[:,:177]=left[:,:177]
    blood_tube(im,X1,3,blood,t,slosh,bleeding); look(im,X2,3,breath,t,hard); return im
def picture(im,z): return Image.fromarray(np.clip(im,0,255).astype(np.uint8)).resize((im.shape[1]*z,im.shape[0]*z),0)
GUN=(pistol,12,[(mag9,2,True),(magak,2,False)],None); GUN2=(pistol,7,[(mag9,1,True),(magak,2,False)],(grenade,2)); AK_=(ak,18,[(magak,4,True),(mag9,5,False)],(molotov,1)); NONE=(fist,None,[(mag9,2,False),(magak,2,False)],None)
if __name__=='__main__':
    Z=5; w=WIDE*Z; rows=[('Fresh: all your blood, fully charged',GUN,1,1,battery,1.2,0,False,False),('Sprinting: it drains and sparks',GUN2,.8,.55,battery,1.5,.9,False,True),('Out of breath: orange, and the last bar blinks',AK_,.38,.14,battery,2.05,-.5,True,True)]
    alt=[('The other battery: one smooth fill, an old worn one',GUN,1,1,cell),('',GUN2,.8,.55,cell),('',AK_,.38,.14,cell)]
    o=Image.new('RGB',(w+60,40+len(rows)*(SH*Z+52)+30+len(alt)*(SH*Z+52)),(24,25,31)); d=ImageDraw.Draw(o); y=24
    for n,s,b,e,l,t,sl,bl,hd in rows: d.text((30,y),n,font=F(22),fill=(225,222,214)); o.paste(picture(whole(s,b,e,l,t,sl,bl,hd),Z),(30,y+32)); y+=SH*Z+52
    y+=30
    for n,s,b,e,l in alt: d.text((30,y),n,font=F(22),fill=(225,222,214)); o.paste(picture(whole(s,b,e,l,1.25,.4,False,e<1),Z),(30,y+32)); y+=SH*Z+52
    o.save('status_parts.png')
    from hatches import place,BASE
    a=BASE.copy(); [place(a,i,'closed') for i in range(6)]; s=whole(GUN2,.8,.55,battery,1.5,.6,False,True); x0=480-WIDE//2; a[6:6+SH,x0:x0+WIDE]=s
    picture(a,2).save('status_in_game.png'); picture(a[0:60,240:720],4).save('status_close.png')
    # moving: rest, sprint, get shot, bleed, catch his breath
    for LOOK,name in ((battery,'status_moving.gif'),(cell,'status_moving_2.gif')):
        fr=[]; blood=1.; breath=1.; lean=0.; speed=0.
        for k in range(200):
            t=k/25; run=.8<t<4.2; want=(1. if run else 0.)*(1 if t<2.6 else -1); speed+=((want-lean)*38-speed*4)/25; lean+=speed/25
            if run: breath=max(.06,breath-1/25/3.3)
            elif t>4.6: breath=min(1,breath+1/25/3.6)
            bleed=3.1<t<5.6
            if abs(t-3.12)<.02: blood-=.16; speed+=7
            if bleed: blood-=.15/25
            fr.append(picture(whole(GUN2,blood,breath,LOOK,t,lean,bleed,run),4))
        pal=Image.new('RGB',(fr[0].width,fr[0].height*4)); [pal.paste(fr[i],(0,j*fr[0].height)) for j,i in enumerate((5,72,86,90))]; pal=pal.quantize(255,Image.MEDIANCUT,kmeans=2); fr=[f.quantize(palette=pal,dither=Image.NONE) for f in fr]
        fr[0].save(name,save_all=True,append_images=fr[1:],duration=40,loop=0)
    print(WIDE,x0,x0+WIDE)
