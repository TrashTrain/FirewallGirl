"""관리자 제시안을 아이와 나란히 놓은 비교판. 프로젝트 루트에서 실행한다."""
from PIL import Image, ImageDraw, ImageFont
A = 'ConceptArt/Story/AdminDesigns/'; H = 760
F = lambda s: ImageFont.truetype('Assets/Galmuri14.ttf', s)
def body(p, h=H):
    im = Image.open(p).convert('RGBA'); im = im.crop(im.getbbox()); return im.resize((round(im.width * h / im.height), h), Image.LANCZOS)
ai = Image.open('Assets/Resources/Characters/AI_Default.png').convert('RGBA').crop((110, 50, 440, 480)); ai = ai.resize((ai.width * 2, ai.height * 2), 0).crop((0, 860 - 860, 660, 860)).resize((round(660 * H / 860), H), 0)
def board(name, title, items, bg):
    cells = [(t, body(A + f + '.png') if f else ai) for t, f in items]; w = sum(c.width + 40 for _, c in cells) + 40
    im = Image.open(f'Assets/Resources/Backgrounds/{bg}_Battle.png').convert('RGB').resize((w, H + 130)); im = Image.blend(im, Image.new('RGB', im.size, (120, 130, 165)), .55).convert('RGBA'); d = ImageDraw.Draw(im); x = 40
    for t, c in cells:
        im.alpha_composite(c, (x, 130)); d.rectangle((x, 74, x + max(150, len(t) * 26), 116), fill=(24, 32, 66)); d.text((x + 12, 80), t, font=F(26), fill='white'); x += c.width + 40
    d.text((40, 18), title, font=F(34), fill='white', stroke_width=3, stroke_fill=(24, 32, 66)); im.convert('RGB').save(A + name + '.png')
board('Compare_Flash', '2스테이지 관리자 플래시', [('아이 (기준)', None), ('A 원래 구도', 'Flash_A'), ('B 바람막이', 'Flash_B'), ('C 스카프', 'Flash_C'), ('D 레이서', 'Flash_D')], 'SSD')
for n, k, b in (('Archive', '1스테이지 아카이브', 'HDD'), ('Tempo', '3스테이지 템포', 'RAM'), ('Render', '4스테이지 렌더', 'GPU'), ('Core', '5스테이지 코어', 'CPU')):
    board('Compare_' + n, k, [('아이 (기준)', None), ('A 원래 구도', n + '_A'), ('B 새 디자인', n + '_B')], b)
