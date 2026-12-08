using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// G02 — 승강장·열차·손님·선택지 배치
///
///   그림 (Game/Citizen/Mini game2 → ArtLayers)
///     · 배경  MG_2_BG.psd (캔버스 1680×448): BG_minigame_2(하늘·건너편 승강장·선로) → BG_Flatform(앞 승강장·노란 선) → BG_Loof(지붕 기둥·시계)
///     · 열차  MG_2_BG_Train.psd 의 BG_Train (앞머리가 왼쪽 → 오른쪽에서 들어옴). 배경과 앞 승강장 사이(선로 위)에 그린다.
///     · 손님  CH_7(곱슬머리 아이·내리는 사람 먼저) · CH_9(휴대폰 보는 아이) · CH_8(짐 들고 뛰려는 아이)
///     · 선택지 그림  MG_2_Card.psd: MG_2_n-1 = 안전한 행동 · MG_2_n-2 = 위험한 행동 (n = 손님 카드 번호)
///   그림이 아직 없으면 단색 배경 · 코드 열차 · 예전 인물 그림 · 글자만 있는 선택지를 쓴다.
/// </summary>
public partial class G02Boarding
{
    // ------------------------------------------------------------ 배치 (게임 영역 좌표, 가운데 0,0)
    // 위에서부터: 승강장 장면(MG_2_BG 캔버스 × SceneScale) → 질문 → 선택지 2개(카드 그림 + 문장) → (아래 별)
    static readonly Vector2 CanvasSize = new Vector2(1680, 448);   // MG_2_BG.psd 캔버스 = 장면 안 좌표 (가운데 0,0)
    const float SceneScale = 0.82f;                                  // 게임 영역에 보이는 크기 (1378×367)
    static readonly Vector2 ScenePos = new Vector2(0, 252);
    static readonly Vector2 ChoiceSize = new Vector2(900, 210);
    static readonly float[] ChoiceX = { -470f, 470f };
    const float ChoiceY = -118f;
    const float QuestionY = 38f;
    static readonly Vector2 CardPicSize = new Vector2(270, 189);    // 선택지 안 카드 그림 (MG_2_Card 약 600×420 비율)

    // 승강장 장면 안 좌표 (캔버스 1680×448, 가운데 0,0, 위가 +)
    //   앞 승강장: 끝 y 316 · 노란 선 y ~369 · 바닥 375~448 (PSD 세로 → 장면: 224 − y)
    const float FeetLine = -201f;                                   // 노란 선 뒤 바닥 (사람 발)
    const float PassengerH = 210f;                                  // 손님 키
    const float PeopleY = FeetLine + PassengerH / 2f;               // 손님 그림 가운데
    static readonly Vector2 PassengerHome = new Vector2(-560, PeopleY);
    // 열차 그림(1460×351)을 캔버스 (400, 105) 에 둔 자리 = 바퀴가 선로 위, 앞 승강장에 아래가 가려짐
    static readonly Vector2 TrainSize = new Vector2(1460, 351);
    static readonly Vector2 TrainHome = new Vector2(400 + 730 - 840, 224 - (105 + 175.5f));
    // 열차 그림 속 앞 칸 출입문 (그림 왼쪽 위 기준 x 228~275, y 83~185)
    static readonly Vector2 TrainDoorPx = new Vector2(251.5f, 134f);
    static readonly Vector2 TrainDoorSize = new Vector2(44, 98);
    static readonly Color DoorOpen = Pal.Hex("2B3245");

    int qPos;
    int success;

    RectTransform scene, passengerRoot, propRoot, trainRt, figRt;
    CanvasGroup passengerCg;
    Image trainDoor;
    Color doorClosed = Color.white;
    Text bubbleText, whoText;
    RectTransform choiceRoot;
    Button rightChoice;

    /// <summary>열차 출입문 앞 (승강장 장면 좌표) — 열차 그림의 문 위치에서 계산</summary>
    Vector2 DoorPos = new Vector2(-190, PeopleY);

    /// <summary>게임 화면: 승강장 + 질문 + 선택지 2개 (손님은 도입 연출 뒤에 등장)</summary>
    protected override void Build()
    {
        BuildPlatform();
        DS.T(area, "어떻게 해야 안전할까요?", 36, DS.Brown, new Vector2(0, QuestionY), new Vector2(900, 50)).name = "Question";
        choiceRoot = UIKit.Rect(area, "Choices").Stretch();
        BuildStars(All.Length); // 도운 손님 수 (3명 모두 도우면 사건 해결)
        qPos = 0;
        success = 0;
        UpdateProgress();
    }

    /// <summary>
    /// 승강장 장면: 둥근 테두리 틀(가림) 안에 캔버스 1680×448 을 SceneScale 로 줄여 넣는다.
    /// 그리는 순서: 배경 → 열차 → 앞 승강장 → 지붕 기둥 → 소품 · 손님 · 말풍선.
    /// 열차는 처음에 오른쪽 밖에 있다가 [출동!] 뒤에 들어온다 (Opening).
    /// </summary>
    void BuildPlatform()
    {
        var frame = UIKit.Img(area, Color.white, UIKit.Rounded, "Platform");
        frame.pixelsPerUnitMultiplier = 24f / 30f;
        frame.rectTransform.Place(ScenePos, CanvasSize * SceneScale);
        UIKit.AddOutline(frame, Pal.Hex("E6D5C4"), new Vector2(4, -4));
        frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;

        scene = UIKit.Rect(frame.rectTransform, "Scene").Place(Vector2.zero, CanvasSize);
        scene.localScale = new Vector3(SceneScale, SceneScale, 1f);

        var bg = DesignLayers.Load(ArtLibrary.Design.Game2Bg);
        if (bg == null)
            Debug.LogWarning($"[G02] 승강장 그림 ArtLayers/{ArtLibrary.Design.Game2Bg} 이 없어 단색 배경을 씁니다.");

        // ① 배경 (하늘 · 건너편 승강장 · 선로)
        if (!CanvasLayer(bg, "BG_minigame_2"))
        {
            var sky = UIKit.Img(scene, Color.white, null, "Sky");
            sky.rectTransform.Stretch();
            UIKit.Gradient(sky, Pal.Hex("BFE3F7"), Pal.Hex("E8F3F8"));
        }

        // ② 열차 — 문 위치를 계산한 뒤 화면 오른쪽 밖으로
        BuildTrain();
        trainRt.anchoredPosition += new Vector2(1900, 0);

        // ③ 앞 승강장 (노란 선) · ④ 지붕 기둥 · 시계 (열차 앞)
        if (!CanvasLayer(bg, "BG_Flatform"))
        {
            DS.Flat(scene, Pal.Hex("C7BFBA"), new Vector2(0, -170), new Vector2(CanvasSize.x + 20, 108), 2, "Floor");
            DS.Flat(scene, Pal.Hex("FFE08A"), new Vector2(0, -145), new Vector2(CanvasSize.x + 20, 20), 2, "SafetyLine");
        }
        CanvasLayer(bg, "BG_Loof");

        // 타는 곳 표시 (문 앞 바닥)
        var mark = DS.Flat(scene, Pal.Hex("0A54A6"), new Vector2(DoorPos.x, -195), new Vector2(120, 34), 10, "BoardingMark");
        DS.T(mark.transform, "3호차", 22, Color.white, Vector2.zero, new Vector2(110, 30));

        propRoot = UIKit.Rect(scene, "Props").Stretch();
        passengerRoot = UIKit.Rect(scene, "Passenger").Place(PassengerHome, new Vector2(170, PassengerH + 10));
        passengerCg = passengerRoot.Add<CanvasGroup>();

        // 손님 말풍선: 손님이 나와 있을 때만, 손님 머리 위에 (꼬리가 머리를 가리킴)
        var head = PassengerHome + new Vector2(0, PassengerH / 2f);
        passengerBubble = UIKit.Rect(scene, "PassengerBubble").Place(head + new Vector2(120, 82), new Vector2(460, 128));
        var tail = DS.Flat(passengerBubble, Color.white, new Vector2(-150, -62), new Vector2(30, 30), 4, "BubbleTail");
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.AddOutline(tail, Pal.Hex("E6D5C4"), new Vector2(3, -3));
        var bubble = DS.Flat(passengerBubble, Color.white, Vector2.zero, new Vector2(460, 128), 30, "Bubble");
        UIKit.AddOutline(bubble, Pal.Hex("E6D5C4"), new Vector2(3, -3));
        whoText = DS.T(passengerBubble, "", 24, DS.RibbonDark, new Vector2(0, 40), new Vector2(440, 34));
        bubbleText = DS.T(passengerBubble, "", 30, DS.Brown, new Vector2(0, -14), new Vector2(444, 84));
        bubbleText.lineSpacing = 1.05f;
        passengerBubble.gameObject.SetActive(false);
    }

    /// <summary>MG_2_BG 레이어 하나를 PSD 캔버스 위치 그대로 (캔버스 밖은 틀이 가림). 그림이 없으면 false.</summary>
    bool CanvasLayer(DesignLayers d, string layer)
    {
        if (d == null || !d.Has(layer)) return false;
        var it = d.Items.Find(i => i.Name == layer);
        var spr = d.Sprite(layer);
        if (spr == null) return false;
        var img = UIKit.Img(scene, Color.white, spr, layer);
        img.raycastTarget = false;
        img.rectTransform.Place(CanvasPos(it.X + it.W / 2f, it.Y + it.H / 2f), new Vector2(it.W, it.H));
        return true;
    }

    /// <summary>PSD 캔버스 픽셀(왼쪽 위 0,0) → 장면 좌표 (가운데 0,0, 위가 +)</summary>
    static Vector2 CanvasPos(float x, float y) => new Vector2(x - CanvasSize.x / 2f, CanvasSize.y / 2f - y);

    /// <summary>
    /// 열차: MG_2_BG_Train 의 BG_Train 그림 + 출입문 자리에 문 열림 표시(처음엔 투명 → 열리면 어둡게).
    /// 그림이 없으면 코드로 그린 KTX (앞머리 왼쪽).
    /// </summary>
    void BuildTrain()
    {
        var d = DesignLayers.Load(ArtLibrary.Design.Game2Train);
        var spr = d?.Sprite("BG_Train");
        if (spr != null)
        {
            var img = UIKit.Img(scene, Color.white, spr, "Train");
            img.raycastTarget = false;
            trainRt = img.rectTransform.Place(TrainHome, TrainSize);
            var doorAt = new Vector2(TrainDoorPx.x - TrainSize.x / 2f, TrainSize.y / 2f - TrainDoorPx.y);
            doorClosed = new Color(DoorOpen.r, DoorOpen.g, DoorOpen.b, 0f);
            trainDoor = DS.Flat(trainRt, doorClosed, doorAt, TrainDoorSize, 8, "Door");
            trainDoor.raycastTarget = false;
            DoorPos = new Vector2(TrainHome.x + doorAt.x, PeopleY);
            return;
        }
        var home = new Vector2(TrainHome.x, -40);
        trainRt = UIKit.Train(scene, home, 1100, 190, false);
        var door = trainRt.Find("Door") as RectTransform;
        if (door != null)
        {
            DoorPos = new Vector2(home.x - door.anchoredPosition.x, PeopleY); // 좌우 뒤집힌 열차
            trainDoor = door.GetComponent<Image>();
            if (trainDoor != null) doorClosed = trainDoor.color;
        }
    }

    RectTransform passengerBubble;
    RectTransform phoneInHand;   // 휴대폰 손님 그림 속 휴대폰 — 정답이면 사라짐 (Boarding.cs)

    /// <summary>손님 말풍선 보이기/숨기기</summary>
    void ShowBubble(bool on)
    {
        if (passengerBubble == null) return;
        passengerBubble.gameObject.SetActive(on);
        if (on) StartCoroutine(UIKit.PopIn(passengerBubble, 0.25f));
    }

    /// <summary>다음 손님 등장: 안절부절 흔들리는 손님 + 소품 + 말풍선, 선택지 2개 (좌우 무작위)</summary>
    void ShowPassenger()
    {
        NewProblem();
        ClearHints();
        var p = All[qPos];

        passengerRoot.ClearChildren();
        propRoot.ClearChildren();
        passengerRoot.anchoredPosition = PassengerHome;
        passengerCg.alpha = 1;
        // 손님 그림 = 시민 캐릭터 (Game/Citizen/Mini game2): ① 곱슬머리 아이 CH_7 ② 휴대폰 보는 아이 CH_9 ③ 짐 든 아이 CH_8
        figRt = CitizenFigure(passengerRoot, p.citizen, PassengerH);
        if (figRt == null) figRt = CharacterArt.Build(passengerRoot, PassengerH, -1, CharacterArt.Right, p.tint); // 그림이 없을 때
        figRt.anchoredPosition = Vector2.zero;
        var fidget = figRt.Add<UIBob>(); // 안절부절 (빠르게 들썩임)
        fidget.amp = 5;
        fidget.speed = 14;
        BuildProp(p.prop);
        whoText.text = p.who;
        bubbleText.text = p.bubble;
        StartCoroutine(UIKit.PopIn(passengerRoot, 0.3f));
        ShowBubble(true);

        BuildChoices(p);
        UpdateProgress();
        gm.Say(p.bubble.Replace("\n", " "));
    }

    /// <summary>선택지 2개: 올바른 행동 / 틀린 행동을 좌우 무작위로 (각각 MG_2_Card 그림 n-1 · n-2)</summary>
    void BuildChoices(Passenger p)
    {
        choiceRoot.ClearChildren();
        bool rightLeft = Random.value < 0.5f;
        rightChoice = Choice(rightLeft ? 0 : 1, p.right, true, CardSprite(p.card, true));
        Choice(rightLeft ? 1 : 0, p.wrong, false, CardSprite(p.card, false));
        SetChoicesVisible(true);
    }

    /// <summary>선택지 카드 그림: MG_2_Card 의 MG_2_{card}-1 (안전) / -2 (위험). 없으면 null.</summary>
    static Sprite CardSprite(int card, bool safe)
    {
        if (card <= 0) return null;
        return DesignLayers.Load(ArtLibrary.Design.Game2Cards)?.Sprite($"MG_2_{card}-{(safe ? 1 : 2)}");
    }

    /// <summary>선택지 카드 하나 (A/B 표시 + 상황 그림 + 문장). 그림이 없으면 문장만. 누르면 OnChoice.</summary>
    Button Choice(int side, string label, bool correct, Sprite pic)
    {
        var pos = new Vector2(ChoiceX[side], ChoiceY);
        DS.Flat(choiceRoot, Pal.Hex("E6D5C4"), pos + new Vector2(0, -9), ChoiceSize, 30, "ChoiceShadow");
        var face = DS.Flat(choiceRoot, Pal.Hex("FFFAF2"), pos, ChoiceSize, 30, "Choice" + (side == 0 ? "A" : "B"));
        UIKit.AddOutline(face, Pal.Hex("E6D5C4"), new Vector2(3, -3));

        Vector2 textPos = new Vector2(20, -4), textSize = ChoiceSize - new Vector2(140, 30);
        Vector2 badgePos = new Vector2(-ChoiceSize.x / 2 + 52, ChoiceSize.y / 2 - 48);
        if (pic != null)
        {
            // 왼쪽: 상황 그림 (카드) / 오른쪽: 문장
            float picX = -ChoiceSize.x / 2 + 12 + CardPicSize.x / 2;
            var im = UIKit.Img(face.transform, Color.white, pic, "CardPic");
            im.preserveAspect = true;
            im.raycastTarget = false;
            im.rectTransform.Place(new Vector2(picX, 0), CardPicSize);
            float left = -ChoiceSize.x / 2 + 12 + CardPicSize.x + 20, right = ChoiceSize.x / 2 - 24;
            textPos = new Vector2((left + right) / 2f, -2);
            textSize = new Vector2(right - left, ChoiceSize.y - 30);
            badgePos = new Vector2(-ChoiceSize.x / 2 + 36, ChoiceSize.y / 2 - 32);   // 그림 왼쪽 위 모서리
        }

        var badge = UIKit.Img(face.transform, Pal.Hex("F2AC6B"), UIKit.Circle, "Badge");
        badge.rectTransform.Place(badgePos, new Vector2(56, 56));
        badge.raycastTarget = false;
        UIKit.AddOutline(badge, Color.white, new Vector2(2, -2));
        DS.T(badge.transform, side == 0 ? "A" : "B", 30, Color.white, Vector2.zero, new Vector2(56, 56));
        var t = DS.T(face.transform, label, pic != null ? 38 : 40, DS.Brown, textPos, textSize);
        t.lineSpacing = 1.15f;
        t.raycastTarget = false;
        Button b = null;
        b = UIKit.MakeButton(face, () => OnChoice(correct, b));
        return b;
    }

    void SetChoicesVisible(bool on)
    {
        if (choiceRoot != null) choiceRoot.gameObject.SetActive(on);
        var q = area.Find("Question");
        if (q != null) q.gameObject.SetActive(on);
    }

    /// <summary>위쪽 진행 글자(손님 n / 3)와 별 갱신</summary>
    void UpdateProgress()
    {
        SetProgress($"손님 {Mathf.Min(qPos + 1, All.Length)} / {All.Length}");
        SetStars(success);
    }

    /// <summary>손님 상황 소품 (내리는 사람들 · 휴대폰 · 큰 가방)</summary>
    void BuildProp(Prop kind)
    {
        phoneInHand = null;
        switch (kind)
        {
            case Prop.Alighting: // 열차 문 앞에서 내리고 있는 사람들 (정답이면 먼저 내린 뒤 손님이 탐) — 시민 CH_3(여자아이) · CH_5(두 아이)
                PropAt(CitizenFigure(propRoot, "CH_3", 190f) ?? CharacterArt.Build(propRoot, 190, -1, CharacterArt.Left, new Color(0.8f, 0.8f, 0.85f)), DoorPos + new Vector2(-10, -6), "Exiter");
                PropAt(CitizenFigure(propRoot, "CH_5", 190f, 0) ?? CharacterArt.Build(propRoot, 190, -1, CharacterArt.Left, new Color(0.9f, 0.85f, 0.8f)), DoorPos + new Vector2(110, -10), "Exiter");
                break;
            case Prop.Phone: // 손에 든 휴대폰 (정답이면 넣고 탐)
            {
                // 그림 속에 휴대폰 레이어가 있으면(CH_6_Phone 등) 그대로, 없으면(CH_9) 오른손에 휴대폰을 그려 손님과 함께 움직이게
                var own = figRt != null ? figRt.GetComponentsInChildren<Image>(true) : new Image[0];
                foreach (var im in own) if (im.name.EndsWith("_Phone")) { phoneInHand = im.rectTransform; break; }
                if (phoneInHand == null && figRt != null)
                {
                    var phone = DS.Flat(figRt, Pal.Text, new Vector2(PassengerH * 0.27f, PassengerH * 0.15f), new Vector2(22, 36), 5, "Phone");
                    phone.raycastTarget = false;
                    DS.Flat(phone.transform, Pal.Hex("9FD3F5"), new Vector2(0, 2), new Vector2(16, 26), 3, "Screen").raycastTarget = false;
                    phone.rectTransform.localRotation = Quaternion.Euler(0, 0, -12);
                    phoneInHand = phone.rectTransform;
                }
                if (phoneInHand != null) phoneInHand.gameObject.AddComponent<CanvasGroup>();
                break;
            }
            case Prop.Bag: // 큰 가방: 손님 옆 바닥 (정답이면 들고 천천히 걸어감) — 그림에 가방이 이미 있으면(CH_8 · CH_4) 따로 그리지 않음
            {
                if (figRt != null && HasLayer(figRt, "_Bag", "_SuitCase")) break;
                var bag = UIKit.Rect(propRoot, "Bag").Place(PassengerHome + new Vector2(100, -60), new Vector2(80, 110));
                DS.Flat(bag, Pal.Brown, Vector2.zero, new Vector2(80, 86), 14, "BagBody");
                DS.Flat(bag, Pal.Brown, new Vector2(0, 50), new Vector2(40, 16), 6, "BagHandle");
                DS.Flat(bag, UIKit.Darken(Pal.Brown, 0.8f), new Vector2(0, 6), new Vector2(80, 8), 3, "BagBelt");
                break;
            }
        }
    }

    /// <summary>그림 안에 이름이 suffix 로 끝나는 레이어가 있는지 (예: CH_8_Bag)</summary>
    static bool HasLayer(RectTransform fig, params string[] suffixes)
    {
        foreach (var im in fig.GetComponentsInChildren<Image>(true))
            foreach (var s in suffixes)
                if (im.name.EndsWith(s, System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>
    /// 시민 캐릭터 그림(Game/Citizen/.../CH_n.psd → ArtLayers/CH_n 레이어)을 조립한 사람 한 명.
    /// CharacterArt.Build 처럼 가운데 기준 · 키 height 로 맞춘다 (반환 rect = 그림 전체 크기 · 가운데 피벗). 그림이 없으면 null.
    /// 표정 레이어가 여러 장이면(CH_7 입 3장 · 눈 감은 얼굴) 기본 표정 하나만 보이게 한다.
    /// </summary>
    static RectTransform CitizenFigure(RectTransform parent, string psd, float height, int natural = 1)
    {
        if (string.IsNullOrEmpty(psd)) return null;
        var d = DesignLayers.Load(psd);
        if (d == null) return null;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (var it in d.Items)
        {
            if (!it.Visible) continue;
            minX = Mathf.Min(minX, it.X); minY = Mathf.Min(minY, it.Y);
            maxX = Mathf.Max(maxX, it.X + it.W); maxY = Mathf.Max(maxY, it.Y + it.H);
        }
        if (maxX <= minX || maxY <= minY) return null;
        float w = maxX - minX, h = maxY - minY, k = height / h;
        float cx = (minX + maxX) / 2f, cy = (minY + maxY) / 2f;
        var fig = UIKit.Rect(parent, "Citizen_" + psd).Place(Vector2.zero, new Vector2(w * k, height));
        var art = UIKit.Rect(fig, "Art").Place(Vector2.zero, new Vector2(w, h));
        art.localScale = new Vector3(k, k, 1f);
        foreach (var it in d.Items)
        {
            if (!it.Visible || HiddenExpression(it.Name)) continue;
            var img = UIKit.Img(art, Color.white, d.Sprite(it.Name), it.Name);
            img.raycastTarget = false;
            img.rectTransform.Place(new Vector2(it.X + it.W / 2f - cx, cy - (it.Y + it.H / 2f)), new Vector2(it.W, it.H));
        }
        CitizenRig.Attach(fig, natural, auto: true); // 가는 쪽 보기 · 팔·다리·머리 움직임 · 눈 깜빡임 (Walk 로 걷기 켜고 끔)
        return fig;
    }

    /// <summary>기본 표정이 아닌 입 모양 레이어 — 겹쳐 보이지 않게 뺀다</summary>
    static bool HiddenExpression(string layer) =>
        layer.EndsWith("_Mouth_Oh") || layer.EndsWith("_Mouth_Open"); // 눈 감은 얼굴은 남겨 둠 → CitizenRig 가 깜빡일 때 씀

    /// <summary>시민 그림 걷기 켜기/끄기 (dir: +1 오른쪽 · −1 왼쪽을 봄, 0 이면 방향 그대로) — 그림이 없으면 아무 일도 안 함</summary>
    static void Walk(RectTransform fig, bool on, int dir = 0, float period = 0.18f)
    {
        var rig = fig != null ? fig.GetComponent<CitizenRig>() : null;
        if (rig == null) return;
        if (dir != 0) rig.Face(dir);
        rig.walking = on;
        rig.stepPeriod = period;
    }

    /// <summary>소품의 위치·이름을 정하고 투명도 조절용 CanvasGroup 을 붙임</summary>
    static void PropAt(RectTransform rt, Vector2 pos, string role)
    {
        rt.anchoredPosition = pos;
        rt.name = role;
        rt.gameObject.AddComponent<CanvasGroup>();
    }
}
