using UnityEngine;

// MiniGame (시작 화면) — 게임 시작 전 사건 안내 카드 (장소 · 탐정 말풍선 · 사건 목표 · 게임 방법 3단계 · [출동!]).
// 게임 중 위쪽 제목줄·별·힌트·타이머는 MiniGame.Header.cs
public partial class MiniGame
{
    // ------------------------------------------------------------ 사건 안내 카드
    /// <summary>
    /// 게임 시작 전 사건 안내 카드. 이 게임의 디자인 카드(IntroDesign, 예: 게임1 = Popup_StageSelect_Game1_*)가 있으면 그것,
    /// 없으면 코드로 그린 카드. [출동!](Enter) → 게임 시작 / 뒤로가기 → 지도로.
    /// </summary>
    void ShowIntro()
    {
        if (ShowIntroDesign()) return;
        var layer = gm.OpenLayer(DS.IntroBg);
        var c = UIKit.Rect(layer, "CaseFile").Place(Vector2.zero, new Vector2(1920, 1080));
        StartCoroutine(UIKit.PopIn(c, 0.3f));

        DS.Back(c, () => { gm.ClosePopupOf(c); gm.ExitGame(); });

        // 장소 이름표 (나무 팻말)
        var tag = DS.Flat(c, Pal.Hex("F3D9BC"), new Vector2(-560, 421), new Vector2(380, 120), 20, "PlaceTag");
        UIKit.AddShadow(tag, Pal.Hex("D9B48E"), new Vector2(0, -8));
        var icon = DS.Flat(tag.transform, Pal.Hex("8EC3EE"), new Vector2(-118, 0), new Vector2(78, 78), 18, "Icon");
        DS.Flat(icon.transform, Color.white, new Vector2(0, 6), new Vector2(50, 30), 8, "Window");
        DS.Flat(icon.transform, Pal.Hex("3E6FA8"), new Vector2(0, -22), new Vector2(54, 10), 4, "Stripe");
        DS.T(tag.transform, GameState.Places[index], 54, DS.Brown, new Vector2(40, 2), new Vector2(240, 90));

        // 탐정 말풍선 + 탐정
        DS.CloudBubble(c, new Vector2(-610, 80), GameState.IntroBubble[index], GameState.IntroHighlight[index]);
        var det = CharacterArt.BuildDetective(c, 400, GameState.Character);
        det.anchoredPosition = new Vector2(-720, -320);
        det.Add<UIBob>().amp = 8;

        // 사건 파일 종이
        Vector2 pc = new Vector2(305, 0);
        DS.Flat(c, Pal.Hex("EBCFAE"), pc + new Vector2(6, -10), new Vector2(1286, 1000), 44, "PaperEdge");
        DS.Flat(c, Pal.Hex("FCF1E7"), pc, new Vector2(1270, 990), 40, "Paper");
        var tape = DS.Flat(c, Pal.Hex("F6B5A8").A(0.85f), pc + new Vector2(0, 492), new Vector2(280, 80), 6, "Tape");
        tape.rectTransform.localRotation = Quaternion.Euler(0, 0, 2f);

        // 사건 목표 (노란 형광펜 밑줄)
        string head = GameState.IntroHeadline[index];
        float hw = Mathf.Min(1040f, head.Length * 52f + 40f);
        DS.Flat(c, Pal.Hex("FFE476"), pc + new Vector2(40, 316), new Vector2(hw, 34), 17, "Marker");
        DS.Magnifier(c, pc + new Vector2(-hw / 2 - 30, 350), 96);
        DS.T(c, head, 54, DS.Brown, pc + new Vector2(40, 340), new Vector2(1080, 84));

        // 게임 방법
        var howTag = DS.Flat(c, Pal.Hex("F8DCC8"), pc + new Vector2(0, 236), new Vector2(230, 62), 31, "HowTag");
        DS.T(howTag.transform, "게임 방법", 32, DS.Brown, Vector2.zero, new Vector2(200, 50));
        var panel = DS.Flat(c, Pal.Hex("FBE7DC"), pc + new Vector2(0, -40), new Vector2(1180, 440), 40, "Steps");
        UIKit.AddOutline(panel, Pal.Hex("F2D3C3"), new Vector2(3, -3));
        var steps = GameState.IntroSteps[index];
        for (int k = 0; k < 3; k++)
        {
            Vector2 sp = pc + new Vector2((k - 1) * 390, 0);
            UIKit.Img(c, Pal.Hex("FDDCD0"), UIKit.Circle, "IconBg").rectTransform.Place(sp + new Vector2(0, 52), new Vector2(230, 230));
            StepIcon(c, sp + new Vector2(0, 52), k);
            DS.Flat(c, DS.NumBrown, sp + new Vector2(-150, -128), new Vector2(46, 46), 10, "Num");
            DS.T(c, (k + 1).ToString(), 30, Color.white, sp + new Vector2(-150, -127), new Vector2(46, 46));
            DS.T(c, steps[k], 30, DS.Brown, sp + new Vector2(28, -128), new Vector2(290, 92), TextAnchor.MiddleLeft);
            if (k < 2) DS.T(c, "▶", 34, DS.NumBrown, sp + new Vector2(195, 52), new Vector2(50, 50));
        }

        DS.Btn(c, "출동!", pc + new Vector2(0, -385), new Vector2(560, 150), DS.Kind.Yellow, () =>
        {
            gm.ClosePopupOf(c);
            StartPlay();
        }, 62);
        gm.MarkDefaultLabel("출동!"); // Enter / 스페이스로도 누름
        Sfx.Play(Sfx.Alert, 0.5f);
    }

    /// <summary>[출동!]: 제한 시간 1분을 시작하고 기본 안내 자막을 띄운다 (안내를 읽는 동안 흐른 시간은 빼고 시작)</summary>
    void StartPlay()
    {
        ResetHintState(false);
        gameLeft = TimeLimit;
        timerStarted = true;
        gm.SetBaseline(Guide);
        gm.Say(Guide + " (1분 안에 해결해요!)");
    }

    /// <summary>
    /// 디자인 사건 안내 카드 (예: Popup_StageSelect_Game1_*): 장소 · 탐정 말풍선 · 놀이 방법 3단계 · [출동!] · 뒤로가기.
    ///   카드 본체("_Smart") + 왼쪽 아래 탐정은 고른 탐정 그림 (공용 기능 Art/DetectiveDesign). 디자인이 없으면 false.
    /// </summary>
    bool ShowIntroDesign()
    {
        var main = IntroDesign != null ? DetectiveDesign.LoadMain(IntroDesign) : null;
        if (main == null) return false;

        var layers = gm.OpenDesignPopup(main, out var root);
        RectTransform stage = null;
        foreach (var img in layers.Values) { stage = (RectTransform)img.transform.parent; break; }
        DetectiveDesign.Apply(main, IntroDesign, layers, stage); // 왼쪽 아래 탐정 = 고른 탐정
        Debug.Log("[안내 메시지] " + DetectiveDesign.Describe(IntroDesign));

        layers.TryGetValue("btn_Back", out var back);
        layers.TryGetValue("btn_Go", out var go);
        DesignLayers.OnClick(back, () => { gm.ClosePopup(root); gm.ExitGame(); });
        gm.MarkDefault(DesignLayers.OnClick(go, () => { gm.ClosePopup(root); StartPlay(); })); // Enter = 출동!
        Sfx.Play(Sfx.Alert, 0.5f);
        return true;
    }

    /// <summary>게임 방법 그림 (도형으로 간단히)</summary>
    void StepIcon(RectTransform c, Vector2 p, int step)
    {
        Color brown = Pal.Hex("B98A6E");
        switch (index * 10 + step)
        {
            case 0: case 20: // 살펴봐요 → 돋보기
                DS.Magnifier(c, p, 150);
                break;
            case 1: // 위험한 친구를 눌러요 → 뛰는 아이 + 속도선
            {
                var kid = CharacterArt.Build(c, 160, -1, CharacterArt.Right, CharacterArt.KidTint);
                kid.anchoredPosition = p + new Vector2(10, 0);
                for (int s = 0; s < 3; s++)
                    DS.Flat(c, brown, p + new Vector2(-75 - s * 6, 20 - s * 22), new Vector2(40, 8), 4, "Speed");
                break;
            }
            case 2: case 12: // 총 3명 → 세 사람
                for (int s = 0; s < 3; s++)
                {
                    var f = CharacterArt.Build(c, 110, -1, CharacterArt.Down, s == 1 ? CharacterArt.KidTint : new Color(0.85f, 0.85f, 1f));
                    f.anchoredPosition = p + new Vector2((s - 1) * 62, -6);
                }
                break;
            case 10: case 30: // 손님 상황 / 엄마 찾기 → 사람 + ?
            {
                var f = CharacterArt.Build(c, 160, -1, CharacterArt.Down, index == 3 ? CharacterArt.MomTint : new Color(1f, 0.88f, 0.8f));
                f.anchoredPosition = p + new Vector2(-20, -4);
                DS.T(c, index == 3 ? "♥" : "?", 64, DS.Brown, p + new Vector2(60, 50), new Vector2(70, 80));
                break;
            }
            case 11: // 행동 카드 → 카드 세 장
                for (int s = 0; s < 3; s++)
                {
                    var card = DS.Flat(c, s == 2 ? Color.white : Pal.Hex("F3E7DC"), p + new Vector2((s - 1) * 28, (s - 1) * 6), new Vector2(84, 112), 12, "Card");
                    card.rectTransform.localRotation = Quaternion.Euler(0, 0, (1 - s) * 12f);
                    UIKit.AddOutline(card, brown, new Vector2(2, -2));
                }
                DS.T(c, "1 2 3", 26, DS.Brown, p + new Vector2(28, 6), new Vector2(84, 40));
                break;
            case 21: // 그림 조각 → 퍼즐 4조각 (하나는 빠짐)
                for (int s = 0; s < 4; s++)
                {
                    Vector2 o = new Vector2(s % 2 == 0 ? -34 : 34, s < 2 ? 34 : -34);
                    if (s == 3) o += new Vector2(30, -24);
                    DS.Flat(c, s == 3 ? Pal.Hex("FFC774") : Pal.Hex("9FC9E8"), p + o, new Vector2(62, 62), 10, "Piece");
                }
                break;
            case 22: // 그림 3개 → 별 세 개
                DS.T(c, "★★★", 58, DS.StarOn, p, new Vector2(220, 80));
                break;
            case 31: // 경보 → 건널목 차단기
                DS.Flat(c, Pal.Hex("5A5F68"), p + new Vector2(-50, -20), new Vector2(12, 120), 4, "Pole");
                for (int s = 0; s < 4; s++)
                    DS.Flat(c, s % 2 == 0 ? Pal.Red : Color.white, p + new Vector2(-10 + s * 30, 30), new Vector2(30, 18), 3, "Bar");
                UIKit.Img(c, Pal.Red, UIKit.Circle, "Lamp").rectTransform.Place(p + new Vector2(-50, 54), new Vector2(34, 34));
                break;
            default: // 엄마 손 잡고 건너기 → 엄마 + 아이
            {
                var mom = CharacterArt.Build(c, 150, -1, CharacterArt.Right, CharacterArt.MomTint);
                mom.anchoredPosition = p + new Vector2(-30, 8);
                var kid = CharacterArt.Build(c, 110, -1, CharacterArt.Right, CharacterArt.KidTint);
                kid.anchoredPosition = p + new Vector2(40, -12);
                break;
            }
        }
    }
}
