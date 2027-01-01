"""스미어 그림을 게임에 연결하고, 보스 공격 클립을 준비, 돌진, 도착해서 치켜듦, 스미어, 타격 순서로 맞춘다. 프로젝트 루트에서 실행하며 다시 실행해도 GUID는 같다.
pack_motion.py나 pack_zipp_forms.py가 연결을 지우므로, 그 둘을 실행했다면 마지막에 다시 실행한다."""
import hashlib, os, re
from smear import SMEAR, B, M
O = 'Assets/Scenes/4.Enemy/Animation/Smear/'; E = 'Assets/Scenes/4.Enemy/Enemy/'
CLIP = {n: n + '_Rush' for n in SMEAR if os.path.exists(f'{B}{n}_Rush.anim')} | {'Overclock': 'Overclock_Flare'}
MOB = {'Troy': 'TestTroy', 'Worm': 'TestWorm', 'ErrorVirus': 'ErrorVirus', 'MemoryLeak': 'Memoryleak', 'SsdRootkit': 'SsdRootkit', 'Ransomware': 'RamsomWare', 'RamLeak': 'Ramleak',
       'Fragment': 'Fragment', 'FragmentEnhanced': 'Fragment', 'BufferOverflow': 'BufferOverflow', 'CoolerFan': 'CoolerFan', 'VramBuffer': 'VramBuffer', 'HeatThrottle': 'HeatThrottle'}
h = lambda t: hashlib.md5(('FirewallGirl.' + t).encode()).hexdigest()
def read(p): return open(p, encoding='utf-8', newline='').read()
def write(p, s): open(p, 'w', encoding='utf-8', newline='').write(s)
def meta(n):
    """보스 시트의 가져오기 설정을 빌려 한 장짜리 스프라이트로 만든다."""
    s = read(B + 'Zipp_Attack.png.meta').replace('\r\n', '\n'); name = n + '_Smear'
    ppu = re.search(r'spritePixelsToUnits: (.*)', read(M + n + '_Motion.png.meta'))[1].strip() if n in MOB else '100'
    a, b = s.index('    sprites:\n'), s.index('    outline: []\n', s.rindex('      weights: []'))
    s = s[:a] + '    sprites: []\n' + s[b:]; t, u = s.index('    nameFileIdTable:\n'), s.index('  mipmapLimitGroupName')
    s = s[:t] + '    nameFileIdTable: {}\n' + s[u:]
    for k, v in {'^guid': h(name), '  spriteMode': '1', '  spritePixelsToUnits': ppu, '    spriteID': h(name + '.id')}.items():
        s, c = re.subn(rf'(?m)^{k.lstrip("^")}: ?.*$', f'{k.lstrip("^")}: {v}', s); assert c == 1, (k, c)
    write(f'{O}{name}.png.meta', s); return f'{{fileID: 21300000, guid: {h(name)}, type: 3}}'
# 출발 전 준비 네 장과, 도착해서 치켜드는 한 장
POSES = {'Zipp': (0, 1, 3, 4, 2), 'ZippCoat': (0, 1, 3, 4, 2), 'ZippOpen': (0, 1, 3, 4, 2), 'Null': (0, 1, 3, 4, 2), 'Overclock': (0, 1, 3, 4, 2),
         'UnrenderedRender': (0, 1, 3, 4, 2), 'UnrenderedRhino': (0, 1, 2, 4, 3), 'UnrenderedTiger': (0, 1, 3, 4, 6), 'UnrenderedGorilla': (0, 1, 2, 4, 3)}
TIMES = ('0', '0.083333336', '0.18333334', '0.28333333', '0.36666667', '0.4', '0.43333334', '0.5')
def clip(n, ref):
    name = CLIP[n]; m = read(f'{B}{name}.png.meta'); g = re.search(r'(?m)^guid: (\w+)', m)[1]; *ready, lift = POSES[n]
    cell = lambda i: f'{{fileID: {re.search(rf"(?m)^      {name}_{i:02}: (-?[0-9]+)", m)[1]}, guid: {g}, type: 3}}'
    order = [cell(i) for i in ready] + [cell(5), cell(lift), ref]
    p = f'{B}{name}.anim'; s = read(p); ref_re = r'\{fileID: -?\d+, guid: \w+, type: 3\}'
    for head, line in (('    curve:', r'      value: '), ('    pptrCurveMapping:', r'    - ')):
        i = s.index(head); hits = list(re.finditer(line + f'({ref_re})', s[i:])); assert len(hits) >= 12, name
        for x, v in reversed(list(zip(hits, order))): s = s[:i + x.start(1)] + v + s[i + x.end(1):]
    i = s.index('    curve:'); hits = list(re.finditer(r'- time: (\S+)', s[i:]))
    for x, v in reversed(list(zip(hits, TIMES))): s = s[:i + x.start(1)] + v + s[i + x.end(1):]
    write(p, s)
def prefab(n, ref):
    p = f'{E}{MOB[n]}.prefab'; s = read(p); nl = '\r\n' if '\r\n' in s else '\n'; key = 'mergedPoses' if n == 'FragmentEnhanced' else 'poses'
    s = s.replace(f'  - {ref}{nl}', ''); x = re.search(rf'  {key}:{nl}((?:  - .*{nl})+)', s); assert x[1].count('guid') == 6, n
    write(p, s[:x.end()] + f'  - {ref}{nl}' + s[x.end():])
if __name__ == '__main__':
    os.makedirs(O, exist_ok=True)
    write(O.rstrip('/') + '.meta', f'fileFormatVersion: 2\nguid: {h("SmearFolder")}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    for n, f in SMEAR.items():
        f().save(f'{O}{n}_Smear.png'); ref = meta(n); prefab(n, ref) if n in MOB else clip(n, ref)
    print(len(SMEAR), '장 연결')
