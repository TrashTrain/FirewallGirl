"""전투, 스테이지, 메인 화면 UI 제시안을 실제 배경과 캐릭터 위에 그린다. 프로젝트 루트에서 실행하면 ConceptArt/UI에 저장한다."""
import math
from PIL import Image, ImageDraw, ImageFont, ImageEnhance
O = 'ConceptArt/UI/'; W, H = 1920, 1080
INK, PAPER, BLUE, SKY, GRAY = (22, 30, 70), (236, 241, 252), (56, 72, 220), (124, 199, 255), (120, 130, 160)
VAX, PAT, ROT, RED, GREEN, GOLD = (255, 150, 50), (96, 186, 92), (150, 120, 220), (226, 78, 58), (46, 150, 84), (255, 206, 84)
font = lambda s: ImageFont.truetype('Assets/Galmuri14.ttf', s)
load = lambda p: Image.open(p).convert('RGBA')
class Board:
    def __init__(s, im): s.im = im.convert('RGBA'); s.d = ImageDraw.Draw(s.im)
    def box(s, x, y, w, h, fill, line=None, t=3):
        l = Image.new('RGBA', (w, h), fill); d = ImageDraw.Draw(l)
        if line: d.rectangle((0, 0, w - 1, h - 1), outline=line, width=t)
        s.im.alpha_composite(l, (x, y)); s.d = ImageDraw.Draw(s.im)
    def poly(s, pts, fill, line=None, t=3):
        l = Image.new('RGBA', s.im.size); d = ImageDraw.Draw(l); d.polygon(pts, fill=fill)
        if line: d.line(list(pts) + [pts[0]], fill=line, width=t, joint='curve')
        s.im.alpha_composite(l); s.d = ImageDraw.Draw(s.im)
    def text(s, x, y, t, size=28, fill=INK, a='la', edge=None): s.d.text((x, y), t, font=font(size), fill=fill, anchor=a, stroke_width=2 if edge else 0, stroke_fill=edge)
    def put(s, m, x, y): s.im.alpha_composite(m, (round(x), round(y))); s.d = ImageDraw.Draw(s.im)
    def window(s, x, y, w, h, title, fill=PAPER):
        s.box(x + 8, y + 8, w, h, (4, 10, 30, 130)); s.box(x, y, w, h, fill, INK, 4); s.d.rectangle((x + 4, y + 4, x + w - 5, y + 40), fill=BLUE); s.d.rectangle((x + 4, y + 41, x + w - 5, y + 43), fill=INK)
        s.text(x + 16, y + 22, title, 24, 'white', 'lm')
        for k in range(3): X = x + w - 34 - k * 28; s.d.rectangle((X, y + 12, X + 21, y + 32), fill=RED if k == 0 else (214, 222, 244), outline=INK, width=2)
    def button(s, x, y, w, h, t, fill=BLUE, ink='white', size=30, line=INK):
        s.box(x + 4, y + 5, w, h, (4, 10, 30, 120)); s.box(x, y, w, h, fill, line, 4); s.d.rectangle((x + 5, y + 5, x + w - 6, y + 9), fill=tuple(min(255, c + 60) for c in fill[:3])); s.text(x + w // 2, y + h // 2 + 1, t, size, ink, 'mm')
    def save(s, n): s.im.convert('RGB').save(O + n + '.png'); return s.im.convert('RGB')
def cover(p, dark=1.0): im = load(p).resize((W, H), 1).convert('RGB'); return ImageEnhance.Brightness(im).enhance(dark)
def cell(p, n, size): m = load(p).crop((0, 0, n, n)); return m.resize((size, size), 0)
def icon(p, size): return load('Assets/UI/BattleScene/' + p + '_Battle.png').resize((size, size), 0)
def face(who, size):
    m = load(f'Assets/Resources/Characters/{who}_Default.png'); x, y, w = {'Tempo': (195, 15, 230), 'Flash': (140, 20, 290), 'Render': (215, 30, 260), 'Core': (335, 15, 230)}[who]
    m = m.crop((x, y, x + w, y + w)).resize((size, size), 1); b = Image.new('RGBA', m.size, (170, 196, 240, 255)); b.alpha_composite(m); return b
ATK, DEF = 'StatusAttack', 'StatusDefend'
CARDS = [('패치', '방화벽 설치', 2, PAT), ('백신', '강제 종료', 3, VAX)]
STATS = [('공격력', 5, 8), ('방어력', 5, 11), ('체력', 96, 92)]
HELP = [('Tempo', '템포', '방어 / 약화', 0), ('Flash', '플래시', '공격 2배', 2), ('Render', '렌더', '코스트 무료', -1)]  # 남은 턴, -1은 잠김
STATE = [('StatusBuff', '2', '공격 증가'), ('StatusDebuff', '1', '드로우 감소'), ('StatusDefend', '3', '방어 유지')]
# ── 전투 ──
def arena():
    b = Board(cover('Assets/Scenes/2.StageScene/Images/Backgrounds/CPU_Battle.png'))
    b.put(cell('Assets/Scenes/Character/Animation/Ai_Idle.png', 160, 480), 430, 250); b.put(cell('Assets/Scenes/4.Enemy/Animation/Boss/RootkitZero_Idle.png', 160, 560), 1200, 190); return b
def hp(b, x, y, w, now, top, atk, de, glass=False):
    b.box(x, y, w, 30, (10, 16, 40, 235), (150, 220, 255) if glass else PAPER); f = round((w - 10) * now / top); b.d.rectangle((x + 5, y + 5, x + 5 + f, y + 24), fill=(72, 120, 255)); b.text(x + w // 2, y + 15, f'{now} / {top}', 22, 'white', 'mm', INK)
    for p, v, X in ((ATK, atk, x - 46), (DEF, de, x + w - 2)): b.put(icon(p, 50), X, y - 10); b.text(X + 25, y + 16, str(v), 24, 'white', 'mm', INK)
def states(b, x, y, dark=False):
    for i, (p, n, _) in enumerate(STATE): X = x + i * 62; b.box(X, y, 54, 54, (12, 20, 48, 225) if dark else PAPER, (96, 190, 255) if dark else INK); b.put(icon(p, 38), X + 8, y + 8); b.box(X + 34, y + 32, 26, 26, (226, 78, 58) if p == 'StatusDebuff' else (46, 120, 220)); b.text(X + 47, y + 45, n, 20, 'white', 'mm')
def pips(b, x, y, used, total, size=26, on=GOLD):
    for i in range(total): b.box(x + i * (size + 8), y, size, size, on if i < used else (90, 100, 130, 255), INK)
def taskbar(b):
    b.d.rectangle((0, 1020, W, H), fill=BLUE); b.d.rectangle((0, 1020, W, 1025), fill=(130, 150, 255)); b.box(10, 1032, 140, 42, SKY, INK); b.text(80, 1053, '시  작', 24, INK, 'mm')
    for i, (t, n, c, col) in enumerate(CARDS + [('루트', '커널 보호', 2, ROT)]): X = 164 + i * 300; b.box(X, 1032, 288, 42, (36, 48, 160) if i < 2 else (86, 104, 236), 'white', 2); b.d.rectangle((X + 4, 1036, X + 14, 1069), fill=col); b.text(X + 26, 1053, n, 23, 'white', 'lm'); b.text(X + 272, 1053, str(c), 24, GOLD, 'rm')
    b.text(1750, 1053, '코스트', 22, 'white', 'rm'); b.text(1896, 1053, '5 / 5', 32, 'white', 'rm')
def battle_a():
    b = arena(); taskbar(b); b.window(24, 150, 372, 560, '조합.exe')
    for i in range(3):
        y = 210 + i * 78
        if i < 2: t, n, c, col = CARDS[i]; b.box(44, y, 332, 66, 'white', INK); b.d.rectangle((47, y + 3, 59, y + 62), fill=col); b.text(72, y + 10, t, 20, col); b.text(72, y + 34, n, 24); b.text(360, y + 33, str(c), 30, INK, 'rm')
        else: b.box(44, y, 332, 66, (214, 222, 240, 255), GRAY, 2); b.text(210, y + 33, '빈 칸', 22, GRAY, 'mm')
    b.box(44, 446, 332, 40, (255, 236, 200), VAX); b.text(210, 466, '백신 + 패치   효과 1.5배', 22, INK, 'mm')
    for i, (n, a, z) in enumerate(STATS): y = 500 + i * 34; b.text(52, y, n, 24); b.text(220, y, f'{a}', 24, GRAY, 'ra'); b.text(250, y, '>', 24, GRAY); b.text(340, y, str(z), 26, GREEN if z > a else RED, 'ra')
    b.text(52, 614, '코스트', 24); pips(b, 160, 614, 5, 5); b.button(44, 650, 332, 48, '효과 적용', size=26)
    b.window(24, 740, 520, 180, '관리자 호출')
    for i, (k, n, e, cd) in enumerate(HELP):
        x = 40 + i * 166; b.put(face(k, 72), x, 794); b.d.rectangle((x, 794, x + 71, 865), outline=INK, width=3); b.text(x + 80, 800, n, 22)
        b.text(x + 80, 832, '사용' if cd == 0 else f'{cd}턴' if cd > 0 else '잠김', 22, GREEN if cd == 0 else RED); b.text(x, 878, e, 20, GRAY)
        if cd: b.box(x, 794, 72, 72, (20, 24, 50, 150))
    hp(b, 600, 790, 340, 96, 96, 5, 5); states(b, 600, 836); hp(b, 1290, 790, 380, 260, 300, 18, 0); b.button(1640, 930, 250, 70, '턴 종료'); return b.save('Battle_A_Window')
def battle_b():
    b = arena(); taskbar(b); b.box(0, 850, W, 170, (236, 241, 252, 245), INK, 4); b.d.rectangle((0, 850, W, 858), fill=BLUE)
    for i in range(3):
        x = 330 + i * 236
        if i < 2: t, n, c, col = CARDS[i]; b.box(x, 876, 214, 120, 'white', INK); b.d.rectangle((x + 3, 879, x + 210, 905), fill=col); b.text(x + 12, 892, t, 20, 'white', 'lm'); b.text(x + 200, 892, str(c), 22, 'white', 'rm'); b.text(x + 107, 950, n, 24, INK, 'mm')
        else: b.box(x, 876, 214, 120, (214, 222, 240, 255), GRAY, 2); b.text(x + 107, 936, '카드를 넣으세요', 20, GRAY, 'mm')
        if i < 2: b.text(x + 225, 936, '+', 30, INK, 'mm')
    b.text(1050, 876, '백신 + 패치  1.5배', 22, VAX)
    for i, (n, a, z) in enumerate(STATS): y = 908 + i * 30; b.text(1050, y, n, 22); b.text(1180, y, str(a), 22, GRAY, 'ra'); b.text(1196, y, '>', 22, GRAY); b.text(1262, y, str(z), 24, GREEN if z > a else RED, 'ra')
    b.button(1300, 880, 260, 112, '효과 적용', size=32); b.button(1600, 880, 290, 112, '턴 종료', RED, size=34)
    b.put(icon(ATK, 44), 26, 880); b.text(82, 902, '5', 30, INK, 'lm'); b.put(icon(DEF, 44), 150, 880); b.text(206, 902, '5', 30, INK, 'lm'); b.text(26, 942, '코스트', 20); pips(b, 26, 966, 5, 5)
    for i, (k, n, e, cd) in enumerate(HELP):
        y = 190 + i * 190; b.box(24, y, 150, 170, PAPER, INK, 4); b.put(face(k, 118), 40, y + 10); b.d.rectangle((40, y + 10, 157, y + 127), outline=INK, width=3); b.text(99, y + 150, n, 22, INK, 'mm')
        if cd: b.box(40, y + 10, 118, 118, (20, 24, 50, 165)); b.text(99, y + 70, str(cd) if cd > 0 else '잠김', 48 if cd > 0 else 28, 'white', 'mm', INK)
        else: b.box(24, y, 150, 170, (0, 0, 0, 0), GOLD, 6)
    hp(b, 520, 762, 340, 96, 96, 5, 5); states(b, 896, 750); hp(b, 1290, 762, 380, 260, 300, 18, 0); return b.save('Battle_B_Console')
def cut(x, y, w, h, c=18): return [(x + c, y), (x + w, y), (x + w, y + h - c), (x + w - c, y + h), (x, y + h), (x, y + c)]
def battle_c():
    b = arena(); taskbar(b); L = (96, 200, 255, 255); G = (10, 18, 46, 214); T = (232, 242, 255)
    b.poly(cut(24, 190, 340, 470), G, L); b.text(48, 210, '조합', 26, L[:3])
    for i in range(3):
        y = 254 + i * 66
        if i < 2: t, n, c, col = CARDS[i]; b.poly(cut(44, y, 300, 56, 10), (*col, 60), (*col, 255)); b.text(62, y + 28, n, 24, T, 'lm'); b.text(326, y + 28, str(c), 28, GOLD, 'rm')
        else: b.poly(cut(44, y, 300, 56, 10), (255, 255, 255, 14), (96, 130, 180, 255), 2); b.text(194, y + 28, '빈 칸', 22, (130, 150, 190), 'mm')
    b.text(48, 460, '백신 + 패치  1.5배', 22, GOLD)
    for i, (n, a, z) in enumerate(STATS): y = 494 + i * 32; b.text(48, y, n, 23, T); b.text(210, y, str(a), 23, (140, 160, 200), 'ra'); b.text(236, y, '>', 23, (140, 160, 200)); b.text(330, y, str(z), 25, (110, 240, 170) if z > a else (255, 120, 110), 'ra')
    b.poly(cut(44, 598, 300, 48, 12), (40, 120, 230, 255), L); b.text(194, 622, '효과 적용', 26, 'white', 'mm')
    for i, (k, n, e, cd) in enumerate(HELP):
        cx, cy = 90 + i * 120, 750; R = 50; m = Image.new('L', (R * 2, R * 2)); ImageDraw.Draw(m).polygon([(R + R * math.cos(math.radians(60 * q - 90)), R + R * math.sin(math.radians(60 * q - 90))) for q in range(6)], fill=255)
        f = face(k, R * 2); f = ImageEnhance.Brightness(f.convert('RGB')).enhance(1 if not cd else .4).convert('RGBA'); f.putalpha(m); b.put(f, cx - R, cy - R)
        pts = [(cx + R * math.cos(math.radians(60 * q - 90)), cy + R * math.sin(math.radians(60 * q - 90))) for q in range(6)]; b.d.line(pts + [pts[0], pts[1]], fill=GOLD if not cd else (96, 130, 180), width=5)
        if cd: b.text(cx, cy, str(cd) if cd > 0 else '잠김', 36 if cd > 0 else 24, 'white', 'mm', INK)
        b.text(cx, cy + 70, n, 22, 'white', 'mm', INK)
    hp(b, 520, 790, 340, 96, 96, 5, 5, True); states(b, 520, 836, True); hp(b, 1290, 790, 380, 260, 300, 18, 0, True)
    b.poly(cut(1620, 910, 270, 84), (200, 50, 70, 235), (255, 170, 170, 255)); b.text(1755, 952, '턴 종료', 34, 'white', 'mm'); return b.save('Battle_C_Glass')
# ── 스테이지 ──
MOB = 'Assets/Scenes/4.Enemy/Animation/Monster/'
def frame(dev, no, title, count, rule, foes, reward, col):
    b = Board(cover(f'Assets/Scenes/2.StageScene/Images/Backgrounds/{dev}_Battle.png', .42)); b.d.rectangle((0, 0, W, 72), fill=BLUE); b.d.rectangle((0, 72, W, 76), fill=INK)
    b.text(28, 36, f'CHAPTER {no:02}  /  {dev}   {title}', 30, 'white', 'lm'); b.text(1890, 36, count, 28, GOLD, 'rm'); b.window(1450, 110, 440, 720, '구역 정보'); b.text(1476, 172, '이 구역의 규칙', 22, col)
    for i, t in enumerate(rule): b.text(1476, 206 + i * 34, t, 23)
    b.d.line((1476, 392, 1864, 392), fill=GRAY, width=2); b.text(1476, 410, '선택한 곳', 22, col)
    for i, (m, n) in enumerate(foes): b.put(cell(MOB + m + '_Idle.png', 160, 160), 1490 + i * 180, 440); b.text(1570 + i * 180, 612, n, 21, INK, 'mm')
    b.text(1476, 646, '보상', 22, col); b.text(1476, 680, reward, 24); b.button(1476, 740, 388, 66, '전투 시작', size=28); b.box(0, 1000, W, 80, (10, 16, 40, 225)); return b
def foot(b, t): b.text(W // 2, 1040, t, 26, 'white', 'mm')
def stage_hdd():
    b = frame('HDD', 1, '회전 디스크', '조각  2 / 6', ['전투가 끝나면 디스크가', '한 칸 돌아갑니다.', '헤드 아래로 온 섹터만', '고를 수 있습니다.'], [('ErrorVirus', '에러코드'), ('BombVirus', '바이러스 파일')], '카드 1장, 증강 선택', (190, 100, 20))
    cx, cy = 720, 540; l = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(l); R = [(400, 290), (284, 178), (172, 80)]; hot = {(0, 0), (1, 0), (2, 0)}; done = {(0, 5), (1, 3)}; elite = {(0, 2), (2, 1)}; heal = {(1, 4), (0, 3)}
    n = [8, 6, 4]; tag = {(0, 0): '전투', (1, 0): '정예', (2, 0): '수리'}
    for r, (a, z) in enumerate(R):
        s = 360 / n[r]
        for k in range(n[r]):
            q = (r, k); c = (40, 86, 190) if q in done else (255, 196, 90) if q in hot else (150, 160, 190); d.pieslice((cx - a, cy - a, cx + a, cy + a), k * s - s / 2, k * s + s / 2, fill=(*c, 255), outline=INK, width=5)
        d.ellipse((cx - z, cy - z, cx + z, cy + z), fill=(30, 36, 70, 255), outline=INK, width=5)
    d.ellipse((cx - 70, cy - 70, cx + 70, cy + 70), fill=(214, 222, 244, 255), outline=INK, width=6); b.put(l, 0, 0)
    for r, (a, z) in enumerate(R):
        s = 2 * math.pi / n[r]
        for k in range(n[r]):
            x, y = cx + (a + z) / 2 * math.cos(k * s), cy + (a + z) / 2 * math.sin(k * s); q = (r, k); b.text(x, y, '완료' if q in done else tag.get(q) or ('정예' if q in elite else '수리' if q in heal else '전투'), 26 if q in hot else 21, 'white' if q in done else INK, 'mm')
    b.text(cx, cy, '보스', 30, RED, 'mm'); b.poly([(1240, 505), (1400, 505), (1400, 575), (1240, 575), (1128, 545), (1128, 535)], (226, 232, 246, 255), INK, 5); b.text(1310, 540, '헤드', 26, INK, 'mm')
    foot(b, '바깥 트랙은 쉽고, 안쪽 트랙일수록 강한 적과 좋은 보상이 있습니다. 조각 6개를 모으면 보스로 갑니다.'); return b.save('Stage_1_HDD')
def stage_ssd():
    b = frame('SSD', 2, '감염 확산', '정화  2 / 6', ['칸 하나를 정화할 때마다', '감염이 이웃 칸으로', '번집니다.', '감염된 칸의 적은 강합니다.', '6칸을 정화하면 보스전'], [('Ransomware', '랜섬웨어'), ('MemoryLeak', '메모리 리크')], '증강 선택 (감염 보너스 +1)', (30, 110, 210))
    kind = ['정화', '전투', '전투', '감염2', '감염1', '전투', '정화', '전투', '수리', '감염1', '감염1', '전투', '감염2', '전투', '전투', '전투']; col = {'정화': (72, 146, 255), '전투': (206, 216, 238), '감염1': (232, 120, 130), '감염2': (190, 40, 66), '수리': (130, 214, 150)}
    for i, k in enumerate(kind):
        x, y = 250 + i % 4 * 250, 130 + i // 4 * 212; b.box(x + 6, y + 8, 220, 186, (0, 0, 0, 120)); b.box(x, y, 220, 186, col[k], GOLD if i == 9 else INK, 8 if i == 9 else 5)
        for q in range(5): b.d.rectangle((x + 20 + q * 38, y - 14, x + 38 + q * 38, y), fill=(200, 210, 230), outline=INK, width=2)
        b.text(x + 110, y + 76, {'감염1': '감염 1단계', '감염2': '감염 2단계'}.get(k, k), 28, 'white' if k in ('정화', '감염2') else INK, 'mm'); b.text(x + 110, y + 122, {'감염1': '적 공격력 +2', '감염2': '적 공격력 +4', '수리': '체력 회복', '정화': '안전', '전투': '일반'}[k], 21, 'white' if k in ('정화', '감염2') else INK, 'mm')
    for x, y, t in ((978, 638, '>'), (602, 748, 'v')): b.text(x + 7, y, t, 40, (255, 120, 130), 'mm', INK)
    foot(b, '급한 불부터 끌지, 쉬운 칸부터 챙길지 매번 고릅니다. 다음에 감염될 칸은 화살표로 미리 보여 줍니다.'); return b.save('Stage_2_SSD')
def stage_ram():
    b = frame('RAM', 3, '메모리 스택', '해제  2 / 6', ['각 스택의 맨 위 블록만', '해제할 수 있습니다.', '같은 스택을 연달아 풀면', '열이 1 오르고, 열만큼', '적의 공격력이 오릅니다.'], [('BufferOverflow', '버퍼오버플로우'), ('RamLeak', '램리크')], '데이터 수집 +2, 증강 선택', (110, 60, 190))
    S = [[('정예', 1), ('전투', 0)], [('수리', 0), ('전투', 0), ('카드', 0)], [('전투', 1), ('정예', 0), ('전투', 0)]]
    for i, st in enumerate(S):
        x = 190 + i * 400; b.box(x - 16, 250, 332, 640, (12, 18, 50, 190), (130, 110, 230), 5); b.text(x + 150, 222, f'스택 {"ABC"[i]}', 28, 'white', 'mm')
        for j in range(4): b.d.rectangle((x - 40, 300 + j * 150, x - 16, 380 + j * 150), fill=GOLD, outline=INK, width=2)
        for j, (k, _) in enumerate(st):
            y = 736 - (len(st) - 1 - j) * 152; top = j == 0; c = {'정예': (226, 120, 90), '전투': (206, 200, 250), '수리': (130, 214, 150), '카드': (255, 214, 120)}[k]; c = c if top else tuple(v * 6 // 10 for v in c)
            b.box(x, y, 300, 138, c, GOLD if top else INK, 7 if top else 4); b.text(x + 150, y + 69, k, 32 if top else 26, INK, 'mm')
    b.text(190, 930, '열', 28, 'white'); pips(b, 240, 930, 2, 6, 34, (255, 120, 60)); b.text(520, 934, '직전에 푼 스택: A', 24, (255, 200, 170))
    foot(b, '아래에 무엇이 있는지 보이므로 푸는 순서를 계획합니다. 6칸을 해제하면 보스가 나옵니다.'); return b.save('Stage_3_RAM')
def stage_gpu():
    b = frame('GPU', 4, '렌더링 미로', '이동  3칸', ['지금 칸과 이어진 방향만', '고를 수 있습니다.', '가기 전에는 무엇이 있는지', '알 수 없습니다.', '출구를 찾으면 보스전'], [('CoolerFan', '쿨러팬'), ('HeatThrottle', '스로틀')], '증강 선택', (20, 140, 120))
    g = 5; q = 164; X, Y = 300, 112; seen = {(0, 4): '시작', (1, 4): '완료', (1, 3): '현재'}; nxt = {(1, 2): '위', (2, 3): '오른쪽'}; ways = [((0, 4), (1, 4)), ((1, 4), (1, 3)), ((1, 3), (1, 2)), ((1, 3), (2, 3))]
    for a, z in ways: b.d.line([(X + p[0] * q + 73, Y + p[1] * q + 73) for p in (a, z)], fill=(140, 240, 220), width=24)
    for i in range(g):
        for j in range(g):
            x, y = X + i * q, Y + j * q; p = (i, j)
            if p in seen: c = GOLD if p == (1, 3) else (72, 190, 170); b.box(x, y, 146, 146, c, INK, 5); b.text(x + 73, y + 73, seen[p], 28, INK, 'mm')
            elif p in nxt: b.box(x, y, 146, 146, (40, 60, 90, 235), GOLD, 6); b.text(x + 73, y + 62, '?', 58, GOLD, 'mm'); b.text(x + 73, y + 116, nxt[p], 22, 'white', 'mm')
            else:
                b.box(x, y, 146, 146, (16, 22, 44, 225), (60, 80, 110), 2)
                for t in ((0, 0, 145, 145), (0, 145, 145, 0), (73, 0, 73, 145), (0, 73, 145, 73)): b.d.line((x + t[0], y + t[1], x + t[2], y + t[3]), fill=(50, 70, 100), width=2)
    b.put(face('Render', 130), 1150, 790); b.d.rectangle((1150, 790, 1279, 919), outline=INK, width=4); b.box(1150, 924, 290, 66, PAPER, INK, 4); b.text(1295, 957, '위, 위쪽이 더 밝아요..', 22, INK, 'mm')
    foot(b, '아직 그려지지 않은 칸은 메시로만 보입니다. 막다른 길에는 보상을 두고, 렌더의 힌트는 맞을 때도 틀릴 때도 있습니다.'); return b.save('Stage_4_GPU')
# ── 메인 화면 ──
M = 'Assets/Scenes/1.MainScene/Image/'
ITEMS = [('새 게임', 'NEW GAME'), ('이어하기', 'CONTINUE'), ('설정', 'SETTINGS'), ('종료', 'EXIT')]
def title(): return Board(cover(M + 'KakaoTalk_20250815_195427845.png'))
def glyph(b, k, x, y, s):  # 메뉴 아이콘: 실행, 되돌리기, 설정, 전원
    d = b.d; u = s / 16; r = lambda a, c, e, f, col: d.rectangle((x + a * u, y + c * u, x + e * u, y + f * u), fill=col)
    r(1, 1, 15, 15, INK); r(2, 2, 14, 14, [(72, 146, 255), (70, 180, 110), (150, 160, 190), RED][k])
    if k == 0: d.polygon([(x + 5 * u, y + 4 * u), (x + 12 * u, y + 8 * u), (x + 5 * u, y + 12 * u)], fill='white')
    if k == 1: d.arc((x + 4 * u, y + 4 * u, x + 12 * u, y + 12 * u), 300, 200, fill='white', width=round(1.8 * u)); d.polygon([(x + 9 * u, y + 2.6 * u), (x + 13 * u, y + 4.6 * u), (x + 9 * u, y + 7 * u)], fill='white')
    if k == 2:
        for i, p in enumerate((9, 5, 10)): Y = 4 + i * 3; r(4, Y + .6, 12, Y + 1.4, 'white'); r(p, Y - .2, p + 2, Y + 2.2, INK)
    if k == 3: d.arc((x + 4 * u, y + 4.5 * u, x + 12 * u, y + 12.5 * u), 310, 230, fill='white', width=round(1.8 * u)); r(7.3, 3, 8.7, 8, 'white')
def bar(b): b.d.rectangle((0, 1020, W, H), fill=BLUE); b.d.rectangle((0, 1020, W, 1025), fill=(130, 150, 255)); b.box(10, 1032, 150, 42, SKY, INK); b.text(85, 1053, '시  작', 24, INK, 'mm'); b.text(1890, 1053, '오전 9:00', 24, 'white', 'rm')
def main_a():
    b = title(); bar(b); x, y, w = 24, 500, 440; b.box(x + 8, y + 8, w, 512, (4, 10, 30, 130)); b.box(x, y, w, 520, BLUE, INK, 4); a = load('Assets/Resources/Characters/AI_Default.png').crop((222, 88, 352, 218)).resize((80, 80), 0); b.box(x + 18, y + 16, 80, 80, SKY, 'white'); b.put(a, x + 18, y + 16); b.text(x + 116, y + 34, '사용자', 28, 'white'); b.text(x + 116, y + 68, '아이가 기다리고 있어요', 20, (200, 216, 255)); b.box(x + 8, y + 110, w - 16, 350, PAPER)
    for i, (k, e) in enumerate(ITEMS):
        Y = y + 118 + i * 84; hot = i == 1
        if hot: b.box(x + 12, Y, w - 24, 80, (72, 110, 230))
        glyph(b, i, x + 28, Y + 10, 60); b.text(x + 108, Y + 14, k, 30, 'white' if hot else INK); b.text(x + 108, Y + 50, {0: '처음부터 시작', 1: 'CHAPTER 02 / SSD', 2: '소리, 화면', 3: '게임 끝내기'}[i], 20, (210, 224, 255) if hot else GRAY)
    b.text(x + w - 20, y + 490, 'FirewallGirl', 20, 'white', 'rm'); return b.save('Main_A_StartMenu')
def main_b():
    b = title(); bar(b)
    for i, (k, e) in enumerate(ITEMS):
        x, y = 60, 60 + i * 225
        if i == 0: b.box(x - 16, y - 14, 192, 200, (72, 146, 255, 110), (200, 226, 255), 3)
        glyph(b, i, x + 20, y, 120); b.box(x + 14, y + 98, 30, 30, 'white', INK, 2); b.d.line((x + 21, y + 121, x + 36, y + 106), fill=INK, width=4); b.text(x + 80, y + 156, k, 30, 'white', 'mm', INK)
    return b.save('Main_B_DesktopIcons')
def main_c():
    b = title(); w, h = 330, 84
    for i, (k, e) in enumerate(ITEMS):
        x = 240 + i * 370; y = 984; hot = i == 0; c = (72, 146, 255) if hot else (44, 58, 120); p = [(x + 24, y), (x + w - 24, y), (x + w, y + h // 2), (x + w - 24, y + h), (x + 24, y + h), (x, y + h // 2)]
        b.poly([(X + 5, Y + 7) for X, Y in p], (0, 0, 0, 130)); b.poly(p, (*c, 255), (190, 220, 255, 255) if hot else (36, 36, 54, 255), 6); b.poly([(x + 28, y + 8), (x + w - 28, y + 8), (x + w - 22, y + 18), (x + 22, y + 18)], (*[min(255, v + 60) for v in c], 255))
        for s in (0, 1): X = x + 34 if not s else x + w - 34; b.poly([(X, y + 32), (X + (14 if s else -14) * -1, y + 42), (X, y + 52), (X + (14 if s else -14), y + 42)], (255, 206, 150, 255))
        b.text(x + w // 2, y + 36, k, 32, 'white', 'mm', INK); b.text(x + w // 2, y + 66, e, 16, (200, 220, 255), 'mm')
    return b.save('Main_C_Emblem')
def main_d():
    b = title(); b.window(1340, 560, 540, 420, 'FirewallGirl.exe'); b.d.polygon([(1412, 634), (1456, 710), (1368, 710)], fill=GOLD, outline=INK, width=4); b.text(1412, 688, '!', 40, INK, 'mm'); b.text(1480, 640, '바이러스가 감지되었습니다.', 24); b.text(1480, 676, '어떻게 하시겠습니까?', 24)
    for i, (k, e) in enumerate(ITEMS): b.button(1366 + i % 2 * 252, 750 + i // 2 * 104, 236, 84, ['치료 시작', '이어서 치료', '설정', '무시하고 종료'][i], BLUE if i == 0 else (214, 222, 244), 'white' if i == 0 else INK, 26)
    return b.save('Main_D_Alert')
def compare(name, items):
    w, h = 960, 540; r = (len(items) + 1) // 2; o = Image.new('RGB', (w * 2 + 60, r * (h + 60) + 20), (22, 24, 34)); d = ImageDraw.Draw(o)
    for i, (t, im) in enumerate(items): x, y = 20 + i % 2 * (w + 20), 10 + i // 2 * (h + 60); d.text((x, y + 8), t, font=font(28), fill='white'); o.paste(im.resize((w, h), 1), (x, y + 50))
    o.save(O + name + '.png')
if __name__ == '__main__':
    compare('Compare_Battle', [('A  시스템 창', battle_a()), ('B  하단 제어판', battle_b()), ('C  유리 HUD', battle_c())])
    compare('Compare_Stage', [('1 HDD  회전 디스크', stage_hdd()), ('2 SSD  감염 확산', stage_ssd()), ('3 RAM  메모리 스택', stage_ram()), ('4 GPU  렌더링 미로', stage_gpu())])
    compare('Compare_Main', [('A  시작 메뉴', main_a()), ('B  바탕화면 아이콘', main_b()), ('C  로고 문양 버튼', main_c()), ('D  경고창', main_d())])
