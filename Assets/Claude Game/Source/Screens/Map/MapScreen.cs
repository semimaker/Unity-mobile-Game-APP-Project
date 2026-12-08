using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 M01] 역 지도 — 탐정이 사건 장소를 골라 출동하는 중심 화면. 이 파일은 지도 위에 올리는 UI(장소 표시)를 그린다.
//
// ■ Screens/Map 폴더 안내 (기능마다 파일 하나)
//   화면 UI (GameManager)
//     MapScreen.cs          화면 열기 · 장소 표시(빨간 느낌표 + 노란 삼각형) · 출발 게이트 표시
//     MapScreen.Design.cs   디자인 지도 UI: 버튼 · 오른쪽 아래 탐정 · 말풍선("안내센터로 GO! GO!")
//     MapScreen.Popups.cs   GAME OPEN 창 · 게임 방법 창
//     MapScreen.Gate.cs     4곳 해결 뒤 게이트 자동문으로 들어가기 → 축하 창 → 엔딩
//     MapScreen.Lock.cs     잠긴 장소(자물쇠): 2번 승강장은 건널목을 해결해야 열림 · 누르면 "건널목에서 사건이 일어났어요!" 안내
//     MapScreen.Sound.cs    왼쪽 아래 확성기 버튼: 배경음악(Audio/Bgm) 켜기/끄기
//   걷기 (GameManager)
//     MapWorld.cs           월드 준비(플레이어·카메라·지도) · 장소로 출동 · [취소] 시 게이트로 스르륵 복귀
//     MapRoute.cs           길 지점·연결 (PSD 좌표) · 길 찾기
//     MapWalk.cs            길 따라 걷는 순서: 건널목 차단기 · 안내센터는 건물을 지나서
//   지도 바닥과 장식 (WorldMap — 월드의 SpriteRenderer 들)
//     WorldMap.cs           코드로 그린 지도 (디자인 지도가 없을 때) · 지도 전체 색(처음 아주 살짝 흐림 → 원래 색)
//     WorldMap.Psd.cs       PSD 좌표 도우미 (모든 장식이 같이 씀)
//     WorldMap.Design.cs    디자인 지도 레이어 · 사이렌 · 입체 열차 모양
//     WorldMap.Crossing.cs  건널목 경보등 · 차단기
//     WorldMap.Gate.cs      게이트 자동문 · 건물 층별 불빛
//     WorldMap.Deco.cs      흔들리는 나무·꽃 · 가로등 · 응급벨 경광등 (배치)
//     MapTrain.cs           열차 움직임 (건널목에서 멈춤)
//     MapDeco.cs            장식 움직임 (바람 · 누르면 통통 · 가로등 깜빡 · 경광등 회전)
//   Player/                 지도 위 탐정(PlayerController) · 따라가는 카메라(CameraFollow) · 다 해결한 탐정 주변 빛(PlayerAura)
//
// ■ 출동 순서
//   1) 느낌표(!)·삼각형 클릭 → OnSpotTapped → GoToSpot: 말풍선 "○○로 GO! GO!" + 길을 따라 걸어감 (MapWalk)
//   2) 도착하면 "GAME OPEN" 창 (ShowGameOpen) → [게임 시작] → 곧바로 OnSpot → StartGame
//      ([취소]·뒤로가기를 누르면 탐정은 그 자리에서 사라졌다가 출발 게이트에서 나타남)
//   3) 게임이 끝나 지도로 돌아오면 탐정은 바로 출발 게이트에 서 있다 (PlaceAtGate)
//   4) 4곳을 모두 해결하면 노란 출발 게이트를 눌러 자동문으로 들어감 → 축하 창 → 엔딩 (MapScreen.Gate)
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    readonly List<RectTransform> spotUIs = new List<RectTransform>(); // 장소 표시 4개 (월드 위치를 따라다님)
    RectTransform destUI;                                             // 출발 게이트 표시

    /// <summary>지도 화면을 연다 (프롤로그 뒤, 미니게임에서 돌아올 때, 그림이 바뀌었을 때)</summary>
    public void ShowMap()
    {
        var s = NewScreen(Scr.Map, worldReady ? (Color?)null : DS.CreamLight);
        walkTarget = -1;
        if (player != null) player.StopAutoWalk();
        if (follow != null) follow.ResetZoom(); // 걷는 동안 다가갔던 카메라를 지도 전체 보기로
        RefreshWorld();

        // 1·3. 왼쪽 위 뒤로가기("정말 그만두시겠어요?") · 오른쪽 위 [게임 방법]
        //      디자인 지도(Map_*.psd)가 있으면 그 레이어(+ 오른쪽 아래 고른 탐정 · 말풍선, MapScreen.Design),
        //      없으면 예전 디자인(08_Map) 버튼, 그것도 없으면 코드로 그린 버튼
        System.Action askQuit = () => QuitConfirm(ShowS00); // 05 그만두기 확인 (GameManager.DesignPopups)
        bool design = BuildDesignMapUi(s, askQuit);
        BuildSoundButton(s); // 왼쪽 아래 확성기: 배경음악 켜기/끄기 (MapScreen.Sound)
        var mapUi = design ? null : DesignLayers.Load(ArtLibrary.Design.Map);
        if (mapUi != null)
        {
            var stage = UIKit.Rect(s, "MapUI").Place(Vector2.zero, new Vector2(1920, 1080));
            var layers = mapUi.Build(stage);
            layers.TryGetValue("btn_Back", out var back);
            layers.TryGetValue("btn_HowToPlay", out var howTo);
            DesignLayers.OnClick(back, askQuit);
            DesignLayers.OnClick(howTo, () => ShowHowTo());
        }
        else if (!design)
        {
            DS.Back(s, askQuit);
            DS.Pill(s, "게임 방법", DS.Icon.Info, false, new Vector2(-250, -149), new Vector2(262, 94), new Vector2(1, 1), () => ShowHowTo());
        }

        // 4. 장소 느낌표 4개 + 출발 게이트 (매 프레임 UpdateMap 이 월드 위치를 따라가게 옮김)
        var spotLayer = UIKit.Rect(s, "Spots").Stretch();
        spotLayer.SetSiblingIndex(0);
        for (int i = 0; i < 4; i++) spotUIs.Add(BuildSpot(spotLayer, i));
        destUI = worldReady ? BuildDestSpot(spotLayer) : null;

        if (!design) BuildMapProfileAndStars(s); // 디자인 지도에는 프로필·별판 대신 오른쪽 아래 탐정이 있다
        FinishShowMap();
    }

    /// <summary>예전(코드) 지도 화면의 위쪽 탐정 프로필 + 왼쪽 아래 해결한 사건 별 4개</summary>
    void BuildMapProfileAndStars(RectTransform s)
    {
        // 2. 위쪽 탐정 프로필: 얼굴 · 이름 · 활동 지역 · 스티커 칸
        var prof = DS.Card(s, new Vector2(560, -145), new Vector2(560, 140));
        prof.rectTransform.Anchor(new Vector2(0, 1), new Vector2(560, -145));
        var face = UIKit.Dot(prof.transform, DS.Cream, new Vector2(-202, 0), 112, "Face");
        CharacterArt.Portrait(face, GameState.Character);
        DS.T(prof.transform, GameState.Nickname, 40, DS.Brown, new Vector2(10, 22), new Vector2(280, 56), TextAnchor.MiddleLeft);
        DS.T(prof.transform, "활동 지역 · " + GameState.RegionName, 28, DS.BrownSoft, new Vector2(10, -28), new Vector2(280, 44),
            TextAnchor.MiddleLeft);
        var stickerSlot = DS.Flat(prof.transform, DS.Cream, new Vector2(206, 0), new Vector2(96, 96), 20, "StickerSlot");
        // 안전 승차권 스티커 칸: 모은 사건 수 (4개를 모두 모으면 엔딩 이수증에 스티커가 붙는다)
        DS.T(stickerSlot.transform, "스티커", 22, DS.Taupe, new Vector2(0, 14), new Vector2(90, 34));
        DS.T(stickerSlot.transform, $"{GameState.CompletedCount} / 4", 24, DS.BrownSoft, new Vector2(0, -18), new Vector2(90, 34));

        // 5. 왼쪽 아래 해결한 사건 별 4개
        var stamps = DS.Card(s, new Vector2(250, 95), new Vector2(420, 120));
        stamps.name = "SolvedBoard";
        stamps.rectTransform.Anchor(Vector2.zero, new Vector2(250, 95));
        DS.T(stamps.transform, "해결한\n사건", 28, DS.BrownSoft, new Vector2(-145, 0), new Vector2(100, 90));
        var solved = DS.Stars(stamps.transform, 4, new Vector2(50, 2), 66, new Vector2(0.5f, 0.5f));
        for (int i = 0; i < 4; i++) solved[i].color = GameState.Completed[i] ? DS.StarOn : DS.StarOff;
    }

    /// <summary>지도 시작 안내 문구 (가운데 흰 버튼)</summary>
    const string MapStartText = "느낌표를 누르면 탐정이 출동해요!";

    /// <summary>지도 화면 마무리: 아래 자막 비우기 + 미니게임에서 돌아왔으면 탐정을 출발 게이트에 세움</summary>
    void FinishShowMap()
    {
        SetBaseline(null); // 안내는 아래 자막 대신 가운데 시작 안내 버튼으로 (ShowMapPrompt)

        // 미니게임을 마치고 돌아왔으면 탐정은 곧바로 출발 게이트(가운데)에 서 있다
        if (returnToCenter)
        {
            returnToCenter = false;
            PlaceAtGate();
        }
    }

    /// <summary>장소 느낌표 배지 · 빛 색 (빨강)</summary>
    static readonly Color SpotRed = Pal.Hex("E8453C");
    /// <summary>장소 표시(Spot) 묶음의 기준점이 탐정 발 위치보다 얼마나 위에 있는지 (UpdateMap 이 이만큼 올려 놓음)</summary>
    const float SpotLift = 170f;
    /// <summary>디자인 지도에서 장소 표시 크기 (지도 그림을 덜 가리도록 조금 작게)</summary>
    const float SpotScaleDesign = 0.85f;

    /// <summary>
    /// 노란 삼각형 ▼: 끝이 정확히 그 장소의 지점(탐정이 걸어가 멈추는 곳)을 가리킨다. 통통 튀며, 눌러도 출동.
    /// 진한 노란 테두리 삼각형 위에 밝은 노란 삼각형을 겹쳐 그린다.
    /// </summary>
    void BuildSpotTriangle(RectTransform spot, int i)
    {
        var tri = UIKit.Rect(spot, "Triangle").Place(new Vector2(0, -SpotLift + 30f), new Vector2(64, 60));
        var edge = UIKit.Img(tri, Pal.Hex("D99A12"), UIKit.TriangleDown, "Edge");
        edge.rectTransform.Place(Vector2.zero, new Vector2(64, 60));
        var face = UIKit.Img(tri, Pal.Hex("FFD84A"), UIKit.TriangleDown, "Face");
        face.rectTransform.Place(new Vector2(0, 5), new Vector2(46, 44));
        edge.raycastTarget = true;
        edge.Add<Clickable>().onClick = _ => OnSpotTapped(i);
        var bob = tri.gameObject.AddComponent<UIBob>(); bob.amp = 6f; bob.speed = 5f;
    }

    /// <summary>장소 표시: 이름표(흰 알약) + 위에 빨간 느낌표 배지 + 아래 노란 삼각형(정확한 지점). 해결한 곳은 초록 체크</summary>
    RectTransform BuildSpot(RectTransform layer, int i)
    {
        bool done = GameState.Completed[i];
        bool locked = SpotLocked(i);
        var root = UIKit.Rect(layer, "Spot" + i).Place(Vector2.zero, new Vector2(240, 210));
        if (locked) { BuildLockedSpot(root, i); return PlaceFallback(root, i); }
        if (!done)
        {
            var glow = UIKit.Img(root, SpotRed.A(0.55f), UIKit.Glow, "Glow");
            glow.rectTransform.Place(new Vector2(0, 40), new Vector2(230, 230));
            glow.Add<UIBlink>().speed = 4;
            BuildSpotTriangle(root, i); // 탐정이 서게 될 정확한 지점 = 노란 삼각형 끝
        }
        var tag = DS.Flat(root, Color.white, new Vector2(0, -36), new Vector2(210, 70), 35, "NameTag");
        UIKit.AddShadow(tag, DS.WhiteSide, new Vector2(0, -7));
        DS.T(tag.transform, GameState.Places[i], 34, DS.Brown, new Vector2(0, 1), new Vector2(190, 56));
        var circle = UIKit.Img(root, Color.white, UIKit.Circle, "Badge");
        circle.rectTransform.Place(new Vector2(0, 52), new Vector2(104, 104));
        circle.raycastTarget = true;
        UIKit.Img(circle.transform, done ? DS.ChipOn : SpotRed, UIKit.Circle, "Fill").rectTransform.Place(Vector2.zero, new Vector2(88, 88));
        DS.T(circle.transform, done ? "✓" : "!", 58, Color.white, new Vector2(0, 2), new Vector2(80, 80));
        if (!done) circle.Add<UIBob>().amp = 5;
        tag.raycastTarget = true;
        tag.Add<Clickable>().onClick = _ => OnSpotTapped(i);

        int idx = i;
        UIKit.MakeButton(circle, () => OnSpotTapped(idx));
        return PlaceFallback(root, i);
    }

    /// <summary>월드가 없으면(코드 지도도 없을 때) 장소 표시를 화면 고정 위치에 둔다: 0 북서, 1 남동, 2 남서, 3 북동</summary>
    RectTransform PlaceFallback(RectTransform root, int i)
    {
        if (worldReady) return root;
        Vector2[] fallback = { new(-520, 200), new(520, -200), new(-520, -200), new(520, 200) };
        root.anchoredPosition = fallback[i];
        return root;
    }


    /// <summary>매 프레임: 장소 표시를 월드 위치(카메라 기준)에 맞춰 옮기고, 걸어가는 목적지는 크게</summary>
    void UpdateMap()
    {
        if (!worldReady || spotUIs.Count == 0) return;
        var layer = spotUIs[0].parent as RectTransform;
        for (int i = 0; i < spotUIs.Count; i++)
        {
            // 크기 k 로 줄이거나 키워도 삼각형 끝이 발 위치에 오도록, 기준점을 SpotLift × k 만큼 위에 둔다
            float k = (designMap != null ? SpotScaleDesign : 1f) * (walkTarget == i ? 1.15f : 1f);
            spotUIs[i].anchoredPosition = WorldToLayer(layer, spotWorld[i]) + new Vector2(0, SpotLift * k);
            spotUIs[i].localScale = Vector3.one * k;
        }
        if (destUI != null)
        {
            destUI.anchoredPosition = WorldToLayer(layer, destWorld); // 탐정 시작 자리 발끝 (버튼은 그보다 DestDrop 아래)
        }
    }

    /// <summary>출발 게이트 버튼이 탐정 발끝보다 얼마나 아래에 있는지 (UI 픽셀) — 건물·탐정을 가리지 않게 발밑에 둔다</summary>
    const float DestDrop = 44f;

    /// <summary>
    /// 출발 게이트 버튼: 탐정 시작 자리 발밑에 놓인 작은 알약 — [깃발] 출발 게이트 (남은 사건 수). 누르면 남은 사건 안내.
    /// (예전에는 탐정 머리 위의 큰 깃발 배지라 역 건물을 가렸다)
    /// 4곳을 모두 해결하면 노랗게 바뀌어 커졌다 작아졌다 하고, 누르면 자동문으로 들어가는 마무리 연출 (MapScreen.Gate)
    /// </summary>
    RectTransform BuildDestSpot(RectTransform layer)
    {
        int left = 4 - GameState.CompletedCount;
        var root = UIKit.Rect(layer, "Destination").Place(Vector2.zero, new Vector2(10, 10)); // 기준점 = 탐정 시작 자리 발끝
        var pill = DS.Flat(root, AllSolved ? DS.StarOn : Color.white, new Vector2(0, -DestDrop), new Vector2(236, 58), 29, "GatePill");
        UIKit.AddShadow(pill, DS.WhiteSide, new Vector2(0, -5));
        pill.raycastTarget = true;
        // 왼쪽 깃발 동그라미 · 가운데 이름 · 오른쪽 남은 사건 수
        var flag = UIKit.Img(pill.transform, AllSolved ? Color.white : DS.StarOff, UIKit.Circle, "Flag");
        flag.rectTransform.Place(new Vector2(-88, 0), new Vector2(44, 44));
        DS.Flat(flag.transform, DS.Taupe, new Vector2(-6, 0), new Vector2(4, 28), 2, "Pole");
        DS.Flat(flag.transform, AllSolved ? DS.Ribbon : DS.Taupe, new Vector2(5, 6), new Vector2(18, 13), 3, "Cloth");
        DS.T(pill.transform, DestName, 27, DS.Taupe, new Vector2(8, 1), new Vector2(140, 50));
        if (!AllSolved)
        {
            UIKit.Img(pill.transform, DS.Brown, UIKit.Circle, "Count").rectTransform.Place(new Vector2(94, 0), new Vector2(38, 38));
            DS.T(pill.transform, left.ToString(), 24, Color.white, new Vector2(94, 1), new Vector2(38, 38));
        }

        UIKit.MakeButton(pill, () =>
        {
            if (PopupOpen || MapBusy) return;
            if (AllSolved) { EnterGate(); return; } // 4곳 모두 해결 → 게이트 문으로 들어가기 (MapScreen.Gate)
            Say($"남은 사건은 {left}개예요!\n느낌표를 눌러 출동해요!");
        });
        if (AllSolved) pill.gameObject.AddComponent<UIPulse>().amount = 0.08f; // "여기를 눌러요!" (위치는 UpdateMap 이 옮기므로 알약만 움직임)
        return root;
    }

    /// <summary>월드 좌표 → UI 층 안의 좌표 (지도 위에 UI 를 겹쳐 놓기 위함)</summary>
    Vector2 WorldToLayer(RectTransform layer, Vector2 world)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, sp, null, out var local);
        return local;
    }

    /// <summary>느낌표를 눌렀을 때: 이미 해결한 곳이면 안내만, 아니면 걸어가서 출동</summary>
    void OnSpotTapped(int i)
    {
        if (PopupOpen || MapBusy) return;
        if (SpotLocked(i)) { OnLockedSpot(i); return; } // 자물쇠: 먼저 해결할 게임이 남음
        if (GameState.Completed[i]) { Say("여기는 이미 해결했어요!\n다른 느낌표를 눌러 봐요."); return; }
        GoToSpot(i);
    }

    /// <summary>장소 i 의 미니게임을 시작한다 (GAME OPEN 의 [게임 시작])</summary>
    void OnSpot(int i)
    {
        if (PopupOpen) return;
        if (GameState.Completed[i])
        {
            Say("이 사건은 이미 해결했어요!\n다른 사건을 찾아봐요.");
            return;
        }
        returnToCenter = true; // 게임이 끝나고 지도로 오면 출발 게이트에 바로 복귀
        StartGame(i);
    }
}
