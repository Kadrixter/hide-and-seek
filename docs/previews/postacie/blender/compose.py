import os, importlib.util
from PIL import Image, ImageDraw, ImageFont
spec = importlib.util.spec_from_file_location('defs', 'defs.py'); defs = importlib.util.module_from_spec(spec); spec.loader.exec_module(defs)
FB='C:/Windows/Fonts/segoeuib.ttf'; FR='C:/Windows/Fonts/segoeui.ttf'
fT=ImageFont.truetype(FB,44); fS=ImageFont.truetype(FR,26); fD=ImageFont.truetype(FR,26); fR=ImageFont.truetype(FB,20); fH=ImageFont.truetype(FB,56)
os.makedirs('final', exist_ok=True)
for i, md in enumerate(defs.models, 1):
    s = md.name.replace(' ', '_')
    f = Image.open(f'blend/{i}_{s}_front.png').convert('RGB'); b = Image.open(f'blend/{i}_{s}_back.png').convert('RGB')
    W = f.width * 2; im = Image.new('RGB', (W, f.height + 110), (14, 15, 18))
    im.paste(f, (0, 0)); im.paste(b, (f.width, 0)); d = ImageDraw.Draw(im)
    d.text((40, 26), f'{i}. {md.name}', font=fT, fill=(240, 240, 240)); d.text((42, 84), md.sub, font=fS, fill=(170, 172, 178))
    col = (226, 92, 72) if md.role == 'szukający' else (110, 190, 140); tw = d.textlength(md.role.upper(), font=fR)
    d.rounded_rectangle((W - 64 - tw, 36, W - 40, 70), 6, outline=col, width=2); d.text((W - 52 - tw, 39), md.role.upper(), font=fR, fill=col)
    d.text((40, f.height + 34), ' '.join(md.desc.split()), font=fD, fill=(195, 197, 203))
    im.save(f'final/{i}_{s}.png', optimize=True)
l = Image.open('blend/lineup.png').convert('RGB'); d = ImageDraw.Draw(l)
d.text((50, 30), 'Hide and Seek - modele postaci (Blender, test)', font=fH, fill=(235, 235, 235))
l.save('final/0_wszystkie.png', optimize=True)
