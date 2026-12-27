"""게임에서 화면에 나오는 한국어 원문을 모두 모은다. 원문이 번역표의 열쇠다."""
import csv, glob, io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
KO = re.compile('[가-힣ㄱ-ㅎ]')
SKIP_FILES = ('AutoPlay', os.sep + 'Editor' + os.sep, 'TextMesh Pro', '3.InGameScene', 'ForceRebootCardObjectTest', os.sep + 'Loc.cs')
SKIP_CALL = re.compile(r'Debug\.Log|\[Header|\[Tooltip|MenuItem|Exception\(|new\(@|new Regex')
ESC = {'n': '\n', 't': '\t', '"': '"', '\\': '\\', "'": "'", '0': '\0', 'r': '\r'}


def parse_string(s, i):
    """s[i]가 문자열 시작일 때 (끝 위치, 보간 여부, 조각 목록)을 준다. 조각은 ('t', 글자) 또는 ('h', 식, 서식)."""
    inter = s[i] == '$'
    i += 2 if inter else 1
    parts, buf = [], ''
    while s[i] != '"':
        c = s[i]
        if c == '\\':
            if s[i + 1] == 'u':
                buf += chr(int(s[i + 2:i + 6], 16)); i += 6
            else:
                buf += ESC[s[i + 1]]; i += 2
        elif inter and c in '{}' and s[i + 1] == c:
            buf += c * 2; i += 2
        elif inter and c == '{':
            j, depth, tail = i + 1, 0, None
            while True:
                d = s[j]
                if d == '"' or s.startswith('$"', j): j = parse_string(s, j)[0]; continue
                if d == "'": j = s.index("'", j + (3 if s[j + 1] == '\\' else 2)) + 1; continue
                if d in '([{': depth += 1
                elif d in ')]' or d == '}' and depth: depth -= 1
                elif d == '}': break
                elif d in ':,' and depth == 0 and tail is None: tail = j
                j += 1
            end = tail or j
            parts += [('t', buf), ('h', s[i + 1:end], s[end:j])]; buf = ''; i = j + 1
        else:
            buf += c; i += 1
    return i + 1, inter, parts + [('t', buf)]


def key_of(parts):
    out, n = '', 0
    for p in parts:
        if p[0] == 't': out += p[1]
        else: out += '{%d%s}' % (n, p[2]); n += 1
    return out


def strings(s, base=0):
    """코드에서 (시작, 끝, 보간 여부, 조각)을 차례로 준다. 주석은 건너뛰고 보간 식 안의 문자열도 찾는다."""
    i = 0
    while i < len(s):
        if s.startswith('//', i): i = (s.find('\n', i) + 1) or len(s)
        elif s.startswith('/*', i): i = s.index('*/', i) + 2
        elif s.startswith(('@"', '$@"', '@$"'), i): i = re.compile(r'(?:[^"]|"")*"').match(s, s.index('"', i) + 1).end()
        elif s[i] == "'": i = s.index("'", i + (3 if s[i + 1] == '\\' else 2)) + 1
        elif s[i] == '"' or s.startswith('$"', i):
            end, inter, parts = parse_string(s, i)
            yield base + i, base + end, inter, parts
            for p in parts:
                if p[0] == 'h' and '"' in p[1]: yield from strings(p[1], None if base is None else base)
            i = end
        else: i += 1


def code_files():
    for p in sorted(glob.glob(os.path.join(ROOT, 'Assets', '**', '*.cs'), recursive=True)):
        if not any(x in p for x in SKIP_FILES): yield p


def read_code(p):
    """오래된 파일 몇 개는 cp949로 저장되어 있다."""
    raw = open(p, 'rb').read()
    try: return raw.decode('utf-8-sig')
    except UnicodeDecodeError: return raw.decode('cp949', errors='replace')


def from_code():
    for p in code_files():
        s = read_code(p)
        for start, end, inter, parts in strings(s):
            key = key_of(parts)
            line = s[s.rfind('\n', 0, start) + 1:start]
            if KO.search(''.join(q[1] for q in parts if q[0] == 't')) and not SKIP_CALL.search(line):
                yield key, os.path.basename(p)


FIELDS = 'm_text|cardName|description|summaryDescription|augmentName|virusName|value|_amountFormat'


def from_assets():
    folders = ['Assets/Resources', 'Assets/Scenes']
    built = set(re.findall(r'enabled: 1\s+path: (.+)', io.open(os.path.join(ROOT, 'ProjectSettings/EditorBuildSettings.asset'), encoding='utf-8').read()))
    for folder in folders:
        for p in sorted(glob.glob(os.path.join(ROOT, folder, '**', '*'), recursive=True)):
            rel = os.path.relpath(p, ROOT).replace('\\', '/')
            if not p.endswith(('.unity', '.prefab', '.asset')) or 'SDF' in p or '3.InGameScene' in rel: continue
            if p.endswith('.unity') and rel not in built: continue
            s = io.open(p, encoding='utf-8', errors='replace').read()
            for m in re.finditer(r'^ *(?:- )?(?:%s): (?:"((?:[^"\\]|\\.)*)"|\'((?:[^\']|\'\')*)\'|(.+(?:\n {4,}(?!- |[\w.\[\]]+:)\S.*)*))' % FIELDS, s, re.M):
                if m[1] is not None:
                    v = re.sub(r'\\\n\s*(?:\\(?= ))?', '', m[1])
                    v = re.sub(r'(?: *\n *)+', lambda q: ' ' if q[0].count('\n') == 1 else '\n' * (q[0].count('\n') - 1), v)
                    v = re.sub(r'\\(?:u([0-9A-Fa-f]{4})|x([0-9A-Fa-f]{2})|(.))', lambda q: chr(int(q[1] or q[2], 16)) if q[1] or q[2] else ESC.get(q[3], q[3]), v)
                else: v = re.sub(r'\n\s*', ' ', m[2] or m[3])
                if KO.search(v): yield v.replace('\r', ''), os.path.basename(p)


def from_story():
    for p in sorted(glob.glob(os.path.join(ROOT, 'Assets/Resources/Story/*.csv'))) + [os.path.join(ROOT, 'Assets/Resources/Test_DialogSheet2.csv')]:
        for r in csv.DictReader(io.open(p, encoding='utf-8-sig', newline='')):
            for v in (r.get('Name') or r.get('Name_Character'), r['Dialog']):
                if v and KO.search(v): yield v.replace('\\', '\n').strip('"'), os.path.basename(p)
    yield io.open(os.path.join(ROOT, 'Assets/Resources/Story/Credits.txt'), encoding='utf-8-sig').read().replace('\r', ''), 'Credits.txt'


def from_patterns():
    """루트킷의 행동 이름은 enum 이름을 그대로 화면에 쓴다."""
    for p in code_files():
        if 'RootkitPatterns' not in p and 'BossRootkitZero' not in p: continue
        for body in re.findall(r'enum \w+\s*\{([^}]*)\}', read_code(p)):
            for name in re.findall(r'\w*[가-힣]\w*', body): yield name, os.path.basename(p)


def collect():
    out = {}
    for source in (from_story, from_code, from_patterns, from_assets):
        for k, where in source(): out.setdefault(k.strip(), []).append(where)
    return out
