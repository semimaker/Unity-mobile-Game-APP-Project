using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [G01] 움직이는 안전탐정 — 군중 속 위험 행동 찾기 (지도 북서 · 2번 승강장)
//
//   승강장에 사람들이 계속 들어오고 나간다. 움직임과 서 있는 위치를 보고 위험하게 행동하는 사람 5명을 누른다.
//     찾아야 할 행동: 뛰기 · 안전선 넘기 · 공놀이
//     안전한 행동:   걷기 · 안전선 뒤에서 기다리기
//   옷 색깔은 단서가 아니다(무작위). 안전한 사람을 누르면 제한 시간 3초 감소.
//   찾은 사람은 그 자리에서 기다리고, 역무원이 데리러 와서 함께 화면 밖으로 나간다.
//
//   파일:  G01FindDanger.cs          설정값·사람 데이터·시작
//          G01FindDanger.Scene.cs    승강장 그림 + 사람 만들기
//          G01FindDanger.Move.cs     사람 이동·걷기 모션 + 역무원
//          G01FindDanger.Control.cs  누르기 판정 + 힌트
//          G01FindDanger.Escalator.cs 에스컬레이터 가림 + 가끔 타고 올라가는 사람 (디자인 승강장 그림을 쓸 때)
// ─────────────────────────────────────────────────────────────────────────────
public partial class G01FindDanger : MiniGame
{
    public override string Title => "지금, 누가 위험하게 행동하나요?";
    public override string Guide => "움직임과 서 있는 위치를 보고 위험한 사람을 눌러요!";
    protected override string HintText => "옷 색깔은 단서가 아니에요.\n움직임과 서 있는 위치를\n자세히 살펴보세요!";

    // 디자인 PSD: 새 화면 Game1_FindDanger(배경 + 승강장 그림 bg_Map + 위쪽 + 별 3칸)가 있으면 그것, 없으면 예전 10_Game1_FindDanger.
    // 힌트 창 3장 = 12_Popup_Hints_Game1
    protected override string HudDesign =>
        DesignLayers.Load(ArtLibrary.Design.Game1Map) != null ? ArtLibrary.Design.Game1Map : ArtLibrary.Design.Game1Hud;
    protected override string HintDesign => ArtLibrary.Design.Game1Hints;
    // 시작 전 사건 안내 카드 = Popup_StageSelect_Game1_Smart/_Sparkle/_Careful (NO.2 platform)
    protected override string IntroDesign => ArtLibrary.Design.StageSelectGame1;
    // 힌트를 열 때마다 차례로: 사람들 사이 지나다니기 → 기차 기다리기 → 에스컬레이터
    static readonly string[] HintLayers = { "Hint1_popup_PassingThroughCrowd", "Hint2_popup_WaitingForTrain", "Hint3_popup_Escalator" };
    protected override string HintLayer(int shownCount) => HintLayers[shownCount % HintLayers.Length];

    const int Goal = 5;
    const float WrongPenalty = 3f;

    // 승강장 장면의 위치값 (장면 좌표, 가운데 0,0, 위가 +). 아래 기본값 = 코드로 그린 승강장.
    // 디자인 승강장 그림(bg_Map)을 쓰면 UseDesignMap() 이 그 그림에 맞는 값으로 바꾼다.
    static readonly Vector2 PanelSize = new Vector2(1560, 560);
    float HalfW = 780f;                // 사람이 나타나고 사라지는 좌우 끝
    float FloorTop = 40f;              // 벽과 바닥 경계
    float LineY = -118f;               // 노란 안전선 (가운데)
    float EdgeY = -178f;               // 승강장 끝
    float[] WalkLanes = { 22f, -18f, -58f }; // 걸어 다니는 줄 3개 (발 위치)
    float WaitLane = -95f;             // 안전선 바로 뒤에서 기다리는 줄
    float CrossLane = -158f;           // 안전선을 넘어 선 자리 (위험)
    float StopGap = 0f;                // 멈춰 서지 않을 가운데 폭의 절반 (디자인 승강장: 별 상자 아래)

    /// <summary>
    /// 디자인 승강장 그림(Game1_FindDanger.psd 의 bg_Map, 1378×735)에 맞춘 위치값.
    /// PSD 세로 좌표 → 장면 좌표: 617.5 − y.  바닥 타일 565~826 · 회색 띠 826~859 · 노란 선 862~883 · 승강장 끝 886~912 · 선로 913~
    /// </summary>
    void UseDesignMap()
    {
        HalfW = 670f;                  // 그림 테두리(약 20px) 안쪽
        FloorTop = 52f;
        LineY = -254f;
        EdgeY = -294f;
        WalkLanes = new[] { -30f, -100f, -170f };
        WaitLane = -225f;              // 회색 띠 = 노란 선 뒤
        CrossLane = -282f;             // 노란 선과 승강장 끝 사이 (위험)
        StopGap = 200f;                // 별 3칸 상자(가운데 아래, 폭 270)에 가려지지 않게
    }

    enum Kind { Walk, Wait, Run, LineCross, Ball, Ride } // Ride = 에스컬레이터 타는 사람 (안전, 디자인 맵에서만)

    class Person
    {
        public Kind kind;
        public bool unsafeAct;
        public RectTransform rt, fig, extras, ball;
        public Image body;
        public float x, lane, h, speed;
        public int dir;                // +1 오른쪽, -1 왼쪽
        public int state;              // 0 걸어 들어옴, 1 멈춰 있음, 2 나감
        public float stopX, waitLeft, animT, phase;
        public int step;
        public bool found, escorted;
        public bool fitted;            // 에스컬레이터 근처 자리 조정을 했는지 (Escalator.cs FitToEscalator)
    }

    class Staff
    {
        public RectTransform rt;
        public Image body;
        public Person target;
        public Vector2 pos;
        public int state;              // 0 데리러 감, 1 잠깐 안내, 2 함께 나감
        public float wait, animT;
        public int step;
    }

    static readonly string[] Rules =
    {
        "", "",
        "역에서는 뛰지 않고\n천천히 걸어요.",
        "열차를 기다릴 때는\n노란 안전선 뒤에 서요.",
        "승강장에서는\n공놀이를 하지 않아요.",
        "", // Ride (안전)
    };

    static readonly Color[] Clothes =
    {
        new(0.8f, 0.85f, 0.95f), new(1f, 0.85f, 0.8f), new(0.85f, 1f, 0.85f), new(0.95f, 0.85f, 1f),
        new(1f, 0.95f, 0.75f), new(0.8f, 0.95f, 1f), new(1f, 0.8f, 0.9f), new(0.9f, 0.9f, 0.8f),
    };

    RectTransform scene, actors;
    readonly List<Person> people = new List<Person>();
    readonly List<Staff> staffs = new List<Staff>();
    readonly List<Kind> unsafeBag = new List<Kind>();
    int foundCount, wrongPress;
    float safeSpawnT, unsafeSpawnT = 1.2f;
    bool completing;

    /// <summary>
    /// 게임 화면: 승강장 + 사람들이 다니는 층.
    ///   디자인 승강장 그림(bg_Map)이 있으면 그 그림 안에 사람들을 넣는다 (그림 테두리 밖은 가림, 별·제목은 그 위에 그려짐).
    ///   없으면 코드로 그린 승강장 패널(BuildPlatform).
    /// </summary>
    protected override void Build()
    {
        var map = HudLayer("bg_Map");
        if (map == null) // 새 맵을 못 쓴 이유를 Console 에 남긴다 (그림 목록에 없음 / 레이어 이름이 다름)
            Debug.LogWarning(DesignLayers.Load(ArtLibrary.Design.Game1Map) == null
                ? $"[G01] 새 승강장 맵을 찾지 못했습니다: 그림 목록(ArtRegistry)에 ArtLayers/{ArtLibrary.Design.Game1Map}/layout 이 없습니다. " +
                  "Unity 창을 눌러 가져오기를 끝내거나 메뉴 Tools ▸ Safety Detective ▸ PSD 레이어 다시 풀기."
                : $"[G01] {ArtLibrary.Design.Game1Map}.psd 에 bg_Map 레이어가 없어 코드로 그린 승강장을 씁니다.");
        else Debug.Log($"[G01] 새 승강장 맵 사용: {ArtLibrary.Design.Game1Map}.psd 의 bg_Map");
        if (map != null)
        {
            scene = map.rectTransform;
            UseDesignMap();
            var mask = map.gameObject.AddComponent<RectMask2D>();
            mask.padding = new Vector4(22, 22, 22, 22); // 갈색 테두리 안쪽만 보이게 (왼·아래·오른·위)
        }
        else
        {
            var im = UIKit.Box(area, Color.white, new Vector2(0, 40), PanelSize, 36, "PlatformScene");
            UIKit.MaskFlat(im);
            UIKit.AddOutline(im, Pal.Hex("E6D5C4"), new Vector2(4, -4));
            scene = im.rectTransform;
            BuildPlatform(scene);
        }
        actors = UIKit.Rect(scene, "Actors").Stretch();
        if (map != null) BuildEscalator(); // 에스컬레이터 가림 그림 + 가끔 타는 사람 (G01FindDanger.Escalator.cs)

        // 처음부터 승강장이 붐비도록 안전한 사람들을 미리 배치
        for (int i = 0; i < 7; i++)
        {
            var p = SpawnSafe();
            // 뒤쪽 줄은 에스컬레이터 앞(사라지는 구간)보다 왼쪽에만 미리 세운다
            float right = BehindEscalator(p.lane) ? EscFadeStart - 40f : HalfW - 80;
            p.x = Random.Range(-HalfW + 80, right);
            p.fitted = true;
            if (p.kind == Kind.Wait) { p.state = 1; p.stopX = p.x; }
        }

        BuildStars(Goal);
        UpdateHud();
        NewProblem();
    }
}
