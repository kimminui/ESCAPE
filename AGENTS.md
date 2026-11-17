# ESCAPE 개발 규칙

이 문서가 도입된 뒤 ESCAPE 저장소를 변경하는 모든 팀원과 Codex는 아래 규칙을 지킨다.

## 이슈와 작업 범위

- 기능, 버그, 리팩터링, 에셋, 설정, 문서 등 저장소 변경은 GitHub 이슈를 만들고 담당자를 할당한 뒤 시작한다. 이미 담당자가 지정된 이슈가 있으면 해당 이슈를 사용한다. 코드 조사와 리뷰는 읽기 전용으로 진행할 수 있다.
- 이슈에 목표, 수정 범위, 직접 확인할 수 있는 완료 조건을 적는다. 버그는 재현 순서와 기대 동작을 함께 적는다. Codex 작업을 시작할 때 이슈 번호와 범위를 알려준다.
- 최신 `main`을 기준으로 이슈별 브랜치를 만들고 이슈별 Codex 채팅에서 작업한다. 브랜치에는 이슈 담당자의 GitHub 사용자명과 이슈 번호를 넣는다. 팀원의 기존 변경을 보존하고, 해당 이슈에 필요한 변경만 커밋한다.
- 한 번에 Unity에서 확인할 수 있는 동작 하나씩 구현하고 확인 결과를 다음 수정에 반영한다. 여러 기능에 영향을 주는 변경은 먼저 영향 범위와 검증 방법을 정리한다. 작업 범위가 바뀌면 수정 전에 이슈에 반영하고, 별개 문제는 후속 이슈로 다룬다.

### GitHub 이슈 분류

- 이슈를 등록하기 전에 저장소와 관련 프로젝트에서 사용할 수 있는 선택지와 팀의 분류 기준을 확인한다. 이슈 내용이나 팀 기준으로 값이 분명하면 다음 기준에 따라 지정한다.

| 항목 | 지정 기준 |
| --- | --- |
| Labels, Type | 이슈 내용에 맞는 기존 레이블과 유형을 선택한다. |
| Fields | 팀 규칙, 사용자 요청, 프로젝트 또는 일정에서 근거를 확인할 수 있는 필드에 값을 입력한다. |
| Projects | 요청이나 팀 규칙에 지정되어 있거나 이슈의 소속이 확인되는 프로젝트에 추가한다. |
| Milestone | 요청이나 팀 일정에서 이슈가 속한 마일스톤을 확인할 수 있을 때 지정한다. |
| Relationships | 실제 상위 이슈, 먼저 완료해야 할 작업, 이 이슈가 완료되어야 진행할 수 있는 작업을 확인해 해당 관계를 연결한다. |
| Assignee | 사용자가 지정한 GitHub 계정을 담당자로 등록한다. 담당자가 필요한데 지정되지 않았으면 사용자에게 확인한다. |

- 지정이 필요한 항목의 값이 불명확하면 항목별 후보와 확인이 필요한 이유를 한 번에 사용자에게 묻는다. 선택지가 없거나 이슈에 해당하지 않는 분류 항목은 비워둔다.
- 예를 들어 `[문서] 빌드 방법 추가`는 문서 개선 작업이므로 기존 `documentation` 레이블을 붙인다. 문서에 맞는 Type이나 관련 프로젝트가 없고 상위·선행·후행 작업도 확인되지 않으면 해당 항목을 비워둔다. 릴리스 마일스톤 지정이 필요하고 `v0.1`과 `v0.2`가 후보인데 대상 릴리스가 정해지지 않았다면 두 후보를 제시하고 어느 릴리스에 포함할지 묻는다. 담당자가 전달되지 않았다면 같은 질문에서 GitHub 사용자명도 확인한다.

## 이름과 커밋

| 항목 | 형식 | 예시 |
| --- | --- | --- |
| 이슈 제목 | `[작업 종류] 목표 또는 기대 동작` | `[기능] 열쇠로 잠긴 문 열기` |
| 브랜치 | `<담당자-GitHub-사용자명>/<이슈번호>-<짧은-영문-설명>` | `minji/42-unlock-door` |
| 커밋 메시지 | `<타입>: <변경 내용>` | `feat: 열쇠로 잠긴 문 열기` |
| PR 제목 | `<타입>: <변경 내용> (#이슈번호)` | `feat: 열쇠로 잠긴 문 열기 (#42)` |

- 커밋 작성자 이름은 작업한 팀원의 GitHub 사용자명이나 본인이 사용하는 표시 이름으로 기록한다. 이메일은 해당 GitHub 계정에 연결된 주소 또는 계정의 GitHub `noreply` 주소를 쓴다. 커밋 전에 `git var GIT_AUTHOR_IDENT`로 적용된 이름과 이메일을 확인한다. 공동 작성자는 실제로 함께 작성한 팀원을 기록한다.
- 커밋 하나에는 한 가지 목적을 담는다. 유형은 `feat`(기능), `fix`(버그), `refactor`(동작을 유지하는 구조 변경), `docs`(문서), `test`(테스트), `chore`(설정·도구)를 쓴다. 커밋과 PR의 변경 내용은 한국어로 적는다.
- 코드와 에셋 이름은 역할이 드러나는 영어로 작성한다. C# 클래스·메서드·프로퍼티와 씬·프리팹은 `PascalCase`, 지역 변수·매개변수는 `camelCase`를 사용한다. `MonoBehaviour` 클래스명과 스크립트 파일명은 `DoorController`와 `DoorController.cs`처럼 일치시킨다.

## C# 코드 스타일

- 새 C# 코드는 공백 4칸으로 들여쓰고, 블록의 여는 중괄호를 다음 줄에 둔다. 접근 제한자를 지정할 수 있는 타입과 멤버에 `public`, `private`, `internal` 등 해당 제한자를 명시한다. 비공개 필드 이름은 `camelCase`로 작성한다.
- 다른 클래스에서 호출하는 공유 메서드의 사용 조건과 결과는 `///` XML 문서 주석에 적는다. `<summary>`에는 동작과 호출 조건, `<param>`에는 매개변수 이름과 전달할 값, `<returns>`에는 반환값의 의미를 적는다. 일반 `//` 주석에는 코드만으로 알기 어려운 구현 의도나 제약의 이유를 남긴다. [Microsoft XML 문서 주석](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/xmldoc/recommended-tags)

```csharp
public sealed class Door
{
    private readonly string requiredKeyId = "storage-room";
    private bool isOpen;

    /// <summary>문이 닫혀 있고 열쇠 ID가 일치하면 문을 연다.</summary>
    /// <param name="keyId">플레이어가 사용한 열쇠의 ID.</param>
    /// <returns>문을 새로 열었으면 <c>true</c>, 이미 열려 있거나 열쇠가 다르면 <c>false</c>.</returns>
    public bool TryOpen(string keyId)
    {
        if (isOpen || keyId != requiredKeyId)
        {
            return false;
        }

        isOpen = true;
        return true;
    }
}
```

## Unity 변경

- Unity Editor는 `ProjectSettings/ProjectVersion.txt`에 지정된 버전을 사용한다. Unity 버전, `ProjectSettings/`, `Packages/` 변경은 수정 전에 이슈 범위에 명시한다.
- 같은 씬이나 프리팹의 수정은 이슈에서 조율해 한 번에 한 명이 맡는다. 수정 후에는 관련 오브젝트의 Inspector 참조와 동작을 확인한다.
- Inspector에서 설정하는 참조와 값은 `[SerializeField] private` 필드에 둔다. 기존 직렬화 필드의 이름을 바꿀 때는 새 필드에 `[FormerlySerializedAs("이전필드명")]`을 붙인다. 컴파일이 끝나면 관련 씬과 프리팹을 열고 Inspector에서 기존 오브젝트 참조와 설정값이 유지됐는지 확인한다. 씬에 배치된 프리팹 인스턴스의 Override 값도 확인한다. [Unity 필드 이름 변경 API](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/serialization/formerlyserializedasattribute)
- 공통 변경은 프리팹 원본에 반영하고, 특정 씬 인스턴스에만 필요한 변경은 해당 인스턴스의 Override로 저장한다. 인스턴스에서 원본으로 변경을 반영할 때는 Inspector의 `Overrides`에서 적용 대상 프리팹과 항목을 확인한 뒤 필요한 항목만 `Apply`한다. [Unity 프리팹 Override](https://docs.unity.com/en-us/engine/6000.3/manual/working-with-gameobjects/prefabs/override/prefab-instance-overrides)
- 같은 GameObject의 컴포넌트가 필요하면 `Awake`에서 `GetComponent`로 찾아 참조를 보관한다. 활성 상태에서 사용하는 이벤트는 `OnEnable`에서 구독하고 `OnDisable`에서 같은 핸들러의 구독을 해제한다.
- `UnityEditor`를 사용하는 도구 스크립트는 해당 기능의 `Editor` 폴더에 둔다. 플레이어 입력은 `Assets/InputSystem_Actions.inputactions`의 `Player` 액션 맵에 정의된 액션과 바인딩을 재사용한다.
- 에셋을 추가·이동·이름 변경·삭제할 때 `.meta`를 함께 반영한다. 이동과 이름 변경은 기존 `.meta`와 GUID를 보존한다. `Library/`, `Temp/`, `Logs/`, `UserSettings/` 등 생성 파일과 개인 설정은 커밋 대상에서 제외한다.

## 검증과 PR

- PR을 올리기 전에 이슈 담당자가 실제 diff를 확인한다. 게임 동작을 바꾼 경우 Unity Console에서 관련 컴파일 오류를 확인하고, Play Mode에서 이슈의 완료 조건을 직접 검증한다.
- PR 본문에 관련 이슈, 변경 내용, 검증 순서와 결과를 적는다. 완료 PR에는 `Closes #42`처럼 이슈를 연결한다. 실행하지 못한 검증은 이유와 남은 확인 절차를 적는다. 조작감이나 연출이 바뀌었을 때는 짧은 영상이나 캡처를 첨부한다.
- Codex는 수행한 확인과 팀원이 직접 확인할 항목을 구분해 보고한다. 커밋, 푸시, PR 생성은 담당자가 요청한 범위에서 진행한다.
- `main`에는 PR을 통해서만 변경을 반영한다. 작성자 외 팀원 최소 한 명이 승인한 뒤 팀원이 머지한다.
