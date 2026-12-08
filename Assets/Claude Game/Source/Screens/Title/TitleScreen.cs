using UnityEngine;

// [화면 S00] 메인 화면: 배경(하늘·해·역·기차) + 메인 탐정 캐릭터 + 제목 + 시작하기·안내사항·설정.
// - 배경: UI Image/Backgrounds/Title 그림이 있으면 그 그림, 없으면 하늘·언덕·나무·역·기차를 코드로 그린다.
// 시작하기 → 보호자 안내사항 → 탐정 선택 → 프롤로그 → 역 지도.
// 화면에 들어올 때마다 지난 플레이 기록을 초기화한다.
public partial class GameManager
{
    GameObject settingsPopup;
    RectTransform titleTrain;   // 메인 화면 오른쪽 기차 (코드로 그린 배경일 때만) — [시작하기] 를 누르면 달려 나감
    bool titleDeparting;        // 기차가 떠나는 중 (시작하기 두 번 눌림 막기)
    UnityEngine.UI.Image titleDetective; // 메인 화면 왼쪽 여탐정 — [시작하기] 때 "가자~!" 포즈로 바뀜

    /// <summary>S00 메인: 게임 상태를 비우고 배경 + 캐릭터 + 제목 + 01_Start 버튼을 만든다.</summary>
    public void ShowS00()
    {
        GameState.Reset();
        ResetWorld();
        titleTrain = null;
        titleDeparting = false;
        titleDetective = null;
        titleBoarding = false;
        titleCheerBubble = null;
        titleCheerStars.Clear();

        var s = NewScreen(Scr.S00, DS.Cream);
        // 모든 그림·버튼은 이 1920×1080 무대 안에 배치해 화면 비율이 달라도 서로 겹치지 않게 한다
        var stage = UIKit.Rect(s, "Stage").Place(Vector2.zero, new Vector2(1920, 1080));

        var bg = ArtLibrary.Sprite(ArtLibrary.Slot.TitleBackground);
        if (bg != null)
        {
            UIKit.CoverImage(s, bg, "TitleBackground").transform.parent.SetSiblingIndex(1); // 바탕색 바로 위, 무대 아래
        }
        else
        {
            DrawTitleSky(s);
            titleTrain = DrawTitleScenery(stage);
        }

        // 메인 화면 캐릭터 (고른 탐정과 상관없이 항상 Art/Characters/MainPage), 원본 비율 유지
        var avatar = CharacterArt.MainPageDetective();
        const float avH = 400f;
        float avW = avatar != null ? avH * avatar.rect.width / avatar.rect.height : avH * 0.6f;
        var avImg = UIKit.Img(stage, avatar != null ? Color.white : Color.clear, avatar, "MainPageDetective");
        avImg.preserveAspect = true;
        var det = avImg.rectTransform.Place(new Vector2(-590, 30), new Vector2(avW, avH));
        if (avatar != null) titleDetective = avImg;
        det.Add<UIBob>().amp = 8;
        var spark = UIKit.StarShape(det, Pal.Yellow, new Vector2(150, 170), 56);
        spark.Add<CanvasGroup>();
        spark.Add<UIBlink>().speed = 6;

        // 제목: 로고 그림이 있으면 로고, 없으면 글자
        var logo = ArtLibrary.Sprite(ArtLibrary.Slot.Logo);
        if (logo != null)
        {
            var li = UIKit.Img(stage, Color.white, logo, "Logo");
            li.preserveAspect = true;
            li.rectTransform.Place(new Vector2(0, 330), new Vector2(1160, 220));
        }
        else DS.TitleText(stage, "출동! 칙칙폭폭 안전탐정", 100, new Vector2(0, 330), new Vector2(1160, 140));

        // 버튼: 시작하기 (가운데 아래, Enter·스페이스) · 안내사항 (오른쪽 위) · 설정 (왼쪽 아래)
        var ui = DesignLayers.Load(ArtLibrary.Design.Start);
        if (ui != null)
        {
            // 디자인 UI 층(01_Start PSD 레이어: btn_Start · btn_Notice) — 누르면 살짝 어두워진다
            var layers = ui.Build(stage);
            layers.TryGetValue("btn_Start", out var startImg);
            layers.TryGetValue("btn_Notice", out var noticeImg);
            // 시작하기 버튼은 문서 좌표(0, -369)보다 조금 아래로 (요청)
            if (startImg != null) startImg.rectTransform.anchoredPosition += new Vector2(0, -StartButtonDrop);
            MarkDefault(DesignLayers.OnClick(startImg, StartPreEntry));
            DesignLayers.OnClick(noticeImg, () => ShowGuardianInfo());
        }
        else
        {
            var start = DS.Btn(stage, "시작하기", new Vector2(0, -368 - StartButtonDrop), new Vector2(865, 145), DS.Kind.Orange, StartPreEntry, 62, null, 60);
            start.Add<UIPulse>().amount = 0.025f;
            MarkDefault(start);
            DS.Pill(stage, "안내사항", DS.Icon.Info, false, new Vector2(-245, -149), new Vector2(250, 94), new Vector2(1, 1), () => ShowGuardianInfo());
        }
        BuildSettingsGear(stage);
    }

    /// <summary>시작하기 버튼을 문서 위치보다 아래로 내리는 거리(px)</summary>
    const float StartButtonDrop = 40f;

    // ============================================================ 기본 배경 (그림이 없을 때)
    /// <summary>화면 전체를 덮는 따뜻한 크림색 하늘 그라데이션</summary>
    static void DrawTitleSky(RectTransform screen)
    {
        var sky = UIKit.Img(screen, Color.white, null, "Sky");
        sky.rectTransform.Stretch();
        sky.rectTransform.SetSiblingIndex(1); // 바탕색 바로 위, 무대 아래
        UIKit.Gradient(sky, Pal.Hex("FFDFAE"), Pal.Hex("FFF5E8"));
    }

    /// <summary>해: 은은한 빛 + 천천히 도는 햇살 12개 + 둥근 몸통 + 하이라이트 + 웃는 얼굴</summary>
    static void DrawSun(RectTransform st, Vector2 c)
    {
        var glow = UIKit.Img(st, Pal.Hex("FFE7B8"), UIKit.Glow, "SunGlow");
        glow.rectTransform.Place(c, new Vector2(380, 380));
        glow.Add<UIPulse>().amount = 0.05f;

        var rays = UIKit.Rect(st, "SunRays").Place(c, new Vector2(260, 260));
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f;
            bool longRay = i % 2 == 0;
            float len = longRay ? 46f : 32f, dist = 92f + len / 2f - 14f;
            var ray = DS.Flat(rays, longRay ? Pal.Hex("FFB648") : Pal.Hex("FFCB6B"),
                new Vector2(-Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * dist, new Vector2(16, len), 8, "Ray");
            ray.rectTransform.localRotation = Quaternion.Euler(0, 0, a);
        }
        rays.gameObject.AddComponent<UISpin>().speed = 12f;

        var body = UIKit.Img(st, Color.white, UIKit.Circle, "Sun");
        body.rectTransform.Place(c, new Vector2(150, 150));
        UIKit.Gradient(body, Pal.Hex("FFE07A"), Pal.Hex("FFB040"));
        UIKit.Img(body.transform, new Color(1f, 1f, 1f, 0.55f), UIKit.Circle, "Shine").rectTransform.Place(new Vector2(-34, 36), new Vector2(34, 22));

        var face = Pal.Hex("9A5A2E");
        foreach (int s in new[] { -1, 1 })
        {
            UIKit.Img(body.transform, face, UIKit.Circle, "Eye").rectTransform.Place(new Vector2(s * 24, 8), new Vector2(13, 16));
            UIKit.Img(body.transform, new Color(1f, 0.55f, 0.45f, 0.55f), UIKit.Circle, "Cheek").rectTransform.Place(new Vector2(s * 42, -14), new Vector2(26, 16));
        }
        var mouth = UIKit.Img(body.transform, face, UIKit.Ring, "Smile");
        mouth.rectTransform.Place(new Vector2(0, -12), new Vector2(34, 34));
        var cover = UIKit.Img(body.transform, Pal.Hex("FFC95E"), null, "SmileTopCover"); // 고리 위쪽 절반을 가려 웃는 입 모양
        cover.rectTransform.Place(new Vector2(0, -1), new Vector2(40, 20));
    }

    /// <summary>해·구름·언덕·나무·기차역 건물·선로·기차. 기차를 돌려준다 ([시작하기] 때 달려 나감).</summary>
    static RectTransform DrawTitleScenery(RectTransform st)
    {
        DrawSun(st, new Vector2(-760, 370));
        (Vector2 pos, float scale, float amp, float phase)[] clouds =
            { (new(-430, 420), 0.55f, 5, 0), (new(820, 190), 0.6f, 6, 1.5f), (new(-820, 140), 0.45f, 4, 3f) };
        foreach (var c in clouds)
        {
            var bob = UIKit.Cloud(st, c.pos, c.scale).Add<UIBob>();
            bob.amp = c.amp;
            bob.phase = c.phase;
        }

        UIKit.Img(st, Pal.Hex("D6E7C2"), DS.BigCircle, "HillBack").rectTransform.Place(new Vector2(900, -2560), new Vector2(4800, 4800));
        UIKit.Img(st, Pal.Hex("C5DDAE"), DS.BigCircle, "Hill").rectTransform.Place(new Vector2(-500, -2900), new Vector2(5400, 5400));

        foreach (var t in new[] { new Vector2(-880, -150), new Vector2(-330, -170), new Vector2(330, -170), new Vector2(880, -160) })
        {
            DS.Flat(st, Pal.Hex("A87754"), t + new Vector2(0, -40), new Vector2(18, 60), 8, "Trunk");
            UIKit.Img(st, DS.GreenDark, UIKit.Circle, "Leaves").rectTransform.Place(t + new Vector2(0, 14), new Vector2(104, 104));
            UIKit.Img(st, DS.Green, UIKit.Circle, "Leaves").rectTransform.Place(t + new Vector2(-6, 20), new Vector2(86, 86));
        }

        // 기차역 건물 (b = 건물 가운데)
        Vector2 b = new Vector2(0, -95);
        UIKit.Img(st, DS.Ribbon, UIKit.Circle, "Dome").rectTransform.Place(b + new Vector2(0, 245), new Vector2(200, 200));
        DS.Flat(st, Color.white, b + new Vector2(0, 262), new Vector2(120, 52), 26, "DomeSign");
        DS.T(st, "KTX", 34, DS.Brown, b + new Vector2(0, 263), new Vector2(120, 50));
        DS.Flat(st, Pal.Hex("EAD5BE"), b + new Vector2(6, -12), new Vector2(620, 300), 30, "WallShadow");
        DS.Flat(st, DS.Paper, b, new Vector2(620, 300), 30, "Wall");
        DS.Flat(st, DS.RibbonDark, b + new Vector2(0, 178), new Vector2(730, 92), 44, "RoofSide");
        DS.Flat(st, DS.Ribbon, b + new Vector2(0, 186), new Vector2(730, 86), 43, "Roof");
        foreach (float x in new[] { -190f, 190f })
        {
            DS.Flat(st, Color.white, b + new Vector2(x, 10), new Vector2(136, 106), 22, "WindowFrame");
            DS.Flat(st, Pal.Hex("CFEAFB"), b + new Vector2(x, 10), new Vector2(116, 86), 18, "Window");
        }
        DS.Flat(st, DS.BrownBtnSide, b + new Vector2(0, -62), new Vector2(140, 196), 66, "DoorSide");
        DS.Flat(st, DS.BrownBtn, b + new Vector2(0, -56), new Vector2(128, 184), 62, "Door");
        UIKit.Img(st, Color.white, UIKit.Circle, "Clock").rectTransform.Place(b + new Vector2(0, 92), new Vector2(54, 54));
        DS.Flat(st, DS.Brown, b + new Vector2(0, 98), new Vector2(5, 18), 2, "Hand");
        DS.Flat(st, DS.Brown, b + new Vector2(6, 92), new Vector2(16, 5), 2, "Hand");

        // 선로 + 기차
        DS.Flat(st, Pal.Hex("E4CDB2"), new Vector2(0, -268), new Vector2(2200, 56), 10, "TrackBed");
        for (int i = 0; i < 30; i++)
            DS.Flat(st, Pal.Hex("C9A27F"), new Vector2(-1080 + i * 75, -268), new Vector2(18, 50), 4, "Sleeper");
        DS.Flat(st, Pal.Hex("8C6A55"), new Vector2(0, -252), new Vector2(2200, 8), 4, "Rail");
        DS.Flat(st, Pal.Hex("8C6A55"), new Vector2(0, -284), new Vector2(2200, 8), 4, "Rail");
        return UIKit.Train(st, new Vector2(620, -200), 560, 150, false); // 왼쪽을 보고 서 있음
    }

    // ============================================================ 보호자 안내사항
    /// <summary>
    /// [시작하기] 뒤 순서: 02 보호자 안내사항 → 03 탐정으로 변신(S01). (탐정 활동 방법은 지도 [게임 방법] 버튼에서)
    /// 크림색 빈 화면 위에 02 보호자 안내사항을 띄우고, [확인] 뒤 03 탐정으로 변신 화면으로 간다.
    /// </summary>
    void StartPreEntry()
    {
        if (titleDeparting) return;
        if (Current == Scr.S00)
        {
            TitleDetectiveCheer(); // 여탐정: 주먹 번쩍 · 윙크 · "가자~!"
            // 메인 화면 기차가 있으면: 기차가 천천히 출발해 화면 밖으로 사라진 뒤 다음 화면
            if (titleTrain != null) { StartCoroutine(TitleTrainDepart()); return; }
            if (titleDetective != null) { StartCoroutine(TitleCheerThenGo()); return; } // 기차 없으면 외치는 모습만 잠깐 보고
        }
        GoToNotice();
    }

    /// <summary>기차가 없는 배경일 때: "가자~!" 를 1.4초 보여 준 뒤 다음 화면</summary>
    System.Collections.IEnumerator TitleCheerThenGo()
    {
        titleDeparting = true;
        yield return new WaitForSecondsRealtime(1.4f);
        titleDeparting = false;
        if (Current == Scr.S00) GoToNotice();
    }

    /// <summary>
    /// [시작하기] 순간 메인 화면 여탐정이 신나는 포즈로 바뀐다:
    ///   그림 Characters/MainPage_Cheer.png (한 손 주먹 번쩍 · 윙크 · 활짝 웃음 · 다른 손은 가슴에) 로 바꾸고,
    ///   통 튀어 오르며 커졌다 돌아오고, 머리 옆에 "가자~!" 말풍선 + 반짝이.
    ///   그림이 없으면 원래 그림 그대로 뛰기·말풍선만.
    /// </summary>
    void TitleDetectiveCheer()
    {
        if (titleDetective == null) return;
        var rt = titleDetective.rectTransform;
        var cheer = ArtLibrary.Sprite("Characters/MainPage_Cheer");
        if (cheer != null) titleDetective.sprite = cheer;

        var bob = rt.GetComponent<UIBob>();
        if (bob != null) Destroy(bob);   // 둥실둥실 대신 신나게 통통
        StartCoroutine(TitleCheerHop(rt));

        // "가자~!" 말풍선: 머리 오른쪽 위 (꼬리는 탐정 쪽)
        var stage = rt.parent;
        Vector2 at = rt.anchoredPosition + new Vector2(rt.sizeDelta.x / 2f + 120f, 135f); // 제목 로고 아래 · 주먹 오른쪽 위
        var bubble = UIKit.Rect(stage, "CheerBubble").Place(at, new Vector2(230, 104));
        titleCheerBubble = bubble;
        var tail = DS.Flat(bubble, Color.white, new Vector2(-92, -34), new Vector2(34, 34), 6, "Tail");
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 30);
        UIKit.AddOutline(tail, Pal.Hex("E6D5C4"), new Vector2(3, -4));
        var box = DS.Flat(bubble, Color.white, Vector2.zero, new Vector2(230, 104), 52, "Bubble");
        UIKit.AddOutline(box, Pal.Hex("E6D5C4"), new Vector2(4, -5));
        DS.T(bubble, "출발~!", 52, DS.Brown, new Vector2(0, 2), new Vector2(220, 90));
        foreach (var g in bubble.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        StartCoroutine(UIKit.PopIn(bubble, 0.3f));

        // 반짝이 셋 (번쩍 든 주먹 둘레 — 말풍선과 겹치지 않게)
        Vector2[] starAt = { new Vector2(40, 62), new Vector2(128, 40), new Vector2(140, -30) };
        for (int i = 0; i < starAt.Length; i++)
        {
            var star = UIKit.StarShape(stage, Pal.Yellow, rt.anchoredPosition + starAt[i], 34 - i * 6);
            titleCheerStars.Add(star);
            star.Add<CanvasGroup>();
            star.Add<UIBlink>().speed = 8 + i * 2;
            StartCoroutine(UIKit.PopIn(star, 0.25f));
        }
        Sfx.Play(Sfx.Sparkle, 0.5f);
    }

    /// <summary>신나서 통! 뛰고(살짝 커졌다 돌아옴) 그 뒤로는 작게 통통 (화면이 바뀔 때까지)</summary>
    System.Collections.IEnumerator TitleCheerHop(RectTransform rt)
    {
        Vector2 basePos = rt.anchoredPosition;
        float t = 0f;
        while (rt != null && Current == Scr.S00 && !titleBoarding) // 기차에 타러 가면 그만 (TitleBoardTrain 이 움직임)
        {
            t += Time.unscaledDeltaTime;
            float big = t < 0.45f ? Mathf.Sin(t / 0.45f * Mathf.PI) : 0f;           // 처음 한 번 크게
            float small = t >= 0.45f ? Mathf.Abs(Mathf.Sin((t - 0.45f) * 7f)) * 0.35f : 0f; // 이후 신나게 통통
            rt.anchoredPosition = basePos + new Vector2(0, (big * 46f + small * 22f));
            float s = 1f + big * 0.08f;
            rt.localScale = new Vector3(s, s, 1f);
            rt.localRotation = Quaternion.Euler(0, 0, t >= 0.45f ? Mathf.Sin((t - 0.45f) * 7f) * 2.5f : 0f);
            yield return null;
        }
    }

    /// <summary>보호자 안내사항 → 탐정 선택 화면으로</summary>
    void GoToNotice()
    {
        NewScreen(Scr.Notice, DS.Cream);
        ShowGuardianInfo(ShowS01);
    }

    /// <summary>
    /// [시작하기] 연출: 오른쪽 기차가 멈춰 있다가 천천히 출발해 점점 빨라지며 진행 방향(왼쪽)으로 달려 화면 밖으로 사라진다.
    /// 그동안 화면 누르기는 막고(투명 가림판), 기차가 다 사라지면 다음 화면으로 넘어간다.
    /// 중간에 화면이 바뀌면(예: 설정 → 처음으로) 그대로 멈춘다.
    /// </summary>
    System.Collections.IEnumerator TitleTrainDepart()
    {
        titleDeparting = true;
        titleBoarding = false;
        var train = titleTrain;
        var screen = train.parent.parent as RectTransform; // 기차 → 무대(1920×1080) → 화면
        // 누르기 막기 (화면 맨 위 투명 가림판)
        if (screen != null)
        {
            var block = UIKit.Img(screen, new Color(0, 0, 0, 0), null, "DepartBlocker");
            block.rectTransform.Stretch();
            block.raycastTarget = true;
        }
        Sfx.Play(Sfx.Train, 0.6f);

        // 무대 기준으로 화면 왼쪽 끝 바깥 (화면이 1920 보다 넓어도 완전히 사라지게)
        float halfScreen = screen != null ? Mathf.Max(960f, screen.rect.width / 2f) : 960f;
        Vector2 from = train.anchoredPosition;
        float toX = -halfScreen - train.sizeDelta.x / 2f - 60f;
        var det = titleDetective != null ? titleDetective.rectTransform : null;
        System.Func<bool> gone = () => train == null || Current != Scr.S00;

        if (det == null)
        {
            // 탐정 그림이 없으면: 예전처럼 천천히 출발 → 점점 빨라져 화면 밖으로
            yield return TrainRun(train, from.x, toX, 3.2f, true, gone);
        }
        else
        {
            // ① 기차가 천천히 와서 기차 한가운데가 탐정 발밑에 오도록 멈춤
            float stopX = det.anchoredPosition.x;
            yield return TrainRun(train, from.x, stopX, 2.2f, false, gone);
            if (gone()) { titleDeparting = false; yield break; }
            // ② 탐정이 찡긋 → 기차 한가운데로 폴짝 쏙 (문은 열지 않음 · 말풍선·반짝이는 타는 순간 바로 지움)
            titleBoarding = true;
            yield return TitleBoardTrain(det, train);
            if (gone()) { titleDeparting = false; yield break; }
            yield return new WaitForSecondsRealtime(0.3f);
            // ③ 기차만 다시 출발 → 점점 빨라져 화면 왼쪽 밖으로
            Sfx.Play(Sfx.Train, 0.5f);
            yield return TrainRun(train, stopX, toX, 2.6f, true, gone);
        }
        if (gone()) { titleDeparting = false; yield break; }
        yield return new WaitForSecondsRealtime(0.25f);
        titleDeparting = false;
        if (Current == Scr.S00) GoToNotice();
    }

    bool titleBoarding;                     // 메인 화면 탐정이 기차에 타는 중 (통통 뛰기 멈춤)
    RectTransform titleCheerBubble;         // "출발~!" 말풍선 — 탐정이 기차에 타는 순간 지움
    readonly System.Collections.Generic.List<RectTransform> titleCheerStars = new System.Collections.Generic.List<RectTransform>(); // 주먹 둘레 반짝이 (같이 지움)

    /// <summary>기차를 fromX → toX 로 dur 초 동안 (accelerate = 점점 빨라짐 / 아니면 부드럽게 출발해 부드럽게 멈춤) + 덜컹</summary>
    System.Collections.IEnumerator TrainRun(RectTransform train, float fromX, float toX, float dur, bool accelerate, System.Func<bool> gone)
    {
        float y = train.anchoredPosition.y, t = 0f;
        while (t < dur)
        {
            if (gone()) yield break;
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            float e = accelerate ? k * k * (0.6f + 0.4f * k) : k * k * (3f - 2f * k);
            float rattle = Mathf.Sin(t * 30f) * 1.5f * Mathf.Min(1f, accelerate ? k * 4f : Mathf.Sin(k * Mathf.PI) * 2f);
            train.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, e), y + rattle);
            yield return null;
        }
        train.anchoredPosition = new Vector2(toX, y);
    }

    /// <summary>
    /// 기차에 타기 (기차 한가운데가 탐정 발밑에 멈춘 뒤): ① 찡긋 (윙크 그림 그대로 살짝 갸웃 + 눈가에 반짝 ✦)
    /// → ② 타는 순간 "출발~!" 말풍선·반짝이를 바로 지우고, 기차 한가운데로 폴짝 뛰며 작아지고 투명해져 쏙 (문은 열지 않음)
    /// → ③ 기차 위에 작은 반짝 (쏙!). 탐정 그림을 자르거나 겹쳐 붙이지 않고 크기·투명도만 바꿔서 화면이 깨지지 않는다.
    /// </summary>
    System.Collections.IEnumerator TitleBoardTrain(RectTransform det, RectTransform train)
    {
        var stage = det.parent;
        Vector2 start = det.anchoredPosition;
        float startScale = det.localScale.x;
        var cg = det.GetComponent<CanvasGroup>();
        if (cg == null) cg = det.gameObject.AddComponent<CanvasGroup>();

        // ① 찡긋: 고개를 살짝 갸웃하며 몸을 움츠렸다 펴고, 윙크한 눈가에 반짝
        var wink = UIKit.StarShape(stage, Color.white, start + new Vector2(10f, 70f), 46f);
        Sfx.Play(Sfx.Sparkle, 0.45f);
        for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
        {
            if (det == null) yield break;
            float u = t / 0.55f, pop = Mathf.Sin(u * Mathf.PI);
            det.localRotation = Quaternion.Euler(0, 0, -7f * pop);
            det.localScale = new Vector3(startScale * (1f + 0.04f * pop), startScale * (1f - 0.05f * pop), 1f);
            if (wink != null) { wink.localScale = Vector3.one * pop * 1.2f; wink.localRotation = Quaternion.Euler(0, 0, u * 180f); }
            yield return null;
        }
        if (wink != null) Destroy(wink.gameObject);
        if (det == null || train == null) yield break;

        // ② 타는 순간: 말풍선·반짝이 바로 지움 → 기차 한가운데로 폴짝 쏙
        if (titleCheerBubble != null) Destroy(titleCheerBubble.gameObject);
        titleCheerBubble = null;
        foreach (var s in titleCheerStars) if (s != null) Destroy(s.gameObject);
        titleCheerStars.Clear();
        float endScale = startScale * 0.22f;
        Sfx.Play(Sfx.Click, 0.4f);
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            if (det == null || train == null) yield break;
            float u = t / 0.6f, e = u * u * (3f - 2f * u);
            Vector2 mid = train.anchoredPosition + new Vector2(0f, 10f);            // 기차 한가운데
            det.anchoredPosition = Vector2.Lerp(start, mid, e) + new Vector2(0, Mathf.Sin(u * Mathf.PI) * 90f);
            float sc = Mathf.Lerp(startScale, endScale, e);
            det.localScale = new Vector3(sc, sc, 1f);
            det.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(u * Mathf.PI) * 8f);
            cg.alpha = 1f - Mathf.Clamp01((u - 0.45f) / 0.55f);                    // 기차에 닿을 즈음 스르륵
            yield return null;
        }
        if (det != null) det.gameObject.SetActive(false);

        // ③ 기차 위에 작은 반짝 (쏙!) — 기차의 자식이라 함께 움직임
        var pop2 = train != null ? UIKit.StarShape(train, Pal.Yellow, new Vector2(0f, train.sizeDelta.y * 0.55f), 34f) : null;
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            if (pop2 != null) pop2.localScale = Vector3.one * Mathf.Sin(t / 0.3f * Mathf.PI) * 1.3f;
            yield return null;
        }
        if (pop2 != null) Destroy(pop2.gameObject);
    }

    /// <summary>
    /// 보호자 안내사항 창. 디자인 PSD(02_Popup_ParentNotice)가 있으면 그 레이어로, 없으면 코드로 그린 수첩.
    /// [확인했어요] → onDone (메인 화면의 [안내사항] 버튼에서는 그냥 닫힘)
    /// </summary>
    static string GuardianNoticeBody =>
        $"본 게임은 철도역 안전 행동을 배우는 교육 게임으로,\n총 {GameState.GameCount}개의 미니게임으로 구성되며 각 1~2분 소요됩니다.\n\n" +
        "틀려도 힌트를 보며 다시 도전할 수 있으니,\n아이가 스스로 해결하도록 함께 응원해 주세요!";

    void ShowGuardianInfo(System.Action onDone = null)
    {
        var design = DesignLayers.Load(ArtLibrary.Design.ParentNotice);
        if (design != null) { DesignNotice(design, "btn_OK", onDone); return; }
        var paper = NotebookPopup("보호자 안내사항", GuardianNoticeBody,
            false, onDone == null);
        DS.Btn(paper, "확인했어요", new Vector2(0, -216), new Vector2(317, 119), DS.Kind.Orange,
            () => { ClosePopupOf(paper); onDone?.Invoke(); }, 42);
        MarkDefaultLabel("확인했어요");
    }

    // ============================================================ 설정 (왼쪽 아래 톱니바퀴)
    /// <summary>흰 동그라미 버튼 위에 갈회색 톱니바퀴를 도형으로 그린다</summary>
    void BuildSettingsGear(RectTransform s)
    {
        var btn = DS.Btn(s, "", new Vector2(110, 110), new Vector2(104, 104), DS.Kind.White, ShowSettings, 40, Vector2.zero, 30);
        btn.name = "Btn_Settings";
        var gear = UIKit.Rect(btn.transform, "Gear").Place(new Vector2(0, 2), new Vector2(64, 64));
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f;
            var tooth = UIKit.Img(gear, DS.Taupe, UIKit.Rounded, "Tooth");
            tooth.pixelsPerUnitMultiplier = 8f;
            tooth.rectTransform.Place(new Vector2(-Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * 25f, new Vector2(14, 16));
            tooth.rectTransform.localRotation = Quaternion.Euler(0, 0, a);
        }
        UIKit.Img(gear, DS.Taupe, UIKit.Circle, "GearBody").rectTransform.Place(Vector2.zero, new Vector2(44, 44));
        UIKit.Img(gear, Color.white, UIKit.Circle, "GearHole").rectTransform.Place(Vector2.zero, new Vector2(18, 18));
    }

    /// <summary>설정 창: 소리 · 캐릭터 목소리 켜고 끄기 + 게임 끝내고 처음으로. 값은 GameSettings 에 저장된다.</summary>
    void ShowSettings()
    {
        if (Current != Scr.S00) return; // 설정은 메인 화면에서만 연다
        if (settingsPopup != null) ClosePopup(settingsPopup);
        var size = new Vector2(1300, 660);
        var card = OpenPopup("설정", null, size, true);
        settingsPopup = card.parent.gameObject;
        var closeBtn = UIKit.RoundBtn(card, "", new Vector2(580, size.y / 2 - 70), 80, Pal.Hex("8E95A0"), Color.white,
            () => { ClosePopup(settingsPopup); settingsPopup = null; }, null, 36);
        UIKit.CrossShape(closeBtn.transform, Color.white, Vector2.zero, 36);

        // 한 줄 = 회색 바탕 + 왼쪽 이름 + ON/OFF 버튼 (누르면 값을 바꾸고 창을 다시 그림)
        void ToggleRow(float y, string label, bool on, System.Action toggle)
        {
            var row = UIKit.Box(card, Pal.Hex("ECEEF2"), new Vector2(0, y), new Vector2(1180, 128), 30, "Row");
            UIKit.TxtAt(row.transform, label, 36, Pal.Navy, new Vector2(-445, 0), new Vector2(270, 100));
            UIKit.Btn(row.rectTransform, on ? "켜짐  ON" : "꺼짐  OFF", new Vector2(-130, 0), new Vector2(300, 84),
                on ? Pal.Green : Pal.Grey, Color.white, () => { toggle(); ShowSettings(); }, 34);
        }
        ToggleRow(110, "소리", GameSettings.SoundOn, GameSettings.ToggleSound);
        ToggleRow(-40, "캐릭터 목소리", GameSettings.VoiceOn, GameSettings.ToggleVoice);

        UIKit.Btn(card, "게임 끝내고 처음으로", new Vector2(0, -size.y / 2 + 100), new Vector2(600, 120), Pal.Hex("E03A3E"), Color.white, () =>
        {
            settingsPopup = null;
            CloseAllPopups();
            ShowS00();
        }, 42);
    }
}
