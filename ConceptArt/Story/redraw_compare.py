"""gen_redraw.py 제시안만 배경 위에 나란히 놓는다. Pillow가 필요하다."""
import os
from PIL import Image, ImageDraw, ImageFont
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
D = 'ConceptArt/Story/RedrawDesigns/'
F = ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf', 30)
def sheet(items, out, h, bg, w=620):
    s = Image.new('RGBA', (w * len(items), h + 90), bg); d = ImageDraw.Draw(s)
    for i, (t, p) in enumerate(items):
        im = Image.open(p).convert('RGBA'); a = im.getchannel('A')
        print(p, im.size, 'alpha', a.getextrema(), 'corner', im.getpixel((0, 0)), 'bbox', a.point(lambda v: 255 if v > 20 else 0).getbbox())
        im = im.crop(a.point(lambda v: 255 if v > 20 else 0).getbbox())
        k = min((w - 20) / im.width, h / im.height); im = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
        s.alpha_composite(im, (i * w + (w - im.width) // 2, 90 + h - im.height)); d.text((i * w + 20, 20), t, font=F, fill='white')
    s.convert('RGB').save(out)
sheet([('A 두 손 짚기', D + 'AI_A.png'), ('B 옆으로 앉기', D + 'AI_B.png'), ('C 올려다보기', D + 'AI_C.png')], D + 'Compare_AI.png', 640, '#1B3F94')
sheet([('E 설명', D + 'Flash_E.png'), ('F 급정지', D + 'Flash_F.png'), ('G 여유', D + 'Flash_G.png'), ('H 준비', D + 'Flash_H.png')], D + 'Compare_Flash.png', 900, '#46568C')
