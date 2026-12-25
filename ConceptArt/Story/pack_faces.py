"""원화의 얼굴 안쪽만 바꿔 표정을 만든다. 몸, 머리, 얼굴 윤곽, 코는 원화의 픽셀을 그대로 쓴다. 프로젝트 루트에서 실행한다."""
import numpy as np
from PIL import Image
from scipy import ndimage as nd
C = 'Assets/Resources/Characters/'; E = 'ConceptArt/Story/Masters/Expressions/'
load = lambda p, m='RGBA': np.array(Image.open(p).convert(m)).astype(int)

# ── 아이: AI_Default와 같은 552x480 도트. 얼굴 88x88칸을 확대해 그린 표정을 원래 격자와 색으로 되돌린다. ──
X, Y, N = 246, 106, 88
old = [load(C + f'AI_{n}.png')[Y:Y + N, X:X + N, :3] for n in ('Default', 'Smile', 'Thinking', 'Thinking2')]
skinish = lambda a: (a[..., 0] > 245) & (a[..., 1] > 225) & (a[..., 2] > 190) & (a[..., 0] - a[..., 2] > 5)
rows = np.arange(N)[:, None] * np.ones((1, N), int)
# 눈을 지운 얼굴. 오른쪽 윤곽은 눈꼬리가 겹치지 않는 그림에서 가져온다(위쪽은 Smile, 아래쪽은 Default).
blank = np.where((rows < 59)[..., None], old[1], old[0]); seen = np.zeros((N, N), bool)
for a in old[:3]:
    s = skinish(a) & (rows > 40) & (rows < 77); blank[s & ~seen] = a[s & ~seen]; seen |= s
lab, _ = nd.label(seen); seen = lab == np.bincount(lab[lab > 0]).argmax()
inside = nd.binary_fill_holes(nd.binary_closing(seen, iterations=4)) & ((blank[..., 0] < 220) | (blank[..., 0] > 232) | (blank[..., 1] > 200))
inside &= (rows > 41) & (rows < 75) & (nd.binary_opening(seen, iterations=1) | nd.binary_dilation(seen, iterations=4)) & ~np.isin(np.arange(N), range(0, 21))[None]
inside[50:75, 24:60] = True; hole = inside & ~seen; far = nd.distance_transform_edt(~seen, return_distances=False, return_indices=True)
blank[hole] = blank[far[0][hole], far[1][hole]]
w = nd.gaussian_filter(inside.astype(float), 2) + 1e-9  # 지운 눈 둘레의 음영 자국을 고르게 편다
soft = np.stack([nd.gaussian_filter(blank[..., c] * inside.astype(float), 2) / w for c in range(3)], 2); blank[inside] = soft[inside].round()
NAVY, SCLERA, AMBER, BLUE, LINE, SKIN = (58, 58, 78), (235, 240, 240), (239, 170, 100), (166, 201, 255), (227, 163, 128), (255, 243, 223)
PAL = np.array([NAVY, SCLERA, AMBER, BLUE, LINE, SKIN])
# 이름: 왼눈, 오른눈, 왼눈썹, 오른눈썹을 고개 기울기에 맞춰 내리는 칸 수
SHIFT = {'Angry': (1, -4, 1, -3), 'Shock': (0, 0, 3, 2), 'Sad': (2, -4, 2, 0), 'Determined': (1, -4, 1, -3), 'Calm': (0, -5, 0, -4),
         'Joy': (0, 0, 0, 2), 'Muse': (0, 0, 0, 0), 'Soft': (0, -2, 0, 0)}
full = load(C + 'AI_Default.png')
for name, shift in SHIFT.items():
    g = Image.open(E + f'AI_{name}.png').convert('RGB'); s = g.width / N; g = np.array(g).astype(int)
    q = [slice(int((i + .3) * s), int((i + .7) * s) + 1) for i in range(N)]
    small = np.array([[np.median(g[q[y], q[x]].reshape(-1, 3), 0) for x in range(N)] for y in range(N)])
    idx = ((small[:, :, None] - PAL) ** 2).sum(3).argmin(2)
    region = inside & (rows < 74)
    ink = (idx != 5) & region & ~((idx == 4) & (nd.binary_dilation(~inside, iterations=3) | (rows < 48)))
    lab, k = nd.label(ink, np.ones((3, 3))); out = blank.copy(); eye = {}
    for j in range(1, k + 1):
        y, x = np.where(lab == j); side = int(x.mean() >= 41)
        if len(y) > 25: eye[side] = min(eye.get(side, 99), y.min())
    for j in range(1, k + 1):
        y, x = np.where(lab == j); side = int(x.mean() >= 41); brow = y.mean() < eye.get(side, 99) and (idx[y, x] == 0).sum() > 2
        ny = y + shift[side + 2 * brow]; ok = region[ny, x]
        out[ny[ok], x[ok]] = PAL[idx[y[ok], x[ok]]]
        if len(y) > 25 and side:  # 원화처럼 오른쪽 눈꼬리가 얼굴 윤곽에 닿게 한다
            lash = [(yy, x[(ny == yy) & (idx[y, x] == 0)].max()) for yy in range(ny.min(), ny.min() + 7) if ((ny == yy) & (idx[y, x] == 0)).any()]
            yy, xx = max(lash, key=lambda v: v[1]); edge = xx + 1
            while edge < N and blank[yy, edge, 0] > 100: edge += 1
            if edge - xx < 8: out[yy, xx:edge + 1] = NAVY; out[yy + 1, max(xx, edge - 2):edge + 2] = NAVY
    r = full.copy(); r[Y:Y + N, X:X + N, :3] = out
    r[Y + 75:Y + 82, X + 38:X + 44] = full[Y + 75:Y + 82, X + 38:X + 44]  # 코
    Image.fromarray(r.astype('uint8')).save(C + f'AI_{name}.png')

# ── 관리자: 원화 상반신을 배경 없이 잘라 쓰고, 확대해 고친 얼굴에서 달라진 부분만 얼굴 안쪽에 얹는다. ──
from PIL import ImageDraw
SIDE = 884  # 원화에서 가져오는 높이. 화면 바닥까지 이어진다
ADMIN = {  # 원화, 확대한 얼굴의 중심, 얼굴 안쪽 다각형(256칸 기준), 표정
    'Archive': ('01-HDD-Archive', (488, 190), [(56, 118), (92, 52), (150, 58), (170, 98), (156, 145), (122, 180), (82, 152)], 'Smile Weak Worry'),
    'Flash': ('02-SSD-Flash', (545, 195), [(102, 88), (126, 66), (190, 80), (203, 98), (194, 138), (182, 168), (154, 186), (120, 168), (100, 130)], 'Talk Soft Worry'),
    'Tempo': ('03-RAM-Tempo', (465, 180), [(86, 72), (138, 80), (166, 108), (152, 154), (118, 184), (80, 140), (72, 118)], 'Stern Soft Hurt'),
    'Render': ('04-GPU-Render', (485, 215), [(36, 140), (112, 62), (174, 62), (232, 80), (212, 160), (182, 204), (144, 212), (96, 190)], 'Shy Smile Unmask'),
    'Core': ('05-CPU-Core', (530, 175), [(88, 78), (134, 56), (188, 82), (188, 134), (158, 182), (128, 160), (104, 128)], 'Laugh Serious Weak')}
# 외곽선과 틈으로 둘러싸여 자동으로 지워지지 않는 배경. 원화 좌표의 점이 속한 흰 영역을 지운다. 흰 옷, 눈, 종이, 폴더 표식은 넣지 않는다.
HOLES = {
    'Archive': [(790, 340), (690, 388), (340, 341), (360, 377), (814, 437), (407, 479), (776, 448), (679, 451), (180, 522), (496, 487), (785, 515), (346, 546),
                (731, 494), (712, 500), (466, 517), (644, 536), (660, 546), (458, 557), (42, 603), (110, 642), (664, 576), (284, 645), (364, 624), (385, 647),
                (233, 741), (174, 825), (382, 188), (400, 228)],
    'Flash': [(665, 123), (666, 261), (334, 735)], 'Core': [(526, 47), (221, 340)], 'Tempo': [], 'Render': []}
ERASE = {'Archive': [[(340, 610), (352, 610), (345, 629), (339, 630), (333, 627)], [(69, 698), (86, 698), (86, 711), (69, 711)],
                     [(482, 493), (488, 490), (489, 498), (483, 512), (478, 520), (472, 521), (473, 510)]]}  # 틈 안에 떠 있는 머리카락 조각
SCRATCH = [(224, 556), (245, 558), (264, 567), (287, 586), (281, 593), (258, 594), (238, 580), (227, 563)]  # 아카이브의 머리카락에 남은 긁힌 자국
def shape(points, size):
    m = Image.new('L', size[::-1]); ImageDraw.Draw(m).polygon(points, fill=1); return np.array(m) > 0
# 머리카락의 흰 광택은 배경이 덜 지워진 것처럼 보이므로 머리색에 맞춘다: 원화 범위(x0, y0, x1, y1), 색
SHINE = {'Archive': ((0, 26, 600, 910), (214, 236, 252)), 'Core': ((470, 15, 660, 130), (255, 226, 150)), 'Tempo': ((380, 9, 640, 130), (206, 206, 216))}
GLOSS = {'Archive': [(542, 73), (528, 85), (502, 96), (415, 109), (452, 109), (433, 112), (100, 514), (113, 774), (153, 701), (78, 787)],
         'Core': [], 'Tempo': []}  # 비우면 범위 전체
INK = np.array((36, 36, 54.))  # 아이의 윤곽선과 같은 계열. 어두운 옷 위에서도 보이도록 조금 더 짙다
OUT, IN = 2.3, 2.3             # 윤곽 바깥과 안쪽으로 칠하는 두께. 화면에서 아이의 2칸 윤곽선(약 5픽셀)과 같다
def cutout(who, art, cx, cy):
    low = art.min(2); lab, k = nd.label(low > 236); ids = np.arange(k + 1); size = nd.sum(low > 236, lab, ids); mean = nd.mean(low, lab, ids)
    edge = np.unique(np.r_[lab[0], lab[-1], lab[:, 0], lab[:, -1]]); outer = set(edge[edge > 0]); gone = set(outer); disc = lab[585, 416] if who == 'Archive' else 0
    for x, y in HOLES[who]:
        for reach in range(10):  # 가까운 영역부터 찾는다. 이미 지운 바깥 배경과 고리의 원반은 건너뛴다
            near = [j for j in np.unique(lab[y - reach:y + reach + 1, x - reach:x + reach + 1]) if j and j not in outer and mean[j] > 247 and size[j] > 30 and j != disc]
            if near: break
        assert near, (who, x, y); gone.update(near)
    if who == 'Render':  # 옷과 머리가 모두 어두우므로 얼굴, 손, 후드 끈을 뺀 흰 영역은 전부 배경이다
        keep = np.zeros(low.shape, bool); keep[cy - 70:cy + 90, cx - 60:cx + 105] = True; keep[320:520, 490:600] = True; keep[540:600, 495:540] = True; keep[280:335, 425:480] = True
        kept = set(np.unique(lab[keep])); gone |= {j for j in ids[1:] if size[j] > 4 and j not in kept}
    bg = np.isin(lab, list(gone))
    for points in ERASE.get(who, ()): bg |= shape(points, bg.shape)
    solid, n = nd.label(~bg, np.ones((3, 3))); area = nd.sum(~bg, solid, range(n + 1))
    return bg | np.isin(solid, np.where(area < (700 if who == 'Archive' else 60))[0])  # 떠 있는 조각
def draw_lines(pic, bg, face):
    L = pic @ (.299, .587, .114)
    flat = nd.grey_opening(L, 9)  # 가는 밝은 줄무늬 옆의 어두운 옷을 선으로 잘못 보지 않게 한다
    line = (L < 118) & (nd.grey_closing(flat, 9) - flat > 38) & ~face
    line = nd.binary_dilation(line, np.array([[0, 0, 0], [0, 1, 1], [0, 1, 1]])) & ~face  # 안쪽 선은 한 칸 굵게
    w = nd.gaussian_filter(line.astype(float), .55)[..., None].clip(0, 1); w = (w * 1.35).clip(0, 1)
    pic = pic * (1 - w) + INK * w
    d = nd.distance_transform_edt(~bg) - nd.distance_transform_edt(bg)  # 그림 안쪽이 양수
    d = nd.gaussian_filter(d, .8)
    disk = np.hypot(*np.mgrid[-5:6, -5:6]) <= 5.2
    thick = nd.binary_dilation(nd.binary_opening(~bg, disk), iterations=2)  # 가는 머리카락과 칩의 핀은 색이 남도록 바깥쪽 위주로 칠한다
    w = (np.where(thick, IN, 1.5) - d + .5).clip(0, 1)[..., None]
    return pic * (1 - w) + INK * w, (d + OUT + .5).clip(0, 1)
for who, (src, (cx, cy), poly, names) in ADMIN.items():
    art = load(f'ConceptArt/Administrators/{src}.png', 'RGB'); bg = cutout(who, art, cx, cy)
    top = max(0, np.where(~bg.all(1))[0][0] - 24); cols = np.where((~bg[top:top + SIDE]).any(0))[0]; x0, x1 = cols[0] - 8, cols[-1] + 9
    area = Image.new('L', (256, 256)); ImageDraw.Draw(area).polygon(poly, fill=1); area = np.array(area) > 0
    face = np.s_[cy - 128:cy + 128, cx - 128:cx + 128]; inner = np.zeros(bg.shape, bool); inner[face] = area
    art = art.astype(float)
    if who == 'Archive':
        bad = shape(SCRATCH, bg.shape); at = nd.distance_transform_edt(bad, return_distances=False, return_indices=True); fill = art[at[0], at[1]]
        fill = np.stack([nd.gaussian_filter(fill[..., c], 3) for c in range(3)], 2); art[bad] = fill[bad]
    if who in SHINE:
        (sx, sy, ex, ey), tint = SHINE[who]; box = np.zeros(bg.shape, bool); box[sy:ey, sx:ex] = True
        hue = art.max(2) - art.min(2); lb, _ = nd.label((art.min(2) > 226) & ~bg)
        hair = np.zeros(bg.shape, bool)
        for x, y in GLOSS[who]: hair |= (lb == lb[y, x]) & (lb[y, x] > 0)
        if not GLOSS[who]: hair = lb > 0
        hair = nd.binary_dilation(hair, iterations=1) & (art.min(2) > 205) & box & ~inner & ~bg
        w = nd.gaussian_filter(hair.astype(float), .8)[..., None]; art = art * (1 - w) + np.array(tint) * w
    for name in ['Default'] + names.split():
        pic = art.astype(float).copy()
        if name != 'Default':
            try: g = np.array(Image.open(E + f'{who}_{name}.png').convert('RGB').resize((256, 256), Image.LANCZOS)).astype(float)
            except FileNotFoundError: continue
            o = pic[face]; best = min((np.abs(np.roll(g, (dy, dx), (0, 1)) - o)[30:226, 30:226].mean(), dy, dx) for dy in range(-4, 5) for dx in range(-4, 5)); g = np.roll(g, best[1:], (0, 1))
            d = np.abs(nd.gaussian_filter(g - o, (1, 1, 0))).max(2); same = area & (d < 10)
            g += np.median((o - g)[same], 0)  # 확대와 축소로 생긴 색 차이를 맞춘다
            d = np.abs(nd.gaussian_filter(g - o, (1, 1, 0))).max(2)
            m = nd.binary_dilation(nd.binary_opening((d > 14) & area), iterations=3) & area
            lb, n = nd.label(m); sz = nd.sum(m, lb, range(n + 1)); m = nd.binary_fill_holes(np.isin(lb, [j for j in range(1, n + 1) if sz[j] > 60]))
            f = nd.gaussian_filter(m.astype(float), 1)[..., None]; pic[face] = o * (1 - f) + g * f
        if who in ('Render', 'Flash'):  # 어두운 머리와 옷 가장자리에 남은 작은 흰 점
            lb, n = nd.label((pic.min(2) > 120) & ~bg & (nd.distance_transform_edt(~bg) < 6), np.ones((3, 3))); sz = nd.sum(lb > 0, lb, range(n + 1))
            pic[nd.binary_dilation(np.isin(lb, np.where((sz > 0) & (sz < 26))[0]) & (lb > 0)) & ~bg & ~inner] = INK
        pic, alpha = draw_lines(pic, bg, inner)
        out = np.dstack([pic, alpha * 255])[top:top + SIDE, x0:x1]
        if who == 'Flash': out = out[:, ::-1]  # 원화는 오른쪽을 본다. 대화 그림은 모두 왼쪽을 보도록 맞춘다
        Image.fromarray(out.clip(0, 255).astype('uint8')).save(C + f'{who}_{name}.png')
