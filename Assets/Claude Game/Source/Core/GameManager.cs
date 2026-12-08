using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>지금 보이는 화면</summary>
public enum Scr { None, S00, Notice, S01, Prologue, Map, Game, Ending } // Notice = 시작하기 뒤 안내 창들

// ─────────────────────────────────────────────────────────────────────────────
// GameManager — "출동! 칙칙폭폭 안전탐정" 의 전체 흐름을 관리하는 단 하나의 관리자.
//
// ■ 게임 흐름
//   S00 메인 → S01 탐정 고르기 → P01~P04 프롤로그 → M01 역 지도 → G01~G04 미니게임 (4번 반복) → E01 엔딩
//
// ■ 씬 설정이 필요 없다
//   게임 씬(Assets/Scenes/MainGame.unity)에서 Play 를 누르면 Boot() 가 GameManager 를 자동으로 만들고, 화면(UI)은 모두 코드로 만든다.
//   다른 씬(그림 확인용 디자인 씬)에서 Play 하면 게임이 켜지지 않아 그 씬 그대로 볼 수 있다.
//
// ■ GameManager 는 기능별 파일로 나뉘어 있다 (partial class — 모두 같은 클래스)
//   Core/                    GameManager.cs (← 이 파일: 부팅 · 화면 전환 · 매 프레임 · 그림 교체 반영)
//                            GameManager.Input.cs (Enter 키 = 기본 버튼 · 무입력 복귀)
//                            GameManager.Overlay.cs (팝업 · 안내 자막 · 토스트) · GameManager.DesignPopups.cs (디자이너 PSD 팝업)
//   Screens/Title/           TitleScreen.cs — S00 메인 + 설정
//   Screens/CharacterSelect/ CharacterSelectScreen.cs — S01 탐정 고르기
//   Screens/Prologue/        PrologueScreen.cs — P01~P04 프롤로그
//   Screens/Map/             MapScreen.cs (M01 지도 화면 UI) · MapScreen.Popups.cs (GAME OPEN·게임 방법)
//                            MapWorld.cs (역 지도 월드: 지도·길·플레이어·카메라·걷기)
//   Screens/Ending/          EndingScreen.cs — E01 엔딩
//   UI/Components/           GameBackdrop.cs — 게임·엔딩 화면 공통 배경
//   MiniGames/Common/        MiniGameLauncher.cs — 미니게임 시작·해결 처리
//
// ■ UI 층 (아래 → 위): Screens(화면) → Popups(팝업) → Toasts(토스트) → Subtitle(자막)
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager : MonoBehaviour
{
    /// <summary>어디서나 GameManager.I 로 접근</summary>
    public static GameManager I { get; private set; }

    // ============================================================ 정책 값 (기획에 따라 조정)
    public const float IdleWarnSeconds = 90f;          // 이 시간 동안 입력이 없으면 "계속할까요?"
    public const float IdleResetSeconds = 10f;         // 그 뒤로도 입력이 없으면 메인 화면으로
    public const float EndingAutoReturnSeconds = 60f;  // 엔딩 화면에서 자동으로 메인으로 돌아가는 시간

    // ============================================================ 화면 상태
    Canvas canvas;
    RectTransform screenLayer, popupLayer, toastLayer, subtitleLayer;
    GameObject screenGO;                                // 지금 화면의 루트
    readonly List<GameObject> popups = new List<GameObject>();

    public Scr Current { get; private set; }
    public float CanvasScale => canvas != null ? canvas.scaleFactor : 1f;

    float idleTimer, endingIdle;
    GameObject idlePopup;

    // ============================================================ 부팅
    /// <summary>
    /// 게임이 실행되는 씬 이름 = Assets/Scenes/MainGame.unity.
    /// 다른 씬(Assets/Scenes/UI_Preview 의 디자인 확인용 씬)에서 Play 하면 게임이 켜지지 않는다.
    /// 씬 이름을 바꾸면 여기도 같이 바꿀 것.
    /// </summary>
    public const string GameSceneName = "MainGame";

    /// <summary>Play 를 누르면 Unity 가 자동으로 부름: MainGame 씬이면 GameManager 를 만들어 게임 시작 (씬에 이미 있으면 만들지 않음)</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
#if UNITY_EDITOR
        Debug.Log($"[Korail UI R5] 화면 정리 수정본 / 씬: {SceneManager.GetActiveScene().name} / 프로젝트: {Application.dataPath}");
#endif
        if (SceneManager.GetActiveScene().name != GameSceneName) return;
        if (I != null || FindAnyObjectByType<GameManager>() != null) return;
        new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        Sfx.Init(gameObject);
        Bgm.Init(gameObject); // 배경음악 (Game 폴더의 BGM_Main 파일, 지도 왼쪽 아래 확성기로 켜고 끔)
        GameSettings.Load();
        SetupWorld();        // Screens/Map/MapWorld.cs
        SetupEventSystem();
        SetupCanvas();
        ArtLibrary.Changed += OnArtChanged;
        ShowS00();
#if UNITY_EDITOR
        Debug.Log("[Korail UI R5] 시작 화면(배경·캐릭터 복원) 생성 완료. 노란 삼각형/승강장 잠금/지도 진입 안내 없음.");
#endif
    }

    void OnDestroy()
    {
        ArtLibrary.Changed -= OnArtChanged;
        if (I == this) I = null;
    }

    /// <summary>클릭·터치를 받기 위한 EventSystem (없으면 만든다)</summary>
    void SetupEventSystem()
    {
        var es = FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            var go = new GameObject("EventSystem");
            es = go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        // 방향키는 화면 기능(S01 탐정 바꾸기 등)에 쓰므로 방향키로 버튼을 고르는 기능은 끈다
        es.sendNavigationEvents = false;
    }

    /// <summary>1920×1080 기준으로 늘었다 줄었다 하는 UI 캔버스 + 4개 층</summary>
    void SetupCanvas()
    {
        var go = new GameObject("SafetyDetectiveUI", typeof(RectTransform));
        go.layer = 5; // UI
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        screenLayer = UIKit.Rect(go.transform, "Screens").Stretch();
        popupLayer = UIKit.Rect(go.transform, "Popups").Stretch();
        toastLayer = UIKit.Rect(go.transform, "Toasts").Stretch();
        subtitleLayer = UIKit.Rect(go.transform, "Subtitle").Stretch();
        BuildSubtitle();
    }

    // ============================================================ 화면 전환
    /// <summary>
    /// 이전 화면과 팝업을 모두 지우고 새 화면 루트를 만든다. 모든 Show○○() 가 맨 처음에 부른다.
    /// bg: 바탕색 (null = 투명 → 뒤의 역 지도 월드가 보임). Pal.Bg 이면 공통 배경(Backdrop)을 깐다.
    /// </summary>
    RectTransform NewScreen(Scr s, Color? bg)
    {
        CloseAllPopups();
        if (screenGO != null) Destroy(screenGO);
        Sfx.StopLoop();
        Current = s;
        var rt = UIKit.Rect(screenLayer, s.ToString()).Stretch();
        if (bg.HasValue)
        {
            var im = UIKit.Img(rt, bg.Value, null, "Background");
            im.rectTransform.Stretch();
            im.raycastTarget = true; // 뒤의 월드를 누르지 못하게
            if (bg.Value == Pal.Bg) BuildSkyBackdrop(rt);
        }
        screenGO = rt.gameObject;
        spotUIs.Clear();
        idleTimer = endingIdle = 0;
        ClearSubtitle();
        UpdateWorldInput();
        return rt;
    }

    /// <summary>지도 화면에서 팝업이 없을 때만 마우스 휠로 지도 확대·축소</summary>
    void UpdateWorldInput()
    {
        if (follow != null) follow.AllowZoomInput = Current == Scr.Map && !PopupOpen;
    }

    /// <summary>
    /// Art 폴더 그림이 바뀌었을 때 (ArtImportWatcher → ArtLibrary.Changed).
    /// 지도·자막 얼굴을 새 그림으로 바꾸고, 지금 화면을 다시 그린다.
    /// 미니게임·엔딩 도중에는 진행이 끊기지 않도록 다음 화면부터 적용한다.
    /// </summary>
    void OnArtChanged()
    {
        Bgm.Refresh();       // 음악 파일을 새로 넣었으면 바로 재생
        RebuildWorldArt();
        RefreshMascot(true);
        switch (Current)
        {
            case Scr.S00: ShowS00(); break;
            case Scr.Notice: StartPreEntry(); break;
            case Scr.S01: ShowS01(); break;
            case Scr.Prologue: ShowPrologue(); break;
            case Scr.Map: ShowMap(); break;
            default: Toast("새 그림은 다음 화면부터 보여요"); break;
        }
    }

    // ============================================================ 매 프레임
    void Update()
    {
        UpdateSubtitle();
        UpdateIdle();

        // Esc: 설정 창이 열려 있으면 닫기
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && settingsPopup != null)
            ClosePopup(settingsPopup);

        HandleDefaultKeys();

        switch (Current)
        {
            case Scr.S01: UpdateS01Keys(); break;
            case Scr.Prologue: UpdatePrologueKeys(); break;
            case Scr.Map: UpdateMap(); break;
        }
    }

    // ============================================================ 공용 도우미
    /// <summary>초 → "mm:ss" (미니게임 타이머 표시)</summary>
    public static string FormatTime(float sec)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(sec));
        return $"{s / 60:00}:{s % 60:00}";
    }
}
