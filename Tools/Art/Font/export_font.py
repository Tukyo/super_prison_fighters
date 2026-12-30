# Writes the font for font_asset.cs: characters as codes, widths, then the strip from the bottom row up
import sys
from font import G,ROWS
cs=[chr(i) for i in range(32,127)]
rows=[''.join(G[c][r] for c in cs) for r in range(ROWS)][::-1]
open('font_export.txt','w').write('\n'.join([','.join(str(ord(c)) for c in cs),','.join(str(len(G[c][0])) for c in cs),''.join(rows)]))
