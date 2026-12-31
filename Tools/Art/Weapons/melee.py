"""The eight melee weapons, drawn pointing right with the edge down, and held the way the game turns them."""
import numpy as np
from PIL import Image, ImageDraw
import prisoner as P, parts2 as Q
from prison import Piece, R
from inventory import ST, WOOD, BRASS, F
from hatches import BASE, put, big, lit
RAGS=R('6e6656','a39a82','cfc6ae'); DARK=R('101016','1f1f28','34343f','4a4a57'); RED=R('5a0f12','9c1c1c','c8322a','e4604c'); ORG=R('7a2f0c','c4500f','ee7a1e','ffab52'); STEEL=((71,77,91),(150,160,178),(226,232,240)); BAT=R('6a3f1c','a8703a','cf9a58','eec689'); RUST=R('3a1e14','6a3520','8f4a28')
def shiv():
    p=Piece(12,3); p.rect(0,0,5,3,RAGS[1]).rect(0,0,5,1,RAGS[2]); [p.line(x,2,x+1,0,RAGS[0]) for x in (0,3)]; p.rect(5,0,5,1,ST[4]).rect(5,1,6,1,ST[3]).rect(5,2,4,1,ST[2]).rect(11,1,1,1,ST[4]); p.px(7,2,RUST[1]); return p,(2,1)
def knuckles():
    p=Piece(5,5); p.rect(0,1,2,3,STEEL[0]).rect(2,0,2,5,STEEL[1]).rect(2,0,2,1,STEEL[2]); [p.px(4,y,STEEL[2]) for y in (0,2,4)]; [p.px(3,y,STEEL[2]) for y in (2,)]; return p,(1,2)
def knuckles_flat():
    p=Piece(9,4); p.rect(0,0,9,2,STEEL[1]).rect(0,0,9,1,STEEL[2]); [p.rect(x,1,1,1,(12,12,16)) for x in (1,3,5,7)]; p.rect(1,2,7,1,STEEL[0]).rect(2,3,5,1,STEEL[1]); return p
def pipe():
    p=Piece(20,5); p.rect(0,1,16,3,ST[2]).rect(0,1,16,1,ST[4]).rect(0,3,16,1,ST[1]).rect(15,0,5,5,ST[2]).rect(15,0,5,1,ST[4]).rect(15,4,5,1,ST[1]).rect(17,0,1,5,ST[1]).rect(19,1,1,3,ST[0])
    for x,y in ((5,2),(6,2),(9,3),(12,2),(13,1),(16,3),(18,2)): p.px(x,y,RUST[1+x%2])
    p.rect(0,1,4,3,DARK[2]).rect(0,1,4,1,DARK[3]).rect(0,3,4,1,DARK[1]); return p,(2,2)
EDGE=(226,232,240)
def plate(p,x,y,w,h,bolts,bolt=1):     # steel bolted over whatever is already drawn there
    m=p.a[...,3]>0; old=p.a.copy(); p.rect(x,y,w,h,ST[3]); rows=[r for r in range(y,min(y+h,p.h)) if m[r,x:x+w].any()]; top=max(1,h//6)
    for i in range(x,min(x+w,p.w)):
        on=[r for r in rows if m[r,i]]
        for r in on[:top]: p.px(i,r,ST[4])
        for r in on[-top:]: p.px(i,r,ST[2])
    for a,b in bolts: p.rect(a,b,bolt,bolt,ST[2]); bolt>1 and p.px(a,b,EDGE)
    p.a[~m]=old[~m]
def bat():
    p=Piece(25,5); p.rect(0,1,1,3,BAT[1]); p.rect(1,1,7,2,DARK[2]).rect(1,1,7,1,DARK[3]); [p.px(x,2,DARK[1]) for x in (2,4,6)]
    for x in range(8,25):
        t=2 if x<11 else 3 if x<15 else 4 if x<18 else 5; y0=2-t//2; p.rect(x,y0,1,t,BAT[1]).rect(x,y0,1,1,BAT[3]).rect(x,y0+1,1,max(1,t//3),BAT[2]).rect(x,y0+t-1,1,1,BAT[0])
    p.cut(24,0,1,1).cut(24,4,1,1); plate(p,12,0,2,5,[(12,2)]); plate(p,18,0,4,4,[(18,1),(21,1),(18,3),(21,3)]); return p,(4,2)
def machete():
    p=Piece(23,5); p.rect(0,1,6,3,WOOD[0]).rect(0,1,6,1,WOOD[1]).rect(0,3,2,1,WOOD[1]); [p.px(x,2,ST[4]) for x in (1,4)]
    for x in range(6,22):
        t=3 if x<11 else 4 if x<19 else 22-x; y0=1 if x<11 else 5-t
        for j in range(t): p.px(x,y0+j,ST[2] if j==0 else (226,232,240) if j==t-1 else ST[4] if j==t-2 else ST[3])
    p.px(9,2,RUST[2]); p.px(13,2,RUST[1]); p.px(14,3,RUST[2]); return p,(3,2)
def axe():
    """a fire axe: the edge flares out on one side, a spike on the other"""
    p=Piece(26,13); y=4; p.rect(0,y,25,2,WOOD[1]).rect(0,y,25,1,WOOD[2]).rect(0,y,2,2,WOOD[0]); [p.px(x,y+1,WOOD[0]) for x in (5,9,14)]
    p.rect(20,y-1,4,4,RED[1]).rect(20,y-1,4,1,RED[2]); p.rect(20,y-2,3,1,RED[2]).rect(21,y-3,1,1,ST[3]).rect(21,y-4,1,1,ST[4])
    for j,(x,w) in enumerate(((20,4),(19,6),(18,8),(17,9),(17,9))): c=RED[1] if j<3 else ST[3]; p.rect(x,y+3+j,w,1,c); p.px(x+w-1,y+3+j,RED[2] if j<3 else ST[4])
    p.rect(17,y+7,9,1,(226,232,240)); p.rect(18,y+8,7,1,(226,232,240)); return p,(5,y)
def katana():
    p=Piece(34,5); p.rect(0,2,9,2,DARK[2]).rect(0,3,9,1,DARK[1]); [p.px(x,2+(x//2)%2,RAGS[2]) for x in range(1,8,2)]; p.rect(9,1,1,4,BRASS[2]).rect(9,3,1,2,BRASS[1])
    for x in range(10,33):
        y=2 if x<20 else 1 if x<29 else 0; p.px(x,y,ST[3] if x%7 else ST[2]); p.px(x,y+1,(232,238,244))
    p.px(33,0,(232,238,244)); return p,(4,2)
def chainsaw():
    p=Piece(31,12); p.rect(2,4,12,7,ORG[1]).rect(2,4,12,1,ORG[3]).rect(2,5,12,2,ORG[2]).rect(2,10,12,1,ORG[0]).rect(5,7,5,3,DARK[1]).rect(6,8,3,1,DARK[3]).rect(0,5,2,5,DARK[1]).rect(0,5,2,1,DARK[2])
    p.rect(4,0,8,1,DARK[2]).rect(4,1,1,3,DARK[1]).rect(11,1,1,3,DARK[1]).rect(12,2,2,2,ST[2])
    p.rect(14,5,16,4,ST[2]).rect(14,6,16,1,ST[3]).rect(14,5,16,1,ST[0]).rect(14,8,16,1,ST[0]).rect(30,6,1,2,ST[0]); [p.px(x,4,ST[4]) for x in range(15,30,3)]; [p.px(x,9,ST[4]) for x in range(16,30,3)]; return p,(1,7)
ALL=[('Shiv',shiv,62,dict(hair=3,hc='black',top='ripped',skin='pale')),('Brass knuckles',knuckles,0,dict(hair=None,top='down',shirt='tank',skin='brown')),('Pipe',pipe,52,dict(hair=0,hc='blue',top='zipped',suit='orange')),('Baseball bat',bat,68,dict(hair=2,hc='blond' if 'blond' in Q.HAIRS else 'brown',top='open',suit='blue')),('Machete',machete,48,dict(hair=6,hc='red' if 'red' in Q.HAIRS else 'pink',top='zipped',suit='green')),('Fire axe',axe,62,dict(hair=5,hc='brown',top='ripped',skin='olive')),('Katana',katana,50,dict(hair=4,hc='black',top='open',suit='purple')),('Chainsaw',chainsaw,0,dict(hair=1,hc='pink',top='long',suit='orange',skin='tan'))]
PAD=26
def hold(img,art,grip,angle,front=False):
    """turned around his fist, one screen pixel at a time like in the game; the fist goes over it"""
    a=np.pad(img,((PAD,0),(6,PAD),(0,0))); base=a.copy(); hx,hy=11.4+P.OX+6,P.HT-3-30.2+PAD; t=np.radians(angle); c,s=np.cos(t),np.sin(t); h,w=art.shape[:2]
    for y in range(a.shape[0]):
        for x in range(a.shape[1]):
            dx,dy=x+.5-hx,y+.5-hy; u=dx*c-dy*s+grip[0]+.5; v=dx*s+dy*c+grip[1]+.5; i,j=int(np.floor(u)),int(np.floor(v))
            if 0<=i<w and 0<=j<h and art[j,i,3]: a[y,x]=art[j,i]
    if not front:
        for y in range(a.shape[0]):
            for x in range(a.shape[1]):
                if (x+.5-hx)**2+(y+.5-hy)**2<2.3**2 and base[y,x,3]: a[y,x]=base[y,x]
    return a
def man(k):
    n,f,ang,look=ALL[k]; p,g=f(); return hold(Q.build(**dict(dict(shirt='tank',shoe='combat',gun=False),**look)),p.a,g,ang,front=(f is knuckles))
def floor(k): return knuckles_flat().a if ALL[k][1] is knuckles else ALL[k][1]()[0].a
if __name__=='__main__':
    Z=6; CW=(34+6+PAD)*Z; H=640; o=Image.new('RGB',(4*(CW+16)+16,2*H+20),(38,41,52)); d=ImageDraw.Draw(o)
    for k in range(8):
        x=16+k%4*(CW+16); y=12+k//4*H; d.text((x,y),ALL[k][0],font=F(26,True),fill=(240,236,225)); m=Image.fromarray(man(k)[6:]); m=m.resize((m.width*Z,m.height*Z),0); o.paste(m,(x,y+20),m)
        d.rectangle([x,y+491,x+CW,y+493],fill=(92,98,116)); a=Image.fromarray(floor(k)); s=7; a=a.resize((a.width*s,a.height*s),0); o.paste(a,(x+30,y+616-a.height),a); d.rectangle([x,y+616,x+CW,y+618],fill=(92,98,116))
    o.save('melee_weapons.png')
    im=BASE.copy(); xs=(120,205,290,360,480,640,730,830)
    for k,x in enumerate(xs): m=man(k); put(im,m,x,504-(m.shape[0]-3)-0,.95)
    for k,x in enumerate((176,196,212,232,262,286,308)): a=floor(k); put(im,a,x if k<6 else 640,396-a.shape[0],.95)
    a=floor(7); put(im,a,740,396-a.shape[0],.95); big(im,(0,0,960,540),2).save('melee_in_game.png'); big(im,(100,420,520,510),4).save('melee_close_1.png'); big(im,(560,420,960,510),4).save('melee_close_2.png')
