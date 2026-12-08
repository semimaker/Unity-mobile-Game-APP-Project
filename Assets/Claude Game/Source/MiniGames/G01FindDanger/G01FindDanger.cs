using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [G01] 움직이는 안전탐정 — 대합실에서 위험 행동 찾기 (기준 시안: Game/Game map/Platform two/GAME1.png)
//
//   등장인물은 모두 한 명씩, 한 번만 나온다 (같은 인물이 두 번 보이지 않음).
//     찾아야 할 사람 4명 (모두 찾으면 클리어)
//       · 캐리어 끄는 아이 CH_4     핑크 바닥 안에서 이리저리 (끝에 닿으면 방향을 바꿈 · 화면 밖으로 나가지 않음)
//       · 노란 선 위 남자아이 CH_5a  노란 선 위를 좌우로 (왼쪽 절반)
//       · 노란 선 위 여자아이 CH_5b  노란 선 위를 좌우로 (오른쪽 절반)
//       · 휴대폰 든 남자아이 CH_6    오른쪽에서 나와 에스컬레이터를 위험하게 타고 올라가 사라짐 → 다시 오른쪽에서 (반복)
//     안전한 사람 (눌러도 벌점 없음 — 안내 말만. 실패는 제한 시간 초과뿐, Popup_Flow.md)
//       · 엄마와 아이 CH_2          좌우로만 걸음
//       · 여자아이 CH_3             좌우로만 걸음
//     장식: 노란 의자에 앉은 아저씨 CH_1 (누를 수 없음)
//   찾으면 → 칭찬 카드(11 Popup_Clear_Game1, 헤더는 찾은 순서대로) → [다음] → 게임 계속 · 마지막이면 결과 "사건 해결!"
//   찾은 사람은 그 자리에서 기다리고, 역무원이 데리러 와서 함께 화면 밖으로 나간다 (다시 나오지 않음).
//   (에스컬레이터를 타는 중에 찾으면 그대로 올라가 사라진다.)
//
//   파일:  G01FindDanger.cs          설정값·사람 데이터·시작
//          G01FindDanger.Scene.cs    승강장 그림(코드 승강장) + 등장인물 만들기
//          G01FindDanger.Move.cs     사람 이동·걷기 모션 + 역무원
//          G01FindDanger.Control.cs  누르기 판정 + 힌트
//          G01FindDanger.Escalator.cs 에스컬레이터 가림 + 휴대폰 아이가 타고 올라감 (디자인 승강장 그림을 쓸 때)
//          G01FindDanger.Citizens.cs  사람 그림 = 시민 캐릭터 CH_1~CH_6: 키 · 의자 아저씨 · 걷기 모션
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

    const int Goal = 4;                // 캐리어 아이 · 노란 선 위 두 아이 · 에스컬레이터 휴대폰 아이

    // 승강장 장면의 위치값 (장면 좌표, 가운데 0,0, 위가 +). 아래 기본값 = 코드로 그린 승강장.
    // 디자인 승강장 그림(bg_Map)을 쓰면 UseDesignMap() 이 그 그림에 맞는 값으로 바꾼다.
    static readonly Vector2 PanelSize = new Vector2(1560, 560);
    float HalfW = 780f;                // 장면 좌우 끝
    float FloorTop = 40f;              // 벽과 바닥(핑크 타일) 경계
    float FloorBottom = -100f;         // 핑크 타일 바닥 아래 끝 (회색 띠 시작)
    float LineY = -118f;               // 노란 안전선 (가운데)
    float EdgeY = -178f;               // 승강장 끝
    float[] WalkLanes = { 22f, -18f, -58f }; // 걸어 다니는 줄 3개 (발 위치) — 뒤 · 가운데 · 앞
    float CrossLane = -158f;           // 키 계산용 맨 앞줄 (Citizens.cs CitizenHeightFor)
    float StopGap = 0f;                // 노란 선 위 두 아이가 들어가지 않을 가운데 폭의 절반 (디자인 승강장: 별 상자 아래)

    /// <summary>
    /// 디자인 승강장 그림(Game1_FindDanger.psd 의 bg_Map, 1378×735)에 맞춘 위치값.
    /// PSD 세로 좌표 → 장면 좌표: 617.5 − y.  바닥 타일 565~826 · 회색 띠 826~859 · 노란 선 862~883 · 승강장 끝 886~912 · 선로 913~
    /// </summary>
    void UseDesignMap()
    {
        HalfW = 670f;                  // 그림 테두리(약 20px) 안쪽
        FloorTop = 52f;
        FloorBottom = -205f;           // 바닥 타일 아래 끝 (PSD 826 = −208.5, 발이 살짝 안쪽)
        LineY = -254f;
        EdgeY = -294f;
        WalkLanes = new[] { -30f, -100f, -170f };
        CrossLane = -282f;
        StopGap = 200f;                // 별 3칸 상자(가운데 아래, 폭 270)에 가려지지 않게
    }

    /// <summary>노란 선 위에 선 발 위치</summary>
    float OnLineLane => LineY - 6f;

    // Walk/Family = 안전 · LineCross/Luggage/Ride = 찾아야 할 위험 행동 (Rules 순서와 같게)
    enum Kind { Walk, Family, LineCross, Luggage, Ride }

    class Person
    {
        public Kind kind;
        public bool unsafeAct;
        public RectTransform rt, fig, extras;
        public Image body;
        public float x, lane, h, speed;
        public int dir;                // +1 오른쪽, -1 왼쪽
        public int state;              // 에스컬레이터: 0 걸어감, 1 타는 중 · 역무원과 나갈 때 3
        public float animT, phase;
        public int step;
        public bool found, escorted;
        public float minX, maxX;       // 좌우로 오가는 범위 (끝에 닿으면 방향을 바꿈)
        public float minLane, maxLane; // 위아래로 오가는 범위 (캐리어 아이만, 핑크 바닥 안)
        public float laneGoal;         // 위아래로 향하는 발 위치 (캐리어 아이)
        public float scale = 1f;       // 멀고 가까움에 따른 크기 (위아래로 움직이는 캐리어 아이만 바뀜)
        public float baseLane;         // 처음 키(h)를 정한 발 위치 — scale = 지금 줄 키 / 이 줄 키
        public CitizenRig rig;         // 팔·다리·머리 움직임 + 가는 쪽 보기 (시민 그림만, Citizens.cs AnimateCitizen)
        public float rideT;            // 에스컬레이터 탄 시간
        public Vector2 rideFeet;       // 타는 중 발 위치 (장면 좌표)
        public float rideScale = 1f;   // 타는 중 크기 (멀어질수록 작게)
        public bool citizen;           // 시민 캐릭터 그림(CH_n 레이어 조립)인지 — 걷기 모션을 몸 흔들기로 (Move.cs Animate)
        public string look;            // 시민 인물 이름 (CH_2 · CH_5a …)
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

    // 찾았을 때 칭찬 카드와 함께 읽어 주는 안전 수칙 (Kind 순서) — Popup_Clear_Game1 카드 문구와 같게
    static readonly string[] Rules =
    {
        "", "",
        "노란선을 넘어 다니면 들어오는 열차에 다칠 수 있어요.\n우리 모두 노란선 뒤에 서요!",               // popup_Game1_YellowLine
        "승강장에서는 뛰어다니면 다른 친구들이 다칠 수 있어요.\n우리 모두 항상 조심해요!",               // popup_Game1_Run (캐리어 아이)
        "에스컬레이터 밖으로 몸을 내밀면 벽에 부딪혀 다칠 수 있어요.\n손잡이를 꼭 잡고 안전하게 타요!", // popup_Game1_Escalator
    };

    static readonly Color[] Clothes =
    {
        new(0.8f, 0.85f, 0.95f), new(1f, 0.85f, 0.8f), new(0.85f, 1f, 0.85f), new(0.95f, 0.85f, 1f),
        new(1f, 0.95f, 0.75f), new(0.8f, 0.95f, 1f), new(1f, 0.8f, 0.9f), new(0.9f, 0.9f, 0.8f),
    };

    RectTransform scene, actors;
    readonly List<Person> people = new List<Person>();
    readonly List<Staff> staffs = new List<Staff>();
    int foundCount;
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
        if (map != null) BuildBenchSitter(); // 왼쪽 노란 의자에 앉은 아저씨 CH_1 (GAME1 시안, Citizens.cs)
        if (map != null) BuildEscalator();   // 에스컬레이터 가림 그림 (G01FindDanger.Escalator.cs)

        BuildCast();                         // 등장인물 한 명씩 (Scene.cs)

        BuildStars(Goal);
        UpdateHud();
        NewProblem();
    }
}
