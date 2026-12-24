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
for who, (src, (cx, cy), poly, names) in ADMIN.items():
    art = load(f'ConceptArt/Administrators/{src}.png', 'RGB'); white = art.min(2) > 244
    lab, k = nd.label(white); ids = range(k + 1); size = nd.sum(white, lab, ids); mean = nd.mean(art.min(2), lab, ids)
    edge = np.unique(np.r_[lab[0], lab[-1], lab[:, 0], lab[:, -1]]); bg = np.isin(lab, edge[edge > 0])
    core = nd.sum(nd.binary_erosion(white, iterations=3), lab, ids)
    holes = [j for j in ids if j and size[j] > (40 if who in ('Render', 'Tempo') else 400) and core[j] > .4 * size[j] and mean[j] > 251]
    if who == 'Archive': holes = [j for j in holes if not (lab[720:840, 95:165] == j).sum() > .5 * size[j]]  # 머리카락의 흰 광택
    if who == 'Render':  # 검은 머리카락 사이의 가는 틈. 얼굴의 흰자위는 건드리지 않는다
        away = np.ones(white.shape, bool); away[cy - 70:cy + 90, cx - 95:cx + 105] = False
        away[320:520, 490:600] = False  # 흰 후드 끈
        holes += [j for j in ids if j and size[j] > 12 and nd.sum(away, lab, j) == size[j]]
    bg |= np.isin(lab, holes)
    alpha = nd.gaussian_filter((~nd.binary_dilation(bg)).astype(float), .7)
    top = max(0, np.where(~bg.all(1))[0][0] - 24); cols = np.where((~bg[top:top + SIDE]).any(0))[0]; x0, x1 = cols[0] - 8, cols[-1] + 9
    area = Image.new('L', (256, 256)); ImageDraw.Draw(area).polygon(poly, fill=1); area = np.array(area) > 0
    face = np.s_[cy - 128:cy + 128, cx - 128:cx + 128]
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
        out = np.dstack([pic, alpha * 255])[top:top + SIDE, x0:x1]
        Image.fromarray(out.clip(0, 255).astype('uint8')).save(C + f'{who}_{name}.png')
