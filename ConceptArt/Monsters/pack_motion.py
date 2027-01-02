"""동작 원본을 전투 도트로 줄이고 대기 6장을 만들어 프리팹의 MobMotion에 연결한다. pack_mobs.py 다음에 프로젝트 루트에서 실행한다."""
import hashlib, os, re, numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
from scipy import ndimage as nd
from pack_mobs import MOBS, SIZE
M = 'ConceptArt/Monsters/Masters/Motion/'; E = 'Assets/Scenes/4.Enemy/Enemy/'; O = 'Assets/Scenes/4.Enemy/Animation/Monster/'; L = E + 'Image/Monster/'
W, H = 272, 216  # 자세 한 칸. 대기 그림(160x160)과 중심이 같다
POSES = 'Windup Dash Strike Guard Charge Release'.split()
FLOAT = {'ErrorVirus', 'RamLeak'}
# 프리팹, 타격 색, 원본에서 줄이는 배율 보정
PREFAB = {'Troy': ('TestTroy', (255, 176, 60), 1), 'Worm': ('TestWorm', (140, 240, 40), 1), 'BombVirus': ('BombVirus', (255, 70, 50), 1), 'ErrorVirus': ('ErrorVirus', (60, 235, 235), 1),
          'MemoryLeak': ('Memoryleak', (255, 45, 130), 1), 'SsdRootkit': ('SsdRootkit', (255, 35, 100), 1), 'Ransomware': ('RamsomWare', (230, 40, 90), 1), 'RamLeak': ('Ramleak', (255, 150, 30), 1),
          'Fragment': ('Fragment', (255, 140, 30), 1), 'FragmentEnhanced': (None, None, 1), 'BufferOverflow': ('BufferOverflow', (255, 130, 25), 1), 'CoolerFan': ('CoolerFan', (190, 70, 255), 1),
          'VramBuffer': ('VramBuffer', (205, 80, 255), 1), 'HeatThrottle': ('HeatThrottle', (255, 150, 60), 1)}
def body(a):
    l, n = nd.label(a, np.ones((3, 3))); s = np.bincount(l.ravel()); s[0] = 0; return l == s.argmax()
def left(n): return Image.open(L + n + '_Left.png').convert('RGBA')
def cells(n):  # 원본의 덩어리를 몸에 가까운 칸으로 나눈다
    p = np.array(Image.open(M + n + '.png').convert('RGBA')); a = p[..., 3] >= 128; h, w = a.shape
    l, k = nd.label(a, np.ones((3, 3))); size = np.bincount(l.ravel(), minlength=k + 1); com = nd.center_of_mass(a, l, range(1, k + 1)); own = np.full(k + 1, -1); main = {}
    where = lambda c: min(1, int(c[0] * 2 / h)) * 3 + min(2, int(c[1] * 3 / w))
    for j in np.argsort(-size[1:]) + 1: main.setdefault(where(com[j - 1]), j)
    assert len(main) == 6, (n, len(main)); dist = np.stack([nd.distance_transform_edt(l != main[c]) for c in range(6)])
    for j in range(1, k + 1):
        if size[j] < 24: continue
        d = dist[:, l == j].min(1); d[where(com[j - 1])] *= 1 if n == 'ErrorVirus' else .5; own[j] = d.argmin()
    for c, j in main.items(): own[j] = c
    return p, own[l], [l == main[c] for c in range(6)]
def poses(n):
    p, own, main = cells(n); ref = np.array(left(n))[..., 3] > 0; rb = body(ref); ry, rx = np.where(rb); h, w = own.shape
    s = np.sqrt(rb.sum() / np.median([main[c].sum() for c in (0, 1, 3, 4)])) * PREFAB[n][2]
    bottoms = [np.where(m)[0].max() + 1 for m in main]; out = []
    for c in range(6):
        y, x = np.where(main[c]); row = np.median(bottoms[c // 3 * 3:c // 3 * 3 + 3]); base = bottoms[c] if abs(bottoms[c] - row) < h * .012 or n == 'Worm' else row
        ax = x.mean() if c not in (2, 5) else x.max() - (x.max() - x.min()) * .5 * min(1, (np.ptp(rx) / s) / np.ptp(x))   # 뻗은 자세는 꼬리 쪽을 기준으로 맞춘다
        tx = W / 2 - SIZE / 2 + rx.mean()
        if n in FLOAT: ay, ty = y.mean(), H / 2 - SIZE / 2 + ry.mean()
        else: ay, ty = base, H / 2 - SIZE / 2 + ry.max() + 1
        K = 4; q = p.astype(float); m = own == c; q[..., 3] = m * 255.; q[..., :3] *= m[..., None]
        mat = (1 / s / K, 0, ax - tx / s, 0, 1 / s / K, ay - ty / s)
        ch = [np.array(Image.fromarray(q[..., i].astype('float32'), 'F').transform((W * K, H * K), Image.AFFINE, mat, Image.NEAREST)).reshape(H, K, W, K).mean((1, 3)) for i in range(4)]
        on = ch[3] >= 117; rgb = np.dstack([np.where(on, ch[i] * 255 / np.maximum(ch[3], 1), 0) for i in range(3)])
        yy, xx = np.where(m); lo = (xx.min() - ax) * s + tx, (yy.min() - ay) * s + ty; hi = (xx.max() - ax) * s + tx, (yy.max() - ay) * s + ty
        if min(lo) < 0 or hi[0] > W or hi[1] > H: print('  잘림', n, POSES[c], [round(float(v)) for v in lo + hi])
        out.append(np.dstack([rgb, on * 255]).clip(0, 255).astype('uint8'))
    sheet = np.hstack(out); al = sheet[..., 3]; pal = left(n).convert('RGB')
    q = np.array(Image.fromarray(sheet[..., :3]).quantize(64, Image.MAXCOVERAGE, kmeans=4, dither=Image.NONE).convert('RGB'))
    print(n, '배율 %.3f' % s); return Image.fromarray(np.dstack([np.where(al[..., None] > 0, q, 0), al]).astype('uint8'))
def idle(n):  # 발은 그대로 두고 몸이 1~2칸 내려앉는 숨쉬기. 떠 있는 적은 아래쪽이 물결친다
    a = np.array(left(n)); on = np.where(a[..., 3].any(1))[0]; top, bot = on[0], on[-1] + 1; hh = bot - top; out = []
    for k, sink in enumerate((0, 0, 1, 2, 2, 1)):
        f = a.copy(); ph = k * np.pi / 3
        if n == 'CoolerFan':  # 날개 7장. 여섯 장 동안 날개 한 칸만큼 돈다
            yy, xx = np.mgrid[0:SIZE, 0:SIZE]; dy, dx = yy - 93, xx - 98.; r = np.hypot(dx, dy); t = np.arctan2(dy, dx) - k * 2 * np.pi / 42; ring = (r > 13.5) & (r < 35)
            f[ring] = a[(93 + r[ring] * np.sin(t[ring])).round().astype(int), (98 + r[ring] * np.cos(t[ring])).round().astype(int)]
        if n in FLOAT:
            g = f.copy()
            for y in range(top, bot):
                q = max(0, (y - top) / hh - .5) * 2; g[y] = np.roll(f[y], round(3 * q * (np.sin(ph - y * .11) - np.sin(-y * .11))), 0)
            f = np.roll(g, -round(1.5 - 1.5 * np.cos(ph)), 0) if top > 3 else g
        else:
            if n == 'Worm':
                g = f.copy()
                for y in range(top, bot): g[y] = np.roll(f[y], round(2.4 * (1 - (y - top) / hh) ** 1.5 * np.sin(ph)), 0)
                f = g
            cuts = [bot - round(hh * .24), bot - round(hh * .46)][:sink] if n != 'Fragment' else [bot - round(hh * .2), bot - round(hh * .24)][:sink]
            for c in cuts: f[top + 1:c + 1] = f[top:c].copy(); f[top] = 0
        out.append(f)
    return Image.fromarray(np.hstack(out))
def meta(name, n, cw, ch, k):
    s = open('Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Attack.png.meta', encoding='utf-8').read(); h = lambda t: hashlib.md5(('FirewallGirl.' + t).encode()).hexdigest()
    i = s.index('    - serializedVersion: 2\n      name: Zipp_Attack_00'); j = s.index('    - serializedVersion: 2\n      name: Zipp_Attack_01'); one = s[i:j]; e = s.index('    outline: []\n', s.index('Zipp_Attack_15')); ids = []; items = ''
    e = s.rindex('    outline: []\n'); t = s.index('    nameFileIdTable:\n'); u = s.index('  mipmapLimitGroupName')
    for x in range(k):
        sid = int(h(f'{name}.{x}')[:15], 16) + 1; ids.append(sid); q = one.replace('Zipp_Attack_00', f'{name}_{x:02}')
        for key, v in (('x', x * cw), ('y', 0), ('width', cw), ('height', ch)): q = re.sub(rf'(?m)^        {key}: \d+$', f'        {key}: {v}', q)
        items += re.sub(r'internalID: .*', f'internalID: {sid}', re.sub(r'spriteID: .*', 'spriteID: ' + h(f'{name}.id.{x}'), q))
    s = s[:i] + items + s[e:t] + '    nameFileIdTable:\n' + ''.join(f'      {name}_{x:02}: {v}\n' for x, v in enumerate(ids)) + s[u:]
    s = re.sub(r'(?m)^guid: .*$', 'guid: ' + h(name), s, count=1); s = re.sub(r'spritePixelsToUnits: .*', f'spritePixelsToUnits: {SIZE * 100 / MOBS[n][2]:.6g}', s)
    open(O + name + '.png.meta', 'w', encoding='utf-8', newline='\n').write(s); return [f'{{fileID: {v}, guid: {h(name)}, type: 3}}' for v in ids]
def draw(n): idle(n).save(O + n + '_Idle.png'); poses(n).save(O + n + '_Motion.png')
SCRIPT = hashlib.md5(b'FirewallGirl.MobMotion').hexdigest()
def link(n, refs):
    pre, c, _ = PREFAB[n]; path = E + pre + '.prefab'; s = open(path, encoding='utf-8', newline='').read(); nl = '\r\n' if '\r\n' in s else '\n'; s = s.replace('\r\n', '\n')
    fid = str(int(hashlib.md5(('MobMotion.' + n).encode()).hexdigest()[:15], 16) + 1); s = re.sub(rf'--- !u!114 &{fid}\n.*?(?=--- !u!|\Z)', '', s, flags=re.S).replace(f'  - component: {{fileID: {fid}}}\n', '')
    go = next(b for b in s.split('--- ') if b.startswith('!u!1 ') and 'm_TagString: Virus' in b); gid = re.match(r'!u!1 &(-?\d+)', go)[1]
    s = s.replace(go, go.replace('  m_Layer:', f'  - component: {{fileID: {fid}}}\n  m_Layer:', 1))
    arr = lambda k, v: f'  {k}:\n' + ''.join(f'  - {r}\n' for r in v) if v else f'  {k}: []\n'
    s = s.rstrip('\n') + f'''
--- !u!114 &{fid}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {gid}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {SCRIPT}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
''' + arr('idle', refs[n][0]) + arr('poses', refs[n][1]) + arr('mergedIdle', refs['FragmentEnhanced'][0] if n == 'Fragment' else []) + arr('mergedPoses', refs['FragmentEnhanced'][1] if n == 'Fragment' else []) \
      + '  accent: {r: %.4g, g: %.4g, b: %.4g, a: 1}\n' % tuple(v / 255 for v in c)
    open(path, 'w', encoding='utf-8', newline='').write(s.replace('\n', nl))
if __name__ == '__main__':
    os.makedirs(O, exist_ok=True); refs = {}
    with ProcessPoolExecutor(6) as ex: list(ex.map(draw, PREFAB))
    for n in PREFAB: refs[n] = meta(n + '_Idle', n, SIZE, SIZE, 6), meta(n + '_Motion', n, W, H, 6)
    for n in PREFAB:
        if PREFAB[n][0]: link(n, refs)
