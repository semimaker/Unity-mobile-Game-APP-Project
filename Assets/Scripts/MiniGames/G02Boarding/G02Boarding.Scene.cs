using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>G02 — 승강장·열차·손님·카드 배치</summary>
public partial class G02Boarding
{
    // ------------------------------------------------------------ 배치 (게임 영역 좌표, 가운데 0,0 = 화면 y -100)
    // 위에서부터: 승강장 장면(높이 300) → 정답 칸 3개 → 카드 놓는 곳 3개 → (아래 별 5개)
    // 서로 겹치지 않도록 줄 사이 간격을 두고, [안내하기]는 오른쪽 가운데에 따로 둔다.
    static readonly Color[] CardColors = { Pal.Hex("FFE3C2"), Pal.Hex("D7ECFF"), Pal.Hex("DDF5D5") };
    static readonly Vector2[] SlotPos = { new Vector2(-330, 5), new Vector2(0, 5), new Vector2(330, 5) };
    static readonly Vector2[] TrayPos = { new Vector2(-330, -145), new Vector2(0, -145), new Vector2(330, -145) };
    static readonly Vector2 CardSize = new Vector2(220, 124);
    static readonly Vector2 ScenePos = new Vector2(0, 238); // 위쪽 제목줄과 넉넉히 떨어지도록
    static readonly Vector2 SceneSize = new Vector2(1720, 300);

    // 승강장 장면 안 좌표 (높이 300: 천장 120~150, 벽, 바닥 -150~-36)
    const float FloorTop = -36f;
    const float PeopleY = -5f;                                  // 사람(키 170) 발이 바닥 위에 오도록
    static readonly Vector2 PassengerHome = new Vector2(-250, PeopleY);

    List<int> queue = new List<int>();
    readonly List<int> failed = new List<int>();
    int qPos;
    int success;
    int served;
    bool retryRound;

    RectTransform scene, passengerRoot, propRoot, trainRt;
    CanvasGroup passengerCg;
    Text bubbleText, whoText;
    readonly RectTransform[] slots = new RectTransform[3];
    readonly DragItem[] cards = new DragItem[3];
    readonly int[] cardSlot = new int[3];
    readonly int[] slotCard = new int[3];
    readonly int[] cardTray = new int[3];
    Button guideBtn;

    /// <summary>열차 출입문 앞 (승강장 장면 좌표) — 실제 열차 그림의 문 위치에서 계산</summary>
    Vector2 DoorPos = new Vector2(160, PeopleY);

    /// <summary>게임 화면: 승강장 + 빈칸 3개 + 카드 3장 + [안내하기] 버튼</summary>
    protected override void Build()
    {
        BuildPlatform();

        for (int i = 0; i < 3; i++)
        {
            var s = DS.Flat(area, Color.white, SlotPos[i], CardSize + new Vector2(14, 14), 24, "Slot" + i);
            UIKit.AddOutline(s, Pal.Hex("E6D5C4"), new Vector2(3, -3));
            DS.T(s.transform, (i + 1).ToString(), 64, DS.StarOff, Vector2.zero, CardSize);
            slots[i] = s.rectTransform;
            if (i < 2) UIKit.Arrow(area, DS.Taupe, (SlotPos[i] + SlotPos[i + 1]) / 2, 30, -90);
        }

        guideBtn = DS.Btn(area, "안내하기", new Vector2(720, -70), new Vector2(300, 120), DS.Kind.Orange, OnGuide, 46);
        gm.MarkDefaultLabel("안내하기"); // Enter / 스페이스로도 누름
        BuildStars(5); // 도운 손님 수 (5명 중 3명 이상이면 사건 해결)

        queue = new List<int> { 0, 1, 2, 3, 4 };
        qPos = 0;
        ShowPassenger();
    }

    /// <summary>
    /// 1번 승강장 장면 (높이 300): 천장·조명 / 벽(역명판·전광판) / 열차 / 바닥·노란 안전선·타는 곳 표시.
    /// 모든 요소가 서로 겹치지 않도록 높이별로 나눠 배치하고, 작은 도형은 납작한 모양을 쓴다.
    /// </summary>
    void BuildPlatform()
    {
        var bg = UIKit.Img(area, Color.white, UIKit.Rounded, "Platform");
        bg.pixelsPerUnitMultiplier = 24f / 30f;
        bg.rectTransform.Place(ScenePos, SceneSize);
        UIKit.Gradient(bg, Pal.Hex("F8F1E6"), Pal.Hex("EDE1D0"));
        UIKit.AddOutline(bg, Pal.Hex("E6D5C4"), new Vector2(4, -4));
        bg.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        scene = bg.rectTransform;

        // 천장 + 조명 (120 ~ 150)
        DS.Flat(scene, Pal.Hex("D9C6AE"), new Vector2(0, 138), new Vector2(SceneSize.x + 20, 36), 2, "Ceiling");
        for (int i = 0; i < 7; i++)
            DS.Flat(scene, Color.white, new Vector2(-780 + i * 260, 128), new Vector2(150, 8), 4, "Lamp");

        // 열차 (벽 앞, 바닥 뒤) — 바퀴는 바닥에 가려짐
        trainRt = UIKit.Train(scene, new Vector2(470, 2), 900, 150, true);
        var door = trainRt.Find("Door") as RectTransform;
        if (door != null) DoorPos = new Vector2(trainRt.anchoredPosition.x + door.anchoredPosition.x, PeopleY);

        // 역명판 (왼쪽 위) + 전광판 (오른쪽 위, 열차 지붕보다 위)
        StationProps.Sign(scene, new Vector2(-560, 94), new Vector2(270, 50), GameState.Station + " · 1번 승강장", 24);
        StationProps.LedBoard(scene, new Vector2(560, 100), new Vector2(320, 36), "KTX 곧 도착합니다", 22);

        // 승강장 바닥 (-150 ~ -36)
        StationProps.Floor(scene, SceneSize.y / 2 + FloorTop, 15, -840, -100, 96);
        // 승강장 끝 흰 선 + 노란 점자 안전선
        DS.Flat(scene, Color.white, new Vector2(0, FloorTop - 2), new Vector2(SceneSize.x + 20, 6), 2, "Edge");
        StationProps.SafetyLine(scene, FloorTop - 18, SceneSize.x + 20, 20, 72, -852);
        // 타는 곳 표시 (출입문 앞 바닥)
        var mark = DS.Flat(scene, Pal.Hex("0A54A6"), new Vector2(DoorPos.x, -112), new Vector2(120, 34), 10, "BoardingMark");
        DS.T(mark.transform, "3호차", 22, Color.white, Vector2.zero, new Vector2(110, 30));

        propRoot = UIKit.Rect(scene, "Props").Stretch();
        passengerRoot = UIKit.Rect(scene, "Passenger").Place(PassengerHome, new Vector2(150, 190));
        passengerCg = passengerRoot.Add<CanvasGroup>();

        // 손님 말풍선 (왼쪽, 역명판 아래)
        var bubble = DS.Flat(scene, Color.white, new Vector2(-575, -8), new Vector2(460, 126), 30, "Bubble");
        UIKit.AddOutline(bubble, Pal.Hex("E6D5C4"), new Vector2(3, -3));
        var tail = DS.Flat(scene, Color.white, new Vector2(-340, -20), new Vector2(30, 30), 4, "BubbleTail");
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        whoText = DS.T(bubble.transform, "", 26, DS.RibbonDark, new Vector2(0, 34), new Vector2(420, 40));
        bubbleText = DS.T(bubble.transform, "", 34, DS.Brown, new Vector2(0, -14), new Vector2(420, 60));
    }

    /// <summary>다음 손님 등장: 손님 그림·상황 소품·말풍선, 카드를 섞어 트레이에 새로 놓음</summary>
    void ShowPassenger()
    {
        NewProblem(false);
        ClearHints();
        var p = All[queue[qPos]];

        // 손님 + 상황 소품
        passengerRoot.ClearChildren();
        propRoot.ClearChildren();
        passengerRoot.anchoredPosition = PassengerHome;
        passengerCg.alpha = 1;
        var fig = CharacterArt.Build(passengerRoot, 170, -1, CharacterArt.Right, p.tint);
        fig.anchoredPosition = Vector2.zero;
        BuildProp(queue[qPos]);
        whoText.text = p.who;
        bubbleText.text = p.bubble;
        StartCoroutine(UIKit.PopIn(passengerRoot, 0.3f));

        // 카드: 무작위 순서로 트레이에 노출
        for (int i = 0; i < 3; i++) if (cards[i] != null) Destroy(cards[i].gameObject);
        var order = new List<int> { 0, 1, 2 };
        for (int i = 0; i < 3; i++) { int j = Random.Range(i, 3); (order[i], order[j]) = (order[j], order[i]); }
        if (order[0] == 0 && order[1] == 1) (order[0], order[2]) = (order[2], order[0]); // 처음부터 정답 순서 방지
        for (int i = 0; i < 3; i++)
        {
            cardTray[order[i]] = i;
            cardSlot[order[i]] = -1;
            slotCard[i] = -1;
        }
        for (int c = 0; c < 3; c++) cards[c] = BuildCard(c, p.cards[c]);

        UpdateGuideBtn();
        UpdateProgress();

        if (retryRound) { problemHintUsed = true; ShowFirstSlotHint(); }
        if (guideMode) StartCoroutine(AutoSolve());
        else gm.Say(p.bubble);
    }

    /// <summary>손님 상황 소품 (0 내리는 사람 · 1 무거운 가방 · 2 승강장 틈)</summary>
    void BuildProp(int i)
    {
        switch (i)
        {
            case 0: // 내리는 사람들
                // 열차 문 앞에서 내리고 있는 사람들 (정답을 맞히면 먼저 내린 뒤 손님이 탐)
                Prop(CharacterArt.Build(propRoot, 150, -1, CharacterArt.Right, new Color(0.8f, 0.8f, 0.85f)), DoorPos + new Vector2(-10, 4), "Exiter");
                Prop(CharacterArt.Build(propRoot, 150, -1, CharacterArt.Right, new Color(0.9f, 0.85f, 0.8f)), DoorPos + new Vector2(70, 0), "Exiter");
                break;
            case 1: // 큰 가방: 손님 옆 바닥에 놓여 있다가, 정답을 맞히면 손님이 들고 탄다 (BoardingScene)
            {
                var bag = UIKit.Rect(propRoot, "Bag").Place(PassengerHome + new Vector2(88, -52), new Vector2(70, 100));
                DS.Flat(bag, Pal.Brown, Vector2.zero, new Vector2(70, 76), 14, "BagBody");
                DS.Flat(bag, Pal.Brown, new Vector2(0, 44), new Vector2(36, 14), 6, "BagHandle");
                DS.Flat(bag, UIKit.Darken(Pal.Brown, 0.8f), new Vector2(0, 6), new Vector2(70, 8), 3, "BagBelt");
                break;
            }
            case 2: // 휴대폰
                DS.Flat(propRoot, Pal.Text, PassengerHome + new Vector2(44, 6), new Vector2(24, 40), 5, "Phone");
                break;
            case 3: // 들어오는 열차 (속도선)
                for (int s = 0; s < 3; s++)
                    DS.Flat(propRoot, DS.Taupe, new Vector2(-40 - s * 12, 50 - s * 28), new Vector2(80, 8), 4, "Speed");
                break;
            case 4: // 앞사람 줄
                // 줄 서 있는 앞사람들 (정답을 맞히면 차례대로 먼저 탐)
                Prop(CharacterArt.Build(propRoot, 160, -1, CharacterArt.Right, new Color(0.85f, 0.85f, 1f)), new Vector2(-100, PeopleY), "Boarder");
                Prop(CharacterArt.Build(propRoot, 160, -1, CharacterArt.Right, new Color(1f, 0.85f, 0.85f)), new Vector2(10, PeopleY), "Boarder");
                break;
        }
    }

    /// <summary>소품 묶음의 위치·이름을 정하고 투명도 조절용 CanvasGroup 을 붙임</summary>
    static void Prop(RectTransform rt, Vector2 pos, string role)
    {
        rt.anchoredPosition = pos;
        rt.name = role;
        rt.gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>끌어서 놓는 행동 카드 한 장</summary>
    DragItem BuildCard(int c, string label)
    {
        // 납작한 카드 + 아래쪽 옅은 두께 (DS 버튼과 같은 느낌)
        var im = DS.Flat(area, CardColors[c], TrayPos[cardTray[c]], CardSize, 22, "Card" + c);
        im.raycastTarget = true;
        UIKit.AddShadow(im, UIKit.Darken(CardColors[c], 0.82f), new Vector2(0, -7));
        UIKit.AddShadow(im, new Color(0.35f, 0.22f, 0.12f, 0.12f), new Vector2(0, -12));
        DS.T(im.transform, label, 32, DS.Brown, new Vector2(0, 2), CardSize - new Vector2(36, 24));
        var d = im.Add<DragItem>();
        d.id = c;
        d.onClick = OnCardClick;
        d.onEnd = OnCardDrop;
        return d;
    }
}
