# 기차역 안전 탐정 — UI 핸드오프 (Unity)

> 이 문서는 **개발자와 AI 도우미(Claude 등)가 함께 읽는 작업 지시서**입니다.
> 같은 폴더의 PSD 파일만으로 Unity에서 화면을 구성할 수 있도록 규칙, 상태 전환, 좌표를 모두 적었습니다.
> 좌표표(맨 아래)는 PSD 파일에서 자동으로 뽑은 값입니다. 사람이 옮겨 적은 값이 아닙니다.

---

## 1. 한눈에 보기

| 항목 | 값 |
|---|---|
| 기준 해상도 | **1920 × 1080** (모든 화면 PSD 동일) |
| 파일 단위 | 화면(또는 팝업) 1개 = PSD 1개 |
| 폴더(그룹) | **없음.** 모든 레이어가 최상위에 평평하게 있음 |
| 레이어 효과 | 없음. 모든 레이어는 일반 픽셀 레이어(스마트 오브젝트 아님) |
| 숨김 레이어 | **상태 변형**(선택/기본, 다른 힌트, 실패 팝업 등). 삭제 금지, 같이 가져와야 함 |
| 같은 이름의 레이어 | 파일 안에 없음 |

---

## 2. 파일 목록과 게임 흐름

```
01_Start → 02_Popup_ParentNotice → 03_CharacterSelect ─┬→ 04_Popup_RegionSelect
                                                     └→ 05_Popup_QuitConfirm (취소 시)
→ 06_Story_Dialogue → 07_Map_Popup_DetectiveGuide → 08_Map → 09_Popup_StageSelect
→ 미니게임 1: 10_Game1_FindDanger  ⇄ 12_Popup_Hints_Game1  → 13_Popup_Results_Game1
→ 미니게임 2: 11_Game2_HelpPassengers ⇄ 12_Popup_Hints_Game2 → 13_Popup_Results_Game2
```

| 파일 | 내용 | 종류 |
|---|---|---|
| 01_Start | 시작 화면 (시작하기, 안내사항 버튼) | 화면 |
| 02_Popup_ParentNotice | 보호자 안내사항 팝업 | 팝업 (bg_Dim 포함) |
| 03_CharacterSelect | 탐정 얼굴·활동 지역 선택, 취소/출발하기 | 화면 |
| 04_Popup_RegionSelect | 활동 지역 5개 중 선택 | 팝업 (bg_Dim 포함) |
| 05_Popup_QuitConfirm | "정말 그만두시겠어요?" 그만두기/계속하기 | 팝업 (bg_Dim 포함) |
| 06_Story_Dialogue | 스토리 대사 + 건너뛰기 | 화면 |
| 07_Map_Popup_DetectiveGuide | 탐정 활동 방법 팝업 | 팝업 |
| 08_Map | 메인 지도 (뒤로가기, 게임 방법) | 화면 |
| 09_Popup_StageSelect | 스테이지 선택 팝업 (뒤로가기만, 본문 그래픽 미완) | 팝업 |
| 10_Game1_FindDanger | 미니게임 1 "위험 행동을 찾아보자!" | 게임 HUD |
| 11_Game2_HelpPassengers | 미니게임 2 "손님이 안전하게 타도록 돕자!" | 게임 HUD |
| 12_Popup_Hints_Game1 / _Game2 | 게임별 힌트 팝업 3종 | 팝업 |
| 13_Popup_Results_Game1 / _Game2 | 게임별 결과 팝업 (성공 / 실패) | 팝업 |
| TBD_* | 그래픽 미완성 화면 안내용. 구현 대상 아님 | — |

---

## 3. 레이어 이름 규칙 (폴더 대신 이름으로 묶음 표시)

형식: **`[묶음]_[종류]_[이름/상태]`**. 묶음이 없는 단독 요소는 `[종류]_[이름]`입니다.

| 종류 접두어 | 의미 |
|---|---|
| `bg_` | 배경. `bg_Dim`은 팝업 뒤 반투명 딤 배경 |
| `btn_` | 버튼 (클릭 가능) |
| `popup_` | 팝업 본체 이미지 |
| `card_` | 선택 카드의 빈 배경 (03 화면, 글자 없음) |
| `txt_` | 카드 위에 얹는 글자 이미지 (상태에 따라 하나만 켬) |
| `title_` | 화면 상단 제목 |
| `dialog_` / `Dialog_` | 대사창 |
| `img_` | 일러스트·자리표시 이미지 |
| `icon_` | 장식 아이콘 (예: 드롭다운 ⌄) |
| `star3_` / `star5_` | 별점 (3칸 / 5칸). 숫자 = 채워진 별 개수 |

| 묶음 접두어 | 의미 |
|---|---|
| `Common_` | 같은 파일 안 여러 상태가 함께 쓰는 요소 (예: 힌트 공통 확인 버튼) |
| `Hint1_` `Hint2_` `Hint3_` | 힌트 순서 |
| `Solved_` / `TryAgain_` | 결과 성공 / 실패 상태 |
| `Capital_` `Honam_` `Chungcheong_` `Gangwon_` `Yeongnam_` | 활동 지역 (수도권·호남권·충청권·강원권·영남권) |
| `Face_` / `Region_` | 03 화면의 탐정 얼굴 카드 / 활동 지역 카드 |

상태 접미어: `_Default`(기본) / `_Selected`(선택됨).

---

## 4. 상태 전환 규칙 (숨김 레이어를 언제 켜는지)

PSD에서 **보이는 레이어 = 첫 화면 기본 상태**입니다. 숨김 레이어는 아래 규칙에 따라 코드로 켜고 끕니다.

### 03_CharacterSelect
카드는 **배경·화살표는 고정하고 글자 이미지만 바꾸는** 구조입니다.
- 탐정 얼굴 카드
  - 고정 요소: `Face_card_bg`(라벨 "탐정 얼굴"이 있는 빈 카드), `Face_btn_Prev` ◀, `Face_btn_Next` ▶
  - ◀ ▶를 누르면 `Face_txt_Smart / Face_txt_Bright / Face_txt_Careful` 중 **하나만** 켭니다 (기본값 Smart = 똑똑탐정).
  - 순환 순서 예: Smart → Bright → Careful → Smart
- 활동 지역 카드
  - 고정 요소: `Region_card_bg`(라벨 "활동 지역"이 있는 빈 카드), `Region_icon_Dropdown` ⌄
  - 카드를 누르면 04 팝업을 열고, 선택 결과에 따라 `Region_txt_Capital / Gangwon / Honam / Chungcheong / Yeongnam` 중 **하나만** 켭니다 (기본값 Capital = 수도권).
- 글자 이미지는 카드 안 같은 자리에 가운데 정렬로 겹쳐 있으므로 위치를 따로 맞출 필요가 없습니다.
- `btn_Cancel` → 05_Popup_QuitConfirm, `btn_Go` → 06_Story_Dialogue

### 04_Popup_RegionSelect
- 지역마다 `_Default`와 `_Selected`가 같은 위치에 겹쳐 있습니다.
- 선택된 지역 하나만 `_Selected`를 켜고 `_Default`는 끕니다. 나머지 지역은 그 반대입니다. 기본값은 Capital(수도권) 선택입니다.
- `btn_Done` → 팝업을 닫고 03 화면의 `Region_card_*`를 갱신합니다.

### 06_Story_Dialogue
- `Dialog_*` 중 **하나만** 켜서 대사를 순서대로 넘깁니다.
- 순서: `Dialog_Narration` → `Dialog_StationStaff_WhatHappened` → `Dialog_StationStaff_Emergency` → `Dialog_Detective_LetsGo`
- `btn_Skip` → 08_Map(또는 07 가이드)으로 건너뜁니다.

### 10_Game1_FindDanger / 11_Game2_HelpPassengers
- 찾은 개수에 맞춰 별점 이미지 **하나만** 켭니다.
  - 게임1(3칸): `star3_0` → `star3_1` → `star3_2` → `star3_3`
  - 게임2(5칸): `star5_1` ~ `star5_5`
- ⚠️ 게임2의 **빈 5칸(0개) 이미지가 아직 없습니다.** 0개일 때는 별점을 숨기거나, 그래픽을 추가로 받아야 합니다.
- `btn_Hint` → 해당 게임의 12 힌트 팝업을 엽니다. `btn_Back` → 08_Map으로 돌아갑니다.

### 12_Popup_Hints_Game1 / _Game2
- `Hint1_popup_*` / `Hint2_…` / `Hint3_…` 중 **하나만** 켭니다. 현재 단계의 힌트입니다.
- `Common_btn_OK`는 항상 보입니다. 누르면 팝업을 닫습니다.

### 13_Popup_Results_Game1 / _Game2
- 성공: `Solved_popup` + `Solved_btn_Done`
- 실패(게임2만 있음): `TryAgain_popup` + `TryAgain_btn_Retry` + `TryAgain_btn_Quit`
- 한 번에 한 묶음(`Solved_*` 또는 `TryAgain_*`)만 켭니다.

---

## 5. Unity로 가져오기

### 방법 A — PSD Importer (권장)
1. Package Manager에서 **2D PSD Importer**를 설치합니다.
2. PSD를 `Assets/UI/Screens/` 등에 넣습니다.
3. PSD를 선택하고 Inspector 상단의 **Importer 드롭다운에서 PSD Importer**를 고릅니다. .psd는 기본적으로 일반 Texture Importer로 들어오기 때문입니다.
4. 권장 설정입니다. 옵션 이름은 패키지 버전에 따라 조금 다를 수 있습니다.
   - Texture Type: **Sprite (2D and UI)**, Sprite Mode: **Multiple**
   - **Import Hidden: 켜기** ← 상태 변형이 숨김 레이어라서 반드시 켜야 합니다
   - Mosaic: 켜기 (레이어를 시트 하나로 묶음), Character Rig: 끄기
   - Use Layer Group: 끄기 (폴더가 없으므로 상관없음)
5. 레이어 하나가 스프라이트 하나가 되고, 스프라이트 이름은 레이어 이름 그대로입니다.

> 참고: PSD Importer가 만드는 프리팹은 SpriteRenderer 기반(월드 공간)입니다. **uGUI(Canvas) UI로 쓸 때는** 생성된 스프라이트를 `Image` 컴포넌트에 넣고, 아래 좌표표대로 배치하는 방법(방법 B)이 더 깔끔합니다.

### 방법 B — Canvas(uGUI)에 직접 배치
1. Canvas → **Canvas Scaler**: Scale With Screen Size, Reference Resolution **1920 × 1080**
2. 화면마다 빈 패널(1920×1080, 앵커 Stretch)을 만들고, 레이어마다 `Image`를 하나씩 만듭니다.
   - **레이어 순서**: 좌표표에서 **위쪽 행 = 앞(위)에 그려짐**입니다. Hierarchy에서는 아래쪽에 둬야 앞에 그려집니다.
   - 크기: 좌표표의 `w × h` (Set Native Size와 같음)
   - 위치: 앵커·피벗을 **가운데(0.5, 0.5)**로 두고 `anchoredPosition = (ux, uy)`로 설정합니다.
     ux, uy는 좌표표의 값을 그대로 쓰면 됩니다.
   - 숨김 레이어는 GameObject를 비활성(`SetActive(false)`)으로 시작합니다.
3. 좌표 변환식 (PSD는 왼쪽 위가 원점이고 y가 아래로 증가):
   ```
   ux = x + w/2 − 960
   uy = 540 − (y + h/2)
   ```

---

## 6. 아직 안 된 것 / 주의

- `TBD_Popup_StageSelect_Example`, `TBD_Popup_CorrectAnswer`: 그래픽 미완성. 추후 별도 전달
- 09_Popup_StageSelect: 뒤로가기 버튼만 있고 팝업 본문 그래픽은 미완성
- 게임2 별점 0개(빈 5칸) 이미지 없음
- 03 캐릭터 선택: 캐릭터 일러스트는 `img_Character_Placeholder`(회색 자리표시)이고, 배경도 추가 예정
- 이미지에 글자가 들어 있어 **글자 수정은 이미지 교체로만** 가능합니다 (폰트 정보 미포함)

---

## 7. 레이어 좌표표 (PSD에서 자동 추출)

- 표의 **위→아래 = 앞→뒤** 순서입니다. 첫 행이 가장 앞에 그려집니다.
- `x, y` = PSD 기준 왼쪽 위 좌표(px), `ux, uy` = Unity 가운데 기준 anchoredPosition
- `보임`: ● 기본으로 보임 / ○ 숨김(상태 변형)


### 01_Start.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_Start` | ● | 526 | 833 | 869 | 152 | 0 | -369 |
| `btn_Notice` | ● | 1547 | 100 | 257 | 104 | 716 | 388 |

### 02_Popup_ParentNotice.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_OK` | ● | 799 | 710 | 323 | 128 | 0 | -234 |
| `popup_ParentNotice` | ● | 409 | 90 | 1102 | 880 | 0 | 10 |
| `bg_Dim` | ● | 0 | 0 | 1920 | 1080 | 0 | 0 |

### 03_CharacterSelect.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_Go` | ● | 935 | 813 | 869 | 152 | 410 | -349 |
| `btn_Cancel` | ● | 696 | 813 | 223 | 152 | -152 | -349 |
| `Face_txt_Smart` | ● | 920 | 580 | 148 | 40 | 34 | -60 |
| `Face_txt_Bright` | ○ | 920 | 580 | 147 | 40 | 34 | -60 |
| `Face_txt_Careful` | ○ | 920 | 580 | 148 | 40 | 34 | -60 |
| `Face_btn_Prev` | ● | 839 | 583 | 29 | 34 | -106 | -60 |
| `Face_btn_Next` | ● | 1122 | 583 | 29 | 34 | 176 | -60 |
| `Face_card_bg` | ● | 764 | 456 | 462 | 232 | 35 | -32 |
| `Region_txt_Capital` | ● | 1449 | 580 | 111 | 40 | 544 | -60 |
| `Region_txt_Gangwon` | ○ | 1449 | 580 | 111 | 40 | 544 | -60 |
| `Region_txt_Honam` | ○ | 1449 | 580 | 111 | 39 | 544 | -60 |
| `Region_txt_Chungcheong` | ○ | 1449 | 580 | 111 | 40 | 544 | -60 |
| `Region_txt_Yeongnam` | ○ | 1450 | 580 | 110 | 40 | 545 | -60 |
| `Region_icon_Dropdown` | ● | 1635 | 591 | 26 | 18 | 688 | -60 |
| `Region_card_bg` | ● | 1274 | 456 | 462 | 232 | 545 | -32 |
| `img_Character_Placeholder` | ● | 120 | 392 | 523 | 568 | -578 | -136 |
| `bg_CharacterSelect` | ● | 0 | 0 | 1920 | 1080 | 0 | 0 |

### 04_Popup_RegionSelect.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_Done` | ● | 799 | 710 | 323 | 128 | 0 | -234 |
| `Capital_btn_Selected` | ● | 305 | 491 | 243 | 160 | -534 | -31 |
| `Capital_btn_Default` | ○ | 305 | 491 | 243 | 160 | -534 | -31 |
| `Honam_btn_Default` | ● | 572 | 491 | 243 | 160 | -266 | -31 |
| `Honam_btn_Selected` | ○ | 572 | 491 | 243 | 152 | -266 | -27 |
| `Chungcheong_btn_Default` | ● | 839 | 491 | 243 | 160 | 0 | -31 |
| `Chungcheong_btn_Selected` | ○ | 839 | 491 | 243 | 152 | 0 | -27 |
| `Gangwon_btn_Default` | ● | 1106 | 491 | 243 | 160 | 268 | -31 |
| `Gangwon_btn_Selected` | ○ | 1106 | 491 | 243 | 152 | 268 | -27 |
| `Yeongnam_btn_Default` | ● | 1373 | 491 | 243 | 160 | 534 | -31 |
| `Yeongnam_btn_Selected` | ○ | 1373 | 491 | 243 | 152 | 534 | -27 |
| `popup_RegionSelect` | ● | 151 | 90 | 1618 | 880 | 0 | 10 |
| `bg_Dim` | ● | 0 | 0 | 1920 | 1080 | 0 | 0 |

### 05_Popup_QuitConfirm.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_Continue` | ● | 962 | 710 | 323 | 128 | 164 | -234 |
| `btn_Quit` | ● | 622 | 710 | 323 | 128 | -176 | -234 |
| `popup_QuitConfirm` | ● | 409 | 90 | 1102 | 880 | 0 | 10 |
| `bg_Dim` | ● | 0 | 0 | 1920 | 1080 | 0 | 0 |

### 06_Story_Dialogue.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_Skip` | ● | 1548 | 122 | 257 | 104 | 716 | 366 |
| `Dialog_Narration` | ● | 121 | 802 | 1680 | 160 | 1 | -342 |
| `Dialog_StationStaff_WhatHappened` | ○ | 121 | 729 | 1680 | 232 | 1 | -305 |
| `Dialog_StationStaff_Emergency` | ○ | 121 | 729 | 1680 | 232 | 1 | -305 |
| `Dialog_Detective_LetsGo` | ○ | 121 | 729 | 1680 | 232 | 1 | -305 |

### 07_Map_Popup_DetectiveGuide.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_OK` | ● | 799 | 712 | 323 | 128 | 0 | -236 |
| `popup_DetectiveGuide` | ● | 151 | 92 | 1618 | 880 | 0 | 8 |

### 08_Map.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_Back` | ● | 117 | 102 | 103 | 104 | -792 | 386 |
| `btn_HowToPlay` | ● | 1537 | 102 | 266 | 104 | 710 | 386 |

### 09_Popup_StageSelect.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `btn_Back` | ● | 197 | 166 | 103 | 104 | -712 | 322 |

### 10_Game1_FindDanger.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `star3_3` | ○ | 826 | 886 | 270 | 96 | 1 | -394 |
| `star3_2` | ○ | 826 | 886 | 270 | 96 | 1 | -394 |
| `star3_1` | ○ | 826 | 886 | 270 | 96 | 1 | -394 |
| `title_Game1_FindDanger` | ● | 671 | 123 | 571 | 59 | -4 | 388 |
| `btn_Back` | ● | 118 | 102 | 103 | 104 | -790 | 386 |
| `btn_Hint` | ● | 1614 | 102 | 191 | 104 | 750 | 386 |
| `star3_0` | ● | 826 | 886 | 270 | 96 | 1 | -394 |

### 11_Game2_HelpPassengers.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `star5_5` | ○ | 751 | 885 | 418 | 96 | 0 | -393 |
| `star5_3` | ○ | 751 | 885 | 418 | 96 | 0 | -393 |
| `star5_4` | ○ | 751 | 885 | 418 | 96 | 0 | -393 |
| `star5_2` | ○ | 751 | 885 | 418 | 96 | 0 | -393 |
| `star5_1` | ○ | 751 | 885 | 418 | 96 | 0 | -393 |
| `title_Game2_HelpPassengers` | ● | 577 | 125 | 760 | 56 | -3 | 387 |
| `btn_Back` | ● | 117 | 102 | 103 | 104 | -792 | 386 |
| `btn_Hint` | ● | 1613 | 102 | 191 | 104 | 748 | 386 |

### 12_Popup_Hints_Game1.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `Common_btn_OK` | ● | 799 | 711 | 323 | 128 | 0 | -235 |
| `Hint1_popup_PassingThroughCrowd` | ● | 488 | 126 | 948 | 804 | 2 | 12 |
| `Hint2_popup_WaitingForTrain` | ○ | 488 | 126 | 948 | 804 | 2 | 12 |
| `Hint3_popup_Escalator` | ○ | 488 | 127 | 948 | 804 | 2 | 11 |

### 12_Popup_Hints_Game2.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `Common_btn_OK` | ● | 799 | 711 | 323 | 128 | 0 | -235 |
| `Hint1_popup_Alighting` | ● | 488 | 127 | 948 | 804 | 2 | 11 |
| `Hint2_popup_PlatformGap` | ○ | 488 | 126 | 948 | 804 | 2 | 12 |
| `Hint3_popup_HeavyLuggage` | ○ | 488 | 126 | 948 | 804 | 2 | 12 |

### 13_Popup_Results_Game1.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `Solved_btn_Done` | ● | 799 | 711 | 323 | 128 | 0 | -235 |
| `Solved_popup` | ● | 371 | 90 | 1178 | 881 | 0 | 10 |

### 13_Popup_Results_Game2.psd  (1920×1080)

| 레이어 | 보임 | x | y | w | h | ux | uy |
|---|:-:|--:|--:|--:|--:|--:|--:|
| `Solved_btn_Done` | ○ | 799 | 711 | 323 | 128 | 0 | -235 |
| `Solved_popup` | ○ | 371 | 89 | 1178 | 881 | 0 | 10 |
| `TryAgain_btn_Retry` | ○ | 969 | 710 | 323 | 128 | 170 | -234 |
| `TryAgain_btn_Quit` | ○ | 629 | 710 | 323 | 128 | -170 | -234 |
| `TryAgain_popup` | ○ | 371 | 89 | 1178 | 881 | 0 | 10 |
