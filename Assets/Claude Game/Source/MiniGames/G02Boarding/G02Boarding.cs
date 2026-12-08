using System.Collections;
using UnityEngine.UI;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [G02] 안전하게 기차를 타보자! — 손님 탑승 돕기 (지도 남동 · 1번 승강장)
//
//   손님 5명이 차례로 오고, 상황에 맞는 행동 카드 3장을 올바른 순서로 놓은 뒤 [안내하기]를 누른다.
//   5명 중 3명 이상 성공하면 완료. 3명 미만이면 안내 팝업 후 모자란 인원만 힌트와 함께 다시 한다.
//
//   파일:  G02Boarding.cs          손님·카드 데이터 · 시작 · 힌트
//          G02Boarding.Scene.cs    승강장·열차·손님·카드 배치
//          G02Boarding.Boarding.cs 정답일 때 탑승 장면 (가방 손님은 가방을 들고 탐)
//          G02Boarding.Control.cs  카드 끌어 놓기 + [안내하기] 판정
// ─────────────────────────────────────────────────────────────────────────────
public partial class G02Boarding : MiniGame
{
    public override string Title => "손님이 안전하게 타도록 돕자!";
    public override string Guide => "카드를 1, 2, 3 칸에 차례로 놓고 [안내하기]를 눌러요!";

    /// <summary>손님별 힌트 포스트잇</summary>
    static readonly string[] Hints =
    {
        "기차에서 내리는 손님이 있어요.\n순서를 다시 한 번\n생각해보아요!",
        "가지고 있는 짐이 많아보여요.\n어떻게 해야 안전하게\n탈 수 있을지 고민해보아요!",
        "기차와 승강장 계단\n사이에 틈이 있어요.\n주의해보세요!",
        "열차가 들어오고 있어요.\n열차가 완전히 멈출 때까지\n어디서 기다려야 할까요?",
        "줄을 서 있는 사람들이 있어요.\n차례를 지키려면\n어떻게 해야 할까요?",
    };

    protected override string HintText => qPos < queue.Count ? Hints[queue[qPos]] : base.HintText;

    // 디자인 PSD: 위쪽(제목·뒤로가기·힌트)과 별 5칸 = 11_Game2_HelpPassengers, 힌트 창 = 12_Popup_Hints_Game2
    protected override string HudDesign => ArtLibrary.Design.Game2Hud;
    protected override string HintDesign => ArtLibrary.Design.Game2Hints;
    // 시작 전 사건 안내 카드 = Popup_StageSelect_Game2_Smart/_Sparkle/_Careful (Game map/Platform One) — 왼쪽 아래 탐정은 고른 탐정 (DetectiveDesign)
    protected override string IntroDesign => ArtLibrary.Design.StageSelectGame2;
    // 위쪽 제목 = 안내 카드(Popup_StageSelect_Game2_Smart)의 갈색 리본 "안전하게 돕기" (카드 그림에서 오려 낸 Platform One/Game2_TitleRibbon.png)
    protected override string TitleArt => "Game2_TitleRibbon";
    // 손님별 힌트 그림 (All 순서). 그림이 없는 손님(열차 기다리기·줄 서기)은 null → 글자 포스트잇(Hints)
    static readonly string[] HintLayers = { "Hint1_popup_Alighting", "Hint3_popup_HeavyLuggage", "Hint2_popup_PlatformGap", null, null };
    protected override string HintLayer(int shownCount) => qPos < queue.Count ? HintLayers[queue[qPos]] : null;

    class Passenger
    {
        public string who, bubble, rule;
        public string[] cards; // 정답 순서
        public Color tint;
    }

    static readonly Passenger[] All =
    {
        new Passenger { who = "내리는 승객 앞 손님", bubble = "사람들이 내리고 있어요!",
            cards = new[] { "옆에서\n기다리기", "다 내렸는지\n보기", "차례로\n타기" },
            rule = "다 내린 뒤 차례로 타요.", tint = new Color(0.8f, 0.9f, 1f) },
        new Passenger { who = "가방을 든 손님", bubble = "가방이 커서 걱정돼요.",
            cards = new[] { "가방\n챙기기", "문에 안 끼게\n조심하기", "천천히\n타기" },
            rule = "소지품을 정리하고\n문에 끼지 않게 해요.", tint = new Color(1f, 0.88f, 0.8f) },
        new Passenger { who = "발밑을 보지 않는 손님", bubble = "휴대폰만 보고 있어요.",
            cards = new[] { "발밑\n보기", "틈을\n조심하기", "천천히\n타기" },
            rule = "열차와 승강장 사이\n틈을 확인해요.", tint = new Color(0.85f, 1f, 0.85f) },
        new Passenger { who = "열차를 기다리는 손님", bubble = "열차가 들어오고 있어요!",
            cards = new[] { "노란 선 뒤에서\n기다리기", "열차가 멈췄는지\n보기", "천천히\n타기" },
            rule = "열차가 완전히 멈출 때까지\n안전한 곳에서 기다려요.", tint = new Color(0.95f, 0.85f, 1f) },
        new Passenger { who = "줄 뒤에 선 손님", bubble = "빨리 타고 싶어요!",
            cards = new[] { "앞사람과\n떨어져 서기", "내 차례\n기다리기", "밀지 않고\n타기" },
            rule = "줄을 서서 차례를 지켜요.", tint = new Color(1f, 1f, 0.8f) },
    };

    // ------------------------------------------------------------ 힌트
    void ShowFirstSlotHint()
    {
        // 첫 번째 카드가 들어갈 자리 표시
        var r = HintRing(slots[0], Vector2.zero, 0);
        r.sprite = UIKit.Rounded;
        r.type = Image.Type.Sliced;
        r.color = Pal.Yellow;
        r.fillCenter = false;
        r.rectTransform.Stretch(-12, -12, -12, -12);
        hintObjs.Add(r.gameObject);
        if (cards[0] != null)
        {
            var s = Sparkle(cards[0].transform, Vector2.zero, 260);
            s.transform.SetAsFirstSibling();
            hintObjs.Add(s.gameObject);
        }
        gm.Say("반짝이는 카드가 1번이에요!");
    }

    /// <summary>힌트 1단계: 첫 칸에 놓을 카드 표시 / 2단계: 모든 카드에 순서 번호</summary>
    protected override void ApplyHint(int level)
    {
        if (busy) return;
        if (level == 1) ShowFirstSlotHint();
        else
        {
            // 전체 순서 안내
            for (int c = 0; c < 3; c++)
                if (cards[c] != null) { Badge(cards[c].transform, c + 1); hintObjs.Add(cards[c].transform.Find("OrderBadge").gameObject); }
            gm.Say("카드의 숫자 순서대로 놓아요!");
        }
    }

    /// <summary>10초 안에 못 정하면: 올바른 카드 순서를 보여 주며 이 손님은 안전하게 태움</summary>
    protected override void OnDecisionTimeout()
    {
        // 대신 풀어 주지 않음: 카드에 순서 번호와 첫 칸 표시만 보여 주고, 아이가 직접 놓아야 함
        if (busy || gm.PopupOpen) return;
        ClearHints();
        ShowFirstSlotHint();
        ApplyHint(2);
        gm.Say("카드의 숫자를 보고 직접 놓아 봐요!");
    }

    /// <summary>정답 안내 모드: 올바른 순서를 보여 주며 진행</summary>
    IEnumerator AutoSolve()
    {
        busy = true;
        yield return new WaitForSecondsRealtime(0.6f);
        for (int c = 0; c < 3; c++)
        {
            if (cards[c] == null) yield break;
            cardSlot[c] = c;
            slotCard[c] = c;
            MoveTo(c, SlotPos[c]);
            Badge(cards[c].transform, c + 1);
            yield return new WaitForSecondsRealtime(0.4f);
        }
        yield return new WaitForSecondsRealtime(0.6f);
        busy = false;
        yield return Result(true, true);
    }
}
