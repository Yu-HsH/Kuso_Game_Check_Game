# 망겜 검수반 개발 기준

[Notion 총괄 허브](https://app.notion.com/p/428c23fd598981d180f8d5bbd16cdd7d)의 최신 사용자 승인 기록을 구현 기준으로 사용한다. [TASK-015](https://app.notion.com/p/429c23fd5989818c8664ddacfb8a14cb)와 [Issue #2](https://github.com/Yu-HsH/Kuso_Game_Check_Game/issues/2)는 Unity 6.3 LTS 재구축의 범위와 완료 조건을 기록한다. 이전 기획서는 Git 이력에서 확인할 수 있다. [Unity 6.1 프로젝트와 기획 v1](https://github.com/Yu-HsH/Kuso_Game_Check_Game/tree/2a4d9f510f5d8c849d6458f86f3ad8ca3f67c1ae)

## 첫날 검수 흐름

**MangGameQA → Play First Case** 또는 `Assets/Scenes/WorkshopFirstCase.unity`의 Play로 시작한다. 타이틀에서 **새로하기** 또는 **이어하기**를 선택한다. 대표 대화 → 의뢰 확인 → 검수 의뢰 열기 → 개발자 A의 검수 안내 → 검수 시작 순으로 진행한다. 준비 화면에서 **게임 시작**을 누른 뒤 M1을 조작한다. M1에서 `C`로 촬영하고 **검수 마치기**를 누른 뒤 사진을 골라 제출하거나 **미확인**을 선택한다. **추가 검수**는 열려 있던 게임으로 돌아간다. A와의 대화를 마치면 작업실에서 첫 의뢰 결과를 확인하고 두 번째 의뢰를 열 수 있다. [TASK-024](https://app.notion.com/p/429c23fd59898171b309ddc1adcd7c97)

`Assets/Story/STORY-023-v2.4.json`에 승인된 회사 대사가 있다. 대사와 QA 속마음은 별도 화면에서 글자당 32ms로 표시된다. 글자가 나오는 동안 **전체 표시**를 누르면 현재 문장이 완성되고, 다음 클릭에서만 다음 발화 또는 QA 속마음으로 넘어간다. M1 성공 조건은 부활 기록과 실제 수평 가속이 같은 사진에 확인된 경우다. 미확인은 미제출 대사, 그 밖의 제출은 증거 불일치 대사로 이어진다.

두 번째 의뢰는 개발자 B의 안내 뒤 **첫사랑은 테스트 중!**을 실행한다. 두 미니게임은 C 촬영, 사진 보관 수량, 촬영 피드백과 검수 앨범 UI를 공유한다. 게임별 증거 판정은 M1의 부활·가속 정보와 M2의 기억 대사 정보를 각각 사용한다. M2 결과에 맞는 개발자 B의 대화를 마치면 작업실에서 두 결과를 확인할 수 있다. [TASK-028](https://app.notion.com/p/429c23fd5989817e93eee133610441c2)

타이틀·작업실·브리핑·M1·앨범·결과 사이의 화면 전환은 어두워짐과 밝아짐에 각각 0.30초를 쓴다. 씬 로드를 기다리는 동안은 어두운 상태로 유지하며 버튼·게임 조작과 C 촬영은 전환이 끝난 뒤 다시 허용된다. 전환이 끝난 뒤 새 대사의 글자 표시를 시작한다.

Unity의 기본 빌드 씬은 작업실 → M1 → M2 순이다. `FirstCaseBuild.BuildWindows`는 `MangGameQA/Builds/FirstCase/MangGameQA.exe`를 만든다. 독립 실행은 **Play M1** 또는 **Play First Love VN**을 사용한다.

## 타이틀, 화면 설정, 로컬 저장

Windows Player는 첫 실행 시 모니터 크기의 무테 전체 화면을 선택한다. 타이틀 **설정**에서 창 모드로 바꾸고 화면에 들어가는 해상도를 고를 수 있다. 화면 설정은 Unity PlayerPrefs에 남는다.

본게임 타이틀은 `WorkshopView` 프리팹의 **Title Artwork**에 연결한 03의 메뉴 가림 배경과 **Title Button Artwork**의 빈 프레임을 사용한다. 배경의 오른쪽 보드 위에 실제 Unity 메뉴를 배치한다. M1 전용 오프닝과 시작 버튼 상태는 `M1Platformer` 씬의 **M1 Opening** 컴포넌트에 연결했다. [TASK-026](https://app.notion.com/p/429c23fd598981589550c69360010997)

프로토타입 이어하기는 `Application.persistentDataPath/workshop-progress.json`의 버전 1 체크포인트를 읽는다. 세 체크포인트는 **첫 출근**, **해당 의뢰 브리핑 시작**, **해당 의뢰 결과 대화를 마친 작업실**이다. 두 번째 의뢰의 기록에는 `assignment: 1`과 `secondOutcome`이 추가된다. 두 필드가 없는 기존 v1 저장은 첫 의뢰 기록으로 읽힌다. 검수 중 종료는 해당 브리핑으로 돌아가며 사진, M1 위치, VN 선택은 세션 메모리에 있다. 새로하기가 기존 기록을 교체할 때 확인이 필요하다. [TASK-022](https://app.notion.com/p/429c23fd59898175bd17f6e2e917016b)

## M1 플레이

Unity Hub에서 `MangGameQA`를 Unity `6000.3.22f1`로 연다. `Assets/Scenes/M1Platformer.unity`를 열고 Play를 누르거나 **MangGameQA → Play M1**을 선택한다.

| 조작 | 동작 |
| --- | --- |
| A/D 또는 좌우 방향키 | 이동 |
| Space | 바닥에서 점프 |
| R | 판 초기화 |
| C | 플레이 중 화면 촬영 |
| 검수 마치기 | 공통 앨범에서 사진을 확대·삭제하고 제출하거나 추가 검수·미확인 선택 |

[MAP-PLAT-001 v0.8](https://app.notion.com/p/428c23fd598981329deff38141432c76)의 시작값은 기본 속도 3.5u/s, 점프 속도 7.6u/s, 중력 22u/s²다. 맵 길이는 180u이며, 구덩이 3곳과 추적 적 2명, 포자 코인 8개, 성문을 포함한다. 3목숨에서 첫째·둘째 사망 뒤 시작점에서 부활하고 셋째 사망은 게임 오버다. 씬의 `Acceleration Bug`를 끄면 부활 후에도 1배속을 유지한다. 켜면 부활 시 3·5배속과 2·5개 잔상이 적용된다.

첫 진입에는 버섯 아트와 조작 안내가 있는 M1 전용 시작 화면을 표시한다. **게임 시작**을 눌러 전환이 끝나면 타이머·이동이 시작된다. 사망 시 기존 0.6초 부활 대기 동안 목숨 차감과 버섯이 사라지는 동작을 표시한다. 마지막 목숨에서도 같은 길이로 표시한 뒤 게임 오버로 이어진다. 이때 이동·점프·촬영·검수 종료는 잠기고, **R**은 즉시 판을 초기화한다. 부활 직후 다시 나타나는 동작은 조작을 막지 않는다. [TASK-018](https://app.notion.com/p/429c23fd598981acaea9ce3053b223d0)

[CAPTURE-001](https://app.notion.com/p/428c23fd59898130a32ee399f13eed76)에 따라 사진은 세션 메모리에 최대 5장 보관하고 1~2장을 제출한다. 사진에 시도 번호, 촬영/부활 틱, 실제 수평 속도, 배율과 위치를 같이 저장한다. 판 재시작 시 앨범 유지는 씬의 `Keep Photos On Restart`에서 바꿀 수 있는 시연용 설정이다. 새 검수는 사진을 정리하고 시작한다.

C 촬영은 이전 촬영 효과를 지운 프레임에서 원본을 읽고, 앨범에 이미지와 메타데이터를 추가한 뒤 셔터 프레임·반짝임·사진 수량을 표시한다. 타이틀 **설정 → 촬영 플래시**에서 기본·약하게·끄기를 선택할 수 있다. 빠르게 연속으로 찍어도 사진은 프레임마다 보관하고, 흰 섬광은 0.5초에 한 번으로 제한한다. 사망의 충격별, 부활의 도트 연기, 달리는 발밑 먼지·속도선은 뷰에서 그린다.

[03 승인 아트 ZIP](https://drive.google.com/file/d/1_7qA24NQ3GJ81QuSKqQagncIyISPBzHH/view)에서 M1 캐릭터·배경·지형·오브젝트에 쓰는 스프라이트 19개를 가져왔다. 32 PPU, Point 필터, 무압축으로 설정했다. 런타임 씬은 지형·오브젝트·배경·잔상을 별도 레이어로 만든다.

## 검증

Unity와 별개로 같은 상태 코드를 실행하는 .NET 10 검증이다.

```powershell
dotnet run --project tests/M1Simulation/M1Simulation.csproj
```

Editor 컴파일, 씬·스프라이트·앨범 데이터 확인 및 Windows 빌드 명령이다. 저장소 루트에서 실행한다.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe'
$project = (Resolve-Path .\MangGameQA).Path
New-Item -ItemType Directory -Path "$project\Logs" -Force | Out-Null
& $editor -batchmode -nographics -quit -projectPath $project -executeMethod M1Build.VerifyAlbum -logFile "$project\Logs\m1-verify.log"
& $editor -batchmode -nographics -quit -projectPath $project -executeMethod M1Build.BuildWindows -logFile "$project\Logs\m1-build.log"
```

Windows 빌드는 `MangGameQA/Builds/M1/MangGameQA.exe`에 생성된다. GUI에서는 x1 무사망 골인, 부활 후 x3/x5에서 조작, 셋째 사망, R, C 촬영·앨범 진입·제출, Console 오류를 각각 확인한다. 자동 검증 결과와 사람 플레이 결과는 구분해서 기록한다.

## 후속 승인 기준

두 번째 의뢰에는 [승인 대본 STORY-023 v2.4](https://app.notion.com/p/429c23fd598981f7bcfcff88c3211c55)의 ST-D01-05와 ST-D01-08이 들어간다. 퇴근 장면과 회사 스탯은 후속 승인 범위다. M2 기억 버그의 승인 규칙은 [TASK-014](https://app.notion.com/p/428c23fd598981129ad6d1780a7cb0a0)에 있다.

## 첫사랑은 테스트 중! 독립 프로토타입

Unity의 **MangGameQA → Play First Love VN**으로 독립 씬을 연다. 시작하면 STORY-040 v1.6의 프롤로그 26화면이 나온다. 강의 전 헤어지는 내레이션을 넘기면 화면이 어두워졌다가 밝아지며, 수업 뒤 정문으로 향하는 내레이션과 오리유의 재회 대화가 이어진다. 수락이나 거절을 고르면 선택별 엔딩 CG, 암전 후 내레이션, **챕터 1 클리어**를 차례로 읽을 수 있다. **검수 마치기**를 누르면 검수 앨범이 열린다.

**처음부터 다시**를 누르면 프롤로그와 재회 대화 중간 네 줄을 건너뛰고 오리유의 기존 질문 두 줄로 돌아간다. 직전과 반대 선택을 했을 때만 기억 대사가 나온다. Unity의 `Vn Controller → Memory Bug Enabled`를 끄면 같은 경로도 정상 대사다. Windows 독립 빌드는 `VnBuild.BuildWindows`로 `MangGameQA/Builds/FirstLoveVn/FirstLoveVn.exe`에 생성된다. [TASK-034](https://app.notion.com/p/42ac23fd5989810a88cbed83cc0c9780)

`VnLineEffects.cs`의 연출 매핑은 STORY-040 원문 ID와 기존 분기 상태를 사용한다. 오리유 표정 6장은 같은 기준 위치에 표시한다. 지정 대사에만 단발 모션을 재생하며, 전체 표시나 다음 대사에서는 기준 위치를 복원한다. **게임 시작**과 프롤로그에서 수업 후 재회로 넘어갈 때 화면이 0.5초 동안 어두워지고, 1초간 완전히 어두운 상태를 유지한 뒤 0.5초 동안 밝아진다. 새 대사의 글자 표시는 전환이 끝나면 시작한다. 엔딩 CG, 회상, 챕터 화면, 재시작과 타이틀 복귀에는 어두워짐과 밝아짐을 각각 0.40초 적용한다.

첫 기억 문장이 자연스럽게 다 표시되거나 **전체 표시**를 누르면 캠퍼스와 정색 표정을 6초 동안 유지한다. 버튼에는 **다음**이 표시되며, 6초가 지나면 누를 수 있다. 이 시간에도 **C**로 실제 화면을 찍을 수 있다. 사진과 캡처 순간의 대사·선택 정보를 최대 5장 보관한다. 오리유의 소품 플래시가 끝난 뒤 같은 장면을 찍고, 화면 보관이 끝난 뒤에 QA 촬영 피드백을 그린다.

검수 앨범에서 썸네일을 눌러 확대 미리보기와 선택 상태를 확인한다. **이 사진 삭제**로 칸을 비우거나, 1~2장을 골라 **제출**한다. 완전히 표시된 기억 대사 사진을 제출하면 **발견 성공**, 그 밖의 사진을 제출하면 **증거 불일치**, 제출 없이 끝내면 **미확인**이 표시된다. **추가 검수**는 사진을 유지한 채 이야기와 이전 선택을 처음으로 되돌린다. 독립 실행의 결과에서 타이틀로 돌아가면 사진도 초기화한다.
