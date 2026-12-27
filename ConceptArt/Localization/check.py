"""번역표를 게임의 원문과 비교한다. --add를 붙이면 번역표에 없는 원문을 빈 줄로 더한다.

python ConceptArt/Localization/check.py [--add]
"""
import csv, io, os, re, sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import keys

HERE = os.path.dirname(os.path.abspath(__file__))
TABLE = os.path.join(keys.ROOT, 'Assets/Resources/Localization/Strings.csv')
LANGS = ['en', 'ja', 'zh-Hans', 'zh-Hant']
HOLE = re.compile(r'\{\d[^}]*\}')
TAG = re.compile(r'<[^<>]+>')
NEGATIVE = '<color=#4152E5>'


def read():
    with io.open(TABLE, encoding='utf-8-sig', newline='') as f: return list(csv.reader(f))


def problems(ko, text):
    if not text: yield '빈 번역'; return
    if set(HOLE.findall(ko)) != set(HOLE.findall(text)): yield '수치 자리가 다름'
    if sorted(TAG.findall(ko)) != sorted(TAG.findall(text)): yield '태그가 다름'
    if ko.count('\n\n') != text.count('\n\n'): yield '빈 줄 수가 다름'
    # 카드와 증강 설명은 부정 수치가 있는 줄에서 나뉘므로 줄 구성이 같아야 한다.
    if ko.count(' / ') != text.count(' / '): yield '" / " 수가 다름'
    if NEGATIVE in ko and '\n' in ko and '\n\n' not in ko:
        if ko.count('\n') - ko[:ko.index(NEGATIVE)].count('\n') != text.count('\n') - text[:text.index(NEGATIVE)].count('\n'):
            yield '부정 효과의 줄 위치가 다름'
    if keys.KO.search(text) and '이재인' not in text: yield '한글이 남음'


def main():
    ignore = {l.rstrip('\n').replace('\\n', '\n') for l in io.open(os.path.join(HERE, 'ignore.txt'), encoding='utf-8')}
    rows, used, bad = read(), keys.collect(), 0
    if rows[0] != ['ko'] + LANGS: print('머리글이 다름:', rows[0]); bad += 1
    table = {}
    for r in rows[1:]:
        if len(r) != 5 or r[0] in table: print('줄이 잘못됨:', repr(r[0])); bad += 1; continue
        table[r[0]] = r[1:]
        for lang, text in zip(LANGS, r[1:]):
            for p in problems(r[0], text): print(f'{lang} {p}: {r[0]!r} -> {text!r}'); bad += 1
    missing = [k for k in used if k not in table and k not in ignore]
    for k in missing: print('번역표에 없음:', repr(k), used[k][0]); bad += 1
    for k in table:
        if k not in used: print('참고, 게임에서 쓰지 않음:', repr(k))
    if '--add' in sys.argv and missing:
        with io.open(TABLE, 'a', encoding='utf-8', newline='') as f:
            csv.writer(f, lineterminator='\n').writerows([k, '', '', '', ''] for k in missing)
        print(len(missing), '줄을 더함')
    print(f'원문 {len(table)}개, 문제 {bad}개')
    return bad > 0


if __name__ == '__main__': sys.exit(main())
