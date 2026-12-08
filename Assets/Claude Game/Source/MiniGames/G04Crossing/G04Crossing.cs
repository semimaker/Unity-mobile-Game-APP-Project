using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [G04] 건널목 건너 목적지 가기 (지도 북동 · 건널목, 9 × 7 격자)
//
//   탐정과 아이가 함께 한 칸씩 이동(↑↓←→ 키 또는 화면 방향 버튼)해 엄마 손을 잡고,
//   함께 건널목을 건너 목적지에 도착한다.
//   건널목 경보는 진행 중 한 번 울린다. 경보 중 건널목에 들어가거나 엄마 없이 도착하면 처음부터 다시.
//
//   파일:  G04Crossing.cs          격자 설정 · 캐릭터 위치/상태 · 시작
//          G04Crossing.Map.cs      격자 맵 그리기
//          G04Crossing.Control.cs  이동 입력 + 건널목 신호
//          G04Crossing.Result.cs   도착·실패 판정 + 결과 그림 + 힌트
//          G04Crossing.Chest.cs    여유 칸의 보물상자 (다음 단계: 열면 안전 수칙 창)
// ─────────────────────────────────────────────────────────────────────────────
public partial class G04Crossing : MiniGame
{
    public override string Title => "건널목을 안전하게 건너자!";
    public override string Guide => "엄마는 멀리 있어요! 길을 찾아 엄마에게 가요.";

    /// <summary>미로를 걸어가는 게임이라 한 단계(엄마 찾기 / 건너기)에 시간을 더 줌</summary>
    protected override float DecisionTime => Mathf.Max(15f, GameState.DecisionSeconds * 2f);

    const int W = 9, H = 7;
    const float Cell = 92f;
    static readonly Vector2 GridPos = new Vector2(-220, 20); // 시안(Crossing game.png)처럼 왼쪽 큰 게임판 · 오른쪽 조작

    // . 바닥, X 장애물, = 선로, C 건널목, P 신호기(통과 불가), D 목적지
    // 엄마를 찾기 어렵도록 화분·벽을 놓은 미로 (엄마는 오른쪽 위 구석, 장애물 19개).
    // 막다른 길은 많지만 정답 길이는 27칸(엄마 옆 16 + 건널목 앞 6 + 건너서 도착 5)이라 1분 안에 충분히 갈 수 있다.
    // 바꿀 때는 출발(1,0)→엄마 옆(7,0), 엄마와 → 건널목 앞(4,3), 건널목(4,4) → 도착(6,6) 길이 모두 이어져 있어야 한다.
    static readonly string[] Layout =
    {
        "..X...X..",
        ".XX.X.X.X",
        "....X....",
        "X.XP..XX.",
        "====C====",
        ".X.X.P.X.",
        "X.XX..D.X",
    };

    static readonly Vector2Int Start = new Vector2Int(1, 0); // 맨 왼쪽 위에서 오른쪽으로 한 칸
    static readonly Vector2Int MomStart = new Vector2Int(8, 0);
    static readonly Vector2Int Crossing = new Vector2Int(4, 4);
    static readonly Vector2Int Approach = new Vector2Int(4, 3);
    static readonly Vector2Int Dest = new Vector2Int(6, 6);

    static readonly Vector2Int[] Dirs = { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right }; // 화면 기준: down = 위쪽 행

    Vector2Int det, kid, mom;
    bool momWith;
    bool signalUsed;
    bool alarm;
    bool tipNearTrack, tipCrossed; // 상황별 안전 안내를 한 번씩만
    Coroutine signalRoutine;

    RectTransform grid, actors, hintLayer, pathLayer;
    readonly Dictionary<Vector2Int, Image> pathDots = new Dictionary<Vector2Int, Image>();
    RectTransform detRt, kidRt, momRt;
    int detFacing = CharacterArt.Down;
    RectTransform barrierTop, barrierBottom, train;
    readonly List<Image> signalLights = new List<Image>();
    Button handBtn;
    readonly Dictionary<Vector2Int, Button> padBtns = new Dictionary<Vector2Int, Button>();

    /// <summary>게임 화면: 격자 지도 + 오른쪽 안내 카드·방향 버튼 (시안에 범례는 없음)</summary>
    protected override void Build()
    {
        BuildGrid();
        BuildPad();
        ResetBoard();
    }

    char At(Vector2Int c) => Layout[c.y][c.x];

    Vector2 CellPos(Vector2Int c) => new Vector2((c.x - (W - 1) / 2f) * Cell, ((H - 1) / 2f - c.y) * Cell);

    /// <summary>그 칸으로 걸어갈 수 있는지 (격자 안 · 벽 아님)</summary>
    bool Walkable(Vector2Int c)
    {
        if (c.x < 0 || c.y < 0 || c.x >= W || c.y >= H) return false;
        char t = At(c);
        return t == '.' || t == 'C' || t == 'D';
    }

    // ------------------------------------------------------------ 상태
    void ResetBoard()
    {
        if (signalRoutine != null) StopCoroutine(signalRoutine);
        signalRoutine = null;
        alarm = false;
        signalUsed = false;
        tipNearTrack = false;
        tipCrossed = false;
        Sfx.StopLoop();
        barrierTop.localRotation = Quaternion.Euler(0, 0, 80);
        barrierBottom.localRotation = Quaternion.Euler(0, 0, 80);
        train.anchoredPosition = new Vector2(-W * Cell, CellPos(Crossing).y);
        SetLights(false);

        det = Start;
        kid = Start;
        mom = MomStart;
        momWith = false;
        ClearMomTalk(); // 다시하기: 남아 있던 엄마 말풍선 지움 (Talk.cs)
        detFacing = CharacterArt.Down;
        actors.ClearChildren();
        momRt = CharacterArt.BuildMom(actors, Cell * 0.95f);
        // 머리 위 흰 이름표 (시안)
        var tag = DS.Flat(momRt, Color.white, new Vector2(0, Cell * 0.6f), new Vector2(60, 28), 14, "MomTag");
        DS.T(tag.transform, "엄마", 19, Pal.Hex("98735D"), Vector2.zero, new Vector2(60, 28));
        kidRt = CharacterArt.Build(actors, Cell * 0.72f, -1, CharacterArt.Down, CharacterArt.KidTint, "Kid");
        detRt = CharacterArt.Build(actors, Cell * 0.9f, GameState.Character, CharacterArt.Down, null, "Detective");
        PlaceActors(true);
        NewProblem();
        ClearHints();
        ClearPathDots();
        RefreshPathDots(); // 처음부터 출발지 → 엄마까지 길 안내 점
        UpdateUI();
    }

    /// <summary>탐정·아이·엄마를 현재 칸 위치로 옮김 (instant = 바로, 아니면 부드럽게)</summary>
    void PlaceActors(bool instant)
    {
        Vector2 kidOffset = kid == det ? new Vector2(24, -10) : Vector2.zero;
        Vector2 detOffset = kid == det ? new Vector2(-14, 4) : Vector2.zero;
        Put(detRt, CellPos(det) + detOffset, instant);
        Put(kidRt, CellPos(kid) + kidOffset + new Vector2(0, -8), instant);
        Put(momRt, CellPos(mom) + (momWith ? new Vector2(0, 4) : Vector2.zero), instant);
    }

    /// <summary>그림 하나를 pos 로 옮김 (instant = 바로)</summary>
    void Put(RectTransform rt, Vector2 pos, bool instant)
    {
        if (rt == null) return;
        if (instant) rt.anchoredPosition = pos;
        else StartCoroutine(UIKit.MoveTo(rt, pos, 0.14f));
    }

    /// <summary>[엄마 손 잡기] 버튼 · 아래 안내 자막 갱신 (진행 표시판은 게임판 뒤에 가려 쓰지 않음)</summary>
    void UpdateUI()
    {
        // 엄마 옆 칸에 도착하면 [엄마 손 잡기] 노출
        bool canHold = !momWith && (Adjacent(det, mom) || Adjacent(kid, mom));
        handBtn.gameObject.SetActive(canHold && !finished);
        gm.SetBaseline(momWith ? "엄마와 함께 건널목을 건너 도착해요!" : Guide);

        // 오른쪽 위 안내 카드: 지금 할 일
        if (alarm) SetInfo("멈춰서 기다려요!", "기차가 지나갈 때까지 기다려요");
        else if (momWith) SetInfo("엄마 손을 꼭 잡아요", "엄마와 함께 건널목을 건너요");
        else if (canHold) SetInfo("엄마를 찾았어요!", "[엄마 손 잡기]를 눌러요");
        else SetInfo("천천히 이동해요", "엄마를 먼저 찾아가요");
    }

    static bool Adjacent(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;
}
