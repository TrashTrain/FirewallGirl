# 다국어 작업 안내

화면에 나오는 한국어 원문이 번역표의 열쇠다. 번역이 없는 글자는 한국어가 그대로 나온다.

| 파일 | 하는 일 |
| --- | --- |
| `Assets/Resources/Localization/Strings.csv` | 번역표. 열은 `ko,en,ja,zh-Hans,zh-Hant` |
| `Assets/Resources/Localization/Fonts.asset` | 언어별 보충 글꼴. 순서는 번역표의 열과 같다 |
| `Assets/Scenes/MainGameLogic/Loc.cs` | 언어 고르기, 번역 찾기, 글꼴 바꾸기 |
| `Assets/Scenes/1.MainScene/Scripts/LanguagePicker.cs` | 설정 창과 작업 표시줄의 언어 선택 |
| `ConceptArt/Localization/check.py` | 빠진 번역과 형식 오류 검사 |
| `ConceptArt/Localization/ignore.txt` | 게임 중에 다른 글자로 덮이는 견본 글자 |

## 번역 고치기

1. `Strings.csv`에서 해당 언어의 칸을 고친다. UTF-8로 저장한다.
2. 프로젝트 폴더에서 `python ConceptArt/Localization/check.py`를 실행해 문제가 0개인지 본다.

`{0}`, `{1}` 자리와 `<color>` 태그는 그대로 둔다. 카드와 증강 설명은 줄 구성으로 긍정과 부정 효과를 나누므로 빈 줄과 줄바꿈 위치도 지킨다.

## 새 글자를 넣을 때

- 코드의 글자는 `Loc.T("원문")`으로, 수치가 들어가면 `Loc.F($"원문 {수치}")`로 감싼다.
- 장면과 프리팹에 적은 글자는 실행할 때 저절로 번역된다.
- 원문을 새로 쓰거나 고친 뒤 `check.py --add`를 실행하면 번역표 끝에 빈 줄이 생긴다. 원문이 바뀌면 이전 번역은 이어지지 않는다.

## 언어를 더할 때

`Loc.cs`의 `Codes`, `Names`, `made` 크기, `FromSystem`, `LanguagePicker.cs`의 `Marks`와 번역표의 열, `Fonts.asset`의 목록에 같은 순서로 더한다. `check.py`의 `LANGS`도 맞춘다.

## 글꼴

일본어는 갈무리14, 중국어는 Fusion Pixel 12px(OFL)을 쓴다. 허가 문서는 `Assets/Fonts/FusionPixel`에 있다.

## 지금 번역의 상태

네 언어 모두 초벌이고 원어민 검수는 받지 않았다. 번체는 간체 번역을 OpenCC로 바꾼 뒤 용어를 손질했다. 타이틀 로고처럼 그림에 그려진 글자와 제작진 이름은 한국어로 남아 있다.
