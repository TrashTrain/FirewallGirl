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
def brow_lines(out, spec):  # 원화처럼 두 줄 사이가 흰 눈썹. 아래 줄은 한 칸 밀려 있다
    bx, by, n, slope = spec; ys = [round(by + slope * i) for i in range(n)]
    for i, y in enumerate(ys): out[y + 1:y + 3, bx + i] = SCLERA
    for i, y in enumerate(ys):
        if i < n - 1: out[y, bx + i] = NAVY
        if i: out[y + 3, bx + i] = NAVY
# 이름: 왼눈, 오른눈, 왼눈썹, 오른눈썹을 고개 기울기에 맞춰 내리는 칸 수
SHIFT = {'Shock': (0, 0, 0, 1), 'Calm': (0, -5, 0, -4),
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
        if brow and name == 'Shock': continue  # 큰 눈과 겹치므로 아래에서 새로 그린다
        ny = y + shift[side + 2 * brow]; ok = region[ny, x]
        out[ny[ok], x[ok]] = PAL[idx[y[ok], x[ok]]]
        if len(y) > 25 and side:  # 원화처럼 오른쪽 눈꼬리가 얼굴 윤곽에 닿게 한다
            lash = [(yy, x[(ny == yy) & (idx[y, x] == 0)].max()) for yy in range(ny.min(), ny.min() + 7) if ((ny == yy) & (idx[y, x] == 0)).any()]
            yy, xx = max(lash, key=lambda v: v[1]); edge = xx + 1
            while edge < N and blank[yy, edge, 0] > 100: edge += 1
            if edge - xx < 8: out[yy, xx:edge + 1] = NAVY; out[yy + 1, max(xx, edge - 2):edge + 2] = NAVY
    if name == 'Shock': brow_lines(out, (271 - X, 151 - Y, 6, -.35)); brow_lines(out, (289 - X, 150 - Y, 6, -.25))
    r = full.copy(); r[Y:Y + N, X:X + N, :3] = out
    r[Y + 75:Y + 82, X + 38:X + 44] = full[Y + 75:Y + 82, X + 38:X + 44]  # 코
    Image.fromarray(r.astype('uint8')).save(C + f'AI_{name}.png')

# 슬픔, 결심, 분노는 기본 얼굴의 눈을 그대로 두고 윗눈꺼풀의 기울기와 눈썹만 바꾼다. 좌표는 AI_Default.png 기준이다.
# 눈꺼풀: 왼눈과 오른눈의 (x, y) 점. 눈썹: 왼쪽과 오른쪽의 (시작 x, 시작 y, 칸 수, 기울기). 마지막은 눈동자를 내리는 칸 수
LIDS = {
    'Sad': ([(268, 174), (272, 171), (277, 168), (282, 167)], [(294, 158.5), (298, 158), (304, 159.5), (309, 162), (314, 166)], (270, 160, 7, -.75), (289, 148, 7, .4), 1),
    'Determined': ([(268, 165), (272, 165.5), (277, 167.5), (282, 170)], [(294, 161.5), (298, 159.5), (304, 157.5), (309, 157.5), (314, 162)], (271, 157, 7, .5), (289, 154, 7, -.75), 0),
    'Angry': ([(268, 165), (272, 166.5), (277, 169.5), (282, 173)], [(294, 163.5), (298, 161), (304, 158.5), (309, 158), (314, 162)], (271, 158, 7, .75), (289, 156, 7, -.95), 0)}
EYES = (268, 283, 164, 183), (294, 315, 153, 175)
bare = full[..., :3].copy(); bare[Y:Y + N, X:X + N] = blank
near = lambda p, c: np.abs(p - c).sum(-1) < 40
for name, (left, right, browl, browr, drop) in LIDS.items():
    out = bare.copy()
    for side, ((x0, x1, y0, y1), pts) in enumerate(zip(EYES, (left, right))):
        src = full[y0:y1, x0:x1, :3]; ball = np.zeros(src.shape[:2], bool)
        for c in ((239, 240, 236), AMBER, BLUE): ball |= near(src, np.array(c))
        ink = near(src, np.array(NAVY)); yy, xx = np.mgrid[y0:y1, x0:x1]
        ball &= ~((xx > 311) | ((xx < 271) & (side == 0) & (yy > 176)))
        pupil = ink & nd.binary_dilation(near(src, np.array(AMBER)), iterations=2) & (yy > (168 if side == 0 else 160)) & ((xx > 276) & (xx < 281) & (yy < 175) if side == 0 else (xx > 303) & (xx < 307) & (yy < 167))
        ball |= pupil; white = np.array((239, 240, 236)); pic = src.copy()
        if drop:  # 눈동자만 내리고 흰자와 아래 속눈썹은 제자리에 둔다
            iris = ball & ~near(src, white); pic[iris] = white; ys, xs = np.where(iris); ok = ys + drop < len(src); ys, xs = ys[ok], xs[ok]; ok = ball[ys + drop, xs]; pic[ys[ok] + drop, xs[ok]] = src[ys[ok], xs[ok]]
        lid = np.interp(np.arange(x0, x1), *zip(*pts)); keep = yy > lid
        lower = ink & ~ball & (yy > lid + 1)
        if side: lower &= (yy > 168) | (xx < 297) | (xx > 313)
        out[y0:y1, x0:x1][ball & keep] = pic[ball & keep]; out[y0:y1, x0:x1][lower] = NAVY
        cols = np.where((ball & keep).any(0))[0]; a, b = cols[0] + x0 - (2 if side == 0 else 1), cols[-1] + x0 + (2 if side == 0 else 4)
        for x in range(a, min(b, x1)):  # 눈꼬리 쪽이 두꺼운 윗속눈썹
            t = (x - a) / max(1, b - a); thick = round(1 + 1.9 * ((1 - t) if side == 0 else t) ** .6) if .06 < t < .97 else 1
            top = round(np.interp(x, *zip(*pts))); out[top - thick + 2:top + 2, x] = NAVY
    for bx, by, n, slope in (browl, browr):
        brow_lines(out, (bx, by, n, slope))
    out[Y + 75:Y + 82, X + 38:X + 44] = full[Y + 75:Y + 82, X + 38:X + 44, :3]
    Image.fromarray(np.dstack([out, full[..., 3]]).astype('uint8')).save(C + f'AI_{name}.png')

# ── 관리자: 아이의 그림체로 새로 그린 그림을 쓰고, 확대해 고친 얼굴에서 눈, 눈썹, 입이 달라진 부분만 얹는다. ──
from gen_admin_faces import SRC, S, CENTER, E as FACES
from PIL import ImageDraw
TOP, HEIGHT = 24, 1011  # 위 여백, 화면에 서는 높이(1080p에서 1:1)
INK = np.array((36, 36, 54.)); OUT = .7  # 그림에 이미 있는 윤곽선 바깥으로 덧대는 두께. 가장자리의 흐린 픽셀도 함께 정리한다
AREA = {  # 표정이 바뀔 수 있는 얼굴 안쪽(340칸 기준). 여기서 원화와 달라진 부분만 바꾼다
    'Archive': [(108, 136), (135, 110), (162, 62), (200, 60), (262, 100), (262, 130), (240, 170), (200, 222), (170, 222), (130, 184)],
    'Flash': [(74, 112), (112, 118), (130, 112), (142, 66), (200, 62), (232, 102), (236, 140), (214, 190), (160, 250), (120, 220), (86, 165)],
    'Tempo': [(108, 100), (122, 80), (180, 76), (214, 104), (222, 150), (190, 220), (158, 246), (120, 212), (134, 184), (128, 150)],
    'Render': [(22, 132), (76, 80), (150, 40), (230, 48), (308, 54), (300, 90), (262, 180), (200, 240), (150, 214), (100, 204), (70, 160)],
    'Core': [(100, 110), (150, 76), (205, 72), (240, 120), (242, 165), (200, 220), (170, 236), (130, 190), (106, 146)]}
HOLE = {'Flash_Soft': (236, 0), 'Render_Shy': (0, 0), 'Render_Unmask': (150, 0), 'Render_Smile': (170, 3)}  # 투명하게 뚫린 곳으로 볼 불투명도와 넓힐 칸
def drawing(who):
    a = np.array(Image.open(SRC + who + '.png').convert('RGBA')).astype(float); on = a[..., 3] > 110
    lab, n = nd.label(on, np.ones((3, 3))); size = np.bincount(lab.ravel()); on &= size[lab] > 60  # 떠 있는 점
    return a[..., :3], on
def fit(g, k, dy, dx):  # 확대해 그린 얼굴을 원화 칸에 맞춘다
    c = S / 2; m = (1 / k, 0, c - (c + dx) / k, 0, 1 / k, c - (c + dy) / k); return np.array(g.transform((S, S), Image.AFFINE, m, Image.BICUBIC)).astype(float)
def finish(rgb, on):
    d = nd.gaussian_filter(nd.distance_transform_edt(on) - nd.distance_transform_edt(~on), .7); w = (.5 - d).clip(0, 1)[..., None]
    out = np.dstack([rgb * (1 - w) + INK * w, (d + OUT + .5).clip(0, 1) * 255]); y = np.where(on.any(1))[0][0]; x = np.where(on.any(0))[0]
    im = Image.fromarray(out.clip(0, 255).astype('uint8')).crop((x[0] - 6, y - TOP, x[-1] + 7, len(on))); s = HEIGHT / im.height
    p = np.array(im).astype('float32'); p[..., :3] *= p[..., 3:] / 255; size = round(im.width * s), HEIGHT
    p = np.dstack([np.array(Image.fromarray(p[..., k], 'F').resize(size, Image.LANCZOS)) for k in range(4)]); p[..., :3] *= 255 / np.maximum(p[..., 3:], 1)
    return Image.fromarray(p.clip(0, 255).astype('uint8'))
for who, (cx, cy) in CENTER.items():
    art, on = drawing(who); face = np.s_[cy - S // 2:cy + S // 2, cx - S // 2:cx + S // 2]
    m = Image.new('L', (S, S)); ImageDraw.Draw(m).polygon(AREA[who], fill=1); area = np.array(m) > 0
    finish(art, on).save(C + who + '_Default.png'); o = art[face]; seen = on[face]
    for name in [k for k in FACES if k.startswith(who)]:
        g = Image.open(SRC + 'Faces/' + name + '.png').convert('RGBA').resize((S, S), Image.LANCZOS)
        def miss(k, dy, dx): t = fit(g, k, dy, dx); ok = seen & (t[..., 3] > 235) & ~area; return np.abs(t[..., :3] - o).mean(2)[ok].mean(), k, dy, dx
        best = min(miss(k, dy, dx) for k in (.99, 1, 1.01) for dy in (-2, 0, 2) for dx in (-2, 0, 2))
        t = fit(g, *best[1:]); g = t[..., :3]; cut, grow = HOLE.get(name, (238, 5)); ok = t[..., 3] >= cut
        if grow: ok = ~nd.binary_dilation(nd.binary_opening(~ok, iterations=2), iterations=grow)
        # 생성 과정에서 투명하게 뚫린 곳: 머리카락과 눈 둘레는 원화를, 맨살은 살색을 쓴다
        skin = np.median(o[area & (o[..., 0] > 235) & (o[..., 2] > 170) & (o[..., 2] < 228)], 0); near = nd.binary_dilation(ok & (np.abs(g - skin).max(2) < 30), iterations=60)
        g = np.where(ok[..., None], g, np.where((near & (who in ('Flash', 'Core')))[..., None], skin, o))
        g += np.median((o - g)[area & ok & seen & (np.abs(g - o).max(2) < 14)], 0); diff = np.abs(nd.gaussian_filter(np.where(seen[..., None], g - o, 0), (.8, .8, 0))).max(2)
        m = nd.binary_dilation(nd.binary_opening((diff > 20) & area), iterations=4) & area; lb, n = nd.label(m); z = np.bincount(lb.ravel()); m = nd.binary_fill_holes(m & (z[lb] > 70)) & seen
        f = nd.gaussian_filter(m.astype(float), .8)[..., None]; pic = art.copy(); pic[face] = o * (1 - f) + g * f
        finish(pic, on).save(C + name + '.png'); print(name, [round(float(v), 3) for v in best], int(m.sum()))
