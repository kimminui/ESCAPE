# ESCAPE

몬스터에게 쫓기며 자동으로 달리는 러너를 점프와 슬라이드로 조작하는 2D 추격 게임이다. 이 문서는 저장소를 처음 받은 팀원이 Unity에서 게임을 실행하고 조작을 확인하는 방법을 안내한다. 작업 규칙은 [AGENTS.md](AGENTS.md)를 따른다.

## 1. 준비

| 항목 | 내용 |
| --- | --- |
| Unity Editor | **6000.3.13f1** (`ProjectSettings/ProjectVersion.txt`). 다른 버전으로 열면 프로젝트 파일이 바뀔 수 있으므로 같은 버전을 쓴다. |
| 설치 도구 | [Unity Hub](https://unity.com/download) |
| Git | 저장소를 받을 때 사용한다. |

Unity Hub에 6000.3.13f1이 없으면 [Unity 다운로드 아카이브](https://unity.com/releases/editor/archive)에서 `6000.3.13f1`을 찾아 Unity Hub로 설치한다. 프로젝트를 먼저 Hub에 추가했다면 Hub가 없는 에디터 버전을 표시하고 설치를 안내한다. 에디터에서 실행하는 데 추가 모듈은 필요하지 않다.

## 2. 프로젝트 받기와 열기

Windows(PowerShell, Git Bash)와 macOS(터미널)에서 같은 명령을 쓴다.

```sh
git clone https://github.com/kimminui/ESCAPE.git
```

1. Unity Hub의 **Projects**에서 **Add → Add project from disk**를 누른다.
2. 받은 `ESCAPE` 폴더(안에 `Assets`, `Packages`, `ProjectSettings`가 있는 폴더)를 선택한다.
   - Windows 예: `C:\Users\<이름>\ESCAPE`
   - macOS 예: `/Users/<이름>/ESCAPE`
3. 목록에 추가된 ESCAPE의 Editor 버전이 6000.3.13f1인지 확인하고 연다. 처음 열 때는 에셋 임포트에 몇 분이 걸린다.

## 3. 게임 실행

Project 창에서 씬을 더블클릭해 연 뒤 상단의 **Play** 버튼(▶)을 누른다. Intake에서는 약 13초 동안 야영지 오프닝이 재생된 뒤 주인공의 첫발부터 조작할 수 있다. 다른 씬에서는 Play를 누르면 러너가 바로 오른쪽으로 달리기 시작한다. 어느 씬이든 뒤에서 몬스터가 쫓아온다.

| 씬 | 용도 |
| --- | --- |
| `Assets/Scenes/Intake.unity` | **실제 게임의 첫 스테이지.** 숲 야영지에서 도시 골목 철문까지 이어지는 약 2분 추격 코스다. 늪을 밟으면 느려지고 속도 신발을 얻으면 잠시 빨라진다. 철문을 지나면 친구와 재회하고 `PLAY AGAIN [ENTER]`로 오프닝부터 다시 한다. |
| `Assets/Scenes/LiftShaft.unity` | 두 번째 스테이지. 계단형 발판이 많다. |
| `Assets/Scenes/Filters.unity` | 세 번째 스테이지. 낮은 셔터가 많다. 클리어하면 `BACK TO INTAKE [ENTER]`로 첫 스테이지로 돌아간다. |
| `Assets/Scenes/MovementPrototype.unity` | **짧은 조작 검증용.** 상자 → 계단 → 낮은 셔터 → 출구로 끝나는 짧은 코스다. 다음 스테이지·재시작 버튼이 없으므로 다시 하려면 Play를 껐다 켠다. |

몬스터에게 잡히면 `CAUGHT`가 표시된다. 스테이지 씬에서는 `TRY AGAIN [ENTER]`(Enter 키 또는 클릭)로 다시 시작한다. Intake는 오프닝을 다시 보여 주지 않는다. 도시 입구 신호등(체크포인트)을 지나기 전이면 첫 추격 지점에서, 지난 뒤면 도시 입구에서 다시 달린다. 다른 스테이지는 처음부터 다시 시작한다. 빌드에 포함된 씬 순서는 **File → Build Profiles**(Scene List)에서 확인할 수 있다.

## 4. 조작

| 동작 | 키보드 | 화면 버튼 | 게임패드 |
| --- | --- | --- | --- |
| 점프 | `Space` | 오른쪽 아래 점프 버튼 | South 버튼 (Xbox `A`) |
| 2단 점프 | 공중에서 `Space` 한 번 더 | 공중에서 점프 버튼 한 번 더 | South 버튼 한 번 더 |
| 슬라이드 | `C`를 **누르고 있기** | 왼쪽 아래 슬라이드 버튼을 **누르고 있기** | East 버튼 (Xbox `B`) 누르고 있기 |
| 결과 화면 버튼 | `Enter` | 버튼 클릭·터치 | South 버튼 |

- 화면 버튼은 에디터 Game 뷰에서 마우스로 누를 수 있고, 모바일에서는 터치로 누른다.
- 슬라이드는 누르는 동안 유지되고 떼면 일어선다. 셔터 아래에서 떼면 머리 위 공간이 생긴 뒤 일어선다. 슬라이드 중에는 점프하지 않는다.
- 2단 점프는 땅에서 시작한 점프 중에 한 번 쓸 수 있다. 발판에서 걸어서 떨어질 때는 공중 점프를 새로 시작할 수 없다.
- 키보드 조작은 Game 뷰를 한 번 클릭해 포커스를 준 뒤 사용한다.

### 처음 확인할 것

`MovementPrototype.unity`를 열고 Play를 누른 뒤 다음을 순서대로 확인한다.

1. 첫 상자 앞에서 `Space`를 눌러 넘는다.
2. 이어지는 세 칸 계단을 점프로 오른다. 높은 칸에서는 `Space`를 한 번 더 눌러 2단 점프할 수 있다.
3. 낮은 셔터 앞에서 `C`를 누르고 있다가 셔터를 지난 뒤 뗀다. 서 있는 채로는 셔터를 통과할 수 없다.
4. 출구에 닿으면 `COURSE COMPLETE`가 표시된다.

같은 조작을 화면의 점프·슬라이드 버튼으로도 확인한다. 실제 스테이지는 `Intake.unity`에서 시작한다.

## 5. 아트 미리보기 (게임 실행과 다름)

**ESCAPE → Chase Art Preview** 메뉴는 캐릭터·배경·HUD 에셋을 검토하는 에디터 창이다. 게임 씬을 실행하지 않으며, 이 창의 슬라이드 키는 `S`다. 실제 게임의 슬라이드는 위 표처럼 `C`다.

아트 미리보기 사용법과 아트 재생성 방법은 [Tools/ChaseArt/README.md](Tools/ChaseArt/README.md)를 본다. 아트를 다시 만들 때는 저장소 루트에서 macOS는 `python3`, Windows는 `python`으로 같은 명령을 실행한다.

## 6. 자동 테스트

**Window → General → Test Runner**의 **PlayMode** 탭에서 `Escape.MovementPrototype.Tests`를 실행한다. 슬라이드 입력 처리(`SlideInputTests`)와 카메라 세로 추적(`CameraFollowTests`) 테스트가 들어 있다. `ForestChaseTests`는 Intake에서 오프닝 인계, 늪·속도 신발 규칙, 재시도 위치, 돌진 예고, 철문 결과를 확인하고, 자동 주행으로 위·아래 경로와 가속 상태 완주를 확인한다.
