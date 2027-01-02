"""게임의 모든 대사를 엑셀 대사집으로 뽑는다. (프로젝트 루트에서 실행, openpyxl과 pillow 필요)
수정 대사를 적은 파일을 덮어쓰지 않도록, 대사집이 이미 있으면 멈춘다."""
import csv, io, os, re, sys
from openpyxl import Workbook
from openpyxl.drawing.image import Image as Pic
from openpyxl.formatting.rule import FormulaRule
from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
from openpyxl.worksheet.datavalidation import DataValidation
from PIL import Image
sys.path.insert(0, 'ConceptArt/Story')
from story import T

OUT = 'ConceptArt/Story/방화벽소녀_대사집.xlsx'
FACES = {'아이': 'AI_', '아이 (A.I.)': 'AI_', '???': 'AI_', '아카이브': 'Archive', '플래시': 'Flash',
         '템포': 'Tempo', '렌더': 'Render', '코어': 'Core', '루트킷': 'Rootkit'}
WHEN = {
    '1_Enter': '지도 진입: 구역 소개', '1_Boss': '보스 버튼: 집행자 조우', '1_Clear': '보스 처치 후: 아카이브 복구',
    '2_Enter': '지도 진입: 구역 소개', '2_Map1': '일반 전투 1회 완료: 플래시 합류', '2_Boss': '보스 버튼: 망각 조우',
    '2_Desperate': '보스전 도중, 체력 30 이하: 플래시의 방벽', '2_Clear': '보스 처치 후: 권한 회복',
    '3_Enter': '지도 진입: 구역 소개', '3_Map1': '일반 전투 1회 완료: 템포의 디코이', '3_Boss': '보스 버튼: 오버클럭 조우',
    '3_Clear': '보스 처치 후: 템포 회복과 사과',
    '4_Enter': '지도 진입: 렌더 합류', '4_Map1': '일반 전투 1회 완료: 길 안내', '4_Map2': '일반 전투 2회 완료: 길 안내',
    '4_Map3': '일반 전투 3회 완료: 길 안내', '4_Map6': '출구 발견', '4_Boss': '보스 버튼: 분신과 본체 설명',
    '4_Clear': '보스 처치 후: 가면을 벗은 렌더',
    '5_Enter': '지도 진입: 코어 합류', '5_Boss': '루트킷 조우', '5_Ambush': '보스전 도중: 루트킷의 기습',
    '5_Rescue': '보스전 도중: 관리자 합류', '5_Render': '보스전 도중: 렌더의 투영', '5_Ending': '보스 처치 후: 마지막 명령과 엔딩'}
read = lambda p: io.open(p, encoding='utf-8-sig', errors='replace').read()

def story(ch):
    for key in [k for k in T if k.startswith(ch + '_')]:
        rows, on = [], ['', '']
        for i, raw in enumerate(T[key].strip().split('\n'), 1):
            c = (raw.split('|') + [''] * 7)[:7]
            for s in (0, 1):
                if c[2 + s]: on[s] = '' if c[2 + s] == '-' else c[2 + s]
            if not c[1].strip(): continue
            pre = FACES.get(c[0])
            rows.append((f'{key}-{i:02}', c[0] or '(지문)', '\n'.join(p.strip() for p in c[1].split(' / ')),
                         next((f for f in on if pre and f.startswith(pre)), ''), ''))
        yield f'{key}  {WHEN[key]}', rows

def prologue():
    rows = []
    for r in csv.DictReader(io.StringIO(read('Assets/Resources/Test_DialogSheet2.csv'))):
        if not r['Dialog']: continue
        n = r['Name_Character']; f = r['Sprite_Character']
        rows.append((f"P-{int(r['Index']):02}", n or '(지문)', '\n'.join(p.strip() for p in r['Dialog'].split('\\')),
                     f if n in FACES else '', ''))
    yield '프롤로그  새 게임을 처음 시작할 때', rows

def tutorial():
    title, rows, n = '', [], 0
    for line in read('Assets/Scenes/10. TutorialScene/Scripts/TutorialManager.cs').split('\n'):
        m = re.search(r'// (\d단계: .+)', line)
        if m and 'SerializeField' not in line and ',' not in line.split('//')[0]:
            if rows: yield title, rows
            title, rows = m[1].strip().replace(' — ', ', '), []
        m = re.search(r'MakeLine\("(.*)", ai(\w+)Sprite\)', line)
        if m:
            n += 1; rows.append((f'T-{n:02}', '아이 (A.I.)', m[1], 'AI_' + m[2], ''))
    if rows: yield title, rows

V = 'Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/'
def battle():
    n = 0
    def pack(path, items):
        nonlocal n
        src, rows = read(path), []
        for name, text, face, memo, *check in items:
            for piece in check or [text.replace('\n', '\\n')]: assert piece in src, (path, piece)
            n += 1; rows.append((f'B-{n:02}', name, text, face, memo))
        return rows
    yield '4챕터 지도  렌더의 길 안내', pack('Assets/Scenes/2.StageScene/Scripts/StageBoard.cs', [
        ('렌더', '여, 여기서부터... 시작이에요..!', '', '출발 칸'),
        ('렌더', '위, 위쪽이 더 밝은 것 같아요...', '', '방향은 위쪽, 오른쪽, 아래쪽, 왼쪽으로 자동으로 바뀐다. 첫 글자를 더듬는 것도 자동이다.', '이 더 밝은 것 같아요...'),
        ('렌더', '기, 길은 하나뿐이에요...', '', '갈 길이 하나일 때'),
        ('렌더', '마, 막다른 길이에요... 되돌아가요...', '', '막다른 길'),
        ('렌더', '차, 찾았어요..! 이 너머예요..!', '', '출구')])
    yield '3챕터 보스전  오버클럭', pack(V + 'BossOverclock.cs', [
        ('템포', '이걸...! 받으시ㅈ...', 'Tempo_Hurt', '2단계 진입'),
        ('템포', '여러분께... 맡기겠습니다...', 'Tempo_Hurt', '3단계 진입')])
    yield '4챕터 보스전  언렌더드', pack(V + 'BossUnrendered.cs', [
        ('(안내)', '한 명만 색이 더 선명한 것 같아요!\n히트박스도 바뀐 것 같아요...', '', '분신 패턴'),
        ('(안내)', '그래픽 레이어가 분리되었습니다.\n카드 정보가 왜곡됩니다.', '', '3단계 진입'),
        ('렌더', '바, 바이러스가 제 권한을 포, 포기한 것 같아요..!', 'Render_Default', '4단계 진입'),
        ('렌더', '드, 드디어 권한이 돌아왔어요..! 조, 조금만 더 힘내세요..!', 'Render_Smile', '4단계 진입, 앞 대사에 이어서')])
    yield '5챕터 보스전  루트킷', pack(V + 'BossRootkitZero.cs', [
        ('(안내)', '코어가 CPU를 지키는 동안 루트킷을 격파하세요.', '', '전투 시작'),
        ('(안내)', '명령어 후킹! 루트 속성으로 변경됐습니다. 취소하거나 조합을 실행하세요.', '', '카드 속성이 바뀔 때'),
        ('(안내)', '루트킷의 기습으로 코어가 쓰러졌습니다. CPU 방어선을 지키세요.', '', '기습 장면 뒤'),
        ('(안내)', '관리자들이 합류했습니다. 템포와 플래시의 지원을 사용하세요.', '', '관리자 합류 장면 뒤'),
        ('코어', '제 코어를 사용했군요! 그만큼 상황이 긴박하다는 뜻이겠죠. 남은 시간을 잘 확인하고 사용해 주세요!', 'Core_Serious', '코어 지원을 처음 쓸 때'),
        ('코어', '좋아, 힘이 어느 정도 돌아왔어요. 잘하고 있어요!', 'Core_Default', '코어의 힘이 돌아올 때'),
        ('코어', '이제 코어를 사용할 수 없어요. 내 힘도 얼마 남지 않았어. 조금만 서둘러 주세요..!', 'Core_Weak', '코어를 더 쓸 수 없을 때'),
        ('템포', '완벽한 타이밍이었습니다.', 'Tempo_Default', '템포 지원을 쓸 때'),
        ('플래시', '더 팍팍 가 보자고!', 'Flash_Talk', '플래시 지원을 쓸 때')])

FONT = '맑은 고딕'
font = lambda **k: Font(name=FONT, **{'size': 10, **k})
fill = lambda c: PatternFill('solid', fgColor=c)
line = Side(style='thin', color='D5DAE3'); BOX = Border(left=line, right=line, top=line, bottom=line)
WRAP = Alignment(wrap_text=True, vertical='center'); MID = Alignment(horizontal='center', vertical='center', wrap_text=True)
NAVY, INPUT, SCENE = '1F2F52', 'FFF9DB', 'DCE6F7'
TINT = {'아이': '2B6CB0', '아이 (A.I.)': '2B6CB0', '???': '2B6CB0', '아카이브': '8A5A00', '플래시': 'B7791F', '템포': '2F855A',
        '렌더': '6B46C1', '코어': 'C05621', '루트킷': 'C53030', '(지문)': '7A8296', '(안내)': '7A8296'}
COLS = [('번호', 14), ('이름', 12), ('현재 대사', 58), ('수정 대사', 58), ('현재 표정', 17), ('바꿀 표정', 17), ('메모', 34)]

def head(ws, row, names):
    for c, name in enumerate(names, 1):
        x = ws.cell(row, c, name); x.font = font(bold=True, color='FFFFFF'); x.fill = fill(NAVY); x.alignment = MID; x.border = BOX

def rows_high(text, width):  # 한글은 두 칸
    return sum(max(1, -(-sum(2 if ord(ch) > 255 else 1 for ch in p) // (width - 3))) for p in text.split('\n'))

def sheet(wb, name, scenes, limit, faces):
    ws = wb.create_sheet(name); head(ws, 1, [c for c, _ in COLS]); ws.row_dimensions[1].height = 24
    for i, (_, w) in enumerate(COLS): ws.column_dimensions['ABCDEFG'[i]].width = w
    r = 2
    for title, rows in scenes:
        ws.merge_cells(start_row=r, end_row=r, start_column=1, end_column=7)
        ws.cell(r, 1, title).font = font(bold=True, size=11, color=NAVY)
        ws.cell(r, 1).alignment = Alignment(vertical='center')
        for c in range(1, 8): ws.cell(r, c).fill = fill(SCENE)
        ws.row_dimensions[r].height = 24; r += 1
        for num, who, text, face, memo in rows:
            for c, v in enumerate((num, who, text, None, face or None, None, memo or None), 1):
                x = ws.cell(r, c, v); x.border = BOX; x.font = font(); x.alignment = MID if c in (1, 2, 5, 6) else WRAP
                if isinstance(v, str): x.data_type = 's'
            ws.cell(r, 1).font = font(size=9, color='7A8296')
            ws.cell(r, 2).font = font(bold=True, color=TINT.get(who, '222222'))
            for c in (4, 6, 7): ws.cell(r, c).fill = fill(INPUT)
            ws.row_dimensions[r].height = max(24, 16 * max(rows_high(text, 58), rows_high(memo, 34)) + 8); r += 1
    ws.freeze_panes = 'C2'; ws.sheet_view.zoomScale = 110
    dv = DataValidation(type='list', formula1=f"'표정 목록'!$B$3:$B${2 + faces}", allow_blank=True)
    ws.add_data_validation(dv); dv.add(f'F2:F{r}')
    ws.conditional_formatting.add(f'D2:D{r}', FormulaRule(formula=[f'LEN($D2)>{limit}'], fill=fill('F9C78B')))
    ws.page_setup.orientation = 'landscape'; ws.page_setup.fitToHeight = 0; ws.sheet_properties.pageSetUpPr.fitToPage = True
    ws.print_title_rows = '1:1'

def face_sheet(wb, names):
    ws = wb.create_sheet('표정 목록'); ws['A1'] = '"바꿀 표정" 칸에서 고를 수 있는 그림'; ws['A1'].font = font(bold=True, size=12, color=NAVY)
    head(ws, 2, ['그림', '이름']); ws.column_dimensions['A'].width = 22; ws.column_dimensions['B'].width = 24
    for r, n in enumerate(names, 3):
        im = Image.open(f'Assets/Resources/Characters/{n}.png').convert('RGBA'); im = im.crop(im.getbbox())
        im = im.crop((0, 0, im.width, min(im.height, im.width))); im.thumbnail((130, 104))
        b = io.BytesIO(); im.save(b, 'PNG'); b.seek(0); ws.add_image(Pic(b), f'A{r}')
        ws.cell(r, 2, n).font = font(); ws.cell(r, 2).alignment = MID; ws.row_dimensions[r].height = 82
    ws.freeze_panes = 'A3'

def main():
    if os.path.exists(OUT): sys.exit(f'{OUT}가 이미 있습니다. 옮기거나 지운 뒤 다시 실행하세요.')
    parts = [('프롤로그', list(prologue())), ('튜토리얼', list(tutorial()))]
    parts += [(f'{c}챕터 {n}', list(story(c))) for c, n in zip('12345', ('HDD', 'SSD', 'RAM', 'GPU', 'CPU와 엔딩'))]
    parts += [('지도와 전투 중', list(battle()))]
    size = lambda p: max(len(x[2]) for _, rows in p for x in rows)
    long_story = max(size(p) for n, p in parts if '챕터 ' in n)
    skip = ('AI_Joy', 'AI_Transform', 'AI_Down', 'AI_Muse')
    names = sorted(f[:-4] for f in os.listdir('Assets/Resources/Characters') if f.endswith('.png')
                   and not f.startswith(skip) and '_upper' not in f)
    wb = Workbook(); g = wb.active; g.title = '안내'
    for name, p in parts: sheet(wb, name, p, long_story if '챕터 ' in name else size(p), len(names))
    face_sheet(wb, names)
    for c, w in zip('ABCDEFG', (22, 14, 40, 40, 17, 17, 30)): g.column_dimensions[c].width = w
    g['A1'] = '방화벽소녀 대사집'; g['A1'].font = font(bold=True, size=16, color=NAVY); g.row_dimensions[1].height = 30
    notes = ['노란 칸(수정 대사, 바꿀 표정, 메모)만 채웁니다. 비워 두면 지금 대사를 그대로 씁니다.',
             '줄바꿈은 Alt+Enter로 넣습니다. 게임에서도 같은 자리에서 줄이 바뀝니다.',
             '대사를 지우거나 새로 넣을 때, 말하는 인물을 바꿀 때는 메모 칸에 적습니다. 예: 삭제 / 이 뒤에 아이 대사 추가: "..."',
             '번호는 게임에 옮길 때 쓰므로 바꾸지 않습니다. 번호가 건너뛴 곳은 대사 없이 연출만 있는 줄입니다.',
             '수정 대사가 주황색이 되면 같은 화면의 지금 가장 긴 대사보다 깁니다. 대화창을 넘칠 수 있습니다.',
             '(지문)은 이름 없이 나오는 설명, (안내)는 전투 화면에 뜨는 문구입니다.']
    for r, t in enumerate(notes, 3):
        g.merge_cells(start_row=r, end_row=r, start_column=1, end_column=7); g.cell(r, 1, f'{r - 2}. {t}').font = font(size=11); g.row_dimensions[r].height = 21
    g['A10'] = '작성 예시'; g['A10'].font = font(bold=True, size=12, color=NAVY); head(g, 11, [c for c, _ in COLS])
    ex = ('1_Enter-02', '사용자', '하드디스크? 파일 저장하는 그거?', '하드디스크면... 파일 저장하는 데 아니야?', None, None, '(예시) 말투를 부드럽게')
    for c, v in enumerate(ex, 1):
        x = g.cell(12, c, v); x.font = font(); x.border = BOX; x.alignment = MID if c in (1, 2, 5, 6) else WRAP
        if c in (4, 6, 7): x.fill = fill(INPUT)
    g.row_dimensions[12].height = 30
    g['A14'] = '진행 상황'; g['A14'].font = font(bold=True, size=12, color=NAVY); head(g, 15, ['시트', '전체 대사', '수정한 대사'])
    for r, (name, _) in enumerate(parts, 16):
        g.cell(r, 1, name).hyperlink = f"#'{name}'!A1"
        g.cell(r, 2, f"=COUNTIF('{name}'!C2:C1000,\"?*\")"); g.cell(r, 3, f"=COUNTIF('{name}'!D2:D1000,\"?*\")")
    e = 15 + len(parts); g.cell(e + 1, 1, '합계'); g.cell(e + 1, 2, f'=SUM(B16:B{e})'); g.cell(e + 1, 3, f'=SUM(C16:C{e})')
    for r in range(16, e + 2):
        for c in (1, 2, 3):
            x = g.cell(r, c); x.border = BOX; x.alignment = MID; x.font = font(bold=r > e, color='2B6CB0' if c == 1 and r <= e else '222222')
    g.sheet_view.showGridLines = False
    g.page_setup.orientation = 'landscape'; g.page_setup.fitToHeight = 0; g.sheet_properties.pageSetUpPr.fitToPage = True
    wb.save(OUT)
    print({n: (sum(len(r) for _, r in p), size(p)) for n, p in parts}, len(names))
if __name__ == '__main__': main()
