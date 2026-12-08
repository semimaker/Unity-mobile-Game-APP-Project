using UnityEngine.UI;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// MiniGame — 세 미니게임(G01·G02·G04)이 공통으로 상속하는 바탕 클래스.
//
// ■ 모든 미니게임이 자동으로 갖는 것
//   시작   사건 안내 카드 (장소 · 탐정 말풍선 · 사건 목표 · 게임 방법 3단계 · [출동!])   → MiniGame.UI.cs
//   위쪽   뒤로가기 · 제목 · [힌트] · 제한 시간 1:00 (20초부터 빨강) · 결정 시간 기차 게이지 → MiniGame.Header.cs
//   아래   별 진행 표시
//   힌트   자동 1단계(오답 2번 또는 결정 시간 절반 동안 진행 없음) · 2단계(오답 3번)
//          결정 시간(10초)이 지나면 가장 강한 힌트 (대신 풀어 주지는 않음)
//   끝     성공 → "사건 해결!" 클립보드 / 시간 초과 → "다시 해볼까요?" 클립보드
//   기록   문제 수 · 힌트 없이 성공 · 첫 시도 정답 · 플레이 시간 (GameState.Record)
//
// ■ 새 미니게임 만들기
//   1) class G05Xxx : MiniGame 을 만들고 아래를 채운다
//        Title / Guide               제목 · 아래 기본 안내 자막
//        Build()                     게임 화면 그리기 (area 안에 1920×880 기준으로)
//        ApplyHint(level)            힌트 1·2단계 보여 주기
//        (선택) HintText · DecisionTime · OnDecisionTimeout
//        (선택) 디자인 PSD: HudDesign(제목·뒤로가기·힌트·별 starN_k) · HintDesign + HintLayer(힌트 창 그림)
//   2) 진행할 때 부르는 함수
//        NewProblem → (오답) RegisterWrong / (진행) RegisterProgress → ProblemSolved 또는 ProblemMissed
//        Praise(칭찬, 수칙) · SetStars(개수) · AddTime(초) · 모두 끝나면 Complete() (잠깐 뒤에 → CompleteAfter(초))
//        힌트 표시는 hintObjs 에 넣어 두면 ClearHints() 가 한 번에 지운다 (공통)
//   3) MiniGameLauncher.StartGame 의 switch 에 추가하고, GameState 문구 표에 한 칸씩 추가한다.
// ─────────────────────────────────────────────────────────────────────────────
public abstract partial class MiniGame : MonoBehaviour
{
    /// <summary>게임 하나를 깨야 하는 제한 시간 (1분). 사건 안내 카드를 닫으면 흐르기 시작한다.</summary>
    public const float TimeLimit = 60f;
    float gameLeft = TimeLimit;
    bool timerStarted;
    Text timerText;
    RectTransform timerBox;

    protected GameManager gm;
    protected RectTransform root;
    protected RectTransform area;      // 헤더 아래 게임 영역 (1920 × 880, 가운데 기준)
    static readonly Vector2 AreaSize = new Vector2(1920, 880);
    const float AreaTop = 205f;        // 제목·뒤로가기·힌트 줄 아래부터
    protected int index;

    protected bool guideMode;          // 시간 종료 후 정답 안내 모드
    protected bool finished;
    protected bool busy;               // 연출 중 입력 잠금

    // 힌트 (문제 단위)
    protected int wrongCount;
    protected float idleTime;
    protected int hintLevel;
    protected bool problemHintUsed;
    protected bool problemHadWrong;

    protected RectTransform progressRoot;
    protected Text progressText;
    Text[] stars;
    Image decisionBar;
    const float DecisionBarWidth = 150f;

    GameRecord rec;
    float startTime;

    /// <summary>화면 위 제목 (예: "위험 행동을 찾아보자!")</summary>
    public abstract string Title { get; }
    /// <summary>하단 기본 안내 자막</summary>
    public abstract string Guide { get; }

    /// <summary>[힌트] 버튼을 눌렀을 때 포스트잇에 보여 줄 문구 (지금 풀고 있는 문제에 맞게 바꿔 쓸 수 있음)</summary>
    protected virtual string HintText => GameState.HintFallback[index];

    // ------------------------------------------------------------ 디자인 PSD (있는 게임만, 없으면 코드로 그림)
    /// <summary>위쪽 제목·뒤로가기·힌트 버튼·아래 별 디자인 PSD 이름 (예: 10_Game1_FindDanger). null = 코드로 그림.</summary>
    protected virtual string HudDesign => null;
    /// <summary>힌트 창 디자인 PSD 이름 (예: 12_Popup_Hints_Game1). null = 코드 포스트잇(HintText).</summary>
    protected virtual string HintDesign => null;
    /// <summary>시작 전 사건 안내 카드 디자인 이름 (파일은 "<이름>_Smart/_Sparkle/_Careful"). null 이면 코드로 그린 카드.</summary>
    protected virtual string IntroDesign => null;
    /// <summary>위쪽 제목을 대신할 그림 파일 이름 (없으면 HUD 디자인의 제목 그림 그대로) · 그 높이 (UI 픽셀)</summary>
    protected virtual string TitleArt => null;
    protected virtual float TitleArtHeight => 130f;
    /// <summary>
    /// 이번에 보여 줄 힌트 레이어 이름 (shownCount = 이 게임에서 힌트를 연 횟수, 0부터).
    /// null 을 돌려주면 그 상황에 맞는 그림이 없으므로 코드 포스트잇(HintText)을 보여 준다.
    /// </summary>
    protected virtual string HintLayer(int shownCount) => null;

    /// <summary>게임 화면 그리기 (area 안, 1920×880 기준). Begin 이 머리줄을 만든 다음 부른다.</summary>
    protected abstract void Build();
    /// <summary>1: 정답 주변 반짝임, 2: 정답 위치/순서 직접 안내</summary>
    protected abstract void ApplyHint(int level);

    /// <summary>게임 시작 (MiniGameLauncher 가 부름): 머리줄 · Build · 안내 카드 · 타이머 준비</summary>
    public void Begin(GameManager manager, RectTransform screen, int gameIndex)
    {
        gm = manager;
        root = screen;
        index = gameIndex;
        startTime = Time.realtimeSinceStartup;
        if (GameState.Record != null)
        {
            // 미니게임 도중 나가면 그 미니게임 진행만 초기화 → 다시 시작할 때 기록도 새로
            GameState.Record.games[index] = new GameRecord { game = GameState.GameIds[index] };
            rec = GameState.Record.games[index];
        }
        BuildHeader();
        // 게임 영역: 1920 × 880 고정 크기로 제목(위쪽 200) 바로 아래에 붙이고,
        // 화면이 1080보다 낮거나 좁으면 통째로 줄여서 제목·별과 겹치지 않게 한다.
        area = UIKit.Rect(root, "Area").Place(new Vector2(0, -AreaTop), AreaSize, new Vector2(0.5f, 1));
        area.pivot = new Vector2(0.5f, 1);
        area.anchoredPosition = new Vector2(0, -AreaTop);
        area.gameObject.AddComponent<FitArea>().Setup(AreaSize, AreaTop);
        Build();
        gm.ClearSubtitle(); // 사건 안내 카드를 보는 동안에는 아래 자막을 숨김
        ShowIntro();
    }

    // ------------------------------------------------------------ 힌트/기록 헬퍼
    /// <summary>오답: 짧은 흔들림 + 부드러운 효과음 (게임은 끝나지 않음)</summary>
    protected void RegisterWrong(RectTransform shakeTarget = null)
    {
        wrongCount++;
        problemHadWrong = true;
        Sfx.Play(Sfx.Wrong, 0.45f);
        if (shakeTarget != null) StartCoroutine(UIKit.Shake(shakeTarget));
        if (!busy && !guideMode) CheckHint();
    }

    /// <summary>진행이 있었음 → 무진행 타이머 초기화</summary>
    protected void RegisterProgress() => idleTime = 0;

    /// <summary>힌트 단계만 초기화 (같은 문제 안에서 다음 단계로 넘어갈 때)</summary>
    protected void ResetHintState(bool resetWrong = true)
    {
        if (resetWrong) wrongCount = 0;
        decisionLeft = DecisionTime; // 다음 결정을 위한 시간 새로 시작
        idleTime = 0;
        hintLevel = 0;
    }

    /// <summary>새 문제 시작</summary>
    protected void NewProblem(bool resetWrong = true)
    {
        ResetHintState(resetWrong);
        problemHintUsed = guideMode;
        problemHadWrong = false;
    }

    /// <summary>문제 해결 기록</summary>
    protected void ProblemSolved(bool assisted = false)
    {
        if (rec == null) return;
        rec.problems++;
        bool hinted = problemHintUsed || assisted;
        if (!hinted) rec.hintFree++;
        if (!hinted && !problemHadWrong) rec.firstTry++;
    }

    /// <summary>문제를 틀린 채 넘어감 (G02 오답 안내)</summary>
    protected void ProblemMissed()
    {
        if (rec != null) rec.problems++;
    }

    /// <summary>정답 피드백: 효과음 + 칭찬 문구, 이어서 안전수칙 한 줄 안내</summary>
    protected void Praise(string praise, string rule)
    {
        Sfx.Play(Sfx.Correct, 0.7f);
        gm.Toast(praise);
        if (!string.IsNullOrEmpty(rule)) StartCoroutine(UIKit.Delay(0.3f, () => { if (gm != null) gm.Say(rule); }));
    }

    /// <summary>글자 진행 표시 (빈 글자면 숨김)</summary>
    protected void SetProgress(string s)
    {
        if (progressText != null) progressText.text = s;
        if (progressRoot != null) progressRoot.gameObject.SetActive(!string.IsNullOrEmpty(s));
    }

    /// <summary>sec 초 뒤에 Complete (마지막 칭찬·탑승 장면을 잠깐 보여 준 다음 결과창)</summary>
    protected void CompleteAfter(float sec) => StartCoroutine(UIKit.Delay(sec, Complete));

    /// <summary>게임 클리어: 기록 저장 후 "사건 해결!" 결과창 (한 번만 실행)</summary>
    protected void Complete()
    {
        if (finished) return;
        finished = true;
        if (rec != null)
        {
            rec.completed = true;
            rec.seconds = Time.realtimeSinceStartup - startTime;
        }
        gm.ShowCompletePopup(index);
    }

    /// <summary>
    /// 뒤로가기 (디자인·코드 HUD 공통, 세 게임 모두): 먼저 "잠깐 멈췄어요" 창으로 게임을 멈추고
    /// [계속하기] 이어서 · [다시하기] 이 게임 처음부터 · [그만두기] → 05 "정말 그만두시겠어요?" 확인 뒤 지도로
    /// </summary>
    void AskExit()
    {
        if (finished) return;
        gm.PauseMenu(RestartGame, QuitToMap);
    }

    /// <summary>[다시하기]: 이 게임 기록을 비우고 처음(사건 안내 카드)부터 다시</summary>
    void RestartGame()
    {
        if (finished) return;
        finished = true;
        if (GameState.Record != null)
            GameState.Record.games[index] = new GameRecord { game = GameState.GameIds[index] };
        Sfx.StopLoop();
        gm.StartGame(index);
    }

    /// <summary>이 게임 기록을 비우고 지도(08_Map)로. 05 확인에서 [그만두기]를 누르면 여기로</summary>
    void QuitToMap()
    {
        if (finished) return;
        if (GameState.Record != null)
            GameState.Record.games[index] = new GameRecord { game = GameState.GameIds[index] };
        gm.ExitGame();
    }

    /// <summary>힌트용 반짝임 (부모 기준 위치)</summary>
    protected Image Sparkle(Transform parent, Vector2 pos, float size, bool sound = true)
    {
        var g = UIKit.Img(parent, Pal.Yellow.A(0.9f), UIKit.Glow, "HintSparkle");
        g.rectTransform.Place(pos, new Vector2(size, size));
        var p = g.Add<UIPulse>();
        p.amount = 0.15f;
        p.speed = 6f;
        var b = g.Add<UIBlink>();
        b.min = 0.35f;
        b.speed = 6f;
        var star = UIKit.StarShape(g.transform, Color.white, Vector2.zero, size * 0.3f);
        star.Add<UISpin>().speed = 120;
        if (sound) Sfx.Play(Sfx.Sparkle, 0.4f);
        return g;
    }

    /// <summary>힌트용 위치 동그라미</summary>
    protected Image HintRing(Transform parent, Vector2 pos, float size, Color? c = null)
    {
        var r = UIKit.Img(parent, c ?? Pal.Orange, UIKit.Ring, "HintRing");
        r.rectTransform.Place(pos, new Vector2(size, size));
        r.Add<UIBlink>().min = 0.4f;
        r.Add<UIPulse>().amount = 0.06f;
        return r;
    }
}
