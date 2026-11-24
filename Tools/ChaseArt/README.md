# ESCAPE 추격 아트 · 이슈 #2

> 이 문서는 아트 검토용 미리보기 창과 아트 재생성을 다룬다. 실제 게임 실행과 조작(점프 `Space`, 슬라이드 `C` 홀드)은 [루트 README](../../README.md)를 본다.

공용 픽셀 에셋과 실내 스테이지 세 곳의 배치 시안이다. 주인공은 긴 생머리와 가방이 오른쪽 옆모습에 드러나도록 그렸다. 1번 Intake는 체크포인트와 기본 점프·슬라이드, 2번 Lift Shaft는 계단형 발판과 높은 코인 경로, 3번 Filters는 끈끈이와 낮은 셔터를 보여준다. 기존 Unity 씬의 게임 로직과 분리된 에셋 검토용 구성이다.

## Unity에서 확인하기

1. Unity `6000.3.13f1`에서 프로젝트를 연 다음 **ESCAPE → Chase Art Preview**를 선택한다. 상단에서 세 스테이지를 바꿀 수 있다. 창의 20:9 영역은 세로 360px을 유지하고 640px 배경의 양쪽을 각각 80px 미러링한다. 기기에서는 3배 정수 배율로 2400×1080이 된다.
2. **S**나 왼쪽 **Slide**를 눌러 진입 자세를 확인한다. 계속 누르면 유지 자세가 반복되고 버튼의 누름 상태가 남는다. 떼면 종료 자세를 거쳐 달리기로 돌아온다. 하단 Last slide에 마지막으로 재생한 단계가 순서대로 표시된다. **Space**나 오른쪽 **Jump**로 상승·정점·하강·착지를 확인한다.
3. **Catch sequence**로 몬스터의 예고 자세와 손을 뻗는 포획 자세를 확인한다. **Chase**로 추격 루프를 다시 볼 수 있다. 화면 선택 메뉴에서는 강화, 잡힘·재시작, 클리어, 엔딩 패널의 배치를 볼 수 있다.
4. Project 창에서 PNG를 펼치면 개별 Sprite를 고를 수 있다. Unity의 **Sprite Editor**에서 슬라이스 크기와 피벗을 확인한다. 오디오는 WAV를 선택한 뒤 Inspector 미리보기로 들을 수 있다. 추격 음악만 게임에서 AudioSource의 **Loop**를 켠다.

## 씬에 배치할 때

| 에셋 | 기준 |
| --- | --- |
| 주인공 | 프레임 48×56px. 좌상단 기준 발 피벗 (24, 51). |
| 몬스터 | 프레임 96×96px. 좌상단 기준 발 피벗 (48, 89). |
| 지형 | 32×32px. 바닥은 윗면을 캐릭터의 발 높이에 맞춘다. 민트색 상자·발판의 윗면과 실제 착지 높이를 맞춘다. |
| SlideShutter | 96×32px. 아랫면과 바닥 사이에 32px를 비운다. 통과 판정은 셔터 영역에만 둔다. |
| StickyLeft / Middle / Right | 같은 높이에서 양 끝 사이에 Middle을 반복한다. 이미지 하단을 바닥 높이에 맞춘다. |
| 체크포인트·출구 | 64×96px. 하단 중심 피벗. 활성화 또는 개방 시 같은 위치에서 상태 스프라이트만 바꿀 수 있다. |
| 픽업 | 코인 16×16px, 신발 24×24px. 점프 코인은 포물선, 슬라이드 코인은 셔터 아래 낮은 줄로 배치한다. |
| HUD | 그림, 패널, 글자를 따로 배치한다. 효과 시간 바는 TimerTrack 위에서 채움 스프라이트를 잘라 사용한다. |
| 배경 | 각 구역의 Far → Mid → Near 순서로 합성한다. 모두 640×360px이다. |

Unity 임포트는 32 PPU, Point 필터, 밉맵과 압축 해제를 적용한다. 캐릭터와 효과 시트는 왼쪽부터 `_00`, `_01` 순서다. 프레임 개수, 권장 FPS, 반복 여부, 각 피벗은 [ArtManifest.json](../../Assets/ChaseArt/ArtManifest.json)에 있다. 주인공은 슬라이드 중 Hold를 반복한다. 몬스터는 달릴 때 Chase를, 셔터 아래를 미끄러질 때 MonsterSlide를 반복한다. Anticipate 다음에는 Catch를 한 번 재생한다.

## 원본과 재생성

- `Layers/`의 OpenRaster 파일은 Krita나 GIMP에서 레이어별로 열 수 있다. 캐릭터는 동작별, 배경은 구역별, 공용 지형은 시트 한 장에 정리했다. 픽업과 HUD의 주요 외형도 원본을 포함한다.
- Python 3 표준 라이브러리만으로 추격 아트를 수정하고 재생성할 수 있다. PNG와 레이어 원본에 같은 수정이 반영되려면 `Characters.py`, `Terrain.py`, `Interface.py`에서 편집한다. `Audio.py`에는 오리지널 합성음 9개와 추격곡의 원본이 있다.
- 저장소 루트에서 `python3 -B Tools/ChaseArt/Build.py --preview-dir /tmp/escape-art-preview`를 실행하면 PNG/WAV, 고정 GUID의 Unity 메타데이터, 원본과 20:9 캡처를 갱신한다. Unity 참조가 있는 파일의 이름·경로를 바꿀 때는 기존 `.meta`와 GUID를 보존한다.
- `Forest.py`는 이슈 #46의 Intake 숲·외곽·도시 배경(구역 사이 연결 그림 포함), 숲 지형과 늪, 철문, 야영 소품, 주인공의 앉기·놀람·기립 동작, 파란 외투 친구의 동작, 오프닝·돌진·철문 효과음을 `Assets/ChaseArt/Forest`와 `Audio`에 만든다.
- PNG는 바이트 단위로 비교하므로 표준 zlib을 쓰는 Python으로 재생성한다. zlib-ng를 쓰는 Python 3.14 배포판에서는 픽셀이 같아도 압축 결과가 달라 기존 PNG가 모두 바뀐다. 예: `uv run --python 3.12 --no-project python -B Tools/ChaseArt/Build.py`.
- 고정 ID는 운영체제와 관계없이 `/` 경로로 계산한다. 재생성 전후에 `python3 -B -m unittest discover -s Tools/ChaseArt -p "test_*.py"`로 저장된 GUID·프레임 ID와 재생성 결과가 그대로인지 확인한다. Windows에서는 `python3` 대신 `python`을 쓴다.

아트와 소리는 이 저장소를 위해 제작했다. 이슈의 [Demon Woods](https://aethrall.itch.io/demon-woods-parallax-background)는 어두운 배경의 분리 레이어를 비교하는 참고 자료다.
