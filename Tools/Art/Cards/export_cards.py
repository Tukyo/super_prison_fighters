# Writes the drawings of the cards for card_assets.cs: a name, its colors, and which color each pixel has. python Tools/run.py Art/Cards/export_cards.py [names]
import sys,base64
from cards import *
want=sys.argv[1:]; out=[]
for n,(tape,title,text) in enumerate(ALL):
    name=title.title().replace(' ','_')
    if want and name not in want or tape=='holofoil': continue # The foil has to be drawn by the shader
    c=card(title,text.split('|'),globals()[title.lower().replace(' ','_')],TAPE[tape],3+n)[::-1].reshape(-1,4); solid=c[:,3]>0; colors,index=np.unique(c[:,:3],axis=0,return_inverse=True); pixels=np.where(solid,index.reshape(-1)+1,0)
    if len(colors)>254: raise SystemExit(f'{name} has {len(colors)} colors')
    out.append(f"{name} {''.join('%02x%02x%02x'%tuple(k) for k in colors)} {base64.b64encode(pixels.astype(np.uint8).tobytes()).decode()}"); print(name,len(colors),'colors')
open('Cards/export.txt','w').write('\n'.join(out))
