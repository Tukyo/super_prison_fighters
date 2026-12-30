from parts2 import *
from multiprocessing import Pool
BG=(52,53,63); F=ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf",19); FB=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",28)
up=lambda a,z: Image.fromarray(a).resize((a.shape[1]*z,a.shape[0]*z),Image.NEAREST)
CREW=[dict(skin='pale',face=0,hair=0,hc='green',top='down',shirt='tank',fl='ripped',bl='full',shoe='combat',hand='fingerless',ad=0,tarm='bands',afl=0,at=0),
 dict(skin='brown',face=2,hair=6,top='down',shirt=None,shoe='barefoot',hand='wraps',tchest='snake',tarm='sleeve',at=1),
 dict(skin='tan',face=3,hair=1,hc='pink',top='ripped',shirt='striped',sc='white',fl='cutoff',bl='ripped',shoe='combat',ad=0,at=2,afl=2),
 dict(skin='olive',face=1,hair=2,hc='bleach',top='open',shirt=None,fl='rolled',bl='rolled',shoe='sneakers',af=1,ad=1,tchest='cross',tleg='flames'),
 dict(skin='dark',face=4,hair=9,hc='bleach',top='zipped',suit='grey',shirt='tee',sc='red',fl='rolled',bl='full',hand='wraps',ah=2,at=3),
 dict(skin='pale',face=2,hair=7,hc='grey',top='down',shirt='striped',sc='white',fl='rolled',bl='cutoff',shoe='slides',hand='rubber',af=3),
 dict(skin='tan',face=0,hair=None,ah=3,top='long',shirt=None,fl='full',bl='ripped',shoe='boots',hand='leather',at=2,afl=1,abl=1),
 dict(skin='brown',face=3,hair=8,hc='red',top='open',shirt='tank',fl='ripped',bl='rolled',shoe='barefoot',ad=2,af=2,tface='tear'),
 dict(skin='pale',face=0,hair=None,top='down',shirt=None,fl='cutoff',bl='cutoff',shoe='combat',af=4,tface='wire',tchest='ribs',tarm='sleeve',tleg='band',at=0,hand='none'),
 dict(skin='olive',face=1,hair=4,top='ripped',suit='black',shirt='striped',sc='red',fl='full',bl='ripped',shoe='sneakers',oc='pink',af=0)]
def job(a): return shot(**a[1]) if a[0] else build(**a[1])
if __name__=='__main__':
    ROWS=[]; g=dict(gun=False); add=lambda t,items,z,crop,per,cell: ROWS.append((t,items,z,crop,per,cell))
    add('Ten prisoners',[('',(0,c)) for c in CREW],9,(0,2,42,60),5,384)
    L=dict(CREW[0],skin='tan',tchest='cross',tleg='band',at=2)
    add('What is under what',[('Accessories',(0,L)),('Clothes',(0,dict(L,wear=1))),('Skin and tattoos',(0,dict(L,wear=0))),('Shot up: all layers',(1,L))],7,(3,3,42,60),4,480)
    add('Faces',[(n,(0,dict(face=i,skin=s,**g))) for i,((n,_),s) in enumerate(zip(FACES,('pale','olive','brown','tan','dark')))],14,(11,12,25,26),5,384)
    HS=((0,'green'),(2,'bleach'),(4,'black'),(6,'black'),(8,'red'))
    add('Hair accessories: each one hides the hair inside it',[(n+', '+HAIR[h][0].lower(),(0,dict(ah=i,hair=h,hc=c,**g))) for i,(n,_,_) in enumerate(HAIRACC) for h,c in HS],6,(6,6,30,30),10,192)
    add('Face accessories',[(n,(0,dict(af=i,hair=h,hc='brown',**g))) for i,((n,_,_),h) in enumerate(zip(FACEACC,(2,5,8,3,None)))],9,(6,6,30,28),5,384)
    add('Torso: how the jumpsuit is worn',[(n,(0,dict(top=k,**g))) for n,k in TOPK],9,(9,21,33,44),5,384)
    add('Shirts (under a rolled down and a ripped jumpsuit)',[(n,(0,dict(top=t,shirt=k,sc=c,**g))) for t in('down','ripped') for (n,k),c in zip(SHIRTS,('dirty','dirty','red','white'))],8,(9,21,33,44),4,480)
    add('Torso accessories',[(n,(0,dict(at=i,top=t,**g))) for i,((n,_,_),t) in enumerate(zip(TORSOACC,('down','down','ripped','open')))],9,(9,19,33,44),5,384)
    add('Legs: front and back picked separately',[(a[0]+' / '+b[0].lower(),(0,dict(fl=a[1],bl=b[1],**g))) for a,b in((LEGK[0],LEGK[0]),(LEGK[1],LEGK[0]),(LEGK[2],LEGK[1]),(LEGK[3],LEGK[2]),(LEGK[0],LEGK[3]))],8,(6,36,28,60),5,384)
    add('Leg accessories (same for the back leg)',[(n,(0,dict(afl=i,**g))) for i,(n,_,_) in enumerate(LEGACC)]+[('Chain, back pad',(0,dict(afl=0,abl=1,**g)))],8,(6,36,28,60),5,384)
    add('Hands',[(n,(0,dict(hand=k,**g))) for n,k in HANDK],9,(16,22,34,36),5,384)
    add('Hand accessories',[(n,(0,dict(ad=i,hand=h,**g))) for i,((n,_,_),h) in enumerate(zip(HANDACC,('leather','none','none')))],9,(16,22,34,38),5,384)
    add('Feet',[(n,(0,dict(shoe=k,fl='rolled',bl='rolled',**g))) for n,k in SHOES],10,(6,47,28,60),5,384)
    B=dict(top='down',shirt=None,fl='cutoff',bl='cutoff',**g)
    add('Tattoos, any color, on bare skin only',[('Tear, bands, cross, band',(0,dict(B,tface='tear',tarm='bands',tchest='cross',tleg='band'))),('Wire, sleeve, ribs, flames',(0,dict(B,skin='pale',tface='wire',tarm='sleeve',tchest='ribs',tleg='flames'))),('Jaw, bands, snake',(0,dict(B,skin='brown',tface='jaw',tarm='bands',tchest='snake'))),('Same, red ink',(0,dict(B,tface='jaw',tarm='sleeve',tchest='snake',tleg='flames',ink='red')))],7,(8,11,34,60),5,384)
    asks=[a for r in ROWS for _,a in r[1]]; 
    with Pool(12) as p: imgs=iter(p.map(job,asks))
    Wd=1960; im=Image.new('RGB',(Wd,6400),BG); d=ImageDraw.Draw(im); y=14; marks=[]
    for title,items,z,(x0,r0,x1,r1),per,cell in ROWS:
        marks.append(y); d.text((24,y),title,font=FB,fill=(255,255,255)); y+=44
        for i,(name,_) in enumerate(items):
            q=up(next(imgs)[r0:r1,x0:x1],z); cx=20+(i%per)*cell; cy=y+(i//per)*((r1-r0)*z+34); im.paste(q,(cx,cy),q); d.text((cx+8,cy+(r1-r0)*z+2),name,font=F,fill=(205,205,215))
        y+=((len(items)+per-1)//per)*((r1-r0)*z+34)+14
    d.rectangle((0,y,Wd,y+150),fill=(5,4,10)); d.text((24,y+6),'Real size on a 1080p screen',font=F,fill=(200,200,210))
    for i,c in enumerate(CREW): q=up(build(**c),2); im.paste(q,(40+i*185,y+146-59*2),q)
    y+=150; im=im.crop((0,0,Wd,y)); im.save('prisoners_v2.png'); print(y,marks)
    m=marks+[y]; im.crop((0,m[3],Wd,m[4])).save('hats.png')
