"""루트킷 시전 9포즈와 주문 효과 16장을 전투 시트로 줄인다. 프로젝트 루트에서 실행한다."""
import re, uuid, os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
M = 'ConceptArt/BattleSprites/Masters/Attack/'; B = 'Assets/Scenes/4.Enemy/Animation/Boss/'

def split(path, n):
    a = np.array(Image.open(path).convert('RGBA')); on = a[..., 3] >= 150; h, w = on.shape
    lab, k = nd.label(on, np.ones((3, 3))); idx = np.arange(1, k + 1)
    size = nd.sum(on, lab, idx); com = nd.center_of_mass(on, lab, idx)
    own = np.full(k + 1, -1)
    for i in range(k):
        if size[i] >= 12: own[i + 1] = min(n-1, int(com[i][0] * n / h)) * n + min(n-1, int(com[i][1] * n / w))
    return a, own[lab], h / n, w / n

def cell(a, mask, ax, ay, s, w, h, tx, ty):
    """원본 (ax, ay)를 셀의 (tx, ty)에 맞추고 면적 평균으로 줄인다."""
    K = 4; p = a.astype('float32').copy(); p[..., 3] = np.where(mask, 255, 0); p[..., :3] *= p[..., 3:] / 255
    t = (1/s/K, 0, ax - tx/s, 0, 1/s/K, ay - ty/s)
    c = [np.array(Image.fromarray(p[..., i]).transform((w*K, h*K), Image.AFFINE, t, Image.NEAREST)).reshape(h, K, w, K).mean((1, 3)) for i in range(4)]
    on = c[3] >= 112
    return np.dstack([np.where(on, c[i] * 255 / np.maximum(c[3], 1), 0) for i in range(3)] + [np.where(on, 255, 0)]).clip(0, 255).astype('uint8')

def save(cells, n, path):
    im = Image.fromarray(np.vstack([np.hstack(cells[r*n:r*n+n]) for r in range(n)]), 'RGBA'); al = np.array(im)[..., 3:]
    q = np.array(im.convert('RGB').quantize(160, Image.MAXCOVERAGE, kmeans=4, dither=Image.NONE).convert('RGB'))
    Image.fromarray(np.dstack([np.where(al > 0, q, 0), al]).astype('uint8')).save(path)

# 가슴 칩의 가로 위치와 발바닥을 맞춰 자세가 바뀌어도 제자리에 서 있게 한다.
a, own, ch, cw = split(M + 'RootkitZero_Cast.png', 3)
chip = [204, 602, 1019, 209, 613, 1029, 215, 611, 1024]; foot = [363, 363, 363, 778, 778, 778, 1203, 1203, 1203]
idle = np.array(Image.open(B + 'RootkitZero_Idle.png').convert('RGBA'))[:160, :160].astype(int)
cy = (idle[..., 3] > 0) & (idle[..., 1] > idle[..., 0] + 50) & (idle[..., 2] > idle[..., 0] + 40)
tx = 128 - 80 + np.where(cy)[1].mean(); print('idle chip x', tx - 48)
out = [cell(a, own == i, chip[i], foot[i], .396, 256, 192, tx, 165) for i in range(9)]
for i, c in enumerate(out):
    y, x = np.where(c[..., 3]); print(i, x.min(), y.min(), x.max() + 1, y.max() + 1)
save(out, 3, B + 'RootkitZero_Skills.png')

a, own, ch, cw = split(M + 'RootkitZero_Spells.png', 4)
save([cell(a, own == i, (i % 4 + .5) * cw, (i // 4 + .5) * ch, .5, 160, 160, 80, 80) for i in range(16)], 4, B + 'RootkitZero_Spells.png')
meta = B + 'RootkitZero_Spells.png.meta'
if not os.path.exists(meta):
    s = open(B + 'RootkitZero_Skills.png.meta', encoding='utf-8').read()
    head, rest = s.split('    sprites:\n', 1); blocks = re.split(r'(?=    - serializedVersion: 2\n      name: )', rest)
    first = blocks[1]; tail = blocks[-1][len(first):] if len(blocks[-1]) > len(first) else ''
    ids = [410000000000000001 + i * 1000003 for i in range(16)]; body = ''
    for i in range(16):
        t = re.sub(r'name: \S+', f'name: RootkitZero_Spells_{i:02}', first, 1)
        t = re.sub(r'x: \d+\n        y: \d+\n        width: \d+\n        height: \d+', f'x: {i%4*160}\n        y: {(3-i//4)*160}\n        width: 160\n        height: 160', t)
        t = re.sub(r'spriteID: \S+', 'spriteID: ' + uuid.uuid4().hex, t); body += re.sub(r'internalID: \d+', f'internalID: {ids[i]}', t, 1)
    tail = re.sub(r'    nameFileIdTable:\n(      .*\n)*', '    nameFileIdTable:\n' + ''.join(f'      RootkitZero_Spells_{i:02}: {ids[i]}\n' for i in range(16)), tail)
    head = re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, head, 1)
    open(meta, 'w', encoding='utf-8', newline='\n').write(head + '    sprites:\n' + body + tail)
