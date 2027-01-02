"""gen_fall.py의 원본을 전투 도트로 줄여 Resources/Fall에 넣는다. 프로젝트 루트에서 실행한다: python ConceptArt/Monsters/pack_fall.py [이름...]"""
import hashlib, os, re, sys, numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
from scipy import ndimage as nd
from pack_mobs import MOBS, SIZE
from gen_fall import M as NAMES, MOB, BOSS
SRC = 'ConceptArt/Monsters/Masters/Fall/'; O = 'Assets/Resources/Fall/'; W, H = 272, 216  # 자세 한 칸. 대기 그림(160x160)과 중심이 같다
FLOAT = {'ErrorVirus', 'RamLeak', 'Zipp', 'Null', 'Overclock', 'RootkitZero'}  # 떠 있다가 바닥으로 떨어진다
SCALE = {}  # 원본에서 줄이는 배율 보정
def left(n): return Image.open((MOB if n in MOBS else BOSS) + n + '_Left.png').convert('RGBA')
def body(a): l, _ = nd.label(a, np.ones((3, 3))); s = np.bincount(l.ravel()); s[0] = 0; return l == s.argmax()
def pack(n):
    p = np.array(Image.open(SRC + n + '.png').convert('RGBA')); a = p[..., 3] >= 128; h, w = a.shape
    l, k = nd.label(a, np.ones((3, 3))); size = np.bincount(l.ravel(), minlength=k + 1); com = nd.center_of_mass(a, l, range(1, k + 1)); main = {}
    col = lambda j: min(2, int(com[j - 1][1] * 3 / w))
    for j in np.argsort(-size[1:]) + 1: main.setdefault(col(j), j)
    assert len(main) == 3, (n, len(main)); dist = np.stack([nd.distance_transform_edt(l != main[c]) for c in range(3)]); own = np.full(k + 1, -1)
    for j in range(1, k + 1):
        if size[j] >= 24: d = dist[:, l == j].min(1); d[col(j)] *= .4; own[j] = d.argmin()
    for c, j in main.items(): own[j] = c
    own = own[l]; ref = np.array(left(n))[..., 3] > 0; ry, rx = np.where(body(ref)); s = np.sqrt(len(ry) / (l == main[0]).sum()) * SCALE.get(n, 1); out = []
    tx, foot, mid = W / 2 - SIZE / 2 + rx.mean(), H / 2 - SIZE / 2 + ry.max() + 1, H / 2 - SIZE / 2 + ry.mean()
    for c in range(3):
        m = own == c; y, x = np.where(l == main[c]); ax, ay, ty = x.mean(), y.max() + 1, foot
        if n in FLOAT and c == 0: ay, ty = y.mean(), mid
        K = 4; q = p.astype(float); q[..., 3] = m * 255.; q[..., :3] *= m[..., None]; mat = (1 / s / K, 0, ax - tx / s, 0, 1 / s / K, ay - ty / s)
        ch = [np.array(Image.fromarray(q[..., i].astype('float32')).transform((W * K, H * K), Image.AFFINE, mat, Image.NEAREST)).reshape(H, K, W, K).mean((1, 3)) for i in range(4)]
        on = ch[3] >= 117; rgb = np.dstack([np.where(on, ch[i] * 255 / np.maximum(ch[3], 1), 0) for i in range(3)])
        yy, xx = np.where(m); box = [(xx.min() - ax) * s + tx, (yy.min() - ay) * s + ty, W - (xx.max() - ax) * s - tx, H - (yy.max() - ay) * s - ty]
        if min(box) < 0: print('  잘림', n, c + 1, [round(float(v)) for v in box])
        out.append(np.dstack([rgb, on * 255]).clip(0, 255).astype('uint8'))
    sheet = np.hstack(out); al = sheet[..., 3]; q = np.array(Image.fromarray(sheet[..., :3]).quantize(64, Image.MAXCOVERAGE, kmeans=4, dither=Image.NONE).convert('RGB'))
    Image.fromarray(np.dstack([np.where(al[..., None] > 0, q, 0), al]).astype('uint8')).save(O + n + '.png'); meta(n); print(n, '배율 %.3f' % s)
def meta(n):
    s = open('Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Attack.png.meta', encoding='utf-8').read(); g = lambda t: hashlib.md5(('FirewallGirl.Fall.' + t).encode()).hexdigest(); name = n + '_Fall'
    i = s.index('    - serializedVersion: 2\n      name: Zipp_Attack_00'); j = s.index('    - serializedVersion: 2\n      name: Zipp_Attack_01'); one = s[i:j]; e = s.rindex('    outline: []\n'); t = s.index('    nameFileIdTable:\n'); u = s.index('  mipmapLimitGroupName'); items = table = ''
    for x in range(3):
        sid = int(g(f'{n}.{x}')[:15], 16) + 1; q = one.replace('Zipp_Attack_00', f'{name}_{x:02}'); table += f'      {name}_{x:02}: {sid}\n'
        for key, v in (('x', x * W), ('y', 0), ('width', W), ('height', H)): q = re.sub(rf'(?m)^        {key}: \d+$', f'        {key}: {v}', q)
        items += re.sub(r'internalID: .*', f'internalID: {sid}', re.sub(r'spriteID: .*', 'spriteID: ' + g(f'{n}.id.{x}'), q))
    s = s[:i] + items + s[e:t] + '    nameFileIdTable:\n' + table + s[u:]; s = re.sub(r'(?m)^guid: .*$', 'guid: ' + g(n), s, count=1)
    open(O + n + '.png.meta', 'w', encoding='utf-8', newline='\n').write(re.sub(r'spritePixelsToUnits: .*', f'spritePixelsToUnits: {SIZE * 100 / MOBS[n][2] if n in MOBS else 100:.6g}', s))
def preview():  # 대기와 세 자세를 나란히 모은다
    done = [n for n in NAMES if os.path.exists(O + n + '.png')]; S = Image.new('RGB', (W * 4 * 3, H * -(-len(done) // 3)), (122, 130, 160))
    for i, n in enumerate(done):
        x, y = i % 3 * W * 4, i // 3 * H; S.paste(left(n), (x + (W - SIZE) // 2, y + (H - SIZE) // 2), left(n)); f = Image.open(O + n + '.png'); S.paste(f, (x + W, y), f)
    S.save('ConceptArt/Monsters/Fall.png')
if __name__ == '__main__':
    os.makedirs(O, exist_ok=True)
    with ProcessPoolExecutor(6) as ex: list(ex.map(pack, sys.argv[1:] or [n for n in NAMES if os.path.exists(SRC + n + '.png')]))
    preview()
