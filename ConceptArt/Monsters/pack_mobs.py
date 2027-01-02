"""Masters의 원본을 160x160 전투 도트로 줄이고 몬스터 데이터에 연결한다. 프로젝트 루트에서 실행: python ConceptArt/Monsters/pack_mobs.py"""
import hashlib, os, re, numpy as np
from PIL import Image
from scipy import ndimage as nd
M = 'ConceptArt/Monsters/Masters/'; E = 'Assets/Scenes/4.Enemy/Enemy/'; O = E + 'Image/Monster/'
SIZE = 160
# 이름: (데이터 에셋, 그림이 차지할 최대 변, 예전 임시 그림의 최대 변 픽셀)
# 예전 그림과 같은 월드 크기가 되도록 PPU를 정한다. 전투 씬이 그림 크기로 배율을 맞추므로 이 값을 바꾸면 공격 이동과 이펙트 크기도 달라진다.
MOBS = {'Troy': ('TestTroy1', 156, 805), 'Worm': ('TestWorm1', 156, 600), 'BombVirus': ('BombVirus', 156, 519), 'ErrorVirus': ('DebuffVirus', 156, 524),
        'MemoryLeak': ('MemoryLeak', 156, 531), 'SsdRootkit': ('SsdRootkit', 156, 524), 'Ransomware': ('Ramsomware', 156, 1024),
        'RamLeak': ('RamLeak', 156, 1024), 'Fragment': ('Fragment', 92, 1024), 'FragmentEnhanced': (None, 156, 1024),
        'BufferOverflow': ('BufferOverflow', 156, 1024), 'CoolerFan': ('CoolerFan', 156, 1024),
        'VramBuffer': ('VramBuffer', 156, 1024), 'HeatThrottle': ('HeatThrottle', 156, 1024)}
def sprite(n, side):
    p = np.array(Image.open(M + n + '.png').convert('RGBA')).astype(float); a = p[..., 3] >= 128
    l, k = nd.label(a, np.ones((3, 3))); size = nd.sum(a, l, range(1, k + 1))
    a &= np.isin(l, 1 + np.where(size >= size.max() * .0008)[0])          # 흩어진 잡티 제거
    y, x = np.where(a); p = p[y.min():y.max() + 1, x.min():x.max() + 1]; a = a[y.min():y.max() + 1, x.min():x.max() + 1]
    h, w = a.shape; s = side / max(h, w); W, H = max(1, round(w * s)), max(1, round(h * s))
    f = lambda c: np.array(Image.fromarray(c.astype('float32'), 'F').resize((W, H), Image.BOX))
    al = f(a * 1.); on = al >= .46
    rgb = np.dstack([f(p[..., i] * a) / np.maximum(al, .01) for i in range(3)]).clip(0, 255).astype(np.uint8)
    rgb[~on] = 0
    q = Image.fromarray(rgb).quantize(40, Image.MAXCOVERAGE, kmeans=4, dither=Image.NONE).convert('RGB')
    im = Image.fromarray(np.dstack([np.where(on[..., None], np.array(q), 0), on * 255]).astype(np.uint8))
    c = Image.new('RGBA', (SIZE, SIZE))
    c.paste(im, (50, SIZE - 2 - H) if n == 'Fragment' else ((SIZE - W) // 2, SIZE - 2 - H))   # 파편은 오른쪽 아래에 두고 프리팹의 _stackOffset만큼 왼쪽 위로 쌓는다
    return c
def main():
    os.makedirs(O, exist_ok=True); base = open(E + 'Image/Boss/Zipp_Left.png.meta', encoding='utf-8').read()
    for n, (asset, side, old) in MOBS.items():
        if not os.path.exists(M + n + '.png'): print('없음', n); continue
        im = sprite(n, side); im.save(O + n + '_Left.png')
        g = hashlib.md5(('FirewallGirl.Monster.' + n).encode()).hexdigest(); m = O + n + '_Left.png.meta'
        t = re.sub(r'(?m)^guid: .*$', 'guid: ' + g, base, count=1)
        t = re.sub(r'spritePixelsToUnits: .*', f'spritePixelsToUnits: {SIZE * 100 / old:.6g}', t)
        t = re.sub(r'spriteID: .*', 'spriteID: ' + hashlib.md5((n + '.sprite').encode()).hexdigest(), t)
        open(m, 'w', encoding='utf-8', newline='\n').write(t)
        ref = '{fileID: 21300000, guid: %s, type: 3}' % g
        if asset: path, pat = E + asset + '.asset', r'virusImage: \{.*?\}'
        else: path, pat = E + 'Fragment.prefab', r'_enhancedSprite: \{.*?\}'
        s = open(path, encoding='utf-8', newline='').read(); s, c = re.subn(pat, lambda k: k[0].split(':')[0] + ': ' + ref, s); assert c == 1, path
        open(path, 'w', encoding='utf-8', newline='').write(s); print(n, im.getbbox())
if __name__ == '__main__': main()
