"""필살기 버튼과 컷씬 제시안. 메인 화면 오른쪽 일러스트를 그대로 쓴다. 실행: python ultimate_designs.py 전투화면.png (1920x1080)"""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageEnhance
O = 'ConceptArt/UI/'; W, H = 1920, 1080
SKY, INK, BLUE, GOLD, WHITE = (96, 200, 255), (12, 20, 56), (65, 82, 229), (255, 214, 92), (255, 255, 255)
font = lambda s: ImageFont.truetype('Assets/Galmuri14.ttf', s)
base = Image.open(sys.argv[1]).convert('RGBA')
girl = Image.open('Assets/Scenes/1.MainScene/Image/Chracter02.png').convert('RGBA')
def art(k): return girl.resize((int(girl.width * k), int(girl.height * k)), 0)
def label(im, x, y, t, size, fill=WHITE, a='lm', edge=INK, w=3): ImageDraw.Draw(im).text((x, y), t, font=font(size), fill=fill, anchor=a, stroke_width=w, stroke_fill=edge)
def layer(im, draw):
    l = Image.new('RGBA', im.size); draw(ImageDraw.Draw(l)); im.alpha_composite(l)
def clip(im, pic, x, y, pts):
    l = Image.new('RGBA', im.size); l.paste(pic, (x, y)); m = Image.new('L', im.size); ImageDraw.Draw(m).polygon(pts, fill=255)
    l.putalpha(Image.composite(l.getchannel('A'), Image.new('L', im.size), m)); im.alpha_composite(l)
def dim(v): return ImageEnhance.Brightness(base).enhance(v)
def lines(d, x0, x1, y0, y1, col, n=26):
    for i in range(n): y = y0 + (y1 - y0) * i // n; s = (i * 977) % 600; d.rectangle((x0 + s, y, min(x1, x0 + s + 500 + (i * 331) % 700), y + 3 + i % 3), fill=col)
def gauge(im, value, x=24, y=910):
    full = value >= 100
    layer(im, lambda d: (d.rectangle((x, y, x + 340, y + 84), fill=(10, 18, 46, 225), outline=GOLD if full else SKY, width=4), d.rectangle((x + 82, y + 50, x + 326, y + 70), fill=(52, 62, 150, 255)), d.rectangle((x + 82, y + 50, x + 82 + 244 * value // 100, y + 70), fill=GOLD if full else SKY)))
    f = girl.crop((215, 120, 325, 230)).resize((68, 68), 0); b = Image.new('RGBA', f.size, BLUE); b.alpha_composite(f); im.paste(b, (x + 8, y + 8))
    label(im, x + 84, y + 27, '긴급 방수', 26, w=0); label(im, x + 326, y + 27, '사용 가능' if full else f'{value}%', 22, GOLD if full else WHITE, 'rm', w=0)
def hud():
    im = base.copy(); gauge(im, 100); gauge(im, 65, 400, 910)
    label(im, 24, 890, '다 찼을 때 (누르면 발동)', 22); label(im, 400, 890, '모으는 중', 22); return im
def band():
    im = dim(.35); pts = [(0, 300), (W, 170), (W, 790), (0, 920)]
    layer(im, lambda d: (d.polygon(pts, fill=BLUE + (255,)), lines(d, 0, W, 330, 780, (130, 190, 255, 150))))
    clip(im, art(2.3), 130, 40, pts)
    layer(im, lambda d: (d.line(pts[:2], fill=WHITE, width=10), d.line(pts[2:], fill=WHITE, width=10)))
    label(im, 1860, 480, '긴급 방수', 112, WHITE, 'rm', INK, 8); label(im, 1860, 580, '최대 수압, 개방!', 48, GOLD, 'rm', INK, 5); return im
def full():
    im = Image.new('RGBA', (W, H), (20, 32, 110, 255)); layer(im, lambda d: lines(d, 0, W, 0, H, (90, 150, 255, 130), 60))
    im.alpha_composite(art(2.9), (60, 0), (0, 120)); mx, my = 60 + int(485 * 2.9), int(185 * 2.9) - 120
    layer(im, lambda d: d.polygon([(mx, my - 60), (W, my - 260), (W, my + 330), (mx, my + 70)], fill=(200, 236, 255, 235)))
    layer(im, lambda d: (d.rectangle((0, 0, W, 90), fill=(0, 0, 0, 255)), d.rectangle((0, H - 90, W, H), fill=(0, 0, 0, 255))))
    label(im, 1850, 860, '긴급 방수', 130, WHITE, 'rm', INK, 8); return im
def windows():
    im = dim(.45)
    def win(x, y, w, h, title, fill):
        layer(im, lambda d: (d.rectangle((x + 8, y + 8, x + w + 8, y + h + 8), fill=(0, 0, 0, 130)), d.rectangle((x, y, x + w, y + h), fill=fill, outline=INK, width=4), d.rectangle((x + 4, y + 4, x + w - 4, y + 44), fill=BLUE)))
        label(im, x + 16, y + 25, title, 24, w=0); layer(im, lambda d: d.rectangle((x + w - 38, y + 12, x + w - 14, y + 36), fill=(226, 78, 58), outline=INK, width=2))
    for i in range(3): win(1180 + i * 60, 170 + i * 70, 560, 230, 'WARNING', (236, 241, 252, 255))
    label(im, 1580, 440, '최대 수압, 개방!', 44, INK, 'mm', w=0)
    win(180, 130, 1060, 780, '긴급 방수.exe', (44, 62, 170, 255)); layer(im, lambda d: lines(d, 190, 1230, 190, 890, (110, 170, 255, 120), 34))
    clip(im, art(2.0), 170, 60, [(184, 176), (1236, 176), (1236, 906), (184, 906)]); label(im, 1210, 850, '긴급 방수', 92, WHITE, 'rm', INK, 7); return im
pages = [('버튼과 게이지', hud()), ('컷씬 1  사선 띠 (추천)', band()), ('컷씬 2  전체 화면', full()), ('컷씬 3  프로그램 창', windows())]
board = Image.new('RGB', (1960, 1240), (30, 38, 84)); d = ImageDraw.Draw(board)
for i, (t, im) in enumerate(pages):
    x, y = 13 + i % 2 * 973, 56 + i // 2 * 610; d.text((x, y - 24), t, font=font(28), fill='white', anchor='lm'); board.paste(im.convert('RGB').resize((960, 540), 1), (x, y))
board.save(O + 'Compare_Ultimate.png')
