"""Masters의 배경과 보스 원화를 Resources로 옮긴다. 아이와 관리자의 표정은 pack_faces.py가 만든다. 프로젝트 루트에서 실행한다."""
import glob, os, numpy as np
from PIL import Image
from scipy import ndimage as nd
M = 'ConceptArt/Story/Masters/'; C = 'Assets/Resources/Characters/'; B = 'Assets/Resources/Backgrounds/'
# 보스 원화에서 닫혀 있는 배경(머리카락 사이 등)과 배경처럼 보이는 흰색. 원화 좌표의 점이 속한 흰 영역을 지우거나 칠한다. 종이, 셔츠, 지퍼는 원래 흰색이라 두었다.
HOLES = {
    'Boss_Unrendered': [(750, 138), (385, 174), (787, 167), (722, 189), (400, 197), (413, 220), (416, 237), (346, 276), (422, 276), (395, 306), (781, 319), (234, 538), (375, 512), (323, 527), (185, 548), (313, 640), (178, 683), (315, 686)],
    'Boss_Zipp': [(211, 359), (1094, 629), (154, 1114), (625, 193)], 'Boss_Overclock': [(550, 549)], 'Boss_Null': [], 'Rootkit': [(291, 314), (319, 303)]}
TINT = {
    'Boss_Unrendered': ((206, 184, 246), None),  # 메시 팔, 머리 끝 메시, 신발의 흰 칸. 이마의 빛은 아래 FACE로 뺀다
    'Boss_Zipp': ((255, 236, 160), [(324, 374), (344, 447), (312, 452), (463, 461), (826, 657), (887, 653), (894, 712), (238, 789), (1106, 168), (1106, 187), (1013, 264), (1013, 277), (968, 350), (967, 361), (901, 412), (899, 422), (837, 461), (836, 470), (777, 503), (777, 510), (726, 534)]),
    'Boss_Overclock': ((214, 214, 226), [(484, 249), (495, 263), (513, 261), (524, 263)]), 'Boss_Null': ((226, 208, 222), []),
    'Rootkit': ((92, 82, 98), [(625, 144), (672, 126), (692, 156), (628, 146), (368, 281), (545, 311), (782, 341), (532, 437), (723, 462), (731, 498), (378, 662)])}
FACE = np.s_[140:270, 480:620]
INK = np.array((36, 36, 54.)); OUT, IN = 1.9, 1.4  # 원화 픽셀 기준 윤곽 두께. 화면에서 약 3픽셀이다
for src, key in (('01-HDD-ZIPP', 'Boss_Zipp'), ('02-SSD-Null', 'Boss_Null'), ('03-RAM-Overclock', 'Boss_Overclock'), ('Unrendered/01-Render-v2', 'Boss_Unrendered'), ('05-CPU-Rootkit-Zero', 'Rootkit')):
    a = np.array(Image.open(f'ConceptArt/Bosses/{src}.png').convert('RGB')).astype(float); low = a.min(2); lab, k = nd.label(low > 236)
    edge = np.unique(np.r_[lab[0], lab[-1], lab[:, 0], lab[:, -1]]); size = np.bincount(lab.ravel(), minlength=k + 1); gone = set(edge[edge > 0])
    for x, y in HOLES[key]: assert lab[y, x], (key, x, y); gone.add(lab[y, x])
    bg = np.isin(lab, list(gone)); dark = nd.median_filter(low, 9) < 120
    if key == 'Boss_Unrendered':  # 어두운 머리와 옷으로 둘러싸인 작은 틈. 얼굴과 메시는 뺀다
        for j, box in enumerate(nd.find_objects(lab), 1):
            if j in gone or not 5 < size[j] < 40 or box[1].start > 780 or (box[0].start < 300 and box[1].start > 440): continue
            ring = nd.binary_dilation(np.pad(lab[box] == j, 6), iterations=6); y0, x0 = box[0].start - 6, box[1].start - 6
            if np.median(low[max(0, y0):y0 + ring.shape[0], max(0, x0):x0 + ring.shape[1]]) < 90: bg |= lab == j
    tint, spots = TINT[key]
    if spots is None: ids = [j for j in range(1, k + 1) if j not in gone and size[j] > 12]; keep = np.zeros_like(bg); keep[FACE] = True; m = np.isin(lab, ids) & ~keep & ~bg
    else: m = np.isin(lab, [lab[y, x] for x, y in spots]) & (lab > 0)
    m = nd.binary_dilation(m, iterations=2) & (low > 175) & ~bg
    if spots is None: m &= ~keep
    w = nd.gaussian_filter(m.astype(float), .7)[..., None]; a = a * (1 - w) + np.array(tint) * w
    # 배경과 맞닿은 밝은 번짐을 안쪽 색으로 바꾼 뒤 윤곽선을 두른다
    halo = ~bg & (nd.distance_transform_edt(~bg) < 3.2) & (low > 150) & ((a.max(2) - a.min(2)) < 60); good = ~bg & ~halo
    at = nd.distance_transform_edt(~good, return_distances=False, return_indices=True); a[halo] = a[at[0], at[1]][halo]
    d = nd.gaussian_filter(nd.distance_transform_edt(~bg) - nd.distance_transform_edt(bg), .8)
    thick = nd.binary_dilation(nd.binary_opening(~bg, np.hypot(*np.mgrid[-5:6, -5:6]) <= 5.2), iterations=2)
    w = (np.where(thick, IN, .7) - d + .5).clip(0, 1)[..., None]; a = a * (1 - w) + INK * w
    im = Image.fromarray(np.dstack([a, (d + OUT + .5).clip(0, 1) * 255]).clip(0, 255).astype('uint8')); im = im.crop(im.getbbox())
    s = 800 / max(im.size); im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS).save(C + key + '.png')
for p in glob.glob(M + 'cg_*.png') + glob.glob(M + 'bg_*.png'):
    Image.open(p).convert('RGB').save(B + os.path.basename(p))
for k in ('HDD', 'SSD', 'RAM', 'GPU', 'CPU'):
    Image.open(f'Assets/Scenes/2.StageScene/Images/Backgrounds/{k}_Battle.png').convert('RGB').save(B + f'{k}_Battle.png')

# 프롤로그: 알림창은 PrologueScene의 AlarmBtn(중심 600,10 / 크기 620x140), 창은 아이가 서는 자리에 맞춰 그린다. 좌표는 1920x1080 기준.
from PIL import ImageDraw, ImageFont
font = lambda s: ImageFont.truetype('Assets/Galmuri14.ttf', s)
base = Image.open(M + 'desktop_base.png').convert('RGB').resize((1920, 1080), Image.LANCZOS)
def window(im, x0, y0, x1, y1, title, bar):
    d = ImageDraw.Draw(im); d.rectangle((x0 + 10, y0 + 10, x1 + 10, y1 + 10), fill=(4, 10, 30))
    d.rectangle((x0, y0, x1, y1), fill=(226, 233, 250), outline=(168, 180, 222), width=4)
    d.rectangle((x0 + 5, y0 + 5, x1 - 5, y0 + bar), fill=(22, 40, 120)); d.text((x0 + 18, y0 + bar / 2 + 2), title, font=font(28), fill='white', anchor='lm')
    for i, k in enumerate('x o _'.split()):
        a = x1 - 12 - (bar - 12) * (i + 1); b = y0 + 9; w = bar - 16
        d.rectangle((a, b, a + w, b + w), fill=(214, 220, 240), outline=(90, 100, 150)); q = w // 4; ink = (30, 40, 90)
        if k == 'x': d.line((a + q, b + q, a + w - q, b + w - q), fill=ink, width=3); d.line((a + w - q, b + q, a + q, b + w - q), fill=ink, width=3)
        if k == 'o': d.rectangle((a + q, b + q, a + w - q, b + w - q), outline=ink, width=3)
        if k == '_': d.line((a + q, b + w - q, a + w - q, b + w - q), fill=ink, width=3)
    return d
a = base.copy(); d = window(a, 1250, 460, 1870, 600, '새 알림', 44)
d.ellipse((1276, 520, 1332, 576), fill=(40, 84, 214)); d.text((1304, 549), '!', font=font(42), fill='white', anchor='mm')
d.text((1354, 549), '읽지 않은 메시지 1개', font=font(38), fill=(24, 36, 84), anchor='lm'); a.save(B + 'bg_desktop.png')
b = base.copy(); d = window(b, 290, 30, 1630, 1000, 'FIREWALL_GIRL.exe', 52)
for y in range(84, 995):
    t = (y - 84) / 911; d.line((296, y, 1624, y), fill=(round(222 - 92 * t), round(233 - 78 * t), round(252 - 32 * t)))
for x in range(296, 1624, 83): d.line((x, 84, x, 995), fill=(196, 211, 242))
for y in range(150, 995, 83): d.line((296, y, 1624, y), fill=(196, 211, 242))
b.save(B + 'bg_desktop2.png')
