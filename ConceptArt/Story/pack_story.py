"""Masters의 배경과 보스 원화를 Resources로 옮긴다. 아이와 관리자의 표정은 pack_faces.py가 만든다. 프로젝트 루트에서 실행한다."""
import glob, os, numpy as np
from PIL import Image
from scipy import ndimage as nd
M = 'ConceptArt/Story/Masters/'; C = 'Assets/Resources/Characters/'; B = 'Assets/Resources/Backgrounds/'
for src, key in (('01-HDD-ZIPP', 'Boss_Zipp'), ('02-SSD-Null', 'Boss_Null'), ('03-RAM-Overclock', 'Boss_Overclock'), ('Unrendered/01-Render-v2', 'Boss_Unrendered'), ('05-CPU-Rootkit-Zero', 'Rootkit')):
    a = np.array(Image.open(f'ConceptArt/Bosses/{src}.png').convert('RGBA')); white = (a[..., :3].min(2) > 236) | (a[..., 3] < 128)
    lab, k = nd.label(white); edge = np.unique(np.r_[lab[0], lab[-1], lab[:, 0], lab[:, -1]]); size = nd.sum(white, lab, range(k + 1))
    bg = np.isin(lab, edge[edge > 0]); mask = nd.gaussian_filter((~nd.binary_dilation(bg, iterations=1)).astype(float), .8)
    a[..., 3] = (mask * 255).astype('uint8'); im = Image.fromarray(a); im = im.crop(im.getbbox())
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
