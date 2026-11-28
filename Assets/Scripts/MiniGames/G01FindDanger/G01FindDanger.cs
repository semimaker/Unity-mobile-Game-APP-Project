using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
// ─────────────────────────────────────────────────────────────────────────────
public partial class G01FindDanger : MiniGame
{
    public override string Title => "지금, 누가 위험하게 행동하나요?";
    public override string Guide => "움직임과 서 있는 위치를 보고 위험한 사람을 눌러요!";
    protected override string HintText => "옷 색깔은 단서가 아니에요.\n움직임과 서 있는 위치를\n자세히 살펴보세요!";

    // 디자인 PSD: 위쪽(제목·뒤로가기·힌트)과 별 3칸 = 10_Game1_FindDanger, 힌트 창 3장 = 12_Popup_Hints_Game1
    protected override string HudDesign => ArtLibrary.Design.Game1Hud;
    protected override string HintDesign => ArtLibrary.Design.Game1Hints;
    // 힌트를 열 때마다 차례로: 사람들 사이 지나다니기 → 기차 기다리기 → 에스컬레이터
    static readonly string[] HintLayers = { "Hint1_popup_PassingThroughCrowd", "Hint2_popup_WaitingForTrain", "Hint3_popup_Escalator" };
    protected override string HintLayer(int shownCount) => HintLayers[shownCount % HintLayers.Length];

    const int Goal = 5;
    const float WrongPenalty = 3f;

    // 승강장 장면 (패널 좌표, 가운데 0,0)
    static readonly Vector2 PanelSize = new Vector2(1560, 560);
    const float HalfW = 780f;
    const float FloorTop = 40f;        // 벽과 바닥 경계
    const float LineY = -118f;         // 노란 안전선 (가운데)
    const float EdgeY = -178f;         // 승강장 끝
    static readonly float[] WalkLanes = { 22f, -18f, -58f };
    const float WaitLane = -95f;       // 안전선 바로 뒤에서 기다리는 줄
    const float CrossLane = -158f;     // 안전선을 넘어 선 자리 (위험)

    enum Kind { Walk, Wait, Run, LineCross, Ball }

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

    /// <summary>게임 화면: 승강장 패널(BuildPlatform) + 사람들이 다니는 층</summary>
    protected override void Build()
    {
        var im = UIKit.Box(area, Color.white, new Vector2(0, 40), PanelSize, 36, "PlatformScene");
        UIKit.MaskFlat(im);
        UIKit.AddOutline(im, Pal.Hex("E6D5C4"), new Vector2(4, -4));
        scene = im.rectTransform;
        BuildPlatform(scene);
        actors = UIKit.Rect(scene, "Actors").Stretch();

        // 처음부터 승강장이 붐비도록 안전한 사람들을 미리 배치
        for (int i = 0; i < 7; i++)
        {
            var p = SpawnSafe();
            p.x = Random.Range(-HalfW + 80, HalfW - 80);
            if (p.kind == Kind.Wait) { p.state = 1; p.stopX = p.x; }
        }

        BuildStars(Goal);
        UpdateHud();
        NewProblem();
    }
}
