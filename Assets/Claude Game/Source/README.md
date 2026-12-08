> 화면 정리: 시작/프롤로그는 흰 배경. 지도 노란 삼각형·승강장 잠금·자동 안내 팝업 제거.
> 현재 구성: 대합실(G01 위험 행동 찾기), 승강장(G02 탑승 돕기), 건널목(G04 건너기)의 총 3개 게임.
> 기존 G03 도움 퍼즐과 메인맵의 기존 남쪽 승강장 표시는 제거했습니다. 북쪽 2번 승강장 위치는 승강장(G02)으로 사용합니다. 완료 조건은 `GameState.GameCount`를 따릅니다.
> 대합실의 이동 지점은 `MapRoute.DesignSpotNode[0] = GuideNode`, 사이렌은 `Siren1`입니다.

# 출동! 칙칙폭폭 안전탐정 — 코드 안내서

어린이 철도 안전 교육 게임입니다. 이 문서는 **처음 코드를 여는 팀원**이 어디를 고치면 되는지 빠르게 찾도록 돕습니다.
각 `.cs` 파일 맨 위에도 그 파일이 하는 일과 그림(화면 배치도)이 적혀 있습니다.

---

## 1. 게임 흐름

디자이너 문서 `Claude Game/UI Image/All sources/README_Unity.md` 2장을 바탕으로 현재 수정 사항을 반영한 흐름입니다 (번호 = PSD 번호).

```
01 시작 ─[시작하기]→ 02 보호자 안내사항 → 03 탐정으로 변신 ─┬→ 04 활동 지역 고르기 (활동 지역 칸)
                                                       └→ 05 정말 그만두시겠어요? (취소 · 지도/미니게임 뒤로가기도 같은 창)
   ─[출발하기]→ 06 프롤로그 대사 (또는 [건너뛰기]) → 08 역 지도 (즉시 플레이, 게임 방법은 버튼으로 열기)
   → (느낌표 → 걸어가기) 09 GAME OPEN 창 → 미니게임
        G01: 10 화면 ⇄ 12 힌트(게임1) → 13 결과(게임1)
        G02: 11 화면 ⇄ 12 힌트(게임2) → 13 결과(게임2: 성공 / 실패 → 다시하기·그만두기)
        G04: 디자인 PSD 가 아직 없어 코드로 그린 화면
   → 지도로 돌아와 다음 사건 … 3곳 모두 해결하면 자동으로 출발 게이트 자동문 안으로 → 축하 창 → E01 엔딩(이수증)
```

- **게임 폴더는 `Assets/Claude Game/` 하나**입니다. 게임에 필요한 것은 모두 이 안에 있습니다:
  ```
  Assets/Claude Game/
  ├─ Scenes/MainGame.unity   ← 게임 씬 (유일한 씬). 여기서 Play
  ├─ Source/                 ← 코드 + 이 README
  ├─ UI Image/               ← 그림 원본
  │   ├─ All sources/        디자이너 PSD 원본 + README_Unity.md
  │   ├─ Characters/         탐정·메인 화면 캐릭터 PNG
  │   └─ Font/               글꼴 (TitleFont = 게임 제목)
  ├─ ArtLayers/              ← PSD 를 레이어별 PNG 로 풀어 둔 것 (자동 생성, 고치지 말 것)
  ├─ Resources/ArtRegistry   ← 게임이 쓰는 그림 목록 (자동 생성, 고치지 말 것)
  └─ Main Page · Character select · Game Open  ← 참고 그림 (Main Page/Map.png 는 MainGame 씬의 지도 기준)
  ```
- **게임 씬은 `Claude Game/Scenes/MainGame.unity`** 입니다. Play 를 누르면 `GameManager` 가 스스로 생기고 모든 화면을 코드로 만듭니다.
  빌드 설정(File ▸ Build Profiles)의 첫 번째 씬이고, 이름을 바꾸면 `Core/GameManager.cs` 의 `GameSceneName` 도 같이 바꿀 것.
- 새 씬은 `Claude Game/Scenes/` 에 **무엇인지 알 수 있는 이름**으로 만든다 (SampleScene · New Scene · 0 처럼 알 수 없는 이름 금지).
  다른 씬에서 Play 하면 게임이 켜지지 않는다.
- 지도에서 미니게임에 들어가는 순서 (방향키 이동 없음):
  1. 가고 싶은 장소 위의 느낌표(!) 아이콘을 누른다.
  2. 탐정이 길을 따라 자동으로 걸어가고, 도착하면 **GAME OPEN** 창이 뜬다. → [게임 시작] (Enter) / [취소]
  3. 게임을 마치고(성공·중간에 나가기·시간 초과 모두) 지도로 돌아오면 탐정은 **곧바로 출발 게이트(가운데)에 복귀**해 있다.

---

## 2. 폴더 지도

| 폴더 | 무엇이 들어 있나 | 이런 걸 고칠 때 |
|---|---|---|
| `Core/` | **GameManager**(전체 흐름·화면 전환), Enter 키·무입력 복귀(`GameManager.Input`), 팝업·자막(`GameManager.Overlay`), 디자인 팝업·05 그만두기 확인(`GameManager.DesignPopups`), **GameState**(플레이 정보 + 모든 문구), GameSettings(소리 설정) | 문구 수정 → `GameState.cs` / 팝업·자막 동작 |
| `Screens/` | 화면(기능)마다 폴더 하나: `Title/`(S00 메인·설정) · `CharacterSelect/`(S01 탐정 고르기) · `Prologue/`(흰 배경 프롤로그 대사) · `Map/`(M01 지도 — 파일 안내는 `Map/MapScreen.cs` 맨 위: 화면 UI `MapScreen`(+`.Design` 말풍선·탐정 · `.Popups` 창 · `.Gate` 마무리) · 걷기 `MapWorld`·`MapRoute`·`MapWalk` · 지도와 장식 `WorldMap`(+`.Psd` 좌표 도우미 · `.Design` 지도·열차 모양 · `.Crossing` 건널목 · `.Gate` 자동문·불빛 · `.Deco` 나무·가로등·경광등) · 움직임 `MapTrain`·`MapDeco` · `Player/` 탐정·카메라) · `Ending/`(E01 엔딩) | 화면 배치·버튼 / 장소 위치 → `Map/MapWorld.cs` 의 `RouteUV` / 걷기 속도·카메라 줌 → `Map/Player/` |
| `MiniGames/` | `Common/`(모든 미니게임 공통 틀·힌트 표시 정리·시작/해결 연결, 승강장 소품 `StationProps`) + 게임별 폴더 `G01`~`G04` | 미니게임 규칙·난이도 |
| `Art/` | **그림 찾기·교체 시스템** `ArtLibrary`(+ 그림 목록 `ArtRegistry`), 디자이너 PSD 레이어 배치 `DesignLayers`, 고른 탐정에 맞는 디자인 그림 `DetectiveDesign`(모든 화면 공용), 사람 그리기 `CharacterArt`(탐정·손님·엄마·역무원) | 그림 슬롯 추가 · 인물 모양 |
| `UI/` | UI 부품 (세 묶음): `UIKit/` — `UIKit`(기본 도구 — 배치·그림·글자 / `.Buttons` 버튼 공통 설정 / `.Effects` 그림자·테두리·그라데이션 / `.Shapes` 화살표·구름·기차·후광(Halo)·히어로 등장(HeroBurst) / `.Sprites` 기본 텍스처 / `.Tween` 움직임) · `DesignKit/` — `DesignKit`(버튼·카드·리본 등 디자인 부품) + `Colors`(색) · `Components/` — `UIComponents`(깜빡임·누르기 등 붙이는 컴포넌트) + `GameBackdrop`(공통 배경) | 색·버튼 모양 |
| `Audio/` | `Sfx` 효과음 (코드로 만든 소리) | 효과음 |
| `Editor/` | `ArtImportWatcher` — 그림을 넣으면 설정 자동 + Play 중 즉시 반영 + 그림 목록(ArtRegistry) 자동 생성, `PsdLayerExport`·`PsdLayerReader` — PSD 를 레이어별 PNG 로 풀기, `EditorSafety` — 튕김 방지 (Play 중 코드가 바뀌면 Play 끝난 뒤 컴파일 · Play 전 씬 자동 저장 · 무거운 작업은 Unity 가 한가할 때) (빌드에는 안 들어감) | Play 전 자동 저장 끄기 → 메뉴 Tools ▸ Safety Detective |

> **GameManager 는 여러 파일에 나뉜 하나의 클래스**(`partial class`)입니다. `Core`, `Screens`(각 화면 폴더), `UI/Components`, `MiniGames/Common` 에 흩어진 `GameManager` 조각이 모두 같은 클래스라서 서로의 변수·함수를 그대로 씁니다.

---

## 3. 그림 바꾸기 (코드 수정 없음)

`Claude Game/UI Image/` 아래에 **정해진 이름으로 PNG(PSD) 를 넣거나 덮어쓰면** 바로 적용됩니다.
**폴더 이름은 마음대로 바꾸거나 정리해도 됩니다** — 에디터가 그림 목록(`Claude Game/Resources/ArtRegistry`)을 자동으로 다시 만들고, 게임은 그 목록에서 파일 이름으로 찾습니다. 파일 이름만 그대로 두세요.
(그림을 Unity 의 Resources 폴더에 넣을 필요가 없습니다. `Claude Game` 폴더 이름을 바꿔도 동작합니다.)

| 파일 경로 (Claude Game/UI Image/…) | 쓰이는 곳 | 파일이 없으면 |
|---|---|---|
| `Characters/Detective0.png` | 똑똑탐정 (S01 1번) — 지도·프로필·미니게임 등 | 투명 (보이지 않음) |
| `Characters/Detective1.png` | 반짝탐정 | 〃 |
| `Characters/Detective2.png` | 꼼꼼탐정 | 〃 |
| `Characters/MainPage.png` | 미니게임의 엄마 (시작 화면에서는 사용하지 않음) | 꼼꼼탐정 그림 |
| `Characters/Commuter0~3.png` | 원본 보관용, 프롤로그에서는 사용하지 않음 | — |
| `Backgrounds/Title.png` | 원본 보관용, 시작 화면은 흰색 | 흰색 |
| `Backgrounds/Map.png` | 역 지도 바닥 그림 | 지도를 코드로 그림 |
| `Backgrounds/Game.png` | 미니게임·엔딩 배경 (프롤로그는 흰색) | 하늘·언덕을 코드로 그림 |
| `UI/Logo.png` | 원본 보관용, 시작 화면에서는 사용하지 않음 | — |
| `Font/Font.ttf` (또는 .otf) | 모든 글자 (다음 Play 부터) | 맑은 고딕 등 OS 글꼴 |
| `Font/TitleFont.ttf` (또는 .otf) | 게임 3·4 위쪽 제목 — 지금 들어 있는 것: 나눔스퀘어라운드 ExtraBold (게임 1·2 디자인 제목 그림과 같은 글꼴) | 기본 글꼴을 같은 갈색으로 두껍게 |

- **Play 중에** 넣거나 바꾸면 지금 화면이 곧바로 다시 그려집니다. (미니게임·엔딩 중이면 다음 화면부터)
- 가져오기 설정(Sprite, 투명, 압축 없음)은 자동으로 맞춰지므로 Inspector 를 만질 필요가 없습니다.
- **캐릭터 그림 규칙**: 배경이 투명한 PNG, 발이 그림 맨 아래에 닿도록 여백 없이 자르기. 크기는 자유 (비율 유지됨).
- 배경 그림은 화면을 꽉 채우도록 비율을 유지한 채 늘려서 남는 부분은 잘립니다. 16:9 권장.
- 새 슬롯이 필요하면 `Art/ArtLibrary.cs` 의 `Slot` 에 이름을 추가하고, 그 그림을 쓸 곳에서 `ArtLibrary.Sprite(…)` 를 부르면 됩니다.

### 디자이너 UI (README_Unity.md 기준) — 어디에 어떻게 적용했나

기준 문서: `Claude Game/UI Image/All sources/README_Unity.md`. **UI 그림은 `All sources` 폴더의 PSD 를 기준**으로 씁니다
(같은 이름이 다른 폴더에도 있으면 `All sources` 것이 먼저, `All sources` 에 없는 것만 다른 폴더에서 찾음).

| 문서 | 적용 내용 | 코드 |
|---|---|---|
| 1. 한눈에 보기 | 1920×1080 기준 · PSD 1개 = 화면/팝업 1개 · 숨김 레이어(상태 변형)도 모두 가져옴 | `Editor/PsdLayerReader.cs`, `Editor/PsdLayerExport.cs` |
| 2. 파일 목록과 흐름 | 위 "게임 흐름" 순서 그대로 (01→02→03→04/05→06→07·08→09→10/11⇄12→13) | `Screens/*`, `MiniGames/Common/MiniGameLauncher.cs` |
| 3. 레이어 이름 규칙 | `btn_` = 버튼, `bg_Dim` = 팝업 딤, `txt_`/`_Default`/`_Selected`/`Hint1~3_`/`Solved_`/`TryAgain_`/`starN_k` = 상태 묶음 — 이름으로 찾아 연결 | `Art/DesignLayers.cs` + 각 화면 |
| 4. 상태 전환 규칙 | 03 이름·지역 글자 하나만 켜기 · 04 고른 지역만 `_Selected` · 06 대사 하나만 켜기 · 10/11 별 하나만 켜기(게임2 0개는 숨김) · `btn_Back` → 05 확인 → 지도 · 12 힌트 하나만 켜기 + `Common_btn_OK` · 13 `Solved_`/`TryAgain_` 묶음 하나만 | 아래 "자주 하는 수정" 표 |
| 5. Unity 로 가져오기 | 방법 B (uGUI): Canvas Scaler 1920×1080, 화면마다 1920×1080 패널, 레이어마다 Image, 가운데 앵커 + `anchoredPosition = (ux, uy)`, 크기 w×h, 숨김 레이어 `SetActive(false)`, 앞뒤 순서 유지. 방법 A(PSD Importer 패키지) 대신 같은 일을 하는 에디터 도구로 레이어를 PNG 로 풂 | `Art/DesignLayers.cs` (`Build`) |
| 7. 레이어 좌표표 | 좌표는 PSD 에서 직접 읽음 → 문서 표와 같은 값 (79개 레이어 대조 완료) | `Claude Game/ArtLayers/<PSD>/layout.txt` |

- PSD 를 `UI Image` 폴더(어느 하위 폴더든)에 넣거나 고치면, 에디터가 자동으로 레이어별 PNG 로 풀어 둡니다 → `Claude Game/ArtLayers/<PSD 이름>/` (+ `layout.txt` 위치표). 직접 고칠 필요 없는 자동 생성 폴더입니다.
- 강제로 다시 풀려면: 메뉴 **Tools ▸ Safety Detective ▸ PSD 레이어 다시 풀기**
- 레이어 이름을 바꾸면 코드의 이름도 같이 바꿔야 합니다. PSD 가 없거나 풀 수 없으면(PSB·16비트 등) 코드로 그린 화면을 씁니다.
- 아직 디자인이 없는 것(문서 6장): 09 본문 그림, 게임2 별 0개, G04 화면 — 지금은 코드로 그린 화면/창.

---

## 4. 자주 하는 수정 — 어디를 열까?

| 하고 싶은 것 | 파일 |
|---|---|
| 대사·안내 문구·사건 이름·힌트 문구 바꾸기 | `Core/GameState.cs` (문구 표) |
| 프롤로그 대사 | 디자인 PSD `06_Story_Dialogue` 의 대사 레이어 (PSD 없으면 `Screens/Prologue/PrologueScreen.cs` → `BuildPrologueDialogDrawn` 의 `lines`) |
| 프롤로그 배경 | `Screens/Prologue/PrologueScreen.cs` → `ShowPrologue`: 흰색. 하단 대사와 건너뛰기만 표시 |
| GAME OPEN 창 문구·버튼 | `Screens/Map/MapScreen.Popups.cs` → `ShowGameOpen` |
| 게임 시작 전 사건 안내 카드 ("지금, 누가 위험하게 행동하나요?" 화면) | `MiniGames/Common/MiniGame.UI.cs` → `ShowIntro`. 게임1(대합실) = `NO.2 platform/Popup_StageSelect_Game1_*.psd`, 게임2(승강장 — 기존 2번 승강장 위치) = `Platform One/Popup_StageSelect_Game2_*.psd` (게임2 위쪽 제목도 이 카드의 리본 그림 `Platform One/Game2_TitleRibbon.png` — 게임 파일의 `TitleArt`) — `_Smart` 카드 본체 + 고른 탐정 그림 (`ShowIntroDesign` → 공용 `Art/DetectiveDesign`). 다른 게임에 붙이려면 그 게임 파일에 `IntroDesign => "이름"` 한 줄 |
| 미니게임 위쪽·별·힌트 그림 연결 | `MiniGames/G01FindDanger/G01FindDanger.cs`·`G02Boarding/G02Boarding.cs` → `HudDesign`·`HintDesign`·`HintLayers` (공통 처리 `MiniGames/Common/MiniGame.Header.cs`) |
| 게임1(위험 행동 찾기) 승강장 맵 | 그림: `Claude Game/Game/Game map/NO.1 platform/Game1_FindDanger.psd` 의 `bg_Map` (없으면 코드로 그린 승강장). 사람이 걷는 줄·노란 선·승강장 끝 위치: `MiniGames/G01FindDanger/G01FindDanger.cs` → `UseDesignMap()` |
| 게임1 등장인물 · 에스컬레이터 | 등장인물(모두 한 명씩, 찾을 사람 4명: 캐리어 CH_4 · 노란 선 위 CH_5a/CH_5b · 에스컬레이터 CH_6): `MiniGames/G01FindDanger/G01FindDanger.Scene.cs` → `BuildCast` (오가는 범위 `SetRange`), 움직임 `G01FindDanger.Move.cs`. 에스컬레이터 `G01FindDanger.Escalator.cs` — 가림 그림 `NO.2 platform/Game1_EscalatorFront.png`(bg_Map 에서 오려 낸 것). 휴대폰 아이가 오른쪽에서 와서 타고 올라감(`RideSeconds`) → 다시 나오는 간격 `rideSpawnT`. 역무원은 왼쪽에서 들어와 왼쪽으로 나감(`StaffSide`) |
| 게임2(승강장) 그림 | `Game/Citizen/Mini game2`: 배경 `MG_2_BG`(하늘·선로 · 앞 승강장 · 지붕 기둥) · 열차 `MG_2_BG_Train` · 손님 `CH_7`·`CH_8`·`CH_9` · 선택지 그림 `MG_2_Card`(n-1 안전 · n-2 위험). 배치 `MiniGames/G02Boarding/G02Boarding.Scene.cs` (장면 축소 `SceneScale`, 손님 발 `FeetLine`), 손님별 카드 번호 `G02Boarding.cs` → `card` |
| 13 결과 창 (성공 / 다시 해볼까요?) | `MiniGames/Common/MiniGameLauncher.cs` → `ShowCompletePopup` · `ShowRetryPopup` |
| 시작하기 뒤 순서 | `Screens/Title/TitleScreen.cs` → `StartPreEntry` · 프롤로그 종료/건너뛰기 → `EnterMapFromPrologue` → 즉시 지도 |
| 시작 화면 배경·버튼 | `Screens/Title/TitleScreen.cs` → `ShowS00` (흰 배경, 시작하기·안내사항·설정만 유지) · `StartButtonDrop` |
| 디자인 PSD 화면의 버튼 연결·상태 레이어 | 시작 화면 `Screens/Title/TitleScreen.cs` · 탐정 고르기/지역 `Screens/CharacterSelect/CharacterSelectScreen.cs` · 안내 창 `Core/GameManager.DesignPopups.cs` → `DesignNotice` |
| "정말 그만두시겠어요?" (05) | `Core/GameManager.DesignPopups.cs` → `QuitConfirm(그만두면 할 일)` — 캐릭터 선택 [취소] · 지도 뒤로가기 · 미니게임 뒤로가기가 모두 이 창 |
| 버튼 클릭음·누른 색 (모든 버튼 공통) | `UI/UIKit/UIKit.Buttons.cs` → `MakeButton` · `Pressable` |
| 승강장 역 이름판·전광판·바닥·안전선 (G01·G02) | `MiniGames/Common/StationProps.cs` |
| 건널목 게임 지도 (장애물·길) | `MiniGames/G04Crossing/G04Crossing.cs` → `Layout` (X 장애물 · = 선로 · C 건널목 · P 신호기 · D 도착) |
| 1번 승강장 탑승 순서 | `MiniGames/G02Boarding/G02Boarding.Boarding.cs` → `BoardingScene` (열차에서 가까운 오른쪽 사람부터) |
| 지도에서 장소 위치·걷는 길 옮기기 | `Screens/Map/MapRoute.cs` → 디자인 지도 `DesignRoutePx`(PSD 좌표 그대로) · `DesignRouteEdges`(길 연결) · `DesignSpotNode`(게임 → 장소) · `SirenGame`(사이렌 → 게임). 코드 지도는 `CodeRouteUV` |
| 지도 그림 (디자인 지도) | `Game/Main Page/Map_Smart.psd`(지도 전체 + 똑똑탐정) · `Map_Sparkle`·`Map_Careful`(다른 탐정). 바탕·지도 그림·사이렌은 월드에(`Screens/Map/WorldMap.Design.cs`), 버튼·오른쪽 아래 탐정·말풍선은 화면 UI 로(`Screens/Map/MapScreen.Design.cs`). 비상벨(사이렌)은 깜빡이고 경광등이 돌다가, 그 장소 게임을 해결하면 불이 꺼짐(돔은 어둡게 남음 — `WorldMap.Design.cs` → `SetSirens`·`SirenOffColor`), 지도 처음 밝기 `Screens/Map/MapWorld.cs` → `MapStartTint`, 탐정은 둥실·눈 깜빡임 |
| **고른 탐정에 맞는 그림 (모든 화면 공용)** | `Art/DetectiveDesign.cs` — 탐정 번호 → 파일 표 `FileSuffix` 한 곳. 새 화면도 PSD 를 `<이름>_Smart / _Sparkle / _Careful` 규칙으로 만들고 `DetectiveDesign.Build(...)` 한 줄이면 고른 탐정이 나온다 (지금: 게임1 안내 메시지 · 역 지도) |
| 지도 크기 · 걷는 속도 · 도착 뒤 쉬는 시간 | `Screens/Map/MapRoute.cs` → `DesignViewPx`(카메라가 보여 줄 영역 — 줄이면 지도가 더 크게) · `WalkZoom`(걷는 동안 다가가는 정도) · `WalkSpeedRatio`(걷는 속도) · `ArrivePause`(목적지 도착 뒤 GAME OPEN 까지) |
| 지도 장소 표시 | `Screens/Map/MapScreen.cs` → `BuildSpot`: 노란 삼각형/잠금 없음. 이름표는 경광등 아래, 느낌표/완료 체크는 위 (`TryGetSpotSirenBounds` · `SpotSirenGap`). 세 장소 모두 처음부터 선택 가능. 출발 게이트 장식 없음 |
| 지도 오른쪽 아래 탐정 말풍선 ("대합실로 GO! GO!") | `Screens/Map/MapScreen.Design.cs` → `SetMapHint`(덮어 쓰는 글자·색 `HintPaper`·`HintInk`) · `SayGoTo`(장소 + 로/으로 + GO! GO!). 원래 문구로 되돌리기 `SetMapHint(null)` |
| 지도 오른쪽 아래 탐정 눈동자가 마우스 커서를 따라봄 | `UI/Components/UIEyeFollow.cs`(움직이는 거리 `range` · 끝까지 바라보는 거리 `reach` · 빠르기 `follow`) — 눈 그림을 흰자·눈동자로 자동으로 나눠서 씀 (탐정 셋 공용). 붙이는 곳 `Screens/Map/MapScreen.Design.cs` → `AnimateMapDetective` |
| 게임 시작 창에서 [취소]·뒤로가기 → 출발 게이트로 복귀 | `Screens/Map/MapWorld.cs` → `ReturnToCenter` · `ReturnToGateRoutine`(스르륵 사라졌다 나타나는 시간) |
| 지도 진입 | `Screens/Prologue/PrologueScreen.cs` → `EnterMapFromPrologue`: 안내·흐림 팝업 없이 바로 지도. [게임 방법] 버튼으로 도움말 열기 |
| 배경음악 · 지도 왼쪽 아래 확성기(켜기/끄기) | 음악 파일: `Game/Sound/BGM_Main.mp3`(이름만 맞으면 게임 폴더 어디든, mp3·wav·ogg) — 넣으면 자동 등록·재생. 재생 `Audio/Bgm.cs`(음량 `Volume`) · 버튼 `Screens/Map/MapScreen.Sound.cs` (아이콘 그림 `Game/Sound/Icon_SoundOn.png`·`Icon_SoundOff.png` — 흰 그림, 버튼에서 갈색으로 칠함) |
| 지도 위를 지나가는 열차 (입체) | `Screens/Map/WorldMap.Design.cs` → `BuildTrain`(칸 수·속도 `TrainSpeedPx`·선로 위치 `TrackX0/Y0/Slope`·건물에서 나오는 곳 `TrainEmergeX`) · `BuildCar`(한 칸 모양 — 색은 `Train…` 상수). 움직임 `Screens/Map/MapTrain.cs`(평소엔 안 나오고 느낌표를 누를 때마다 한 대 `PassNow` · 항상 왼쪽→오른쪽 · 지도 화면에서만 · 건널목 정지). 승강장 지붕 가림판 `Game/Main Page/Map_PlatformRoofFront.png` |
| 건널목 경보등 · 차단기 · 건너는 순서 | `Screens/Map/WorldMap.Crossing.cs`(경보등 `LampPx` · 차단기 `BarrierPx`·올라가는 각도 `BarrierUpAngle` · 열차 정지선 `StopLineX`) · 순서와 탐정 대사 `Screens/Map/MapWalk.cs` → `CrossRoutine` · `CrossingSafetyLine` · 안전 교육 열차(탐정 도착에 맞춰 열차를 불러 정지선에 세움) `MapWalk.WalkNodes` → `SummonTrain` · `Screens/Map/MapTrain.cs` → `ArriveAt` |
| 탐정이 걷는 길 (아스팔트 길·가로등·계단·건널목) · 대합실 건물 연출 | 지점 `Screens/Map/MapRoute.cs` → `DesignRoutePx`·`DesignRouteEdges` · 걷는 순서 `Screens/Map/MapWalk.cs`(대합실: `ToGuideThroughBuilding` — 자동문 → 1층 불 → 2층 불 → 옆문으로 나옴). 건물 불빛 그림·위치 `Screens/Map/WorldMap.Gate.cs` (`Light1FPx`·`Light2FPx`·`BuildingExit`) |
| 흔들리는 나무·덤불·꽃 · 더 심은 꽃 · 가로등 · 응급벨 경광등 | 배치 `Screens/Map/WorldMap.Deco.cs`(`PlantPx` · `ExtraFlowerPx`·`FlowerTints` · `StreetLampPx`) · 움직임 `Screens/Map/MapDeco.cs`(`IdleSway`·`WindSway`·`TapSway`·`BeaconSpeed`). 그림 `Game/Main Page/MapDeco/`(지도 그림에서 오려 낸 것 — 지도 그림이 바뀌면 다시 오려야 함) |
| 3곳 해결 뒤 자동으로 출발 게이트로 들어가기 · 축하 창 | `Screens/Map/MapScreen.Gate.cs` → `EnterGate`(탐정 주변 빛 `Screens/Map/Player/PlayerAura.cs` → 걷기 → 문 열림 → 들어가며 사라짐 → 문 닫힘 → `ShowGameClear` 축하 창 → 엔딩) · 문 시간 `DoorTime`. 자동문 그림·위치 `Screens/Map/WorldMap.Gate.cs` (`GateDoorPx`·`GateDoorW/H`·`GateDoorTilt`) |
| 지도 화면 맞춤·확대 한계 | `Screens/Map/Player/CameraFollow.cs` (`maxZoomInRatio`, `zoomStepRatio`) · 지도 비율 `Screens/Map/MapWorld.cs` → `MapAreaFrom` |
| 미니게임 제한 시간 (기본 1:00) | `MiniGames/Common/MiniGame.cs` → `TimeLimit` |
| 결정 시간 (기차 게이지, 기본 10초) | `Core/GameState.cs` → `DecisionSeconds` |
| 무입력 시 메인 복귀 시간 | `Core/GameManager.cs` → `IdleWarnSeconds` 등 |
| 색 바꾸기 | `UI/DesignKit/Colors.cs` |
| 효과음 | `Audio/Sfx.cs` |
| 새 미니게임 추가 | `MiniGames/Common/MiniGame.cs` 맨 위 "새 미니게임 만들기" 참고 |

---

## 5. 알아 두면 좋은 것

- **화면 크기**: 모든 UI 좌표는 1920×1080 기준 픽셀입니다. (0,0) = 부모의 가운데.
- **Enter / 스페이스**: 화면·팝업마다 "기본 버튼" 하나가 Enter 로 눌립니다 (`MarkDefault`, `MarkDefaultLabel`).
- **Play 설정**: 이 프로젝트는 Play 할 때 *Domain Reload* 가 꺼져 있습니다. `static` 변수에 Unity 오브젝트(Sprite 등)를 저장할 때는 꺼낼 때마다 `== null` 로 확인해야 합니다 (Play 를 다시 하면 파괴되어 있을 수 있음). `ArtLibrary` 가 그 예시입니다.
- **Unity 객체에는 `??` 를 쓰지 않습니다.** (에디터에서 "가짜 null" 때문에 동작이 달라짐 → `if (x == null)` 사용)
- **기록**: 플레이 기록은 개인 정보 없이 기기 안(`persistentDataPath/safety_detective_records.json`)에만 저장됩니다.
- **씬**: `MainGame` 씬의 `Map` 스프라이트는 지도의 **가운데 위치와 높이** 기준으로만 쓰이고 화면에서는 숨겨집니다. 가로는 자동으로 16:9 로 맞춰지므로 씬에서 Map 을 가로세로 다르게 늘려도 괜찮습니다.
- **지도 카메라**: 지도 화면에 들어오면 항상 **지도 전체가 화면에 딱 맞게** 보입니다 (Game 창 크기를 바꿔도 자동으로 다시 맞춤). 휠로 확대하면 탐정을 따라갑니다.
- **VS Code 탐색기 정리** (`.vscode/settings.json`): Unity 가 자동으로 만드는 파일·폴더는 숨겨 둡니다 (`.meta` · `.csproj` · `Packages` · `.vscode` · `Library`/`Temp`/`Logs` · `Assets/Settings` · PSD 에서 자동으로 풀린 `Claude Game/ArtLayers` · 그림·씬 파일). 또 **한 기능의 나뉜 파일은 본 파일 아래로 접혀** 보입니다 — 예: `UIKit.cs` 옆 ▸ 를 열면 `UIKit.Buttons.cs` · `UIKit.Effects.cs` …, `GameManager.cs` 아래 `GameManager.Input.cs` …. 숨긴 파일이 필요하면 설정의 `files.exclude` 에서 그 줄을 지우면 됩니다.

---

## 6. 코드 작성 규칙 (팀 공통)

- **기능은 그 기능의 파일에 넣는다.** 화면 → `Screens/<화면 이름>/` 폴더(그 화면에서만 쓰는 그림·부품도 같은 폴더), 지도 월드·이동 → `Screens/Map/`, 미니게임 → 그 게임 폴더, 여러 화면이 같이 쓰는 도구 → `UI/`·`Art/`. 한 파일에 여러 기능을 섞지 않는다.
- **파일이 길어지면(약 300줄 넘음) 기능 이름으로 나눈다.** 예: `G04Crossing.Map.cs`, `G04Crossing.Control.cs`. 너무 작은 조각(약 80줄 미만)은 가까운 기능 파일에 합친다.
- **파일 맨 위 머리말을 최신으로 유지한다.** 하는 일 · 화면 배치 · 흐름 · 파일 구성이 바뀌면 머리말과 이 README 도 같이 고친다.
- **함수 위에 한 줄 설명**(`/// <summary>`)을 단다. "무엇을 하는지 / 누가 부르는지" 위주로, 쉬운 말로.
- **쓰지 않게 된 코드와 파일은 바로 지운다.** 예전 방식이 남아 있으면 다음 사람이 헷갈린다.
- 그림 파일 경로는 코드에 직접 쓰지 말고 `ArtLibrary.Slot` 을 쓴다.
- **고른 탐정에 따라 그림이 달라지는 화면은 반드시 `DetectiveDesign` 을 쓴다.** 탐정별로 따로 if 문을 쓰지 말 것 — 탐정 번호 → 파일 표는 `DetectiveDesign.FileSuffix` 한 곳에만 둔다.
- **같은 코드를 두 번 쓰지 않는다.** 버튼은 `UIKit.MakeButton`/`Pressable`, 그림자·테두리는 `UIKit.AddShadow`/`AddOutline`, 그라데이션은 `UIKit.Gradient`, 아래 띠는 `BottomBand`, 미니게임 힌트 표시는 `hintObjs` + `ClearHints()`(공통), 기준점+위치는 `Anchor`, 자식 비우기는 `ClearChildren` 을 쓴다.
