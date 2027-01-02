"""시작 바 코스트 표시 제시안. 실제 전투 화면 위에 그린다. 실행: python cost_designs.py 전투화면.png (1920x1080)"""
import sys
from PIL import Image, ImageDraw, ImageFont
O = 'ConceptArt/UI/'
font = lambda s: ImageFont.truetype('Assets/Galmuri14.ttf', s)
WHITE, GOLD, DARK, EDGE, LIGHT = (255, 255, 255), (255, 214, 92), (26, 34, 110), (24, 20, 96), (142, 168, 255)
LAYERS = ((52, 62, 150), GOLD, (52, 200, 104), (176, 255, 160))  # 빈 칸, 1~5, 6~10, 11 이상
base = Image.open(sys.argv[1]).convert('RGB')
bar = base.crop((1000, 1020, 1001, 1080)).resize((330, 60))  # 빈 시작 바 한 줄을 늘려 지금 숫자를 지운다
base.paste(bar, (1580, 1020))
def num(d, x, y, t, size, fill=WHITE, a='mm'): d.text((x, y), t, font=font(size), fill=fill, anchor=a, stroke_width=1, stroke_fill=fill)
def tray(d, x, w): d.rectangle((x, 1029, x + w, 1073), fill=DARK, outline=EDGE, width=2); d.line((x, 1074, x + w, 1074), fill=LIGHT, width=2); d.line((x + w + 1, 1029, x + w + 1, 1074), fill=LIGHT, width=2)
def plain(d, n): num(d, 1870, 1052, f'{n}/5', 34)
def clock(d, n): tray(d, 1790, 116); d.polygon([(1816, 1036), (1802, 1054), (1811, 1054), (1807, 1067), (1822, 1048), (1813, 1048)], fill=GOLD); num(d, 1866, 1052, f'{n}/5', 32)
def cells(d, n):
    tray(d, 1700, 206)
    for i in range(5): d.rectangle((1709 + i * 21, 1036, 1725 + i * 21, 1066), fill=LAYERS[min(max(0, n - i + 4) // 5, 3)])
    num(d, 1862, 1052, f'{n}/{max(n, 5)}', 30)
rows = [('A', '숫자만', plain), ('B', '시계 칸 + 번개', clock), ('C', '배터리 칸 + 숫자 (적용함, 5를 넘으면 초록색)', cells)]
board = Image.new('RGB', (1500, 3 * 330 + 10), (30, 38, 84)); b = ImageDraw.Draw(board)
for i, (k, name, draw) in enumerate(rows):
    b.text((20, 28 + i * 330), f'{k}  {name}', font=font(28), fill='white', anchor='lm')
    for j, n in enumerate((8 if k == 'C' else 5, 2)):
        im = base.copy(); draw(ImageDraw.Draw(im), n)
        board.paste(im.crop((1550, 940, 1920, 1080)).resize((735, 278), 0), (10 + j * 745, 50 + i * 330))
board.save(O + 'Compare_Cost.png')
