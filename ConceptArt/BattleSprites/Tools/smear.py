"""타격 직전에 한 장만 보이는 스미어 그림을 그린다. 흐림 없이 단색 도트만 쓴다.
원래 자세의 중심과 그림 중심이 같다. 게임 연결은 pack_smear.py가 한다."""
import numpy as np
from PIL import Image, ImageDraw
B = 'Assets/Scenes/4.Enemy/Animation/Boss/'; M = 'Assets/Scenes/4.Enemy/Animation/Monster/'
W, H = 400, 320
Y, X = np.mgrid[0:H, 0:W].astype(float)
INK = (28, 18, 40)

def pose(sheet, i, cols, cw, ch):
    """시트의 i번 자세를 큰 칸 가운데에 놓는다."""
    c = Image.open(sheet).convert('RGBA').crop((i % cols * cw, i // cols * ch, i % cols * cw + cw, i // cols * ch + ch))
    o = Image.new('RGBA', (W, H)); o.paste(c, ((W - cw) // 2, (H - ch) // 2)); return o
def boss(n, i, ch=192): return pose(f'{B}{n}.png', i, 4, 256, ch)
def mob(n, i=1): return pose(f'{M}{n}_Motion.png', i, 6, 272, 216)
def erase(im, poly):
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).polygon(poly, fill=255)
    a = np.array(im); a[np.array(m) > 0] = 0; return Image.fromarray(a)
def outline(a, c=INK):
    m = a[..., 3] > 0; g = m.copy()
    g[1:] |= m[:-1]; g[:-1] |= m[1:]; g[:, 1:] |= m[:, :-1]; g[:, :-1] |= m[:, 1:]
    a[g & ~m] = (*c, 255)
def stack(*ls):
    o = Image.new('RGBA', (W, H))
    for l in ls: o.alpha_composite(l if isinstance(l, Image.Image) else Image.fromarray(l))
    return o

def arc(cx, cy, tip, sweep, sq, under):
    """중심에서 본 반지름과, 꼬리 0에서 끝 1까지의 진행도. under면 아래쪽에서 올라온다."""
    f = -1 if under else 1
    r = np.hypot(X - cx, (cy - Y) / sq); t = np.degrees(np.arctan2(f * (cy - Y) / sq, X - cx)) % 360
    R = np.hypot(tip[0] - cx, (cy - tip[1]) / sq); a1 = np.degrees(np.arctan2(f * (cy - tip[1]) / sq, tip[0] - cx)) % 360
    return r, (t - (a1 - sweep)) / sweep, R
def strands(L, r, u, rows, tones):
    """여러 가닥. rows는 (반지름, 시작, 굵기), tones는 어두운 색부터 밝은 색."""
    for R, st, w in rows:
        v = np.clip((u - st) / (1 - st), 0, 1); half = w / 2 * v ** .7 * np.clip((1 - u) / .09, 0, 1) ** .6; d = r - R - 3 * (1 - v); m = (u > st) & (u <= 1) & (abs(d) <= half)
        for k, c in enumerate(tones): L[m & (d > half * (-1 + 2 * k / len(tones)) * 1.01) & (v > .18 * k)] = (*c, 255)
def band(L, r, u, R, width, tones, slits):
    """주먹이나 날이 지나온 넓은 띠. tones는 안쪽부터 바깥쪽, 꼬리는 결을 따라 찢는다."""
    v = np.clip(u, 0, 1); th = np.maximum(width * v ** 1.15 * np.clip((1 - u) / .16, 0, 1) ** .6, 1); q = (R + width * .34 - r) / th; m = (u >= 0) & (u <= 1) & (q >= 0) & (q <= 1)
    for lim, c in tones: L[m & (q <= lim)] = (*c, 255)
    for f, e in slits: L[m & (abs(q - f) * th < 1.2) & (u < e)] = 0

def swing(body, tip, center, kind, tones, size, sweep=105, sq=.9, under=False, ink=INK, extra=None):
    """몸 뒤에 휘두른 궤적을 깐다. 좌표는 400x320 기준이다."""
    L = np.zeros((H, W, 4), np.uint8); r, u, R = arc(*center, tip, sweep, sq, under); u = u * .97
    if extra: strands(L, r, u, *extra)
    if kind == 'claw':
        n = 4; strands(L, r, u, [(R + size * (k / (n - 1) - .74), (.22, .05, .0, .12)[k], size / n * .98) for k in range(n)], tones)
    else: band(L, r, u * .93, R, size, tones, [(.34, .5), (.6, .72), (.82, .6)])
    outline(L, ink); return stack(L, body)

def ram(body, reach=34):
    """들이받는 적은 약하게. 몸 뒤쪽의 색을 결대로 늘인다."""
    a = np.array(body); on = a[..., 3] > 0; L = np.zeros_like(a); ys = np.where(on.any(1))[0]; y0, y1 = ys[0], ys[-1]; h = y1 - y0
    for k, (p, t, l) in enumerate([(.20, 3, .55), (.34, 5, 1), (.48, 4, .7), (.62, 6, .95), (.77, 4, .6)]):
        y = int(y0 + h * p); rows = range(y - t // 2, y - t // 2 + t); edge = [np.where(on[i])[0].max() for i in rows if on[i].any()]
        if not edge: continue
        e = min(edge); near = a[y, max(0, e - 16):e - 3]; near = near[near[:, 3] > 0][:, :3]
        if not len(near): continue
        c = near[np.argsort(near.sum(1))[len(near) * 2 // 3]]     # 윤곽선이 아닌 몸 색
        for j, i in enumerate(rows):
            n = round(reach * l * (1 - .55 * abs(j - (t - 1) / 2) / (t / 2))); L[i, e - 4:max(edge) + n, :3] = c; L[i, e - 4:max(edge) + n, 3] = 255
    outline(L); return stack(L, body)

PURPLE = [(56, 30, 84), (92, 46, 140), (150, 72, 214)]; CLAW = [(42, 30, 62), (84, 62, 120), (255, 196, 60)]; GOLD = [(196, 124, 40), (250, 184, 44), (255, 222, 120)]
def fist(d, m, l): return [(1, d), (.72, m), (.34, l)]
def null():
    body = erase(boss('Null_Rush', 6), [(112, 148), (148, 148), (152, 176), (147, 182), (152, 192), (184, 212), (184, 226), (112, 226)])
    L = np.zeros((H, W, 4), np.uint8); cx, cy = 180, 164; r = np.hypot(X - cx, (cy - Y) / .94); t = np.degrees(np.arctan2((cy - Y) / .94, X - cx)) % 360
    u = (t - 48) / 176; ok = (u >= 0) & (u <= 1); d = 108 - 8 * (1 - u) - r
    th = np.where(u < .86, 3 + 41 * np.clip(u / .86, 0, 1) ** 1.25, 44 * np.clip((1 - u) / .14, 0, 1) ** .6); m = ok & (d >= 0) & (d <= th); q = d / np.maximum(th, 1)
    for lim, c in [(1, (56, 24, 72)), (.72, (104, 38, 108)), (.52, (196, 18, 84)), (.36, (255, 33, 104))]: L[m & (q < lim + .01)] = (*c, 255)
    L[m & (d < 3) & (u > .2) & (u < .94)] = (255, 176, 206, 255)
    for f, e in [(.66, .62), (.84, .74), (.45, .34)]: L[m & (abs(q - f) * th < 1.2) & (u < e)] = 0
    outline(L, (30, 12, 42))
    arm = Image.new('RGBA', (W, H)); dr = ImageDraw.Draw(arm); ink = (30, 12, 42, 255)
    top = [(104, 156), (114, 168), (126, 174), (140, 176), (152, 177)]; bot = [(154, 188), (146, 186), (134, 187), (122, 194), (112, 208), (104, 214)]
    dr.polygon(top + bot, fill=(56, 24, 72, 255)); dr.line(top, fill=ink); dr.line(bot, fill=ink); dr.line([(120, 176), (132, 179), (148, 180)], fill=(104, 38, 108, 255))
    return stack(L, arm, body)
def coat():
    body = erase(boss('ZippCoat_Rush', 6), [(130, 132), (172, 132), (178, 144), (182, 156), (172, 166), (130, 166)])
    arm = Image.new('RGBA', (W, H)); arm.alpha_composite(boss('ZippCoat_Rush', 7).crop((116, 132, 213, 168)), (89, 132))
    return swing(stack(arm, body), (100, 150), (188, 150), 'claw', CLAW, 62, 112, .92, extra=([(58, .3, 15), (42, .52, 9)], GOLD))

SMEAR = {  # 이름: (연결할 곳, 그리는 함수)
    'Null': null, 'ZippCoat': coat,
    'Zipp': lambda: swing(boss('Zipp_Rush', 7), (128, 170), (214, 172), 'claw', CLAW, 62, 112, .92, extra=([(54, .38, 14)], GOLD)),
    'ZippOpen': lambda: swing(boss('ZippOpen_Rush', 7), (124, 150), (222, 154), 'claw', CLAW, 84, 114, .92, extra=([(52, .36, 16)], GOLD)),
    'Overclock': lambda: swing(boss('Overclock_Flare', 7, 160), (126, 150), (212, 156), 'band', fist((206, 42, 18), (255, 122, 24), (255, 222, 92)), 46, 118, 1, ink=(92, 18, 24)),
    'UnrenderedRender': lambda: swing(boss('UnrenderedRender_Rush', 7), (128, 155), (212, 160), 'band', fist((92, 34, 150), (168, 82, 246), (236, 196, 255)), 42, 116, 1),
    'UnrenderedTiger': lambda: swing(boss('UnrenderedTiger_Rush', 7), (126, 170), (214, 172), 'claw', [(112, 30, 168), (190, 70, 240), (246, 190, 255)], 66, 118, 1),
    'UnrenderedGorilla': lambda: swing(boss('UnrenderedGorilla_Rush', 7), (108, 158), (206, 164), 'band', fist(*PURPLE), 60, 114, .98),
    'UnrenderedRhino': lambda: ram(boss('UnrenderedRhino_Rush', 5), 44),
    'ErrorVirus': lambda: swing(mob('ErrorVirus'), (118, 168), (210, 172), 'band', fist((0, 104, 120), (0, 196, 206), (170, 255, 250)), 38, 120, 1.05),
    'FragmentEnhanced': lambda: swing(mob('FragmentEnhanced'), (134, 212), (232, 204), 'band', fist((116, 22, 40), (200, 40, 52), (255, 150, 40)), 54, 116, 1.15),
    'Ransomware': lambda: swing(mob('Ransomware'), (138, 190), (226, 190), 'claw', [(96, 20, 62), (206, 28, 84)], 50, 114, 1.12),
    'RamLeak': lambda: swing(mob('RamLeak', 2), (110, 180), (200, 150), 'claw', [(196, 62, 14), (255, 140, 24), (255, 210, 60)], 54, 112, .95, True, (92, 24, 20)),
    'VramBuffer': lambda: swing(mob('VramBuffer'), (130, 182), (232, 192), 'band', fist(*PURPLE), 60, 118, 1.2),
    **{n: (lambda n=n: ram(mob(n))) for n in 'Troy Worm MemoryLeak SsdRootkit Fragment BufferOverflow CoolerFan HeatThrottle'.split()},
}
def sheet(path):
    o = Image.new('RGBA', (W * 5, H * 5), (120, 130, 150, 255)); d = ImageDraw.Draw(o)
    for k, (n, f) in enumerate(SMEAR.items()): o.alpha_composite(f(), (k % 5 * W, k // 5 * H)); d.text((k % 5 * W + 6, k // 5 * H + 6), n)
    o.save(path)
if __name__ == '__main__': sheet('ConceptArt/BattleSprites/Preview/Smear/Smear_Frames.png')
