using System.Collections;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [G02] 안절부절 손님 돕기 — 승강장 (CONCEPT 문서 기준)
//
//   도입    이야기 애니메이션 (G02Boarding.Opening.cs): 탐정 2명·직장인들이 이리저리 돌아다니고,
//           열차가 브레이크 "치이이익" 소리와 함께 점점 느려지며 들어와 문이 열림 → 사람들이 한 줄로 서려다 우왕좌왕
//           → 탐정 2명의 대사 → 게임 화면
//   미션    안절부절하는 손님 3명을 도와라!
//   방식    선택지 고르기
//   진행    ① 손님 말풍선 → ② 선택지 2개 중 올바른 행동 하나를 누름
//           → ③ 손님이 그대로 안전하게 탐 → 칭찬 카드 (Popup_Flow.md 11_Popup_Clear_Game2:
//              1번째 잘했어요 → 2번째 멋져요 → 3번째 대단해요 + 손님별 수칙) → [다음] → 다음 손님
//   오답    손님이 멈칫 → "다시 생각해볼까요?" 창 (13_Popup_Retry_Game2, 손님별 문구) → [다시하기] → 같은 손님 다시
//   완료    3명을 모두 도우면 완료 (별 = 도운 손님 수)
//
//   파일:  G02Boarding.cs          손님 데이터 · 힌트
//          G02Boarding.Opening.cs  도입 이야기 애니메이션
//          G02Boarding.Scene.cs    승강장·열차·손님·선택지 배치
//          G02Boarding.Boarding.cs 정답일 때 탑승 장면
//          G02Boarding.Control.cs  선택 판정 · 멈칫 · 칭찬 카드 · "다시 생각해볼까요?"
// ─────────────────────────────────────────────────────────────────────────────
public partial class G02Boarding : MiniGame
{
    public override string Title => "손님이 안전하게 타도록 돕자!";
    public override string Guide => "손님의 말을 듣고, 안전한 행동을 골라요!";

    protected override string HintText => qPos < All.Length ? All[qPos].hint : base.HintText;

    // 디자인 PSD: 위쪽(제목·뒤로가기·힌트)과 별 = 11_Game2_HelpPassengers, 힌트 창 = 12_Popup_Hints_Game2
    protected override string HudDesign => ArtLibrary.Design.Game2Hud;
    protected override string HintDesign => ArtLibrary.Design.Game2Hints;
    // 위쪽 제목 = 갈색 리본 "안전하게 돕기" (Platform One/Game2_TitleRibbon.png)
    protected override string TitleArt => "Game2_TitleRibbon";
    // 손님별 힌트 그림 (12_Popup_Hints_Game2 레이어). 그림이 없으면 글자 포스트잇(hint)
    protected override string HintLayer(int shownCount) => qPos < All.Length ? All[qPos].hintLayer : null;

    // 사건 안내 = 공통 팝업 (기존 PSD 카드 Popup_StageSelect_Game2 는 '카드 순서·2명 이상' 문구가 그림에 박혀 있어 쓰지 않음)
    protected override bool ShowIntroCustom() => ShowIntroPopup();

    enum Prop { Alighting, Phone, Bag }

    class Passenger
    {
        public string who, bubble;
        public string right, wrong;     // 올바른 선택지 / 틀린 선택지
        public string rule;             // 안전수칙 (자료 문구)
        public string clearBody;        // 정답 칭찬 카드 본문 (Popup_Flow.md 11_Popup_Clear_Game2)
        public string retryLine;        // 오답 "다시 생각해볼까요?" 창 문구 (손님 순서별 13_Popup_Retry_Game2)
        public string hint, hintLayer;  // 오답·[힌트] 때 힌트 팝업
        public string boardLine;        // 탑승 장면 자막
        public Prop prop;
        public Color tint;              // 시민 그림이 없을 때 쓰는 기본 인물 색
        public string citizen;          // 손님 그림 = 시민 캐릭터 PSD (Game/Citizen/Mini game2/CH_n)
        public int card;                // 선택지 그림 번호 n (MG_2_Card 의 MG_2_n-1 안전 · MG_2_n-2 위험)
    }

    /// <summary>CONCEPT 손님 표 (순서대로 등장)</summary>
    static readonly Passenger[] All =
    {
        new Passenger
        {
            who = "열차를 기다리는 손님", bubble = "문 열렸다! 얼른 타야지!",
            right = "내리는 사람이 다 내릴\n때까지 기다려요", wrong = "문이 열리자마자\n바로 타요",
            rule = "승객이 모두 내린 후\n천천히 타기",
            clearBody = "열차 문이 열리면\n내리는 사람을 먼저 기다려요.\n모두 내린 뒤 천천히 타요!",
            retryLine = "앗! 내리는 사람과 부딪힐 수 있어요.",
            hint = "기차에서 내리는 손님이 있어요.\n누가 먼저 움직여야 할까요?", hintLayer = "Hint1_popup_Alighting",
            boardLine = "내리는 사람이 다 내린 뒤 천천히 타요.",
            prop = Prop.Alighting, tint = new Color(0.8f, 0.9f, 1f), citizen = "CH_7", card = 3,  // 곱슬머리 아이 (카드 3: 내리는 사람 먼저)
        },
        new Passenger
        {
            who = "휴대폰을 보는 손님", bubble = "(화면만 보며)\n그냥 타면 되지~",
            right = "발밑을 보고\n틈을 조심해요", wrong = "화면을 보면서\n그냥 타요",
            rule = "승강장과 열차 사이 공간에\n발이 빠지지 않도록 주의하기",
            clearBody = "휴대폰은 잠시 넣어 두고\n계단과 발밑을 살펴요.\n열차와 승강장 사이 틈을 조심해요!",
            retryLine = "앗! 발이 틈에 빠질 수 있어요.",
            hint = "기차와 승강장 사이에\n틈이 있어요.\n어디를 봐야 할까요?", hintLayer = "Hint2_popup_PlatformGap",
            boardLine = "휴대폰은 넣고, 발밑의 틈을 보며 타요.",
            prop = Prop.Phone, tint = new Color(0.85f, 1f, 0.85f), citizen = "CH_9", card = 2,    // 휴대폰 보는 아이 (카드 2: 발밑 틈)
        },
        new Passenger
        {
            who = "짐을 든 손님", bubble = "자리 없어지면 어떡해!\n뛰어가자!",
            right = "천천히\n걸어서 가요", wrong = "짐을 들고\n뛰어가요",
            rule = "승강장에서 장난치거나\n뛰어다니지 않기",
            clearBody = "짐이 많을 때는 뛰지 말고\n짐이 문에 걸리지 않게\n천천히 타요!",
            retryLine = "앗! 짐을 들고 뛰면 넘어질 수 있어요.",
            hint = "가지고 있는 짐이 많아보여요.\n어떻게 해야 안전하게\n탈 수 있을지 고민해보아요!", hintLayer = "Hint3_popup_HeavyLuggage",
            boardLine = "짐을 꼭 들고 천천히 걸어가요.",
            prop = Prop.Bag, tint = new Color(1f, 0.88f, 0.8f), citizen = "CH_8", card = 1,       // 짐 든 아이 (카드 1: 짐 들고 뛰지 않기)
        },
    };

    // (도입 이야기 애니메이션 → G02Boarding.Opening.cs)

    // ------------------------------------------------------------ 힌트
    /// <summary>1단계: 올바른 선택지 반짝임 / 2단계: 반짝임 + 동그라미 + 안내</summary>
    protected override void ApplyHint(int level)
    {
        if (busy || rightChoice == null) return;
        ClearHints();
        var s = Sparkle(rightChoice.transform, Vector2.zero, 420, level == 1);
        s.transform.SetAsFirstSibling();
        hintObjs.Add(s.gameObject);
        if (level >= 2)
        {
            var r = HintRing(rightChoice.transform, Vector2.zero, 0, Pal.Yellow);
            r.sprite = UIKit.Rounded;
            r.type = UnityEngine.UI.Image.Type.Sliced;
            r.fillCenter = false;
            r.rectTransform.Stretch(-14, -14, -14, -14);
            hintObjs.Add(r.gameObject);
            gm.Say("반짝이는 행동이 안전해요!");
        }
    }
}
