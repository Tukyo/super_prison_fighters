# All the cards, for review. python Tools/run.py Art/Cards/cards.py [part of a title]
import sys,os
from handmade import *
ORANGE,DARK,PINK,BLUE,ACID,FLAME=C('e08a3c 3b3846 dc9aa0 6f93c4 7fbf3a e8702a')
P2=lambda p:list(zip(p,p[1:])); LOOP=lambda p:list(zip(p,p[1:]+p[:1]))
def line(im,w,*pts,col=INK): pen(im,[list(q) for q in P2(list(pts))],w,col)          # straight, with corners
def curve(im,w,*pts,col=INK): pen(im,[list(pts)],w,col)
def many(im,w,*segs,col=INK): pen(im,[[(a,b),(c,d)] for a,b,c,d in segs],w,col)
def shape(im,pts,col=None,step=3,w=1.,seed=1,hw=.75): # paper, pencil, then the outline
    im[poly(pts)]=PAPER
    if col is not None: hatch(im,pts,col,step,hw,seed)
    pen(im,[list(q) for q in LOOP(list(pts))],w)
def ball(im,x,y,r,col=None,step=3,w=1.,r2=None): c=circle(x,y,r,r2,17); im[poly(c)]=PAPER; col is not None and hatch(im,c,col,step,.75,int(x)); pen(im,[c],w)
def dots(im,pts,r=.9,col=INK): [dot(im,x,y,r,col) for x,y in pts]
def dashed(im,pts,w=.5,col=INK,on=3,off=3): # along a smooth line
    p=np.array(hand.smooth(pts,4) if len(pts)>2 else pts,float); d=np.r_[0,np.cumsum(np.hypot(*np.diff(p,axis=0).T))]; f=lambda t:(np.interp(t,d,p[:,0]),np.interp(t,d,p[:,1])); t=0
    while t<d[-1]: pen(im,[[f(t),f(min(t+on,d[-1]))]],w,col); t+=on+off
POSE=dict(stand=[[(0,7),(0,28)],[(0,12),(-7,20),(-8,28)],[(0,12),(7,20),(8,28)],[(0,28),(-4,38),(-6,49)],[(0,28),(4,38),(6,49)]],
 run=[[(-1,7),(-7,26)],[(-3,12),(6,18),(13,12)],[(-3,12),(-12,14),(-17,22)],[(-7,26),(4,31),(4,43)],[(-7,26),(-14,34),(-25,33)]],
 cheer=[[(0,7),(0,28)],[(0,13),(-9,8),(-12,-3)],[(0,13),(9,8),(12,-3)],[(0,28),(-5,38),(-7,49)],[(0,28),(5,38),(7,49)]],
 point=[[(0,7),(0,28)],[(0,13),(11,13),(22,11)],[(0,13),(-8,19),(-4,27)],[(0,28),(-4,38),(-6,49)],[(0,28),(4,38),(6,49)]],
 jump=[[(0,7),(-2,25)],[(0,12),(-10,6),(-13,-3)],[(0,12),(10,7),(14,-2)],[(-2,25),(-11,28),(-13,38)],[(-2,25),(7,28),(5,38)]],
 fly=[[(-3,6),(-13,20)],[(-6,10),(4,14),(10,8)],[(-6,10),(-14,7),(-20,1)],[(-13,20),(-22,21),(-29,16)],[(-13,20),(-8,28),(-4,36)]])
def guy(im,x,y,pose='stand',face='sad',flip=False,r=6.5,w=.85,k=1.): f=-1 if flip else 1; man(im,x,y,[[(x+a*f*k,y+b*k) for a,b in l] for l in POSE[pose]],face,r,w)
def shade_guy(im,x,y,pose,col,flip=False): f=-1 if flip else 1; pen(im,[circle(x,y,6.5)]+[[(x+a*f,y+b) for a,b in l] for l in POSE[pose]],.8,col)
def pistol(im,x,y,f=1,seed=3,back=False): # its muzzle ends up at (x+36*f, y+5)
    q=lambda *p:[(x+a*f,y+b) for a,b in p]; shape(im,q((2,12),(15,12),(13,33),(1,33)),BROWN,3,1.,seed+1); shape(im,q((0,0),(36,0),(36,11),(0,11)),GREY,3,1.,seed); line(im,.75,*q((15,18),(22,19),(24,12))); many(im,.6,*[(x+a*f,y+2,x+a*f,y+9) for a in(4,8,12)])
def flash(im,x,y,f=1,k=1.): shape(im,[(x+a*f*k,y+b*k) for a,b in((0,0),(6,-9),(8,-4),(17,-10),(13,-2),(22,1),(13,4),(16,12),(8,6),(5,12))],GOLD,3,.75,5)
def slug(im,x,y,ang=0,k=1.,col=GOLD,w=.9): # a bullet, pointing the way it flies
    a=np.radians(ang); R=lambda u,v:(x+(u*np.cos(a)-v*np.sin(a))*k,y+(u*np.sin(a)+v*np.cos(a))*k); c=[R(*q) for q in((-8,-5),(3,-5),(8,-3.4),(11,0),(8,3.4),(3,5),(-8,5))]; shape(im,c,col,3,w,4); line(im,w*.7,R(3,-5),R(3,5))
def knife(im,x,y,ang=0,k=1.,col=GREY): # its point is at 26, its end at -14
    a=np.radians(ang); R=lambda u,v:(x+(u*np.cos(a)-v*np.sin(a))*k,y+(u*np.sin(a)+v*np.cos(a))*k); shape(im,[R(*q) for q in((0,-3.5),(17,-3.5),(26,2.5),(0,3))],col,3,.9,2); shape(im,[R(*q) for q in((-14,-2.6),(0,-2.6),(0,2.6),(-14,2.6))],BROWN,3,.9,3); line(im,.9,R(0,-6),R(0,6))
def drop(im,x,y,k=1.,col=BLOOD,out=True): c=[(x,y-7*k),(x+4*k,y),(x+3.4*k,y+4*k),(x,y+6*k),(x-3.4*k,y+4*k),(x-4*k,y)]; im[poly(c)]=col; out and pen(im,[list(q) for q in LOOP(c)],.6)
def puddle(im,x,y,w,h=2.6,col=BLOOD): im[((xx-x)/w)**2+((yy-y)/h)**2<=1]=col
def bone(im,a,b,t=3.4,col=None): # from a to b
    a,b=np.array(a,float),np.array(b,float); u=(b-a)/np.hypot(*(b-a)); n=np.array([-u[1],u[0]]); c=[a+n*t*.6,a+n*t*1.6-u*t*.6,a-u*t*1.6+n*t*.7,a-u*t*.4,a-u*t*1.6-n*t*.7,a-n*t*1.6-u*t*.6,a-n*t*.6,b-n*t*.6,b-n*t*1.6+u*t*.6,b+u*t*1.6-n*t*.7,b+u*t*.4,b+u*t*1.6+n*t*.7,b+n*t*1.6+u*t*.6,b+n*t*.6]; shape(im,[tuple(q) for q in c],col,3,.85)
def heart(im,x,y,k,col=RED): c=[(x,y+13*k),(x-12*k,y),(x-13*k,y-7*k),(x-8*k,y-12*k),(x-2*k,y-10*k),(x,y-6*k),(x+2*k,y-10*k),(x+8*k,y-12*k),(x+13*k,y-7*k),(x+12*k,y)]; shape(im,c,col,3,1.,3)
def ground(im,y,a=16,b=112): line(im,.7,(a,y),(b,y+1))

def double_dash(im): shade_guy(im,36,50,'run',C('b9bccb')[0]); shade_guy(im,62,50,'run',C('8d97a8')[0]); guy(im,94,50,'run','happy'); ground(im,95); many(im,.55,(14,58,24,58),(12,68,20,68),(16,80,24,80)); many(im,.6,(40,102,60,102),(56,99,60,102),(56,105,60,102),(70,102,90,102),(86,99,90,102),(86,105,90,102))
def razor_dash(im):
    guy(im,80,58,'run','happy',w=.9); knife(im,99,71,-6,.5); many(im,.5,(40,46,72,54),(38,70,66,72),(42,84,62,84))
    man(im,33,45,[],'dead'); line(im,.85,(33,52),(33,62)); line(im,.85,(33,56),(25,62),(22,56)); line(im,.85,(33,56),(41,61),(45,55)); line(im,.85,(27,72),(27,84),(23,95),(20,106)); line(im,.85,(27,84),(33,95),(34,106)); curve(im,.8,(16,72),(34,66),(54,61),col=RED); drop(im,40,72,.5); drop(im,20,78,.45); drop(im,34,78,.4); ground(im,107,14,108)
def ghost(im):
    c=[(44,104),(42,70),(46,52),(58,44),(71,51),(76,68),(76,104),(70,98),(65,105),(59,98),(54,105),(49,98)]; im[poly(c)]=np.array([255,255,255.]); pen(im,[list(q) for q in LOOP(c)],1.); [ball(im,x,64,2.6,INK,1,.7) for x in(54,66)]; ball(im,60,76,3,INK,1,.7,4); line(im,.85,(52,104),(50,113),(46,113)); line(im,.85,(67,104),(70,113),(75,112))
    slug(im,24,84,0,.8); dashed(im,[(36,84),(88,84)]); slug(im,98,84,0,.8); write(im,'BOO',42,.9,.7,4,84)
def double_jump(im):
    guy(im,80,42,'jump','happy'); dashed(im,[(22,106),(32,84),(46,78),(56,88)]); dashed(im,[(56,88),(60,70),(70,64)]); [ball(im,x,y,r,None,3,.75) for x,y,r in((50,93,4),(57,95,5),(64,93,4))]; many(im,.5,(52,102,50,106),(58,103,58,108),(64,102,66,106)); ground(im,110,14,46); ground(im,110,86,112); many(im,.45,*[(46+k*5,112,44+k*5,117) for k in(0,8)])
def greased(im):
    man(im,88,78,[[(82,82),(60,88)],[(76,84),(86,92),(98,88)],[(78,83),(70,74),(76,66)],[(60,88),(46,84),(36,88)],[(60,88),(48,92),(38,97)]],'shock'); shape(im,[(58,94),(80,92),(83,98),(80,103),(58,104),(55,99)],PINK,3,.95); write(im,'SOAP',95.5,.42,.35,3,60)
    [ball(im,x,y,r,None,3,.6) for x,y,r in((30,66,3),(40,58,4.4),(52,66,2.4),(24,78,2),(46,72,2))]; many(im,.55,(14,86,28,86),(12,94,30,94),(16,102,44,102)); ground(im,107)
def cardio(im): heart(im,62,66,1.75); many(im,2.4,(42,56,82,56)); many(im,1.6,(42,56,82,56),col=np.array([255,255,255.])); [dot(im,x,65,1.6,INK) for x in(55,68)]; curve(im,.8,(55,72),(61,76),(68,72)); line(im,.95,(54,86),(44,96),(47,107),(53,107)); line(im,.95,(69,86),(82,92),(90,85),(95,89)); line(im,.95,(39,68),(30,76),(36,84)); line(im,.95,(85,68),(96,66),(98,56)); many(im,.55,(14,66,24,66),(12,78,22,78),(16,90,28,90)); drop(im,94,46,.4,BLUE); drop(im,101,53,.35,BLUE); ground(im,109)
def extra_pint(im):
    c=[(40,50),(78,50),(75,110),(43,110)]; f=[(41,60),(77,60),(75,109),(43,109)]; im[poly(f)]=BLOOD; hatch(im,f,C('8a1620')[0],5,.6,3); pen(im,[list(q) for q in LOOP(c)],1.1); curve(im,1.1,(78,62),(94,64),(93,88),(76,94)); curve(im,.9,(78,69),(87,71),(86,83),(77,86))
    foam=[(37,56),(35,48),(42,42),(50,44),(57,38),(66,43),(75,41),(82,48),(80,56),(70,59),(58,57),(48,60)]; shape(im,foam,C('dc7a80')[0],4,1.,2); drop(im,32,72,.6); drop(im,28,88,.5); many(im,.9,(49,68,48,98),col=C('e8a0a0')[0])
def fast_clotting(im):
    ball(im,64,56,19,None); many(im,.9,(56,53,60,55),(72,53,68,55)); [dot(im,x,57,1.6,INK) for x in(58,70)]; curve(im,.8,(57,66),(64,68),(71,66))
    def aid(x,y,a,k=1.): t=np.radians(a); R=lambda u,v:(x+(u*np.cos(t)-v*np.sin(t))*k,y+(u*np.sin(t)+v*np.cos(t))*k); shape(im,[R(*q) for q in((-12,-4),(12,-4),(14,0),(12,4),(-12,4),(-14,0))],C('e0a878')[0],2,.8,2); line(im,.6,R(-4,-4),R(-4,4)); line(im,.6,R(4,-4),R(4,4))
    line(im,.95,(64,75),(64,102)); line(im,.95,(64,82),(50,90),(42,84)); line(im,.95,(64,82),(78,90),(87,84)); line(im,.95,(64,102),(56,117)); line(im,.95,(64,102),(72,117)); aid(72,43,28); aid(50,66,-40,.8); aid(64,91,-22); aid(83,88,-30,.7); aid(57,112,-64,.6)
def thick_skin(im):
    ball(im,62,88,27,C('e6b48c')[0],4,1.1,24); man(im,62,54,[[(38,80),(26,86),(24,96)],[(86,80),(98,86),(100,96)],[(52,110),(51,118),(46,118)],[(73,110),(74,118),(80,118)]],'happy',9,1.); knife(im,36,74,40,.62); knife(im,92,72,142,.62); knife(im,62,122,-90,.55); knife(im,90,102,205,.58); many(im,.5,(26,54,32,60),(98,52,92,58))
def adrenaline(im):
    a=np.radians(-32); R=lambda u,v:(60+u*np.cos(a)-v*np.sin(a),76+u*np.sin(a)+v*np.cos(a)); q=lambda *p:[R(*c) for c in p]; shape(im,q((-24,-9),(18,-9),(18,9),(-24,9)),None); f=q((-10,-8),(17,-8),(17,8),(-10,8)); hatch(im,f,ACID,2,.8,2); line(im,1.,*q((-10,-9),(-10,9))); pen(im,[list(c) for c in LOOP(q((-24,-9),(18,-9),(18,9),(-24,9)))],1.1); shape(im,q((18,-4),(24,-3),(24,3),(18,4)),GREY,2,.9); line(im,.8,*q((24,0),(46,0))); line(im,1.8,*q((-24,0),(-38,0))); line(im,1.3,*q((-38,-9),(-38,9))); line(im,1.2,*q((-24,-13),(-24,13))); many(im,.6,*[(*R(k,-9),*R(k,-4)) for k in(-4,2,8,13)]); drop(im,104,44,.5,ACID)
    many(im,.7,(24,52,30,58),(36,44,38,52),(16,66,24,68)); write(im,'!!!',98,1.2,1.,3,78)
def second_wind(im):
    shape(im,[(18,106),(18,66),(23,55),(35,50),(47,55),(52,66),(52,106)],GREY,4,1.1,2); im[poly([(23,65),(47,65),(47,79),(23,79)])]=PAPER; write(im,'RIP',67,.95,.8,3,25); curve(im,1.,(14,108),(40,101),(66,103),(92,101),(114,108)); m=[(16,109),(40,102),(66,104),(92,102),(112,109),(112,116),(16,116)]; hatch(im,m,BROWN,3,.8,4)
    def b(a,c,t=1.5): line(im,t+.85,a,c); line(im,t-.35,a,c,col=np.array([255,255,255.]))                                   # one little bone
    b((80,104),(82,86),1.7); b((88,104),(87,86),1.7); [ball(im,x,y,2.6,None,3,.75) for x,y in((81,82),(86,81),(84,77),(89,78))]                      # two bones in the arm, and the wrist
    for P in([(77,73),(71,63),(67,55),(64,48)],[(82,71),(79,59),(77,49),(76,41)],[(87,71),(87,58),(87,47),(88,38)],[(92,72),(95,61),(97,51),(100,43)]): [b((a[0]+(c[0]-a[0])*.10,a[1]+(c[1]-a[1])*.10),(a[0]+(c[0]-a[0])*.72,a[1]+(c[1]-a[1])*.72),1.35) for a,c in P2(P)]
    for a,c in(((94,79),(101,74)),((103,72),(108,65))): b(a,c,1.35)
    many(im,.6,(60,64,55,60),(108,52,113,49),(70,100,68,95),(96,100,98,95),(24,104,22,99),(28,104,29,98))
def acid_blood(im):
    drop(im,64,56,3.1,ACID); curve(im,1.1,(57,56),(57,65),(62,69),col=C('d4f08a')[0]); c=[(14,98),(48,98),(50,106),(56,101),(60,114),(66,104),(71,112),(76,100),(80,98),(114,98),(114,104),(84,104),(78,112),(72,121),(65,116),(58,122),(52,114),(46,104),(14,104)]; shape(im,c,GREY,3,1.,3); [drop(im,x,y,k,ACID) for x,y,k in((54,87,.5),(74,85,.6),(88,92,.4))]
    for x0 in(38,64,92): curve(im,.6,(x0,92),(x0-3,86),(x0+2,80),(x0-1,74)) if x0!=64 else None
    write(im,'TSSS',44,.8,.6,3,84)
def bone_bomb(im):
    for a in range(0,360,45): t=np.radians(a+12); bone(im,(63+31*np.cos(t),80+27*np.sin(t)),(63+45*np.cos(t),80+39*np.sin(t)),2.5)
    ball(im,63,78,19,DARK,2,1.2); [ball(im,x,75,5,None,3,.8) for x in(55,71)]; [dot(im,x,75,2.2,INK) for x in(55,71)]; shape(im,[(61,84),(65,84),(63,80)],None,3,.6); im[poly([(54,88),(72,88),(70,94),(56,94)])]=PAPER; many(im,.6,(54,88,72,88),(56,94,70,94),(58,88,58,94),(63,88,63,94),(68,88,68,94)); curve(im,1.,(70,60),(74,50),(82,50),(84,44)); flash(im,84,42,1,.5)
def heavy_hands(im):
    man(im,64,44,[[(64,51),(64,78)],[(64,58),(50,64),(36,77)],[(64,58),(78,64),(92,77)],[(64,78),(58,95),(56,112)],[(64,78),(70,95),(72,112)]],'sad',7.5,.95); SK=C('e6b48c')[0]
    for x,f in((32,1),(96,-1)): # f points to his body, where the thumb is
        q=lambda *p:[(x+a*f,b) for a,b in p]; shape(im,q((-5,76),(6,76),(8,81),(14,85),(15,98),(15,109),(12,113),(9,110),(7,113),(3,113),(1,110),(-1,113),(-5,113),(-7,110),(-9,113),(-13,113),(-15,109),(-15,86),(-8,81)),SK,3,1.15,x)
        many(im,.85,*[(x+a*f,99,x+a*f,109) for a in(-7.5,0,7.5)]); curve(im,.7,*q((-14,99),(-11,96.5),(-7.5,99))); curve(im,.7,*q((-7.5,99),(-4,96.5),(0,99))); curve(im,.7,*q((0,99),(4,96.5),(7.5,99))); curve(im,.7,*q((7.5,99),(11,96.5),(14,99)))
        shape(im,q((14,84),(18,88),(18,96),(14,101),(7,102),(5,98),(11,95),(11,88)),SK,3,.95,x+1)
    many(im,.7,(14,115,50,115),(78,115,114,115),(20,118,30,118),(98,118,108,118)); many(im,.6,(12,104,9,101),(12,110,8,110),(116,104,119,101),(116,110,120,110)); drop(im,51,46,.4,BLUE); drop(im,77,41,.35,BLUE)
def impatient(im):
    ball(im,64,74,23,None,3,1.3); ball(im,64,74,19,None,3,.6); many(im,.8,(64,57,64,60),(64,88,64,91),(47,74,50,74),(78,74,81,74)); line(im,1.1,(64,74),(64,62)); line(im,1.1,(64,74),(73,79)); shape(im,[(60,46),(68,46),(68,51),(60,51)],GOLD,2,.9); many(im,1.,(82,55,86,51),(46,55,42,51)); line(im,1.,(55,95),(46,105),(50,116),(56,116)); line(im,1.,(73,95),(86,101),(94,95),(98,99)); many(im,.9,(52,66,59,69),(76,66,69,69)); many(im,.55,(14,70,30,70),(12,82,30,82),(18,94,34,94)); write(im,'NOW!',42,.9,.75,5,86)
def boomerang(im):
    guy(im,34,64,'point','happy'); dashed(im,[(58,70),(82,54),(106,58),(110,78),(96,96),(70,100),(48,88)],.55); knife(im,88,55,8,.72); many(im,.7,(47,87,54,86),(47,87,50,94)); curve(im,.6,(104,46),(109,47),(112,52)); curve(im,.6,(78,44),(74,45),(71,49)); ground(im,114,16,60)
def rubber_bullets(im):
    many(im,1.2,(18,38,18,118),(110,38,110,118)); [many(im,.5,(18,y,13,y+5),(110,y,115,y+5)) for y in range(42,116,9)]; dashed(im,[(30,112),(107,92)]); dashed(im,[(107,92),(21,70)]); dashed(im,[(21,70),(84,51)]); [many(im,.6,*q) for q in(((104,86,100,82),(105,98,102,102)),((24,64,28,60),(24,76,28,80)))]
    slug(im,86,50,-16,1.35,PINK,1.); [dot(im,x,y,1.1,INK) for x,y in((90,46),(91,51))]; write(im,'BOING!',96,.7,.6,3,30)
def contraband(im):
    shape(im,[(30,78),(92,78),(92,106),(30,106)],C('d8a060')[0],4,1.1,2); ic=[(28,80),(28,70),(94,70),(94,80),(88,84),(82,79),(76,86),(70,79),(62,85),(55,79),(48,86),(42,79),(35,84)]; shape(im,ic,PINK,3,1.,3); line(im,1.1,(20,108),(104,108)); line(im,.9,(26,112),(98,112))
    for x in(42,62,82): shape(im,[(x-1.6,70),(x-1.6,58),(x+1.6,58),(x+1.6,70)],BLUE,2,.7); drop(im,x,51,.6,FLAME)
    c=[(40,89),(78,87),(80,98),(41,100)]; im[poly(c)]=PAPER; [dashed(im,[a,b],.6,INK,2,2) for a,b in LOOP(c)]; knife(im,54,94,-3,.72)
def inside_man(im):
    ball(im,48,76,17,C('e6b48c')[0],4,1.); shape(im,[(28,62),(31,50),(48,43),(65,50),(68,62)],BLUE,2,1.1,3); shape(im,[(26,62),(70,62),(74,67),(28,67)],DARK,2,.9); shape(im,[(44,50),(52,50),(50,57),(46,57)],GOLD,2,.7); dot(im,43,74,1.6,INK); many(im,.9,(53,74,59,74)); curve(im,.9,(42,84),(49,87),(56,83)); curve(im,1.,(30,90),(24,100),(22,114)); curve(im,1.,(64,92),(73,100),(76,114)); shape(im,[(37,93),(60,93),(66,114),(30,114)],BLUE,3,1.,5)
    ball(im,98,84,6.5,None,3,1.3); line(im,1.3,(98,91),(98,112)); many(im,1.3,(98,106,104,106),(98,111,105,111)); write(im,'PSST!',46,.95,.75,5,76)
def crowd_favorite(im):
    for x in(24,38,52,66): many(im,1.6,(x,38,x,114)); 
    many(im,1.6,(18,40,72,40),(18,114,72,114)); man(im,45,62,[],'happy',8); line(im,.95,(45,70),(45,96)); line(im,.95,(45,78),(34,86),(30,80)); [many(im,1.5,(x,54,x,72),col=INK) for x in(38,52)]; line(im,1.1,(45,78),(60,74),(78,64)); knife(im,92,57,-24,.68); many(im,.55,(78,74,84,71),(82,80,90,76)); heart(im,94,88,.55); heart(im,106,104,.36); heart(im,84,106,.36)
def snitch(im):
    guy(im,32,62,'point','happy'); guy(im,94,62,'stand','sad'); shape(im,[(86,54),(84,43),(90,48),(94,40),(98,48),(104,43),(102,54)],GOLD,2,.9); line(im,.9,(94,24+8),(94,37)); many(im,.9,(90,33,94,37),(98,33,94,37)); many(im,.6,(60,68,72,66),(60,76,70,76),(60,60,70,56)); ground(im,113)
def cannibal(im):
    pen(im,[circle(63,96,38,13,21)],1.1); pen(im,[circle(63,95,29,8,21)],.6); leg=[(46,58),(62,55),(63,72),(61,86),(76,90),(80,96),(76,99),(50,98),(47,88),(44,72)]; shape(im,leg,C('e6b48c')[0],3,1.05,3); im[poly([(46,58),(62,55),(62,60),(46,63)])]=BLOOD; line(im,.9,(46,58),(62,55)); ball(im,54,53,4,None,3,.9); drop(im,43,70,.45); many(im,.6,(72,93,74,97),(76,93,78,97))
    line(im,1.,(20,60),(20,112)); many(im,.8,(16,46,16,56),(20,46,20,56),(24,46,24,56)); curve(im,.8,(16,56),(20,61),(24,56)); shape(im,[(104,46),(110,52),(110,78),(104,78)],GREY,2,.9); line(im,1.3,(107,78),(107,112)); [curve(im,.6,(x,48),(x-3,43),(x+2,38),(x,33)) for x in(72,82)]
def spatial_targeting(im):
    shape(im,[(58,60),(72,60),(72,116),(58,116)],C('b8764f')[0],4,1.1,3); many(im,.6,*[(58,y,72,y) for y in range(68,114,8)]); dashed(im,[(22,92),(38,74),(52,44),(72,40),(92,48),(100,60)],.6,RED,4,3); slug(im,93,51,48,.7); guy(im,98,76,'stand','shock',r=6,k=.82); pistol(im,14,98,1) if False else None; man(im,24,78,[[(24,85),(24,100)],[(24,89),(33,88),(40,84)],[(24,89),(18,95),(22,101)],[(24,100),(20,116)],[(24,100),(28,116)]],'happy',6); many(im,1.3,(39,85,47,81)); many(im,1.2,(40,85,41,90)); ground(im,117,14,112)
def kinetic_brain(im):
    c=[(24,72),(25,60),(33,53),(43,50),(53,52),(62,57),(66,66),(64,76),(56,81),(50,83),(48,92),(42,90),(41,82),(30,81)]; shape(im,c,PINK,3,1.15,3); curve(im,.8,(30,62),(37,66),(34,74)); curve(im,.8,(44,52),(42,60),(49,64),(47,72)); curve(im,.8,(56,56),(54,64),(60,69)); curve(im,.8,(36,77),(42,73),(48,77)); 
    for k in range(3): curve(im,.7,(70+k*6,58-k*3),(74+k*7,68),(70+k*6,78+k*3),col=BLUE)
    pistol(im,76,84,1) if False else None; q=lambda *p:[(a,b) for a,b in p]; shape(im,q((92,64),(98,65),(95,82),(89,80)),BROWN,2,.9); shape(im,q((91,54),(113,58),(112,66),(90,63)),GREY,2,.9); dashed(im,[(90,92),(88,104)],.5); dashed(im,[(100,94),(99,106)],.5); ground(im,112,78,112); many(im,.5,(94,46,95,41),(106,48,109,44))
def blood_bullets(im):
    pistol(im,58,46,1); shape(im,[(20,46),(42,46),(45,74),(40,80),(22,80),(17,74)],None,3,1.1); f=[(18,60),(44,60),(45,74),(40,79),(22,79),(18,74)]; im[poly(f)]=BLOOD; pen(im,[list(q) for q in LOOP([(20,46),(42,46),(45,74),(40,80),(22,80),(17,74)])],1.1); many(im,1.,(26,40,36,40),(31,40,31,46)); curve(im,1.7,(31,80),(34,102),(54,104),(66,94),(66,80)); curve(im,.8,(31,80),(34,102),(54,104),(66,94),(66,80),col=BLOOD)
    for x,y in((102,51),(110,66)): drop(im,x,y,.55)
    slug(im,102,92,0,.85,C('c8393a')[0]); many(im,.55,(82,88,90,88),(78,95,89,95))
def momentum(im):
    ball(im,52,78,20,DARK,2,1.3); dot(im,45,70,3,PAPER); many(im,.75,(12,66,28,66),(10,78,26,78),(14,90,29,90),(18,56,34,58)); man(im,96,62,[[(93,68),(86,84)],[(91,74),(102,76),(108,68)],[(91,74),(98,82),(108,84)],[(86,84),(96,92),(106,92)],[(86,84),(90,98),(102,106)]],'dead'); many(im,.8,(74,58,79,52),(77,68,84,66),(76,98,82,103)); curve(im,.9,(52,58),(50,46),(56,38)); ground(im,112)
def field_goal(im):
    line(im,1.4,(86,116),(86,86)); line(im,1.4,(66,44),(66,86),(106,86),(106,44)); line(im,1.8,(74,72),(97,50)); line(im,.8,(74,72),(97,50),col=BROWN); shape(im,[(90,48),(97,42),(106,46),(104,58),(97,58)],GREY,2,1.,3); dashed(im,[(38,104),(52,86),(70,74)],.5); man(im,24,70,[[(24,77),(27,95)],[(25,82),(15,86),(12,80)],[(25,82),(34,84),(38,76)],[(27,95),(21,106),(20,116)],[(27,95),(38,100),(47,94)]],'happy',6.5); many(im,.6,(82,36,80,31),(92,34,93,29),(102,36,106,32)); ground(im,117)
def leaky(im):
    guy(im,92,52,'run','shock'); [drop(im,x,y,k) for x,y,k in((72,66,.55),(60,72,.5),(50,64,.45),(44,80,.5),(32,74,.45),(26,88,.4),(62,88,.45))]; [dot(im,x,y,1.8,BLOOD) for x,y in((90,64),(87,70),(89,76))]; puddle(im,30,107,14); puddle(im,58,108,11); puddle(im,82,107,8,2.); many(im,.5,(14,60,28,60),(12,68,22,68)); ground(im,111)
def splinters(im):
    bone(im,(18,88),(40,80),4.2); shape(im,[(44,82),(50,74),(48,70),(55,72),(60,66),(58,76),(66,78),(58,82),(60,90),(52,84),(46,90)],GOLD,3,.8); [shape(im,q,None,3,.8) for q in([(66,64),(78,57),(74,64)],[(70,74),(84,72),(74,79)],[(66,88),(80,92),(68,94)],[(60,56),(66,48),(67,56)],[(62,98),(70,106),(60,103)])]; guy(im,99,58,'cheer','shock',k=.95); [dot(im,x,y,1.6,BLOOD) for x,y in((99,72),(98,79),(101,84))]; slug(im,30,58,40,.7); ground(im,112,72,112)
def blood_skates(im):
    b=[(40,42),(60,42),(60,66),(74,72),(84,78),(85,90),(38,90),(39,70)]; shape(im,b,np.array([255,255,255.]),4,1.15,2); many(im,.9,*[(54,48+k*5,64,47+k*5) for k in range(4)]); many(im,1.,(40,48,60,48)); many(im,1.1,(46,90,46,98),(76,90,76,98)); shape(im,[(36,98),(92,98),(96,94),(94,103),(38,103)],GREY,2,1.,3); puddle(im,64,110,44,5); many(im,.7,(34,108,60,108),col=C('e88a8a')[0]); many(im,.6,(14,62,30,62),(12,74,28,74),(16,86,30,86)); drop(im,102,96,.45); drop(im,108,84,.35)
def shrapnel(im):
    for a,l in((-80,40),(-48,46),(-20,46),(8,46),(38,42),(68,34),(112,34),(142,42),(172,46),(200,46),(230,46),(258,40)):
        t=np.radians(a); c,s_=np.cos(t),np.sin(t); x,y=63+l*c,78+l*.82*s_; shape(im,[(x+7*c,y+6*s_),(x-3*c-3*s_,y-3*s_+3*c),(x-3*c+3*s_,y-3*s_-3*c)],GREY,2,.8); many(im,.5,(63+24*c,78+20*s_,63+(l-9)*c,78+(l-9)*.82*s_))
    s8=[(63+(21 if k%2 else 12)*np.cos(k*np.pi/8),78+(19 if k%2 else 11)*np.sin(k*np.pi/8)) for k in range(16)]; shape(im,s8,FLAME,3,1.,3); ball(im,63,78,6,GOLD,2,.8)
def laser_sight(im):
    pistol(im,16,66,1); shape(im,[(26,78),(44,78),(44,84),(26,84)],DARK,2,.9); many(im,1.,(45,81,90,59),col=RED); man(im,96,60,[[(96,69),(96,92)],[(96,75),(86,84),(88,94)],[(96,75),(106,84),(104,94)],[(96,92),(91,104),(90,116)],[(96,92),(101,104),(102,116)]],'shock',9); dot(im,95,54,2.2,RED); drop(im,109,52,.35,BLUE); ground(im,117,78,112)
def switch(im):
    pistol(im,24,56,1); shape(im,[(24,50),(33,50),(33,56),(24,56)],GREY,2,.9); line(im,1.6,(28,50),(21,41)); dot(im,21,41,3,RED); [slug(im,70+k*12,61+(k%2)*2,0,.52,GOLD,.8) for k in range(4)]; [slug(im,74+k*12,74-(k%2)*2,0,.52,GOLD,.8) for k in range(3)]; [shape(im,[(x,y),(x+5,y-2),(x+6,y+1),(x+1,y+3)],GOLD,2,.7) for x,y in((48,46),(40,39),(56,38),(64,47))]; write(im,'BRRRRT!',98,1.05,.9,5)
def loaded_deck(im):
    def c(cx,cy,a,col,f):
        t=np.radians(a); R=lambda u,v:(cx+u*np.cos(t)-v*np.sin(t),cy+u*np.sin(t)+v*np.cos(t)); q=[R(-17,-25),R(17,-25),R(17,25),R(-17,25)]; im[poly(q)]=np.array([255,255,255.]); pen(im,[list(z) for z in LOOP(q)],1.15); f(*R(0,1)); f(*R(-11,-18),.32); f(*R(11,18),.32)
    def spade(x,y,k=1.): shape(im,[(x,y-13*k),(x+11*k,y+2*k),(x+8*k,y+8*k),(x+2*k,y+5*k),(x+4*k,y+13*k),(x-4*k,y+13*k),(x-2*k,y+5*k),(x-8*k,y+8*k),(x-11*k,y+2*k)],INK,1,.7)
    c(44,78,-14,RED,lambda x,y,k=1.:heart(im,x,y,.95*k)); c(80,78,12,INK,spade); many(im,.6,(62,42,62,36),(52,43,48,38),(73,43,77,38),(20,52,15,48),(106,50,111,46)); write(im,'+1',106,1.,.8,3,92)
def cellmate(im):
    for x,f in((42,False),(84,False)): guy(im,x,58,'stand','happy',k=1.1); b=[(x-7,68),(x+7,68),(x+8,90),(x-8,90)]; shape(im,b,ORANGE,3,.95,3); many(im,.6,(x-7,75,x+7,75),(x-8,83,x+8,83))
    line(im,.95,(49,72),(62,68),(77,70)); many(im,1.6,(21,38,21,118),(63,38,63,56),(106,38,106,118)); line(im,1.4,(16,40),(112,40)); ground(im,114)
def warden(im):
    beam=[(50,46),(76,46),(81,112),(45,112)]; hatch(im,beam,C('f2cf5a')[0],2,.9,2); many(im,1.1,(50,46,45,112),(76,46,81,112)); shape(im,[(45,38),(81,38),(76,46),(50,46)],GREY,2,1.); man(im,63,68,[[(63,75),(63,92)],[(63,80),(53,72),(52,62)],[(63,80),(73,72),(74,62)]],'shock',7); c=[(48,113),(52,102),(58,97),(61,92),(66,92),(69,98),(75,103),(79,113)]; shape(im,c,FLAME,2,1.); puddle(im,63,115,26,3,DARK); [curve(im,.6,(x,106),(x-3,99),(x+2,92),(x,85)) for x in(34,92)]; many(im,.7,(30,54,40,58),(96,54,86,58),(26,68,38,70),(100,68,88,70))
def death_row(im):
    shape(im,[(46,48),(80,48),(80,90),(46,90)],BROWN,3,1.1,2); shape(im,[(40,84),(86,84),(86,92),(40,92)],BROWN,3,1.,3); many(im,1.6,(43,92,43,115),(83,92,83,115),(43,104,83,104)); man(im,63,58,[[(63,66),(63,86)],[(63,72),(50,80),(42,82)],[(63,72),(76,80),(84,82)],[(63,86),(55,94),(55,112)],[(63,86),(71,94),(71,112)]],'shock',7.5,1.); shape(im,[(54,52),(56,44),(70,44),(72,52)],GREY,2,1.); curve(im,.9,(63,44),(64,36),(78,34),(92,38),(98,34)); [shape(im,[(x,y),(x+7*f,y+1),(x+4*f,y+8),(x+9*f,y+9),(x+1*f,y+20),(x+3*f,y+11),(x-1*f,y+10)],GOLD,2,.8) for x,y,f in((24,56,1),(102,56,-1),(18,84,1),(108,84,-1))]
def not_guilty(im):
    a=np.radians(-34); R=lambda u,v:(66+u*np.cos(a)-v*np.sin(a),62+u*np.sin(a)+v*np.cos(a)); q=lambda *p:[R(*c) for c in p]; line(im,2.7,*q((0,8),(0,54))); line(im,1.3,*q((0,8),(0,54)),col=BROWN); shape(im,q((-17,-9),(17,-9),(17,9),(-17,9)),BROWN,3,1.15,3); shape(im,q((-21,-11),(-16,-11),(-16,11),(-21,11)),GOLD,2,.95); shape(im,q((16,-11),(21,-11),(21,11),(16,11)),GOLD,2,.95); shape(im,[(24,104),(62,104),(66,112),(20,112)],BROWN,3,1.1,2); many(im,.9,(26,92,18,86),(38,88,35,78),(56,95,62,88)); write(im,'BONK',40,.9,.75,3,20)
def blood_moon(im):
    ball(im,64,68,27,None,3,1.2); m=np.hypot(xx-64,yy-68)<25.6; im[m]=C('c8393a')[0]; [ball(im,x,y,q,C('8a1620')[0],2,.7) for x,y,q in((54,58,5),(74,72,6.5),(58,80,3.6),(72,54,3))]
    for x,y0,y1 in((46,87,104),(56,93,116),(66,94,108),(76,91,113),(84,85,98)): many(im,1.9,(x,y0,x,y1)); many(im,1.,(x,y0-3,x,y1),col=BLOOD)
    for x,y in((24,48),(104,44),(102,96)): curve(im,.9,(x-9,y+3),(x-5,y-3),(x,y+1)); curve(im,.9,(x,y+1),(x+5,y-3),(x+9,y+3))
    dots(im,[(18,72),(108,68),(28,96),(20,112),(110,114)],.9)
def contagious(im):
    s8=[(30+(15 if k%2 else 8)*np.cos(k*np.pi/8),80+(19 if k%2 else 10)*np.sin(k*np.pi/8)) for k in range(16)]; shape(im,s8,BLOOD,2,.9,3); bone(im,(14,54),(22,62),2.); bone(im,(40,52),(34,60),2.); bone(im,(16,106),(23,98),2.); bone(im,(46,104),(39,96),2.); guy(im,68,60,'cheer','shock',k=.95); [dot(im,x,y,1.7,BLOOD) for x,y in((68,72),(66,80),(69,86))]; bone(im,(50,78),(58,76),1.8); guy(im,101,60,'stand','sad',k=.95); many(im,.8,(78,38,96,38),(92,35,96,38),(92,41,96,38)); drop(im,110,52,.35,BLUE); ground(im,110,56,113)
def piercing_bullets(im):
    [guy(im,x,54,'stand' if x>40 else 'cheer','dead',k=1.) for x in(36,62,88)]; many(im,1.1,(12,72,100,72),col=RED); slug(im,103,72,0,.75); [dot(im,x,72,2.6,INK) for x in(36,62,88)]; [dot(im,x,72,1.4,BLOOD) for x in(36,62,88)]; [drop(im,x,y,.35) for x,y in((43,79),(69,78),(95,81))]; many(im,.55,(12,66,22,66),(12,78,20,78)); ground(im,105)

ALL=[('white','STEEL TOES','ONE KICK.|NEXT STOP: WALL'),('white','GREASED',"DON'T DROP|THE SOAP."),('white','CARDIO','NEVER SKIP|LEG DAY.'),('white','EXTRA PINT','ONE MORE FOR|THE ROAD.'),('white','FAST CLOTTING',"IT'S JUST|A SCRATCH."),('white','HEAVY HANDS','THEY WEIGH|A TON.'),('white','IMPATIENT',"CAN'T WAIT|TO HIT YOU."),('white','CONTRABAND','MOM BAKED|A CAKE.'),('white','INSIDE MAN','I KNOW A GUY.'),('white','SNITCH','IT WAS HIM.'),('white','LASER SIGHT','HOLD STILL.'),
('green','HOLLOW POINTS','SMALL WAY IN,|BIG WAY OUT.'),('green','DOUBLE DASH','ONCE IS|NEVER ENOUGH.'),('green','GHOST',"CAN'T|TOUCH THIS."),('green','DOUBLE JUMP','JUMP. THEN JUMP|OFF NOTHING.'),('green','BOOMERANG','IT ALWAYS|COMES HOME.'),('green','RUBBER BULLETS','DUCK. TWICE.'),('green','CROWD FAVORITE','THEY LOVE ME|IN BLOCK C.'),('green','CANNIBAL','TASTES LIKE|CHICKEN.'),('green','KINETIC BRAIN','HANDS ARE|FOR LOSERS.'),('green','FIELD GOAL',"AND IT'S GOOD!"),('green','LEAKY','WATCH|YOUR STEP.'),('green','BLOOD SKATES','THE REDDER,|THE BETTER.'),
('red','BUCKSHOT','COME CLOSER.|SAY CHEESE.'),('red','RAZOR DASH','EXCUSE ME.|COMING THROUGH.'),('red','ADRENALINE','LESS BLOOD,|MORE SPEED.'),('red','BONE BOMB',"IF I GO,|YOU'RE COMING."),('red','SPATIAL TARGETING','HIDE ALL|YOU WANT.'),('red','MOMENTUM','NO BRAKES.'),('red','SPLINTERS','SHARING|IS CARING.'),('red','SWITCH','TOTALLY LEGAL.'),('red','PIERCING BULLETS','GET IN LINE.'),
('orange','VAMPIRE','WASTE NOT,|WANT NOT.'),('orange','THICK SKIN','THANKS FOR|THE KNIVES.'),('orange','SECOND WIND','NOT TODAY.'),('orange','BLOOD BULLETS','OUT OF AMMO?|NOT REALLY.'),('orange','SHRAPNEL','ONE FOR|EVERYBODY.'),
('purple','ADAMANTIUM',"GO ON, HIT ME.|IT'S YOUR AXE."),('purple','ACID BLOOD','BLEED ON|SOMEBODY.'),('purple','NOT GUILTY',"I WASN'T|EVEN THERE."),('purple','BLOOD MOON','IT NEVER STOPS.'),('purple','CONTAGIOUS','PASS IT ON.'),
('holofoil','RAT',"HE FINDS STUFF.|DON'T ASK."),('holofoil','LOADED DECK','WHY PICK ONE?'),('holofoil','CELLMATE','HE FOLLOWS ME|EVERYWHERE.'),('holofoil','WARDEN','LIGHTS OUT.'),('holofoil','DEATH ROW','FIVE MORE|SECONDS.')]
if __name__=='__main__':
    want=' '.join(sys.argv[1:]).upper(); D='Cards/Review'; os.makedirs(D,exist_ok=True); done={}; assert len(ALL)==47
    for n,(t,title,text) in enumerate(ALL):
        if want and want not in title: continue
        c=card(title,text.split('|'),globals()[title.lower().replace(' ','_')],TAPE.get(t),3+n); done.setdefault(t,[]).append(c); Image.fromarray(c).resize((TW*5,TH*5),0).save(f'{D}/{n+1:02}_{t.title()}_{title.title().replace(" ","_")}.png')
    for g,(t,cs) in enumerate(done.items()):
        cols=min(4,len(cs)); rows=-(-len(cs)//cols); s=np.zeros((rows*(TH+10)+14,cols*(TW+10)+14,3)); s[:]=BG
        for i,c in enumerate(cs): s=over(s,c,8+i%cols*(TW+10),6+i//cols*(TH+10))
        Image.fromarray(s.astype(np.uint8)).resize((s.shape[1]*3,s.shape[0]*3),0).save(f'{D}/_All_{g+1}_{t.title()}.png' if not want else f'{D}/_Test.png')
