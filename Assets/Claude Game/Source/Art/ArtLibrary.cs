using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// ArtLibrary — 교체 가능한 그림(캐릭터·배경·로고·글꼴)을 한 곳에서 불러온다.
//
// ■ 그림 바꾸는 방법 (코드 수정 없음)
//   Assets/Claude Game/UI Image/ 아래 정해진 이름으로 PNG 를 넣거나 덮어쓰면 끝.
//   (게임은 그림 목록 ArtRegistry 로 찾는다 — 에디터가 자동으로 만들어 주므로 폴더를 옮겨도 된다)
//   - 넣으면: 그 그림이 바로 쓰인다 (Play 중이면 지금 화면이 다시 그려짐 → ArtImportWatcher).
//   - 지우면: 코드로 그린 기본 화면으로 돌아간다 (캐릭터는 다른 탐정 그림으로 대체).
//   - 캐릭터는 배경이 투명한 PNG, 발이 그림 맨 아래에 닿게 잘라서 넣는다.
//
// ■ 슬롯 (파일 경로 = Assets/Claude Game/UI Image/<슬롯>.png — 그 자리에 없으면 같은 파일 이름을 어디서든 찾는다)
//   Characters/Detective0  똑똑탐정 (S01에서 고르는 1번)
//   Characters/Detective1  반짝탐정
//   Characters/Detective2  꼼꼼탐정
//   Characters/MainPage    메인 화면 고정 캐릭터 · 엄마 역할
//   Backgrounds/Title      메인 화면 배경 (없으면 하늘·역·기차를 코드로 그림)
//   Backgrounds/Map        역 지도 그림   (없으면 지도를 코드로 그림)
//   Backgrounds/Game       미니게임·엔딩 배경 (없으면 하늘·언덕을 코드로 그림)
//   UI/Logo                메인 화면 제목 로고 (없으면 글자로 씀)
//   Font/Font              모든 글자 글꼴 파일(.ttf/.otf) — 다음 Play 부터 적용 (없으면 맑은 고딕 등 OS 글꼴)
//   Font/TitleFont         게임 제목 글꼴 (지금: 나눔스퀘어라운드 ExtraBold = 게임 1·2 디자인 제목과 같은 글꼴)
//
// ■ 디자인 PSD (Design 클래스의 이름) — 레이어로 풀어서 쓴다 (Editor/PsdLayerExport → Art/DesignLayers)
//   01_Start 시작 화면 버튼 · 02 보호자 안내 · 07 탐정 활동 방법 · 03 탐정으로 변신 · 04 지역 고르기 · 05 그만두기 확인
//   06_Story_Dialogue 프롤로그 대사 상자 · 08_Map 지도 버튼 · 09 GAME OPEN 뒤로가기
//   10·11 미니게임 G01·G02 상단(제목·뒤로가기·힌트)·별 · 12_Popup_Hints_Game1·2 힌트 창
//   13_Popup_Results_Game1·2 게임별 결과 (성공 Solved_* · 게임2 실패 TryAgain_*).  PSD 가 없으면 코드로 그린 창을 쓴다.
//   "All sources" 폴더 = 디자이너가 전달한 기준 UI 세트(README_Unity.md): 같은 이름이 여러 폴더에 있으면 이쪽을 먼저 쓴다.
//
// ■ 코드에서 쓰는 법
//   var s = ArtLibrary.Sprite(ArtLibrary.Slot.TitleBackground);   // 없으면 null
//   ArtLibrary.Changed += 다시그리기;                              // 그림이 바뀌면 호출됨
// ─────────────────────────────────────────────────────────────────────────────
public static class ArtLibrary
{
    /// <summary>그림 목록(ArtRegistry)에서 UI Image 폴더 그림 경로의 앞부분</summary>
    public const string Folder = "Art";

    /// <summary>슬롯 이름 모음. 새 슬롯이 필요하면 여기에 추가하고 위 표에도 적는다.</summary>
    public static class Slot
    {
        public const string MainPage = "Characters/MainPage";
        public const string TitleBackground = "Backgrounds/Title";
        public const string MapBackground = "Backgrounds/Map";
        public const string GameBackground = "Backgrounds/Game";
        public const string Logo = "UI/Logo";
        public const string Font = "Font/Font";
        public const string TitleFont = "Font/TitleFont";

        /// <summary>고르는 탐정 3명: 0 똑똑 · 1 반짝 · 2 꼼꼼</summary>
        public static string Detective(int i) => "Characters/Detective" + Mathf.Clamp(i, 0, 2);

    }

    /// <summary>
    /// 디자인 그림 창 (1920×1080 한 장짜리 화면 그림) 의 파일 이름. Art 폴더 어디에 두어도 이름으로 찾는다 (ByName).
    /// 없으면 같은 화면을 코드로 그린다.
    /// </summary>
    public static class Design
    {
        public const string Start = "01_Start";                              // 메인 화면 UI 층 (시작하기 · 안내사항 버튼 그림)
        public const string ParentNotice = "02_Popup_ParentNotice";          // 보호자 안내사항 (시작하기 뒤 1번째)
        public const string DetectiveGuide = "07_Map_Popup_DetectiveGuide";  // 탐정 활동 방법 (2번째)
        public const string CharacterSelect = "03_CharacterSelect";          // 탐정으로 변신! (3번째, 탐정·지역 고르기)
        public const string RegionSelect = "04_Popup_RegionSelect";          // 활동 지역 고르기 (03 의 활동 지역 칸)
        public const string QuitConfirm = "05_Popup_QuitConfirm";            // 정말 그만두시겠어요? (03 의 취소)
        public const string StoryDialogue = "06_Story_Dialogue";             // 프롤로그 대사 상자 4개 + 건너뛰기
        public const string Map = "08_Map";                                  // 지도 화면 뒤로가기 · 게임 방법 버튼 (디자인 지도가 없을 때)
        // 디자인 지도: "<이름>_Smart" 에 지도 전체 + 똑똑탐정, "_Sparkle"·"_Careful" 에 그 탐정 그림 (Game/Main Page, DetectiveDesign)
        public const string MapDetective = "Map";
        public const string StageSelect = "09_Popup_StageSelect";            // GAME OPEN 창의 뒤로가기 (게임별 창이 없을 때)
        // 게임1 시작 전 사건 안내 카드: "<이름>_Smart" 에 카드 본체 + 똑똑탐정, "_Sparkle"·"_Careful" 에 그 탐정 그림만 (Game/Game map/NO.2 platform)
        public const string StageSelectGame1 = "Popup_StageSelect_Game1";
        // 게임2(1번 승강장) 시작 전 사건 안내 카드: 같은 방식 — "_Smart" 에 카드 본체 + 똑똑탐정, "_Sparkle"·"_Careful" 에 그 탐정 그림만 (Game/Game map/Platform One)
        public const string StageSelectGame2 = "Popup_StageSelect_Game2";
        public const string Game1Map = "Game1_FindDanger";                   // G01 새 화면: 배경 + 승강장 그림(bg_Map) + 제목·뒤로가기·힌트·별 3칸 (Game/Game map/NO.1 platform)
        public const string Game1Hud = "10_Game1_FindDanger";                // G01 예전 화면: 제목·뒤로가기·힌트 버튼·별 3칸 (Game1Map 이 없을 때)
        public const string Game2Hud = "11_Game2_HelpPassengers";            // G02 제목·뒤로가기·힌트 버튼·별 5칸
        public const string ClearGame1 = "Popup_Clear_Game1";                // 11 정답 칭찬 카드 (Platform two): 뛰기·에스컬레이터·노란선 카드 + [다음] — 게임2도 본문만 바꿔 씀
        public const string Game2Bg = "MG_2_BG";                             // G02 승강장 배경 (Game/Citizen/Mini game2): 하늘·선로 · 앞 승강장 · 지붕 기둥
        public const string Game2Train = "MG_2_BG_Train";                    // G02 열차 그림 BG_Train (앞머리 왼쪽)
        public const string Game2Cards = "MG_2_Card";                        // G02 선택지 그림: MG_2_n-1 안전 · MG_2_n-2 위험
        public const string Game1Hints = "12_Popup_Hints_Game1";             // G01 힌트 창 3장
        public const string Game2Hints = "12_Popup_Hints_Game2";             // G02 힌트 창 3장
        public const string Results1 = "13_Popup_Results_Game1";             // G01 결과 (성공 Solved_*)
        public const string Results2 = "13_Popup_Results_Game2";             // G02 결과 (성공 Solved_* / 실패 TryAgain_*)
    }

    /// <summary>그림이 추가·교체·삭제되었을 때 (Play 중 에디터에서) 호출된다.</summary>
    public static event Action Changed;

    // ============================================================ 그림 찾기
    // 그림은 그림 목록(ArtRegistry, 에디터가 자동으로 만듦)에서 경로 또는 파일 이름으로 찾는다.
    // ByName("03_CharacterSelect") 처럼 파일 이름(확장자 없이)만으로도 찾을 수 있어 폴더를 옮겨도 동작한다.

    static string FileName(string path) => path.Substring(path.LastIndexOf('/') + 1);

    // 만든 스프라이트 보관. Play 를 다시 시작하면 파괴되므로 꺼낼 때마다 Unity null 인지 확인한다.
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    /// <summary>목록 경로(확장자 없이)의 그림 → 스프라이트 (없으면 null)</summary>
    static Sprite Load(string resPath, bool pivotAtFeet)
    {
        string key = resPath + (pivotAtFeet ? "#feet" : "");
        if (cache.TryGetValue(key, out var cached) && cached != null) return cached;
        var tex = ArtRegistry.Get<Texture2D>(resPath);
        if (tex == null) { cache.Remove(key); return null; }
        var s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
            pivotAtFeet ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f), 100f);
        s.name = FileName(resPath);
        cache[key] = s;
        return s;
    }

    /// <summary>
    /// 슬롯 그림을 스프라이트로 돌려준다. 파일이 없으면 null.
    /// 정해진 경로에 없으면 같은 파일 이름을 Art 폴더 전체에서 찾는다 (폴더를 옮겨도 동작).
    /// pivotAtFeet = true 면 피벗이 그림 아래 가운데(캐릭터 발밑), 아니면 가운데.
    /// </summary>
    public static Sprite Sprite(string slot, bool pivotAtFeet = false)
        => Load(Folder + "/" + slot, pivotAtFeet) ?? ByName(FileName(slot), pivotAtFeet);

    /// <summary>슬롯에 그림 파일이 있는지</summary>
    public static bool Has(string slot) => Sprite(slot) != null;

    /// <summary>UI Image 폴더 어디에 있든 파일 이름(확장자 없이)이 같은 그림. 없으면 null.</summary>
    public static Sprite ByName(string fileName, bool pivotAtFeet = false)
    {
        string path = FindPath(fileName);
        return path != null ? Load(path, pivotAtFeet) : null;
    }

    /// <summary>
    /// 목록에서 파일 이름이 같은 UI Image 경로. 같은 이름이 여러 폴더에 있으면 "All sources"(디자이너 기준 세트)를 먼저.
    /// </summary>
    static string FindPath(string fileName)
    {
        string other = null;
        foreach (var p in ArtRegistry.Paths)
        {
            if (!p.StartsWith(Folder + "/") || FileName(p) != fileName) continue;
            if (p.Contains("/All sources/")) return p;
            if (other == null) other = p;
        }
        return other;
    }

    /// <summary>글꼴 슬롯 (정해진 경로 → 없으면 같은 파일 이름). 없으면 null.</summary>
    static Font LoadFont(string slot)
    {
        var f = ArtRegistry.Get<Font>(Folder + "/" + slot);
        if (f != null) return f;
        string path = FindPath(FileName(slot));
        return path != null ? ArtRegistry.Get<Font>(path) : null;
    }

    /// <summary>소리 파일(mp3·wav·ogg) — 게임 폴더 어디에 있든 파일 이름(확장자 없이)으로 찾는다. 없으면 null. (Audio/Bgm)</summary>
    public static AudioClip Clip(string fileName)
    {
        string path = FindPath(fileName);
        return path != null ? ArtRegistry.Get<AudioClip>(path) : null;
    }

    /// <summary>Font/Font 모든 글자 글꼴 (없으면 null → OS 글꼴)</summary>
    public static Font Font() => LoadFont(Slot.Font);

    /// <summary>Font/TitleFont 게임 제목 글꼴 (없으면 null → 기본 글꼴을 두껍게 써서 비슷하게)</summary>
    public static Font TitleFont() => LoadFont(Slot.TitleFont);

    /// <summary>
    /// 보관한 그림과 색인을 버리고 Changed 를 알린다. ArtImportWatcher(에디터)가 Art 폴더 변화를 감지하면 부른다.
    /// </summary>
    public static void NotifyChanged()
    {
        // 예전 스프라이트는 파괴하지 않는다: 다시 그리지 않는 화면(미니게임 등)이 아직 쓰고 있을 수 있음
        cache.Clear();
        ArtRegistry.Reload();
        Changed?.Invoke();
    }
}
