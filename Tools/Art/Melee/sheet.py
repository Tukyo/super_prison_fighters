import glob,sys
from PIL import Image,ImageDraw,ImageFont
D='film/'; f=ImageFont.truetype('arial.ttf',20); fb=ImageFont.truetype('arialbd.ttf',26)
names=['Guard','Winding up','Punch, front hand','Punch, back hand','Punch up','Punch down','Kick, winding up','Kick, front leg','Kick, back leg','Low kick','High kick','Kick with a gun in hand']
Z=4; w,h=76*Z,64*Z; o=Image.new('RGB',(6*w+70,2*(h+38)+60),(20,21,26)); d=ImageDraw.Draw(o)
for i,n in enumerate(names):
    x=10+i%6*(w+10); y=20+i//6*(h+48); o.paste(Image.open(D+f'still{i:02d}_001.png').resize((w,h),0),(x,y+28)); d.text((x,y),n,font=f,fill=(230,230,225))
o.save(D+'melee_poses.png')
for n in('punch','kick','wall'):
    fr=[Image.open(p).convert('RGB') for p in sorted(glob.glob(D+n+'_*.png'))]; W,H=fr[0].size
    big=[]
    for t in('Real speed','Slowed down 4x'):
        for p in fr:
            b=p.resize((W*5,H*5),0); ImageDraw.Draw(b).text((10,8),t,font=f,fill=(255,255,255)); big.append(b)
    big[0].save(D+n+'.gif',save_all=True,append_images=big[1:],duration=[20]*len(fr)+[80]*len(fr),loop=0)
    # contact sheet for checking
    s=Image.new('RGB',(W*3*4,H*3*4))
    ks=[int(k*(len(fr)-1)/15) for k in range(16)]
    for j,k in enumerate(ks): s.paste(fr[k].resize((W*3,H*3),0),(j%4*W*3,j//4*H*3))
    s.save(D+n+'_check.png')
