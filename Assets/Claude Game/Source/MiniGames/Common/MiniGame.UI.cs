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
        if (ShowIntroCustom()) return;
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

    /// <summary>
    /// 게임마다 따로 만든 사건 안내 카드 (예: G04 건널목 = Guide message 시안의 팝업). 만들었으면 true.
    /// 카드의 [출동!]은 StartPlay() 를 불러야 한다.
    /// </summary>
    protected virtual bool ShowIntroCustom() => false;

    /// <summary>[출동!] 직후 게임별 도입 연출 (예: G02 열차 도착 + 내레이션). 기본은 없음.</summary>
    protected virtual void OnPlayStart() { }

    /// <summary>[출동!]: 제한 시간 1분을 시작하고 기본 안내 자막을 띄운다 (안내를 읽는 동안 흐른 시간은 빼고 시작)</summary>
    protected void StartPlay()
    {
        ResetHintState(false);
        gameLeft = TimeLimit;
        timerStarted = true;
        gm.SetBaseline(Guide);
        gm.Say(Guide + " (1분 안에 해결해요!)");
        OnPlayStart();
    }

    // ------------------------------------------------------------ 사건 안내 팝업 (시안: Game map/Crossing Game/Guide message.png)
    static readonly Color IntroText = Pal.Hex("8C6249");
    static readonly Color IntroAccent = Pal.Hex("F2AC6B");

    /// <summary>
    /// 게임 화면을 갈색으로 흐리게 덮고, 황토 테두리 + 위쪽 손잡이 탭이 달린 크림색 카드를 띄운다:
    /// "장소 · 사건 안내" · 왼쪽 탐정 · 오른쪽 대사(+ 주황 강조) · 사건 목표 · 번호 3단계 · [출동!]
    /// 글자는 GameState 의 IntroBubble/IntroHighlight/IntroHeadline/IntroSteps. ShowIntroCustom 에서 부른다.
    /// 좌표는 1920×1080 기준 (시안 1804×1010 을 1.064배).
    /// </summary>
    protected bool ShowIntroPopup()
    {
        var layer = gm.OpenLayer(DS.DimDark);
        var card = UIKit.Rect(layer, "CaseIntro").Place(Vector2.zero, new Vector2(1128, 814));
        StartCoroutine(UIKit.PopIn(card, 0.3f));

        // 카드 틀: 그림자 → 황토 테두리 → 크림 종이 → 위쪽 손잡이 탭
        DS.Flat(card, Pal.Hex("D2C5B6"), new Vector2(0, -14), new Vector2(1128, 814), 56, "Shadow");
        DS.Flat(card, Pal.Hex("DFBE8D"), Vector2.zero, new Vector2(1128, 814), 56, "Border");
        DS.Flat(card, Pal.Hex("FEFCF5"), Vector2.zero, new Vector2(1090, 776), 42, "Paper");
        DS.Flat(card, Pal.Hex("B28F66"), new Vector2(0, 399), new Vector2(345, 74), 30, "Tab");

        DS.T(card, $"{GameState.Places[index]} · 사건 안내", 54, IntroText, new Vector2(0, 285), new Vector2(900, 80));

        // 왼쪽 탐정 (고른 탐정)
        var det = CharacterArt.BuildDetective(card, 234, GameState.Character);
        det.anchoredPosition = new Vector2(-357, 106);
        det.Add<UIBob>().amp = 6;

        // 오른쪽 탐정 대사 + 강조
        DS.T(card, GameState.IntroBubble[index], 36, IntroText, new Vector2(150, 150), new Vector2(600, 160)).lineSpacing = 1.15f;
        var hl = DS.T(card, GameState.IntroHighlight[index], 48, IntroAccent, new Vector2(150, 53), new Vector2(420, 64));
        hl.Add<UIPulse>().amount = 0.04f;

        // 사건 목표
        DS.T(card, GameState.IntroHeadline[index], 44, IntroText, new Vector2(0, -43), new Vector2(1000, 64));

        // 번호 3단계 (주황 동그라미 + 한 줄 문장)
        var steps = GameState.IntroSteps[index];
        for (int k = 0; k < 3; k++)
        {
            float y = -118 - k * 54;
            UIKit.Img(card, IntroAccent, UIKit.Circle, "Num").rectTransform.Place(new Vector2(-398, y), new Vector2(38, 38));
            DS.T(card, (k + 1).ToString(), 24, Color.white, new Vector2(-398, y + 1), new Vector2(38, 38));
            DS.T(card, steps[k].Replace("\n", " "), 30, IntroText, new Vector2(-357 + 330, y), new Vector2(660, 48), TextAnchor.MiddleLeft);
        }

        DS.Btn(card, "출동!", new Vector2(0, -325), new Vector2(328, 92), DS.Kind.Orange, () =>
        {
            gm.ClosePopupOf(card);
            StartPlay();
        }, 46);
        gm.MarkDefaultLabel("출동!"); // Enter / 스페이스로도 누름
        Sfx.Play(Sfx.Alert, 0.5f);
        return true;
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
        AnimateIntroDetective(layers); // 돋보기를 눈에 갖다 대고 살펴본 뒤 내리기를 반복
        if (IntroDesign == ArtLibrary.Design.StageSelectGame1 && layers.TryGetValue("popup_StageSelect", out var card))
            Game1StepCitizens(card.rectTransform); // 놀이 방법 3단계 그림 → 시민 캐릭터 CH_1~CH_6

        layers.TryGetValue("btn_Back", out var back);
        layers.TryGetValue("btn_Go", out var go);
        DesignLayers.OnClick(back, () => { gm.ClosePopup(root); gm.ExitGame(); });
        gm.MarkDefault(DesignLayers.OnClick(go, () => { gm.ClosePopup(root); StartPlay(); })); // Enter = 출동!
        Sfx.Play(Sfx.Alert, 0.5f);
        return true;
    }

    /// <summary>
    /// 대합실 사건 안내 카드(Popup_StageSelect_Game1, Game map/Platform two)의 놀이 방법 3단계 그림을 시민 캐릭터로 바꾼다.
    /// 카드 그림에 들어 있는 원래 그림(달리는 실루엣 · 뛰는 아이 · 실루엣 셋)은 흰색으로 덮고 그 자리에:
    ///   ① 움직이는 친구들을 살펴보아요   → CH_2(엄마와 아이) · CH_5(두 아이)가 걸어가는 모습 + 속도선
    ///   ② 위험한 행동을 찾아서 눌러봐요 → CH_6(손 번쩍 든 아이) + 누르는 표시(동그라미 · 노란 반짝 줄)
    ///   ③ 3명의 친구들을 찾아보세요!    → CH_1(아저씨) · CH_3(여자아이) · CH_4(여행 가방 아이) 딱 세 명 + 머리 위 빨간 표시
    /// 좌표는 PSD(1920×1080) 기준이고, 카드 그림(PSD 104,84 · 1712×912)의 자식으로 붙여 창이 열릴 때 함께 움직인다.
    /// </summary>
    static void Game1StepCitizens(RectTransform card)
    {
        Vector2 P(float x, float y) => new Vector2(x - 960f, 540f - y);      // PSD → 카드 안 좌표
        var white = Color.white;
        var brown = Pal.Hex("C9967A");
        // 원래 그림 덮기 (번호 동그라미·화살표·아래 글자는 그대로)
        DS.Flat(card, white, P(1087f, 476f), new Vector2(150, 151), 8, "Step1Cover");
        DS.Flat(card, white, P(1324f, 479f), new Vector2(174, 157), 8, "Step2Cover");
        DS.Flat(card, white, P(1576f, 466f), new Vector2(173, 131), 8, "Step3Cover");

        RectTransform Fig(string psd, float h, Vector2 feetPsd, float bobPhase)
        {
            var f = CharacterArt.BuildCitizen(card, psd, h);
            if (f == null) return null;
            f.anchoredPosition = P(feetPsd.x, feetPsd.y) + new Vector2(0, h / 2f);   // 발밑을 feet 에
            var bob = f.gameObject.AddComponent<UIBob>(); bob.amp = 3f; bob.speed = 4f; bob.phase = bobPhase;
            return f;
        }

        // ① 움직이는 친구들: 걸어가는 엄마와 아이 + 두 아이, 뒤쪽(왼쪽)에 속도선
        Fig("CH_2", 118f, new Vector2(1050f, 545f), 0f);
        Fig("CH_5", 90f, new Vector2(1128f, 545f), 1.2f);
        for (int i = 0; i < 2; i++)
            DS.Flat(card, brown, P(998f - i * 6, 500f + i * 18), new Vector2(26 - i * 6, 6), 3, "Speed");

        // ② 위험한 행동: 손을 번쩍 든 아이 + 누르는 동그라미 + 노란 반짝 줄
        var kid = Fig("CH_6", 140f, new Vector2(1318f, 552f), 0.6f);
        var ring = UIKit.Img(card, new Color(1f, 0.82f, 0.25f, 0.9f), UIKit.Ring, "TapRing");
        ring.rectTransform.Place(P(1330f, 478f), new Vector2(150, 150));
        ring.gameObject.AddComponent<UIPulse>().amount = 0.08f;
        ring.transform.SetSiblingIndex(kid != null ? kid.GetSiblingIndex() : ring.transform.GetSiblingIndex()); // 아이 뒤에
        for (int i = 0; i < 3; i++)
        {
            var ray = DS.Flat(card, Pal.Hex("F7C23B"), P(1388f + i * 12, 412f + i * 12), new Vector2(7, 22), 3, "Spark");
            ray.rectTransform.localRotation = Quaternion.Euler(0, 0, -30f - i * 30f);
        }

        // ③ 3명의 친구들: 아저씨 · 여자아이 · 여행 가방 아이 (한 사람씩만 있는 그림으로 딱 세 명) + 머리 위 빨간 표시 셋
        Fig("CH_1", 96f, new Vector2(1513f, 528f), 0.3f);
        Fig("CH_3", 96f, new Vector2(1565f, 528f), 1.5f);
        Fig("CH_4", 88f, new Vector2(1628f, 528f), 2.4f);
        for (int i = 0; i < 3; i++)
        {
            var mark = DS.Flat(card, Pal.Hex("F07A6A"), P(1513f + i * 57, 420f + (i == 1 ? -6 : 0)), new Vector2(7, 22), 3, "Alert");
            mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 30f - i * 30f);
        }
        foreach (var g in card.GetComponentsInChildren<UnityEngine.UI.Graphic>())
            if (g.gameObject != card.gameObject) g.raycastTarget = false;   // 그림만 — 누르기는 카드·버튼이 받음
    }

    /// <summary>안내 카드 왼쪽 아래 탐정(지금 보이는 …_Face · …_UpperBody · …_Arm 레이어)에 돋보기 살펴보기 움직임을 붙인다</summary>
    static void AnimateIntroDetective(System.Collections.Generic.Dictionary<string, UnityEngine.UI.Image> layers)
    {
        UnityEngine.UI.Image Find(string tail)
        {
            foreach (var kv in layers)
                if (kv.Key.EndsWith(tail) && kv.Value != null && kv.Value.gameObject.activeSelf) return kv.Value;
            return null;
        }
        var arm = Find("_Arm");
        if (arm == null) return;
        arm.gameObject.AddComponent<IntroInspect>().Setup(arm, Find("_Face"), Find("_UpperBody"));
    }

    /// <summary>게임 방법 그림 (도형으로 간단히)</summary>
    void StepIcon(RectTransform c, Vector2 p, int step)
    {
        Color brown = Pal.Hex("B98A6E");
        switch (index * 10 + step)
        {
            case 0: // 살펴봐요 → 돋보기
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
            case 10: case 20: // 손님 상황 / 엄마 찾기 → 사람 + ?
            {
                var f = CharacterArt.Build(c, 160, -1, CharacterArt.Down, index == GameState.CrossingGame ? CharacterArt.MomTint : new Color(1f, 0.88f, 0.8f));
                f.anchoredPosition = p + new Vector2(-20, -4);
                DS.T(c, index == GameState.CrossingGame ? "♥" : "?", 64, DS.Brown, p + new Vector2(60, 50), new Vector2(70, 80));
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
            case 21: // 경보 → 건널목 차단기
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


/// <summary>
/// 사건 안내 카드(Popup_StageSelect_Game1_*) 왼쪽 아래 탐정: 돋보기를 눈에 갖다 대고 이리저리 살펴본 뒤 원래 자세로 돌아오기를 반복한다.
///   팔 레이어(137×236: 위쪽 돋보기 · 아래쪽 소매)를 팔꿈치(아래쪽)를 축으로 돌려 들어 올리면 렌즈가 오른쪽 눈 앞에 온다.
///   렌즈는 하늘색으로 칠해져 있어 눈을 가리므로, 실행할 때 팔 그림에서 렌즈 하늘색을 지워(ClearLens) 투명한 유리로 만든다 → 렌즈 너머로 진짜 눈이 비쳐 보임.
///   순서(약 4.6초 반복): 가만히(살짝 숨쉬기) 1.8초 → 들어 올리기 0.5초 → 살펴보기 1.6초 → 내리기 0.5초 → 반짝 ✦
///   좌표 기준은 PSD 팔 레이어 (Smart/Sparkle/Careful 모두 같은 크기·자리).
/// </summary>
public class IntroInspect : MonoBehaviour
{
    const float Idle = 1.8f, Raise = 0.5f, Look = 1.6f, Lower = 0.5f;
    const float LiftDeg = 24f, LiftUp = 36f, LiftScale = 1.1f;  // 팔꿈치 축 회전 · 위로 · 렌즈가 가까워 보이게
    static readonly Vector2 Elbow = new Vector2(40f, 225f);     // 팔 레이어 안 팔꿈치 (왼쪽 위 기준 px)
    static readonly Vector2 Lens = new Vector2(73f, 62f);       // 팔 레이어 안 렌즈 가운데

    RectTransform arm, face, body;
    Vector2 armPos, facePos, bodyPos;
    const float LensD = 92f;                                    // 렌즈 안쪽 지름 (팔 레이어 px)
    RectTransform lens, sparkle;
    UnityEngine.UI.Image tint, glare;
    float t;

    static readonly System.Collections.Generic.Dictionary<Sprite, Sprite> clearCache = new System.Collections.Generic.Dictionary<Sprite, Sprite>();

    /// <summary>
    /// 팔 그림에서 렌즈 안 하늘색 유리를 지운(투명) 복사본을 만든다. 텍스처가 읽기 불가여도 되도록 RenderTexture 로 복사.
    /// 렌즈 가운데 색에서 바깥으로 16방향을 따라가며 색이 달라지는 곳(갈색 테)까지를 렌즈로 본다.
    /// </summary>
    static Sprite ClearLens(Sprite src, Vector2 layerSize)
    {
        if (src == null) return null;
        if (clearCache.TryGetValue(src, out var done) && done != null) return done;
        try
        {
            var tex = src.texture;
            int w = tex.width, h = tex.height;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            var px = copy.GetPixels32();
            float sx = w / Mathf.Max(1f, layerSize.x), sy = h / Mathf.Max(1f, layerSize.y);
            float cx = Lens.x * sx, cy = h - Lens.y * sy;                 // 텍스처는 아래가 0
            var glassC = px[Mathf.Clamp((int)cy, 0, h - 1) * w + Mathf.Clamp((int)cx, 0, w - 1)];
            bool Glass(Color32 c) => c.a > 200 && Mathf.Abs(c.r - glassC.r) + Mathf.Abs(c.g - glassC.g) + Mathf.Abs(c.b - glassC.b) < 70;
            if (!Glass(glassC) || glassC.b < glassC.r) return null;      // 렌즈 가운데가 하늘색이 아니면 손대지 않음
            float r = LensD * 0.6f * sx;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f, d = 0f;
                while (d < LensD * sx)
                {
                    int x = (int)(cx + Mathf.Cos(a) * d), y = (int)(cy + Mathf.Sin(a) * d);
                    if (x < 0 || y < 0 || x >= w || y >= h || !Glass(px[y * w + x])) break;
                    d += 0.5f;
                }
                r = Mathf.Min(r, d);
            }
            r += 1.2f * sx;                                               // 테두리와 섞인 하늘색 가장자리까지
            for (int y = Mathf.Max(0, (int)(cy - r - 2)); y <= Mathf.Min(h - 1, (int)(cy + r + 2)); y++)
                for (int x = Mathf.Max(0, (int)(cx - r - 2)); x <= Mathf.Min(w - 1, (int)(cx + r + 2)); x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d > r) continue;
                    var c = px[y * w + x];
                    float keep = Mathf.Clamp01(d - (r - 1.5f));              // 가장자리 1.5px 는 부드럽게
                    if (d < r - 1.5f || Glass(c)) c.a = (byte)(c.a * keep);
                    px[y * w + x] = c;
                }
            copy.SetPixels32(px);
            copy.Apply();
            var s = Sprite.Create(copy, new Rect(0, 0, w, h), new Vector2(src.pivot.x / src.rect.width, src.pivot.y / src.rect.height), src.pixelsPerUnit);
            s.name = src.name + "_ClearLens";
            clearCache[src] = s;
            return s;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[안내 카드] 돋보기 렌즈를 투명하게 바꾸지 못했어요: " + e.Message);
            return null;
        }
    }

    public void Setup(UnityEngine.UI.Image armImg, UnityEngine.UI.Image faceImg, UnityEngine.UI.Image bodyImg)
    {
        arm = armImg.rectTransform;
        face = faceImg != null ? faceImg.rectTransform : null;
        body = bodyImg != null ? bodyImg.rectTransform : null;

        // 팔: 축을 팔꿈치로 (그림 자리는 그대로)
        var size = arm.sizeDelta;
        var pivot = new Vector2(Elbow.x / size.x, 1f - Elbow.y / size.y);
        arm.anchoredPosition += Vector2.Scale(pivot - arm.pivot, size);
        arm.pivot = pivot;
        armPos = arm.anchoredPosition;
        // 얼굴: 축을 목(아래 가운데)으로
        if (face != null)
        {
            var fs = face.sizeDelta;
            var fp = new Vector2(0.5f, 0.06f);
            face.anchoredPosition += Vector2.Scale(fp - face.pivot, fs);
            face.pivot = fp;
            facePos = face.anchoredPosition;
        }
        if (body != null) bodyPos = body.anchoredPosition;

        // 렌즈 = 투명한 유리: 팔 그림의 하늘색 렌즈를 지워(ClearLens) 뒤의 얼굴·눈이 그대로 비쳐 보이게 한다.
        // 유리 느낌은 아주 옅은 반사광(빗금 하이라이트)만 남긴다.
        var cleared = ClearLens(armImg.sprite, size);
        if (cleared != null) armImg.sprite = cleared;
        Vector2 lensLocal = new Vector2(Lens.x - size.x * pivot.x, (size.y - Lens.y) - size.y * pivot.y);
        lens = UIKit.Rect(arm, "LensGlass").Place(lensLocal, new Vector2(LensD, LensD));
        glare = UIKit.Img(lens, new Color(1f, 1f, 1f, 0.7f), UIKit.Circle, "Glare");                 // 반짝 비치는 빛 (왼쪽 위)
        glare.rectTransform.Place(new Vector2(-22, 22), new Vector2(24, 12));
        glare.rectTransform.localRotation = Quaternion.Euler(0, 0, 40);
        tint = UIKit.Img(lens, new Color(1f, 1f, 1f, 0.45f), UIKit.Circle, "Glare2");               // 작은 반사 점
        tint.rectTransform.Place(new Vector2(-6, 31), new Vector2(8, 8));
        // 다 살펴본 뒤 반짝 ✦ (렌즈 옆)
        sparkle = UIKit.StarShape(arm, Pal.Yellow, lensLocal + new Vector2(62, 40), 34);
        sparkle.localScale = Vector3.zero;
        foreach (var g in arm.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        t = Random.Range(0f, 0.8f);
    }

    static float Ease(float k) => k * k * (3f - 2f * k);

    void Update()
    {
        if (arm == null) return;
        t += Time.unscaledDeltaTime;
        float cycle = Idle + Raise + Look + Lower;
        float c = Mathf.Repeat(t, cycle);
        float lift;                                   // 0 = 원래 자세, 1 = 돋보기를 눈에
        if (c < Idle) lift = 0f;
        else if (c < Idle + Raise) lift = Ease((c - Idle) / Raise);
        else if (c < Idle + Raise + Look) lift = 1f;
        else lift = 1f - Ease((c - Idle - Raise - Look) / Lower);
        float looking = c >= Idle + Raise && c < Idle + Raise + Look ? (c - Idle - Raise) / Look : -1f;

        // 숨쉬기 (몸 전체 살짝 위아래)
        float breathe = Mathf.Sin(t * 2.2f) * 3f;
        if (body != null) body.anchoredPosition = bodyPos + new Vector2(0, breathe * 0.6f);

        // 팔: 팔꿈치 축으로 들어 올림 + 살펴보는 동안 이리저리 (작은 원)
        float scanX = 0f, scanY = 0f, scanRot = 0f;
        if (looking >= 0f)
        {
            float a = looking * Mathf.PI * 2f;
            scanX = Mathf.Sin(a) * 8f; scanY = Mathf.Sin(a * 2f) * 4f; scanRot = Mathf.Sin(a) * 3f;
        }
        arm.anchoredPosition = armPos + new Vector2(scanX * lift, LiftUp * lift + scanY + breathe);
        arm.localRotation = Quaternion.Euler(0, 0, LiftDeg * lift + scanRot + Mathf.Sin(t * 1.7f) * 1.5f * (1f - lift));
        arm.localScale = Vector3.one * Mathf.Lerp(1f, LiftScale, lift);

        // 얼굴: 돋보기 쪽(오른쪽)으로 살짝 고개를 기울이고, 살펴볼 땐 갸웃
        if (face != null)
        {
            face.anchoredPosition = facePos + new Vector2(0, breathe);
            face.localRotation = Quaternion.Euler(0, 0, -4f * lift + (looking >= 0f ? Mathf.Sin(looking * Mathf.PI * 2f) * 2f : 0f));
        }

        // 유리 반사광: 렌즈를 눈에 댔을 때 살짝 반짝 (렌즈 자체는 투명 → 뒤의 눈이 그대로 보임)
        float shine = 0.45f + 0.35f * lift + (looking >= 0f ? Mathf.Sin(looking * Mathf.PI * 4f) * 0.1f : 0f);
        glare.color = new Color(1f, 1f, 1f, shine);
        tint.color = new Color(1f, 1f, 1f, shine * 0.7f);

        // 내리고 난 직후 반짝 ✦
        float pop = c < 0.5f ? Mathf.Sin(c / 0.5f * Mathf.PI) : 0f;
        sparkle.localScale = Vector3.one * pop;
        sparkle.localRotation = Quaternion.Euler(0, 0, c * 240f);
    }
}