#!/usr/bin/env python3
"""Writes the title on the cover of README.md. tools/cover.sh calls it: tools/cover.py PICTURE OUT FONTS"""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
src,out,fonts=sys.argv[1:4]
im=Image.open(src).convert('RGB'); W,H=im.size; u=W/2400
face=ImageFont.truetype(fonts+'/BarlowCondensed-Bold.ttf',int(212*u)); small=ImageFont.truetype(fonts+'/BarlowCondensed-Bold.ttf',int(100*u))
layer=Image.new('RGBA',im.size,(0,0,0,0)); d=ImageDraw.Draw(layer)
def spaced(x,y,t,f,gap,fill,draw):
    for c in t: draw.text((x,y),c,font=f,fill=fill,anchor='ls'); x+=draw.textlength(c,font=f)+gap
    return x-gap
x,y=int(96*u),int(252*u)
shade=Image.new('L',im.size,0); s=ImageDraw.Draw(shade)
end=spaced(x,y,'TIDEBREAK',face,6*u,200,s); spaced(x,y+114*u,'WARS',small,30*u,200,s)
shade=shade.filter(ImageFilter.GaussianBlur(16*u))
im.paste(Image.new('RGB',im.size,(10,28,52)),(0,0),shade.point(lambda v:int(v*0.75)))
end=spaced(x,y,'TIDEBREAK',face,6*u,(250,252,253,255),d); right=spaced(x+4*u,y+114*u,'WARS',small,30*u,(250,252,253,255),d)
m=y+80*u; d.line([(right+44*u,m),(end-4*u,m)],fill=(232,84,52,255),width=max(2,int(9*u)))
im.paste(layer,(0,0),layer); im.save(out,quality=90,optimize=True,progressive=True)
