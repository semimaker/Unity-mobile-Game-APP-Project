using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 S00] 메인 화면 — 게임을 켜면 처음 보이는 화면.
//
//   ┌──────────────────── 1920×1080 무대 ────────────────────┐
//   │                 제목 (또는 Art/UI/Logo)    [안내사항] │   ← 버튼 그림: 01_Start (있으면)
//   │  여자 탐정        기차역 건물       기차               │
//   │  (MainPage)                                            │
//   │ [⚙ 설정]            [   시작하기   ]                    │
//   └────────────────────────────────────────────────────────┘
//
// - 배경: UI Image/Backgrounds/Title 그림이 있으면 그 그림, 없으면 하늘·언덕·나무·역·기차를 코드로 그린다.
// - 시작하기 → 02 보호자 안내사항 → 03 탐정으로 변신 (StartPreEntry, CharacterSelectScreen.cs)  — README_Unity.md 2장 흐름
// - 안내사항 → 보호자 안내 수첩 / 설정(톱니바퀴) → 소리·캐릭터 목소리·처음으로
// - 화면에 들어올 때마다 지난 플레이 기록(GameState)을 초기화한다.
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    GameObject settingsPopup;

    /// <summary>S00 메인(시작) 화면: 게임 상태를 비우고 01_Start 디자인 + 캐릭터 + 해</summary>
    public void ShowS00()
    {
        GameState.Reset();
        ResetWorld();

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
            DrawTitleScenery(stage);
        }

        // 메인 화면 캐릭터 (고른 탐정과 상관없이 항상 Art/Characters/MainPage)
        // 자리·크기: 디자인 씬(Scenes/UI_Preview/01_Start.unity) 위치에서 조금 더 왼쪽으로 — 가운데 (-590, 30), 키 400.
        // 그림 비율은 원본 그대로 유지한다 (씬에서는 가로세로 배율이 달라 살짝 늘어나 있었음).
        var avatar = CharacterArt.MainPageDetective();
        const float avH = 400f;
        float avW = avatar != null ? avH * avatar.rect.width / avatar.rect.height : avH * 0.6f;
        var avImg = UIKit.Img(stage, avatar != null ? Color.white : Color.clear, avatar, "MainPageDetective");
        avImg.preserveAspect = true;
        var det = avImg.rectTransform.Place(new Vector2(-590, 30), new Vector2(avW, avH));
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

    // ============================================================ 기본 배경 (그림이 없을 때)
    /// <summary>화면 전체를 덮는 따뜻한 크림색 하늘 그라데이션</summary>
    static void DrawTitleSky(RectTransform screen)
    {
        var sky = UIKit.Img(screen, Color.white, null, "Sky");
        sky.rectTransform.Stretch();
        sky.rectTransform.SetSiblingIndex(1); // 바탕색 바로 위, 무대 아래
        var g = UIKit.Gradient(sky, Pal.Hex("FFDFAE"), Pal.Hex("FFF5E8"));
    }

    /// <summary>시작하기 버튼을 문서 위치보다 아래로 내리는 거리(px)</summary>
    const float StartButtonDrop = 40f;

    /// <summary>
    /// 해: 은은한 빛 + 천천히 도는 햇살 12개 + 위가 밝은 둥근 몸통 + 반짝 하이라이트 + 웃는 얼굴(눈·볼·입).
    /// </summary>
    static void DrawSun(RectTransform st, Vector2 c)
    {
        var glow = UIKit.Img(st, Pal.Hex("FFE7B8"), UIKit.Glow, "SunGlow");
        glow.rectTransform.Place(c, new Vector2(380, 380));
        glow.Add<UIPulse>().amount = 0.05f;

        // 햇살: 길쭉한 둥근 막대 12개를 원 둘레에 (긴 것·짧은 것 번갈아), 전체가 천천히 회전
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

        // 몸통 (위 밝은 노랑 → 아래 주황) + 하이라이트
        var body = UIKit.Img(st, Color.white, UIKit.Circle, "Sun");
        body.rectTransform.Place(c, new Vector2(150, 150));
        UIKit.Gradient(body, Pal.Hex("FFE07A"), Pal.Hex("FFB040"));
        UIKit.Img(body.transform, new Color(1f, 1f, 1f, 0.55f), UIKit.Circle, "Shine").rectTransform.Place(new Vector2(-34, 36), new Vector2(34, 22));

        // 웃는 얼굴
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

    /// <summary>해·구름·언덕·나무·기차역 건물·선로·기차</summary>
    static void DrawTitleScenery(RectTransform st)
    {
        // 해 + 구름 (구름은 천천히 위아래로 흔들림)
        DrawSun(st, new Vector2(-760, 370));
        (Vector2 pos, float scale, float amp, float phase)[] clouds =
            { (new(-430, 420), 0.55f, 5, 0), (new(820, 190), 0.6f, 6, 1.5f), (new(-820, 140), 0.45f, 4, 3f) };
        foreach (var c in clouds)
        {
            var bob = UIKit.Cloud(st, c.pos, c.scale).Add<UIBob>();
            bob.amp = c.amp;
            bob.phase = c.phase;
        }

        // 언덕 (화면 아래를 덮는 큰 원 두 개)
        UIKit.Img(st, Pal.Hex("D6E7C2"), DS.BigCircle, "HillBack").rectTransform.Place(new Vector2(900, -2560), new Vector2(4800, 4800));
        UIKit.Img(st, Pal.Hex("C5DDAE"), DS.BigCircle, "Hill").rectTransform.Place(new Vector2(-500, -2900), new Vector2(5400, 5400));

        // 나무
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
        UIKit.Train(st, new Vector2(620, -200), 560, 150, false);
    }

    // ============================================================ 보호자 안내사항
    /// <summary>
    /// [시작하기] 뒤 순서: 02 보호자 안내사항 → 03 탐정으로 변신(S01). (07 탐정 활동 방법은 프롤로그 뒤 지도에서)
    /// 크림색 빈 화면 위에 02 보호자 안내사항을 띄우고, [확인] 뒤 03 탐정으로 변신 화면으로 간다.
    /// </summary>
    void StartPreEntry()
    {
        NewScreen(Scr.Notice, DS.Cream);
        ShowGuardianInfo(ShowS01);
    }

    /// <summary>
    /// 보호자 안내사항 창. 디자인 PSD(02_Popup_ParentNotice)가 있으면 그 레이어로, 없으면 코드로 그린 수첩.
    /// [확인했어요] → onDone (메인 화면의 [안내사항] 버튼에서는 그냥 닫힘)
    /// </summary>
    void ShowGuardianInfo(System.Action onDone = null)
    {
        var design = DesignLayers.Load(ArtLibrary.Design.ParentNotice);
        if (design != null) { DesignNotice(design, "btn_OK", onDone); return; }
        var paper = NotebookPopup("보호자 안내사항",
            "본 게임은 철도역 안전 행동을 배우는 교육 게임으로,\n총 4개의 미니게임으로 구성되며 각 1~2분 소요됩니다.\n\n" +
            "틀려도 힌트를 보며 다시 도전할 수 있으니,\n아이가 스스로 해결하도록 함께 응원해 주세요!",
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
