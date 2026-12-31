# Writes the drawings of the cards for card_assets.cs: a name, its colors, and which color each pixel has. python Tools/run.py Art/Cards/export_cards.py [names]
import sys,base64
import handmade
from cards import *
want=sys.argv[1:]; out=[]
for n,(tape,title,text) in enumerate(ALL):
    name=title.title().replace(' ','_')
    if want and name not in want: continue
    if tape=='holofoil': handmade.foil=lambda tx,ty: np.broadcast_to(np.array([250.,0,250.]),handmade.FX.shape+(3,)) # The shader draws it. Here it's only a mark, and how dark it is
    c=card(title,text.split('|'),globals()[title.lower().replace(' ','_')],TAPE.get(tape),3+n)[::-1].reshape(-1,4); solid=c[:,3]>0; colors,index=np.unique(c[:,:3],axis=0,return_inverse=True); pixels=np.where(solid,index.reshape(-1)+1,0)
    if len(colors)>254: raise SystemExit(f'{name} has {len(colors)} colors')
    alpha=lambda k: 128+round(k[0]/250*100) if tape=='holofoil' and k[1]==0 and k[0]==k[2] and k[0]>60 else 255
    out.append(f"{name} {''.join('%02x%02x%02x%02x'%(*k,alpha(k)) for k in colors)} {base64.b64encode(pixels.astype(np.uint8).tobytes()).decode()}"); print(name,len(colors),'colors')
open('Cards/export.txt','w').write('\n'.join(out))
