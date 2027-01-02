"""집행자.ZIP의 페이즈 2(ZippCoat), 페이즈 3(ZippOpen) 원본을 전투 도트, 클립, 애니메이터 상태로 만든다. 프로젝트 루트에서 실행한다: python ConceptArt/BattleSprites/Tools/pack_zipp_forms.py"""
import hashlib, os, re, numpy as np
from PIL import Image
from scipy import ndimage as nd
SRC = 'ConceptArt/BattleSprites/Masters/ZippForms/'; BOSS = 'Assets/Scenes/4.Enemy/Enemy/Image/Boss/'; AN = 'Assets/Scenes/4.Enemy/Animation/Boss/'; FALL = 'Assets/Resources/Fall/'
FORMS = {'ZippCoat': 2, 'ZippOpen': 3}
GRID = {'Rush': (4, 3), 'Cast': (3, 4), 'Misc': (3, 4)}
CAST = (0, .1, .21666667, .4, .55, .68333334)
RUSH = (0, .06666667, .13333334, .21666667, .28333334, .36666667, .43333334, .5, .56666666, .68333334, .8, .9)
# 상태: (원본 시트, 자세 번호, 시간, 길이)
CLIPS = {'ZippCoat': {'Rush': ('Rush', range(12), RUSH, 1), 'Summon': ('Cast', range(6), CAST, .8), 'Compress': ('Cast', range(6, 12), CAST, .8)},
         'ZippOpen': {'Rush': ('Rush', range(12), RUSH, 1), 'Drain': ('Cast', range(6), CAST, .8), 'Reform': ('Cast', range(6, 12), CAST, .8)}}
for c in CLIPS.values(): c['Enter'] = ('Misc', range(6), CAST, .8); c['Hit'] = ('Misc', range(6, 9), (0, .1, .2), .3)
IDLE = {'Rush': (0, 11), 'Cast': (5, 11), 'Misc': (5,)}  # 대기와 같은 자세. 크기와 자리의 기준이다
SHIFT = {}  # (이름_시트, 자세): 전투 도트 기준으로 옮길 칸 (x, y)
CW, CH = 256, 192
gid = lambda t: hashlib.md5(('FirewallGirl.ZippForms.' + t).encode()).hexdigest()
num = lambda t: int(gid(t)[:15], 16) + 1
def largest(a): l, _ = nd.label(a, np.ones((3, 3))); s = np.bincount(l.ravel()); s[0] = 0; return l == s.argmax()
def cells(n, s):
    p = np.array(Image.open(f'{SRC}{n}_{s}.png').convert('RGBA')); a = p[..., 3] >= 128; H, W = a.shape; gc, gr = GRID[s]
    l, k = nd.label(a, np.ones((3, 3))); size = np.bincount(l.ravel(), minlength=k + 1); com = np.array(nd.center_of_mass(a, l, range(1, k + 1))); cell = lambda j: min(gr - 1, int(com[j - 1][0] * gr / H)) * gc + min(gc - 1, int(com[j - 1][1] * gc / W)); main = {}
    for j in np.argsort(-size[1:]) + 1: main.setdefault(cell(j), j)
    assert len(main) == gc * gr, (n, s, len(main))
    dist = np.stack([nd.distance_transform_edt(l != main[c]) for c in range(gc * gr)]); own = np.full(k + 1, -1)
    for j in range(1, k + 1):
        if size[j] >= 24: d = dist[:, l == j].min(1); d[cell(j)] *= .4; own[j] = d.argmin()
    for c, j in main.items():
        own[j] = c; b = nd.find_objects((l == j).astype(int))[0]
        if b[1].stop - b[1].start > W / gc * 1.25 or b[0].stop - b[0].start > H / gr * 1.2: print('  붙음?', n, s, c + 1)
    return p, own[l], l, main, W / gc, H / gr, gc
def pack(n, s, w=CW, h=CH):
    ref = np.array(Image.open(BOSS + n + '_Left.png'))[..., 3] > 0; ry, rx = np.where(ref); p, own, l, main, cw, ch, gc = cells(n, s)
    sc = np.mean([(np.sqrt(len(ry) / (own == i).sum()) + (np.ptp(ry) + 1) / (np.ptp(np.where(own == i)[0]) + 1)) / 2 for i in IDLE[s]])  # 넓이와 키의 중간으로 맞춘다
    def mid(i): y, x = np.where(own == i); return np.array([x.mean() - i % gc * cw, y.mean() - i // gc * ch])
    base = np.mean([mid(i) for i in IDLE[s]], 0); out = {}
    def draw(i, w, h, floor=False):
        o = np.array([i % gc * cw, i // gc * ch]) + (mid(i) if i in IDLE[s] else base); t = np.array([rx.mean() + w / 2 - 80, ry.mean() + h / 2 - 80]) + SHIFT.get((f'{n}_{s}', i), (0, 0)); m = own == i; yy, xx = np.where(m)
        if floor: o[1] = np.where(l == main[i])[0].max() + 1; t[1] = ry.max() + 1 + h / 2 - 80
        L, R, T, B = (xx.min() - o[0]) * sc + t[0], w - (xx.max() - o[0]) * sc - t[0], (yy.min() - o[1]) * sc + t[1], h - (yy.max() - o[1]) * sc - t[1]
        fix = np.array([-min(0, L - 1) + min(0, R - 1), -min(0, T - 1) + min(0, B - 1)])
        if fix.any(): print('  칸에 맞춰 옮김', n, s, i + 1, fix.round(1)); t = t + fix
        K = 4; q = p.astype(float); q[..., 3] = m * 255.; q[..., :3] *= m[..., None]; mat = (1 / sc / K, 0, o[0] - t[0] / sc, 0, 1 / sc / K, o[1] - t[1] / sc)
        c = [np.array(Image.fromarray(q[..., j].astype('float32')).transform((w * K, h * K), Image.AFFINE, mat, Image.NEAREST)).reshape(h, K, w, K).mean((1, 3)) for j in range(4)]
        on = c[3] >= 117; return np.dstack([np.where(on, c[j] * 255 / np.maximum(c[3], 1), 0) for j in range(3)] + [on * 255]).clip(0, 255).astype('uint8')
    print(n, s, '배율 %.3f' % sc); return draw
def flat(a): q = np.array(Image.fromarray(a[..., :3]).quantize(64, Image.MAXCOVERAGE, kmeans=4, dither=Image.NONE).convert('RGB')); return Image.fromarray(np.dstack([np.where(a[..., 3:] > 0, q, 0), a[..., 3]]).astype('uint8'))
def idle(n):  # 몸은 그대로 두고 머리카락, 자락, 폴더만 도트 단위로 일렁이게 한다
    a = np.array(Image.open(BOSS + n + '_Left.png')); on = a[..., 3] > 0; b = largest(on); y0, y1 = np.where(b)[0][[0, -1]]; H = y1 - y0; out = []; loose = on & ~b; l, k = nd.label(loose, np.ones((3, 3)))
    for f in range(16):
        ph = f / 16 * 2 * np.pi; c = np.zeros_like(a)
        for j in range(1, k + 1):
            y, x = np.where(l == j); yy = np.clip(y + int(round(1.4 * np.sin(ph + j * 1.7))), 0, 159); c[yy, x] = a[y, x]
        for y in range(160):
            u = (y - y0) / H; w = max(0, .16 - u) * 14 + max(0, u - .5) * 5.2; row = np.where(b[y])[0]
            if len(row): c[y, np.clip(row + int(round(w * np.sin(ph - y * .085))), 0, 159)] = a[y, row]
        out.append(c)
    return np.vstack([np.hstack(out[i:i + 4]) for i in range(0, 16, 4)])
def meta(path, name, cols, rows, count, w, h):
    s = open(AN + 'Zipp_Rush.png.meta', encoding='utf-8').read().replace('\r\n', '\n'); one = s[s.index('    - serializedVersion: 2\n      name: Zipp_Rush_00'):s.index('    - serializedVersion: 2\n      name: Zipp_Rush_01')]; i = s.index('    - serializedVersion: 2\n      name: Zipp_Rush_00'); e = s.rindex('    outline: []\n'); t = s.index('    nameFileIdTable:\n'); u = s.index('  mipmapLimitGroupName'); items = table = ''
    for x in range(count):
        q = one.replace('Zipp_Rush_00', f'{name}_{x:02}'); sid = num(f'{name}.{x}'); table += f'      {name}_{x:02}: {sid}\n'
        for key, v in (('x', x % cols * w), ('y', (rows - 1 - x // cols) * h), ('width', w), ('height', h)): q = re.sub(rf'(?m)^        {key}: \d+$', f'        {key}: {v}', q)
        items += re.sub(r'internalID: .*', f'internalID: {sid}', re.sub(r'spriteID: .*', 'spriteID: ' + gid(f'{name}.id.{x}'), q))
    s = s[:i] + items + s[e:t] + '    nameFileIdTable:\n' + table + s[u:]; open(path + '.meta', 'w', encoding='utf-8', newline='\n').write(re.sub(r'(?m)^guid: .*$', 'guid: ' + gid(name), s, count=1))
def clip(name, times, length, loop):
    s = open(AN + 'Zipp_Hit.anim', encoding='utf-8').read().replace('\r\n', '\n'); r = lambda x: f'{{fileID: {num(f"{name}.{x}")}, guid: {gid(name)}, type: 3}}'
    i = s.index('    curve:\n') + 11; j = s.index('    attribute: m_Sprite'); s = s[:i] + ''.join(f'    - time: {t:g}\n      value: {r(x)}\n' for x, t in enumerate(times)) + s[j:]
    i = s.index('    pptrCurveMapping:\n') + 22; j = s.index('  m_AnimationClipSettings:'); s = s[:i] + ''.join(f'    - {r(x)}\n' for x in range(len(times))) + s[j:]
    s = s.replace('m_Name: Zipp_Hit', 'm_Name: ' + name).replace('m_StopTime: 0.3', f'm_StopTime: {length:g}')
    if loop: s = s.replace('m_LoopTime: 0', 'm_LoopTime: 1').replace('m_SampleRate: 60', 'm_SampleRate: 10')
    open(f'{AN}{name}.anim', 'w', encoding='utf-8', newline='\n').write(s); m = open(AN + 'Zipp_Hit.anim.meta', encoding='utf-8').read().replace('\r\n', '\n')
    open(f'{AN}{name}.anim.meta', 'w', encoding='utf-8', newline='\n').write(re.sub(r'(?m)^guid: .*$', 'guid: ' + gid(name + '.anim'), m))
def controller():
    s = open(AN + 'Zipp.controller', encoding='utf-8').read().replace('\r\n', '\n'); docs = re.split(r'(?m)^(?=--- )', s); docs = [d for d in docs if 'Phase2' not in d.split('m_Position')[0] and 'Phase3' not in d.split('m_Position')[0]]
    new = {str(num('state.' + k)) for k in names()} | {str(num('back.' + str(p))) for p in (2, 3)}; docs = [d for d in docs if not (d.startswith('--- ') and d.split('&')[1].split('\n')[0] in new)]
    state = {re.search(r'm_Name: (.*)', d)[1]: d for d in docs if d.startswith('--- !u!1102')}; back = next(d for d in docs if d.startswith('--- !u!1101')); child = ''; add = []
    for y, (k, (n, m)) in enumerate(names().items()):
        d = state['Idle' if not m else 'Hit' if m == 'Hit' else 'BossAttack']; d = re.sub(r'&-?\d+', f'&{num("state." + k)}', d, count=1); d = re.sub(r'm_Name: .*', 'm_Name: ' + k, d); d = re.sub(r'm_Motion: .*', f'm_Motion: {{fileID: 7400000, guid: {gid(n + "_" + (m or "Idle") + ".anim")}, type: 2}}', d)
        if m == 'Hit': b = num('back.' + k[5]); d = re.sub(r'- \{fileID: -?\d+\}', f'- {{fileID: {b}}}', d); add.append(re.sub(r'm_DstState: .*', f'm_DstState: {{fileID: {num("state." + k[:6])}}}', re.sub(r'&-?\d+', f'&{b}', back, count=1)))
        add.append(d); child += f'  - serializedVersion: 1\n    m_State: {{fileID: {num("state." + k)}}}\n    m_Position: {{x: {810 if k[5] == "2" else 1050}, y: {50 + y % 6 * 60}, z: 0}}\n'
    for i, d in enumerate(docs):
        if d.startswith('--- !u!1107'): d = re.sub(r'  - serializedVersion: 1\n    m_State: \{fileID: (\d+)\}\n    m_Position: .*\n', lambda m: '' if m[1] in new else m[0], d); docs[i] = d.replace('  m_ChildStateMachines:', child + '  m_ChildStateMachines:')
    open(AN + 'Zipp.controller', 'w', encoding='utf-8', newline='\n').write(''.join(docs + add))
def names(): return {f'Phase{p}{"Attack" if m == "Rush" else m}': (n, m) for n, p in FORMS.items() for m in ['', *CLIPS[n]]}
def main():
    for n in FORMS:
        im = Image.fromarray(idle(n)); im.save(f'{AN}{n}_Idle.png'); meta(f'{AN}{n}_Idle.png', n + '_Idle', 4, 4, 16, 160, 160); clip(n + '_Idle', [i / 10 for i in range(16)], 1.6, True)
        lm = open(BOSS + 'Zipp_Left.png.meta', encoding='utf-8').read(); open(f'{BOSS}{n}_Left.png.meta', 'w', encoding='utf-8', newline='\n').write(re.sub(r'(?m)^guid: .*$', 'guid: ' + gid(n + '_Left'), lm.replace('\r\n', '\n').replace('Zipp_Left', n + '_Left')))
        draw = {s: pack(n, s) for s in GRID}; rows = []
        for m, (s, ids, times, length) in CLIPS[n].items():
            f = [draw[s](i, CW, CH) for i in ids]; cols = 4 if len(f) == 12 else 3; sh = flat(np.vstack([np.hstack(f[i:i + cols]) for i in range(0, len(f), cols)])); sh.save(f'{AN}{n}_{m}.png'); meta(f'{AN}{n}_{m}.png', f'{n}_{m}', cols, len(f) // cols, len(f), CW, CH); clip(f'{n}_{m}', times, length, False)
            a = np.array(sh); rows += [np.hstack([a[i // cols * CH:i // cols * CH + CH, i % cols * CW:i % cols * CW + CW] for i in range(k, min(k + 6, len(f)))]) for k in range(0, len(f), 6)]
            if m == 'Rush': y, x = np.where(a[CH:CH * 2, CW * 3:, 3] > 0); e = x <= x.min() + 6; print('  타격 끝', n, x.min() + 3 - CW // 2, CH // 2 - int(y[e].mean()))
        sh = flat(np.hstack([draw['Misc'](i, 272, 216, i > 9) for i in range(9, 12)])); sh.save(f'{FALL}{n}.png'); meta(f'{FALL}{n}.png', n + '_Fall', 3, 1, 3, 272, 216); a = np.array(sh); rows.append(np.hstack([a[24:, 272 * i + 8:272 * i + 264] for i in range(3)]))
        S = Image.new('RGB', (CW * 6, CH * len(rows)), (122, 130, 160))
        for i, r in enumerate(rows): r = Image.fromarray(r); S.paste(r, (0, i * CH), r)
        S.save(f'ConceptArt/BattleSprites/Preview/{n}.png')
    controller()
if __name__ == '__main__': main()
