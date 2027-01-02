"""덱 구성 화면 제시안을 실제 카드 데이터와 게임의 창 그림으로 그린다. 프로젝트 루트에서 실행하면 ConceptArt/UI에 저장한다."""
import glob, json, re
from PIL import Image, ImageDraw, ImageFont
O = 'ConceptArt/UI/'; W, H = 1920, 1080
INK, SUB, LINE, PAPER, BLUE = (22, 32, 74), (86, 98, 136), (184, 196, 226), (246, 248, 255), (56, 72, 220)
UP, DOWN, HOT, DESK = (226, 78, 58), (65, 82, 229), (220, 232, 255), (30, 38, 84)
TYPE = {1: ('백신', 'Vaccine', (216, 104, 12)), 2: ('패치', 'Patch', (47, 154, 80)), 3: ('루트', 'Root', (125, 82, 200)), 4: ('특수', 'Special', (168, 120, 0))}
STAT = ['공격력', '방어력', '코스트', '체력', '회피율']
SKILL = {'Quarantine': '검역', 'QuarantineAll': '전체 검역', 'Detonate': '검역 배율', 'Traceback': '반격', 'PortBlock': '적 약화', 'Backdoor': '다음 뽑기', 'Copy': '복제', 'Undo': '조합 횟수',
         'Convert': '속성 변환', 'Reserve': '카드 보관', 'Debug': '디버프 제거', 'PowerSave': '코스트 이월'}
font = lambda s: ImageFont.truetype('Assets/Galmuri14.ttf', s)
def cards():
    src = open([p for p in glob.glob('Assets/**/*.cs', recursive=True) if 'enum CardSkill' in open(p, encoding='utf-8', errors='ignore').read()][0], encoding='utf-8').read()
    names = [re.sub(r'//.*|=.*', '', l).strip(' ,\r') for l in re.search(r'enum CardSkill\s*\{(.*?)\}', src, re.S)[1].split('\n')]
    names = [n for l in names for n in re.split(r'\s*,\s*', l) if n]
    out = []
    for p in sorted(glob.glob('Assets/Resources/Cards/*.asset')):
        t = open(p, encoding='utf-8').read(); g = lambda k, d='0': (re.search(r'^  ' + k + r': (.*(?:\n    .*)*)', t, re.M) or [0, d])[1]
        s = lambda k: (lambda v: json.loads(re.sub(r'\s*\n\s*', ' ', v.replace('\\\n    \\ ', ' ').replace('\\\n    ', ''))) if v.startswith('"') else v)(g(k))
        if g('rank') != '0': continue
        k = names[int(g('skill'))]; pos, neg = int(g('positiveStatValue')), int(g('negativeStatValue'))
        out.append(dict(name=s('cardName'), type=int(g('cardType')), cost=int(g('cost')), up=(SKILL.get(k, STAT[int(g('positiveStatType'))]), pos), down=(STAT[int(g('negativeStatType'))], neg), desc=s('description')))
    return sorted(out, key=lambda c: (c['type'], c['cost'], c['name']))
CARDS = cards(); PICK = [0, 2, 5, 7, 8, 10, 13]  # 고른 상태로 보여 줄 카드
class Board:
    def __init__(s): s.im = Image.new('RGBA', (W, H), DESK); s.d = ImageDraw.Draw(s.im)
    def rect(s, x, y, w, h, fill, line=None, t=3): s.d.rectangle((x, y, x + w - 1, y + h - 1), fill=fill, outline=line, width=t if line else 0)
    def text(s, x, y, t, size=28, fill=INK, a='lm', bold=False): s.d.text((x, y), t, font=font(size), fill=fill, anchor=a, stroke_width=1 if bold else 0, stroke_fill=fill)
    def fit(s, x, y, t, size, w, **k):
        while font(size).getlength(t) > w: size -= 1
        s.text(x, y, t, size, **k)
    def window(s, x, y, w, h, title, k=2):
        m = Image.open('Assets/UI/WindowBlank.png').convert('RGBA'); l, b, r, t = 5, 5, 50, 21; mw, mh = m.size
        for (a0, a1, X0, X1) in ((0, l, 0, l * k), (l, mw - r, l * k, w - r * k), (mw - r, mw, w - r * k, w)):
            for (b0, b1, Y0, Y1) in ((0, t, 0, t * k), (t, mh - b, t * k, h - b * k), (mh - b, mh, h - b * k, h)):
                s.im.alpha_composite(m.crop((a0, b0, a1, b1)).resize((X1 - X0, Y1 - Y0), 0), (x + X0, y + Y0))
        s.d = ImageDraw.Draw(s.im); s.text(x + 9 * k, y + 11 * k, title, 13 * k, 'white')
    def art(s, x, y, w, h, kind, dim=False):
        m = Image.open(f'Assets/Resources/CardIllustrations/{TYPE[kind][1]}.png').convert('RGBA'); mw, mh = m.size; c = min(mw / w, mh / h); cw, ch = c * w, c * h
        m = m.crop((int((mw - cw) / 2), int((mh - ch) * .3), int((mw + cw) / 2), int((mh - ch) * .3 + ch))).resize((w, h), 1); back = Image.new('RGBA', (w, h), 'white'); back.alpha_composite(m); s.im.paste(back, (x, y)); s.d = ImageDraw.Draw(s.im)
    def button(s, x, y, w, h, t, on=True): s.rect(x, y, w, h, BLUE if on else (150, 158, 190), INK, 4); s.text(x + w // 2, y + h // 2 + 1, t, 32, 'white', 'mm', True)
    def cost(s, x, y, n, size=52): s.rect(x, y, size, size, INK); s.text(x + size // 2, y + size // 2 + 1, str(n), int(size * .68), (255, 214, 92), 'mm', True)
    def tag(s, x, y, kind, w=68, h=32, size=22): s.rect(x, y, w, h, TYPE[kind][2]); s.text(x + w // 2, y + h // 2 + 1, TYPE[kind][0], size, 'white', 'mm')
    def stat(s, x, y, w, c, size=26, up=True):
        n, v = c['up' if up else 'down']; col = UP if up else DOWN; s.text(x, y, '▲' if up else '▼', size - 6, col); s.fit(x + size + 4, y, n, size, w - size - 4 - (64 if v else 0), fill=INK)
        if v: s.text(x + w, y, f'{v:+d}', size + 6, col, 'rm', True)
    def wrap(s, x, y, t, size, w, lines, fill=SUB):
        t = re.sub('<.*?>', '', t).replace('\n', ' '); row, n = '', 0
        for word in t.split(' '):
            if font(size).getlength(row + word) > w: s.text(x, y + n * (size + 8), row, size, fill); row = ''; n += 1
            if n == lines: return
            row += word + ' '
        s.text(x, y + n * (size + 8), row, size, fill)
    def check(s, x, y, size=36): s.rect(x, y, size, size, BLUE); s.d.line((x + 8, y + size * .5, x + size * .42, y + size - 10, x + size - 7, y + 9), fill='white', width=5)
    def save(s, n): s.im.convert('RGB').save(O + n + '.png'); return s.im.convert('RGB')
def tabs(b, x, y, w=130, gap=8, h=48):
    for i, (t, col) in enumerate([('전체 20', INK)] + [(f"{v[0]} {sum(c['type'] == k for c in CARDS)}", v[2]) for k, v in TYPE.items()]):
        on = i == 0; X = x + i * (w + gap); b.rect(X, y, w, h, col if on else 'white', col, 3); b.text(X + w // 2, y + h // 2 + 1, t, 24, 'white' if on else col, 'mm')
def summary(b, x, y, picked, step=150):
    for i, (k, v) in enumerate(TYPE.items()): b.rect(x + i * step, y - 11, 22, 22, v[2]); b.text(x + 30 + i * step, y, f"{v[0]} {sum(c['type'] == k for c in picked)}", 24)
def deck_a():
    """지금 배치를 지키고 카드의 글자와 크기만 정리한다."""
    b = Board(); picked = [CARDS[i] for i in PICK]; b.window(0, 0, W, 800, '덱 구성'); w, h, gx, gy = 456, 224, 12, 14
    for i, c in enumerate(CARDS[:12]):
        x, y = 22 + i % 4 * (w + gx), 54 + i // 4 * (h + gy); on = i in PICK; col = TYPE[c['type']][2]; b.rect(x, y, w, h, HOT if on else 'white', BLUE if on else LINE, 5 if on else 3); b.rect(x + 5, y + 5, 10, h - 10, col)
        b.art(x + 15, y + 5, 88, h - 10, c['type']); b.fit(x + 118, y + 32, c['name'], 30, w - 190, bold=True); b.cost(x + w - 60, y + 8, c['cost']); b.tag(x + 118, y + 56, c['type'])
        b.stat(x + 118, y + 122, w - 136, c, 28); b.rect(x + 118, y + 150, w - 136, 2, (214, 221, 240)); b.stat(x + 118, y + 182, w - 136, c, 28, False)
        if on: b.check(x + 196, y + 54, 36)
    b.rect(1892, 60, 14, 720, (214, 221, 240)); b.rect(1892, 60, 14, 420, SUB); b.window(0, 806, W, 274, f'내 덱  {len(picked)} / 10')
    for i in range(10):
        x, y = 22 + i % 5 * 322, 860 + i // 5 * 102
        if i < len(picked): c = picked[i]; b.rect(x, y, 312, 92, 'white', TYPE[c['type']][2], 3); b.rect(x + 3, y + 3, 10, 86, TYPE[c['type']][2]); b.fit(x + 24, y + 28, c['name'], 25, 230, bold=True); b.text(x + 296, y + 28, str(c['cost']), 28, INK, 'rm', True); mini(b, x + 24, y + 66, c)
        else: b.rect(x, y, 312, 92, (232, 237, 250), LINE, 2); b.text(x + 156, y + 47, '빈 칸', 24, (140, 152, 186), 'mm')
    b.text(1646, 880, '3장 더 고르세요', 26, UP); b.button(1646, 950, 250, 90, '덱 확정', False); return b.save('Deck_A_Grid')
def mini(b, x, y, c, size=22, gap=14):
    for k, col in (('up', UP), ('down', DOWN)): n, v = c[k]; t = f'{n} {v:+d}' if v else n; b.text(x, y, t, size, col); x += font(size).getlength(t) + gap
def deck_b():
    """왼쪽은 고를 카드, 오른쪽은 완성되는 덱. 겹치는 카드 없이 덱 열 장을 한눈에 본다."""
    b = Board(); picked = [CARDS[i] for i in PICK]; b.window(0, 0, 1330, H, '가진 카드'); tabs(b, 24, 58); b.rect(1040, 58, 250, 48, 'white', LINE, 3); b.text(1165, 83, '정렬: 속성', 24, INK, 'mm'); w, h = 412, 224
    for i, c in enumerate(CARDS[:12]):
        x, y = 24 + i % 3 * (w + 12), 122 + i // 3 * (h + 12); on = i in PICK; col = TYPE[c['type']][2]; b.rect(x, y, w, h, HOT if on else 'white', BLUE if on else LINE, 5 if on else 3); b.rect(x + 5, y + 5, w - 10, 50, col)
        b.fit(x + 18, y + 31, c['name'], 28, w - 90, fill='white', bold=True); b.cost(x + w - 55, y + 5, c['cost'], 50); b.stat(x + 20, y + 88, w - 40, c, 28); b.stat(x + 20, y + 130, w - 40, c, 28, False); b.rect(x + 20, y + 154, w - 40, 2, (214, 221, 240))
        if on: b.rect(x + 5, y + 164, w - 10, 55, BLUE); b.text(x + w // 2, y + 192, '덱에 있음', 24, 'white', 'mm')
        else: b.wrap(x + 20, y + 177, c['desc'], 19, w - 36, 2)
    b.rect(1296, 122, 14, 930, (214, 221, 240)); b.rect(1296, 122, 14, 560, SUB); b.window(1340, 0, 580, H, f'내 덱  {len(picked)} / 10'); summary(b, 1366, 78, picked, 134)
    for i in range(10):
        x, y = 1362, 104 + i * 80
        if i < len(picked): c = picked[i]; col = TYPE[c['type']][2]; b.rect(x, y, 536, 72, 'white', LINE, 2); b.rect(x, y, 12, 72, col); b.cost(x + 22, y + 13, c['cost'], 46); b.fit(x + 82, y + 22, c['name'], 25, 390, bold=True); mini(b, x + 82, y + 52, c, 20); b.text(x + 510, y + 37, '×', 32, SUB, 'mm')
        else: b.rect(x, y, 536, 72, (232, 237, 250), LINE, 2); b.text(x + 268, y + 37, '빈 칸', 24, (140, 152, 186), 'mm')
    b.text(1366, 936, f"평균 코스트 {sum(c['cost'] for c in picked) / len(picked):.1f}", 24); b.text(1896, 936, '3장 더 고르세요', 24, UP, 'rm'); b.button(1362, 966, 536, 88, '덱 확정', False); return b.save('Deck_B_Split')
def deck_c():
    """작은 칸으로 스무 장을 한 화면에 모두 보여 주고, 가리킨 카드의 설명은 오른쪽에 크게 띄운다."""
    b = Board(); picked = [CARDS[i] for i in PICK]; b.window(0, 0, 1420, 850, '가진 카드'); tabs(b, 24, 58); w, h, look = 268, 168, 6
    for i, c in enumerate(CARDS[:20]):
        x, y = 24 + i % 5 * (w + 8), 120 + i // 5 * (h + 10); on = i in PICK; col = TYPE[c['type']][2]; b.rect(x, y, w, h, HOT if on else 'white', INK if i == look else BLUE if on else LINE, 6 if i == look else 5 if on else 3); b.rect(x + 6, y + 6, w - 12, 8, col)
        b.fit(x + 16, y + 40, c['name'], 24, w - (108 if on else 74), bold=True); b.cost(x + w - 48, y + 18, c['cost'], 40); b.stat(x + 16, y + 90, w - 32, c, 24); b.stat(x + 16, y + 134, w - 32, c, 24, False)
        if on: b.check(x + w - 84, y + 22, 32)
    c = CARDS[look]; b.window(1430, 0, 490, 850, '카드 정보'); b.art(1450, 58, 450, 330, c['type']); b.cost(1822, 68, c['cost'], 68); b.tag(1452, 408, c['type'], 90, 40, 26); b.text(1560, 429, '커먼', 26, SUB); b.fit(1452, 486, c['name'], 42, 440, bold=True)
    b.stat(1452, 562, 440, c, 34); b.rect(1452, 594, 440, 2, LINE); b.stat(1452, 628, 440, c, 34, False); b.wrap(1452, 696, c['desc'], 24, 440, 3); b.text(1675, 812, '누르면 덱에 넣습니다', 24, BLUE, 'mm'); b.window(0, 856, W, 224, f'내 덱  {len(picked)} / 10')
    for i in range(10):
        x, y = 24 + i * 162, 908
        if i < len(picked): c = picked[i]; col = TYPE[c['type']][2]; b.rect(x, y, 154, 150, 'white', col, 3); b.rect(x + 3, y + 3, 148, 8, col); two(b, x + 77, y + 44, c['name'], 138); b.text(x + 77, y + 98, f"{c['up'][0]} {c['up'][1]:+d}" if c['up'][1] else c['up'][0], 20, UP, 'mm'); b.text(x + 77, y + 126, f"{c['down'][0]} {c['down'][1]:+d}", 20, DOWN, 'mm')
        else: b.rect(x, y, 154, 150, (232, 237, 250), LINE, 2); b.text(x + 77, y + 76, '빈 칸', 22, (140, 152, 186), 'mm')
    b.text(1773, 932, '3장 더 고르세요', 24, UP, 'mm'); b.button(1652, 966, 244, 90, '덱 확정', False); return b.save('Deck_C_Inspector')
def two(b, x, y, t, w):
    if font(22).getlength(t) <= w: return b.text(x, y, t, 22, INK, 'mm', True)
    p = t.split(' '); k = max(1, len(p) // 2); b.text(x, y - 14, ' '.join(p[:k]), 21, INK, 'mm', True); b.text(x, y + 14, ' '.join(p[k:]), 21, INK, 'mm', True)
if __name__ == '__main__':
    done = [('A  지금 배치 유지, 카드만 정리', deck_a()), ('B  좌우 분할, 덱 목록', deck_b()), ('C  스무 장 한눈에, 카드 정보 창', deck_c())]
    now = Image.open('ConceptArt/UI/Deck_Now.png').convert('RGB'); w, h = 960, 540; o = Image.new('RGB', (w * 2 + 60, 2 * (h + 60) + 20), (22, 24, 34)); d = ImageDraw.Draw(o)
    for i, (t, im) in enumerate([('지금 화면', now)] + done): x, y = 20 + i % 2 * (w + 20), 10 + i // 2 * (h + 60); d.text((x, y + 8), t, font=font(28), fill='white'); o.paste(im.resize((w, h), 1), (x, y + 50))
    o.save(O + 'Compare_Deck.png')
