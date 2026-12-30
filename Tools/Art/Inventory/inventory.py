"""The inventory: a sign in the top stone, and what hangs on his belt."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import prisoner as P, parts2 as Q
from prison import Piece, R
from font import G
ST=R('14161c','2a2e38','474d5b','7f8899','aab4c4'); WOOD=R('4a2412','7a3d1c','a65a2a'); GRIP=R('1a1512','3f342b','544639')
GRN=R('1d2b16','35502a','55783c','86a85c'); BRASS=R('6e4716','c08a30','f2c75c'); GLASS=R('1f3a20','3a6b38','6fa65c'); FIRE=R('b8330f','ff7a1e','ffd257'); RAG=R('8a8272','cfc6ae')
SKIN=R('a8694a','c98a62','dfa577'); INK=(232,226,210); RED=(214,58,48); PLATE=R('12151b','1f2531','2e3645','515d70','7c889c')

# ---------------- icons
def pistol():
    p=Piece(22,14); p.rect(1,1,20,5,ST[2]).rect(1,1,20,1,ST[4]).rect(1,2,20,1,ST[3]).rect(20,3,1,2,ST[0]); [p.rect(x,2,1,3,ST[1]) for x in (3,5,7)]
    p.rect(2,6,16,1,ST[1]).rect(2,7,6,6,GRIP[1]).rect(1,10,6,4,GRIP[1]).rect(3,8,3,4,GRIP[2]).rect(8,9,4,1,ST[1]).rect(11,7,1,2,ST[1]).rect(1,0,1,1,ST[3]).rect(19,0,1,1,ST[3]); return p
def ak():
    p=Piece(40,14); p.rect(0,4,9,4,WOOD[1]).rect(0,4,9,1,WOOD[2]).rect(0,8,5,1,WOOD[0]).rect(9,3,14,4,ST[2]).rect(9,3,14,1,ST[4]).rect(9,7,13,1,ST[1])
    p.rect(23,3,8,4,WOOD[1]).rect(23,3,8,1,WOOD[2]).rect(31,4,9,1,ST[3]).rect(31,5,7,1,ST[1]).rect(36,1,1,3,ST[2]).rect(21,1,2,2,ST[2]).rect(11,8,3,5,WOOD[0]).rect(10,10,3,3,WOOD[0])
    for i,(x,y) in enumerate(((17,8),(17,9),(18,10),(19,11),(20,12))): p.rect(x,y,5,1,ST[1]).rect(x,y,1,1,ST[3])
    return p
def fist():
    p=Piece(15,13); p.rect(1,2,11,8,SKIN[1]).rect(2,1,9,1,SKIN[2]).rect(1,10,10,2,SKIN[0]); [p.rect(x,1,1,5,SKIN[0]) for x in (4,7,10)]; p.rect(2,6,7,3,SKIN[2]).rect(2,9,7,1,SKIN[0]); return p
def mag9(): p=Piece(6,13); p.rect(0,2,6,11,ST[1]).rect(0,2,1,11,ST[3]).rect(1,0,4,2,BRASS[1]).rect(1,0,3,1,BRASS[2]).rect(0,12,6,1,ST[3]); [p.rect(3,y,1,1,BRASS[1]) for y in (4,6,8,10)]; return p
def magak():
    p=Piece(10,13)
    for y in range(2,13): x=(0,0,0,0,0,0,1,1,2,2,3,3,4)[y]; p.rect(x,y,6,1,ST[1] if y%3 else ST[2]).rect(x,y,1,1,ST[3])
    return p.rect(1,0,4,2,BRASS[1]).rect(1,0,3,1,BRASS[2])
def grenade(): p=Piece(10,13); p.rect(1,4,8,8,GRN[1]).rect(2,12,6,1,GRN[0]).rect(2,4,5,7,GRN[2]).rect(2,5,2,3,GRN[3]).rect(1,7,8,1,GRN[0]).rect(5,4,1,8,GRN[0]).rect(3,1,4,3,ST[2]).rect(3,1,5,1,ST[4]).rect(8,2,1,5,ST[3]); return p
def molotov(): p=Piece(9,14); p.rect(1,7,7,7,GLASS[1]).rect(3,4,3,3,GLASS[1]).rect(2,8,1,5,GLASS[2]).rect(3,9,4,4,(150,92,30)).rect(3,3,3,2,RAG[0]).rect(4,2,2,2,RAG[1]).rect(5,0,1,2,FIRE[2]).rect(6,1,1,2,FIRE[1]).rect(4,1,1,1,FIRE[1]); return p

# ---------------- the sign
def put(im,a,x,y,k=1.):
    h,w=a.shape[:2]; m=a[...,3]>0; reg=im[y:y+h,x:x+w]; reg[m]=np.clip(a[m][:,:3]*k,0,255)
def write(im,x,y,t,c):
    for ch in t:
        for j,r in enumerate(G[ch]):
            for i,b in enumerate(r):
                if b=='#': im[y+j,x+i]=c
        x+=len(G[ch][0])+1
    return x
def wide(t): return sum(len(G[c][0])+1 for c in t)-1
SW,SH=182,25
def sign(weapon,bullets,mags,tool):
    """mags: (icon, how many, does it fit)"""
    p=Piece(SW,SH,4); p.rect(0,0,SW,SH,PLATE[2]).rect(0,0,SW,1,PLATE[4]).rect(0,SH-1,SW,1,PLATE[0]).rect(0,0,1,SH,PLATE[3]).rect(SW-1,0,1,SH,PLATE[1]).speck(1,1,SW-2,SH-2,PLATE[3],.03).speck(1,1,SW-2,SH-2,(106,53,32),.02)
    for x,w in ((6,72),(81,58),(142,34)): p.rect(x,3,w,SH-6,PLATE[0]).rect(x,SH-4,w,1,PLATE[3])
    for x in (2,SW-4):
        for y in (3,SH-5): p.rect(x,y,2,2,PLATE[4]).px(x+1,y+1,PLATE[0])
    im=p.a[...,:3].astype(float); w=weapon()
    y=(SH-w.h)//2
    if bullets is None: put(im,w.a,6+(72-w.w)//2,y)
    else:
        put(im,w.a,9+(40-w.w)//2,y); t=str(bullets); write(im,74-wide(t),7,t,INK if bullets else RED)
    x=85
    for icon,n,fits in mags:
        i=icon(); put(im,i.a,x,6,1. if fits else .38); write(im,x+i.w+2,7,str(n),INK if fits else (84,88,98)); x+=28
    if tool: i=tool[0](); put(im,i.a,147,(SH-i.h)//2); write(im,162,7,str(tool[1]),INK)
    return im

# ---------------- the belt, over a finished prisoner
def belt(img,mags=(),tool=None,n=0):
    f=P.Fig(1.0); f.img=img.copy(); body=f.img[...,3]>0
    def b(x,row,c):
        px,py=x+P.OX,P.HT-3-row
        if 0<=px<f.w and 0<=py<f.h: f.img[py,px]=(*c,255)
    for x in range(-4,4) if mags or n else (): 
        for r,c in ((21,(24,18,16)),(20,(58,42,30))):
            if body[P.HT-3-r,x+P.OX]: b(x,r,c)
    x=2
    for kind in mags:         # in front, one next to the other
        low=18 if kind=='9' else 17
        for r in range(low,21): s=1 if kind=='a' and r<19 else 0; b(x+s,r,ST[3]); b(x+1+s,r,ST[1])
        b(x,21,BRASS[2]); b(x+1,21,BRASS[1]); x-=3
    for k in range(n):        # behind
        x=-4-k*4
        if tool=='grenade':
            for r in (17,18,19): b(x,r,GRN[2]); b(x+1,r,GRN[3] if r==19 else GRN[2]); b(x+2,r,GRN[1])
            b(x+1,20,ST[3]); b(x+2,20,ST[4]); b(x+1,16,GRN[1])
        else:
            for r in (16,17,18): b(x,r,GLASS[2]); b(x+1,r,(176,110,36)); b(x+2,r,GLASS[1])
            b(x+1,19,GLASS[2]); b(x+1,20,RAG[1]); b(x+2,21,RAG[1])
    return f.img

STATES=[('Just fists',(fist,None,[],None)),('A fresh pistol: loaded, plus two magazines',(pistol,12,[(mag9,2,True)],None)),('With two grenades',(pistol,7,[(mag9,2,True)],(grenade,2))),
        ('You grab a used AK: 6 bullets, and the 9mm goes dark because it doesn\'t fit',(ak,6,[(mag9,2,False)],(grenade,2))),('A fresh AK: both kinds on you',(ak,30,[(magak,2,True),(mag9,2,False)],(molotov,1))),('Empty, nothing that fits: throw it',(ak,0,[(mag9,1,False)],(molotov,1)))]
WHO=[('Nothing',dict(hair=0,hc='green',top='zipped',fl='ripped'),((),None,0)),('Two magazines',dict(hair=0,hc='green',top='zipped',fl='ripped'),(('9','9'),None,0)),('Magazines, two grenades',dict(hair=0,hc='green',top='zipped',fl='ripped'),(('9','9'),'grenade',2)),
     ('AK magazines, a molotov',dict(hair=1,hc='pink',top='open',suit='blue',skin='brown'),(('a','a'),'molotov',1)),('Clothes rolled down',dict(hair=3,hc='black',top='down',suit='orange',skin='pale'),(('9',),'grenade',1))]
F=lambda s,b=False: ImageFont.truetype('arialbd.ttf' if b else 'arial.ttf',s)
def man(look,b): return belt(Q.build(**dict(dict(shirt='tank',shoe='combat'),**look)),*b)

if __name__=='__main__':
    # the sign and the belt, close up
    Z=5; B=9; W=SW*Z*2+90; rows=3; top=70+rows*(SH*Z+62); o=Image.new('RGB',(W,top+80+P.HT*B+20),(24,25,31)); d=ImageDraw.Draw(o); d.text((30,18),'The sign: weapon and bullets, magazines, tool',font=F(28,True),fill=(240,236,225))
    for i,(t,s) in enumerate(STATES):
        x=30+i%2*(SW*Z+30); y=66+i//2*(SH*Z+62); d.text((x,y),t,font=F(20),fill=(205,203,196)); o.paste(Image.fromarray(sign(*s).astype(np.uint8)).resize((SW*Z,SH*Z),0),(x,y+30))
    d.text((30,top+4),'The belt: what everyone else sees',font=F(28,True),fill=(240,236,225))
    for i,(t,l,b) in enumerate(WHO):
        im=Image.fromarray(man(l,b)); im=im.resize((im.width*B,im.height*B),0); x=30+i*(W-60)//5; o.paste(im,(x,top+70),im); d.text((x+20,top+48),t,font=F(20),fill=(205,203,196))
    o.save('inventory_parts.png')
    # in the game, true size
    a=np.asarray(Image.open('arena_px.png').convert('RGB')).astype(float).copy(); put(a,np.dstack([sign(*STATES[2][1]),np.full((SH,SW),255.)]),480-SW//2,6)
    def stand(i,x,floor,flip,label=None,k=.92):
        m=man(WHO[i][1],WHO[i][2]); m=m[:,::-1] if flip else m; put(a,m,x,floor-(P.HT-3),k)
        if label: write(a,x+(17-wide(label)//2 if not flip else 17-wide(label)//2),floor-P.HT-15,label,(240,240,240))
    stand(2,196,396,False,'P1'); stand(3,276,396,True,'P2'); stand(4,520,504,False)
    s=Image.fromarray(np.clip(a,0,255).astype(np.uint8)); s.resize((1920,1080),0).save('inventory_in_game.png'); s.crop((150,305,340,412)).resize((1520,856),0).save('inventory_close.png')
