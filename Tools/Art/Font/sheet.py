from PIL import Image,ImageDraw
from font import G
BG=(17,18,22);CELL=(27,29,35);LINE=(52,56,66);INK=(232,226,210);OR=(236,118,38);DIM=(140,142,150)
def width(t,s=1): return sum(len(G[c][0])+1 for c in t)*s-s
def text(d,x,y,t,col=INK,s=1):
    for c in t:
        for j,r in enumerate(G[c]):
            for i,p in enumerate(r):
                if p=='#': d.rectangle([x+i*s,y+j*s,x+i*s+s-1,y+j*s+s-1],fill=col)
        x+=(len(G[c][0])+1)*s
W=1600
im=Image.new('RGB',(W,1500),BG);d=ImageDraw.Draw(im)
def grid(title,chars,y,s=5,cols=13):
    text(d,40,y,title,OR,2);y+=36
    cw=(W-80)//cols;ch=18*s
    for n,c in enumerate(chars):
        x=40+n%cols*cw;yy=y+n//cols*(ch+6)
        d.rectangle([x,yy,x+cw-7,yy+ch-1],fill=CELL)
        for row in (0,10): 
            ly=yy+2*s+row*s; d.line([x,ly,x+cw-7,ly],fill=LINE)
        text(d,x+(cw-6-len(G[c][0])*s)//2,yy+2*s,c,INK,s)
    return y+((len(chars)-1)//cols+1)*(ch+6)+18
y=30
y=grid('Capitals',[chr(i) for i in range(65,91)],y)
y=grid('Lower case',[chr(i) for i in range(97,123)],y)
y=grid('Numbers',list('0123456789'),y)
y=grid('Special characters',[chr(i) for i in range(33,127) if not chr(i).isalnum()],y)
im=im.crop((0,0,W,y+6));im.save('font_v1_characters.png')
# in use: native 960x540, doubled like a 1080p screen
im=Image.new('RGB',(960,540),BG);d=ImageDraw.Draw(im)
text(d,30,20,'TUKYOWAVE',INK,6)
text(d,30,112,'Size 3: Host  Join  7KQ4XB',OR,3)
text(d,30,164,'Size 2: The quick brown fox jumps over the lazy dog',INK,2)
y=208
for t in ['Size 1: The quick brown fox jumps over the lazy dog. 0123456789',
 'THE QUICK BROWN FOX JUMPS OVER THE LAZY DOG!',
 'Waiting for a friend... Send them this code: 7KQ4XB',
 '"Can\'t connect," it said (error #42). Try again? [Yes] / [No]',
 'user_name@mail.com  50% + 25% = 75%  $1,200  ~5 & <6>  {a|b}  C:\\dir  2*3^2  `ok`; -9']:
    text(d,30,y,t);y+=20
text(d,30,y+14,'Easy to mix up, so check these:',DIM)
text(d,30,y+36,'O0Q  Il1|!  S5  B8  Z2  G6  uv  rn m  gq9  ,.;:',INK,3)
text(d,30,y+92,'Dim text, for hints and things you can\'t pick',DIM)
text(d,30,y+112,'Orange text, for what is selected',OR)
im.resize((1920,1080),0).save('font_v1_in_use.png')
