"""Masters의 표정 시트와 원화를 Resources의 초상과 배경으로 바꾼다. 프로젝트 루트에서 실행한다."""
import glob, os, numpy as np
from PIL import Image
from scipy import ndimage as nd
M = 'ConceptArt/Story/Masters/'; C = 'Assets/Resources/Characters/'; B = 'Assets/Resources/Backgrounds/'
NAMES = {'Archive': 'Default Smile Weak Worry', 'Flash': 'Default Talk Soft Worry', 'Tempo': 'Default Stern Soft Hurt',
         'Render': 'Default Shy Smile Unmask', 'Core': 'Default Laugh Serious Weak', 'AI': 'Angry Shock Sad Determined', 'AI2': 'Calm Joy Muse Soft'}
anchor = {}
for who, names in NAMES.items():
    if who == 'AI2': anchor[who] = anchor['AI']
    a = np.array(Image.open(M + f'port_{who}.png').convert('RGBA')).astype(float); h = a.shape[0] // 2
    a[..., 3] = np.clip((a[..., 3] - 120) / 90, 0, 1) * 255
    for i, n in enumerate(names.split()):
        c = a[i // 2 * h:i // 2 * h + h, i % 2 * h:i % 2 * h + h].copy()
        lab, k = nd.label(c[..., 3] > 0); size = nd.sum(c[..., 3] > 0, lab, range(1, k + 1))
        c[~np.isin(lab, 1 + np.where(size > 60)[0])] = 0
        rows = np.where((c[..., 3] > 0).sum(1) > 25)[0]; bottom = rows.max() + 1  # 허리에서 잘린 선을 바닥에 맞춘다
        out = np.zeros((h, h, 4)); out[h - bottom:] = c[:bottom]
        # 표정이 바뀔 때 인물이 옆으로 튀지 않도록 첫 그림의 머리 위치에 맞춘다
        top = np.where(out[..., 3].any(1))[0][0]; head = out[top + 60:top + 215, :, 3] > 0
        lab, _ = nd.label(head); big = np.argmax(np.bincount(lab.ravel())[1:]) + 1; x = np.where(lab == big)[1].mean()
        if who not in anchor: anchor[who] = x + (h / 2 - (np.where(out[..., 3].any(0))[0][[0, -1]].sum() / 2) if who != 'AI2' else 0)
        out = np.array(Image.fromarray(out.astype('uint8')).transform((h, h), Image.AFFINE, (1, 0, round(x - anchor[who]), 0, 1, 0)))
        Image.fromarray(out.astype('uint8')).save(C + f'{who[:2] if who.startswith("AI") else who}_{n}.png')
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
