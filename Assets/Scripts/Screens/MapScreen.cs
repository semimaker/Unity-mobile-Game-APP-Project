using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 M01] 역 지도 — 탐정이 사건 장소를 골라 출동하는 중심 화면.
//
//   ┌[←] [얼굴 · 똑똑탐정 · 활동 지역 · 스티커]           [게임 방법]┐
//   │      (!)2번 승강장                    (!)건널목                 │
//   │                    [깃발] 출발 게이트                            │
//   │      (!)안내센터                      (!)1번 승강장              │
//   └[해결한 사건 ★★☆☆]                                             ┘
//
// - 지도 그림·길·걷는 탐정은 월드에 있다 (World/MapWorld.cs). 이 파일은 그 위의 UI 만 그린다.
// - 뒤로가기·게임 방법 버튼: 디자인 PSD 08_Map 이 있으면 그 레이어, 없으면 코드 버튼.
// - 이 화면에서 뜨는 창(GAME OPEN · 게임 방법)은 MapScreen.Popups.cs
// - 출동 순서:
//     1) 느낌표(!) 클릭 → OnSpotTapped → GoToSpot (탐정이 그 장소까지 자동으로 걸어감, MapWorld)
//     2) 도착하면 "GAME OPEN" 창 (ShowGameOpen) → [게임 시작] → 곧바로 OnSpot → StartGame (전환 효과 없음)
//        ([취소]를 누르면 탐정은 가운데로 돌아감)
//     3) 게임이 끝나 지도로 돌아오면 탐정은 바로 출발 게이트(가운데)에 서 있다 (PlaceAtGate)
// - 4곳을 모두 해결하면 지도로 돌아오지 않고 (마지막 게임 결과 창 뒤) 엔딩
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
        RefreshWorld();

        // 1·3. 왼쪽 위 뒤로가기("정말 그만두시겠어요?") · 오른쪽 위 [게임 방법]
        //      디자인 PSD(08_Map)가 있으면 그 버튼 레이어, 없으면 코드로 그린 버튼
        System.Action askQuit = () => QuitConfirm(ShowS00); // 05 그만두기 확인 (GameManager.DesignPopups)
        var mapUi = DesignLayers.Load(ArtLibrary.Design.Map);
        if (mapUi != null)
        {
            var stage = UIKit.Rect(s, "MapUI").Place(Vector2.zero, new Vector2(1920, 1080));
            var layers = mapUi.Build(stage);
            layers.TryGetValue("btn_Back", out var back);
            layers.TryGetValue("btn_HowToPlay", out var howTo);
            DesignLayers.OnClick(back, askQuit);
            DesignLayers.OnClick(howTo, () => ShowHowTo());
        }
        else
        {
            DS.Back(s, askQuit);
            DS.Pill(s, "게임 방법", DS.Icon.Info, false, new Vector2(-250, -149), new Vector2(262, 94), new Vector2(1, 1), () => ShowHowTo());
        }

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

        // 4. 장소 느낌표 4개 + 출발 게이트 (매 프레임 UpdateMap 이 월드 위치를 따라가게 옮김)
        var spotLayer = UIKit.Rect(s, "Spots").Stretch();
        spotLayer.SetSiblingIndex(0);
        for (int i = 0; i < 4; i++) spotUIs.Add(BuildSpot(spotLayer, i));
        destUI = worldReady ? BuildDestSpot(spotLayer) : null;

        // 5. 왼쪽 아래 해결한 사건 별 4개
        var stamps = DS.Card(s, new Vector2(250, 95), new Vector2(420, 120));
        stamps.name = "SolvedBoard";
        stamps.rectTransform.Anchor(Vector2.zero, new Vector2(250, 95));
        DS.T(stamps.transform, "해결한\n사건", 28, DS.BrownSoft, new Vector2(-145, 0), new Vector2(100, 90));
        var solved = DS.Stars(stamps.transform, 4, new Vector2(50, 2), 66, new Vector2(0.5f, 0.5f));
        for (int i = 0; i < 4; i++) solved[i].color = GameState.Completed[i] ? DS.StarOn : DS.StarOff;

        SetBaseline("느낌표를 누르면 탐정이 출동해요!");

        // 미니게임을 마치고 돌아왔으면 탐정은 곧바로 출발 게이트(가운데)에 서 있다
        if (returnToCenter)
        {
            returnToCenter = false;
            PlaceAtGate();
        }
    }

    /// <summary>장소 표시: 이름표(흰 알약) + 위에 주황 느낌표 배지 (해결한 곳은 초록 체크)</summary>
    RectTransform BuildSpot(RectTransform layer, int i)
    {
        bool done = GameState.Completed[i];
        var root = UIKit.Rect(layer, "Spot" + i).Place(Vector2.zero, new Vector2(240, 210));
        if (!done)
        {
            var glow = UIKit.Img(root, DS.Ribbon.A(0.6f), UIKit.Glow, "Glow");
            glow.rectTransform.Place(new Vector2(0, 40), new Vector2(230, 230));
            glow.Add<UIBlink>().speed = 4;
        }
        var tag = DS.Flat(root, Color.white, new Vector2(0, -36), new Vector2(210, 70), 35, "NameTag");
        UIKit.AddShadow(tag, DS.WhiteSide, new Vector2(0, -7));
        DS.T(tag.transform, GameState.Places[i], 34, DS.Brown, new Vector2(0, 1), new Vector2(190, 56));
        var circle = UIKit.Img(root, Color.white, UIKit.Circle, "Badge");
        circle.rectTransform.Place(new Vector2(0, 52), new Vector2(104, 104));
        circle.raycastTarget = true;
        UIKit.Img(circle.transform, done ? DS.ChipOn : DS.Ribbon, UIKit.Circle, "Fill").rectTransform.Place(Vector2.zero, new Vector2(88, 88));
        DS.T(circle.transform, done ? "✓" : "!", 58, Color.white, new Vector2(0, 2), new Vector2(80, 80));
        if (!done) circle.Add<UIBob>().amp = 5;
        tag.raycastTarget = true;
        tag.Add<Clickable>().onClick = _ => OnSpotTapped(i);

        int idx = i;
        UIKit.MakeButton(circle, () => OnSpotTapped(idx));
        if (!worldReady)
        {
            // 월드가 없으면 화면 고정 위치에 배치
            // 0 북서, 1 남동, 2 남서, 3 북동
            Vector2[] fallback = { new(-520, 200), new(520, -200), new(-520, -200), new(520, 200) };
            root.anchoredPosition = fallback[i];
        }
        return root;
    }

    /// <summary>매 프레임: 장소 표시를 월드 위치(카메라 기준)에 맞춰 옮기고, 걸어가는 목적지는 크게</summary>
    void UpdateMap()
    {
        if (!worldReady || spotUIs.Count == 0) return;
        var layer = spotUIs[0].parent as RectTransform;
        for (int i = 0; i < spotUIs.Count; i++)
        {
            spotUIs[i].anchoredPosition = WorldToLayer(layer, spotWorld[i]) + new Vector2(0, 170);
            spotUIs[i].localScale = Vector3.one * (walkTarget == i ? 1.15f : 1f);
        }
        if (destUI != null)
        {
            destUI.anchoredPosition = WorldToLayer(layer, destWorld) + new Vector2(0, 175);
        }
    }

    /// <summary>
    /// 가운데 출발 게이트 표시: 회색 깃발 + 남은 사건 수. 누르면 남은 사건 안내.
    /// (4곳을 모두 해결하면 지도로 돌아오지 않고 바로 엔딩으로 간다)
    /// </summary>
    RectTransform BuildDestSpot(RectTransform layer)
    {
        int left = 4 - GameState.CompletedCount;
        var root = UIKit.Rect(layer, "Destination").Place(Vector2.zero, new Vector2(230, 230));
        var circle = UIKit.Img(root, Color.white, UIKit.Circle, "Badge");
        circle.rectTransform.Place(new Vector2(0, 40), new Vector2(116, 116));
        circle.raycastTarget = true;
        UIKit.Img(circle.transform, DS.StarOff, UIKit.Circle, "Fill").rectTransform.Place(Vector2.zero, new Vector2(100, 100));
        DS.Flat(circle.transform, DS.Taupe, new Vector2(-14, 0), new Vector2(8, 62), 3, "Pole");
        DS.Flat(circle.transform, DS.Taupe, new Vector2(10, 15), new Vector2(40, 28), 5, "Flag");
        UIKit.Img(circle.transform, DS.Brown, UIKit.Circle, "Count").rectTransform.Place(new Vector2(40, -38), new Vector2(46, 46));
        DS.T(circle.transform, left.ToString(), 28, Color.white, new Vector2(40, -37), new Vector2(46, 46));

        var label = DS.Flat(root, Color.white, new Vector2(0, -50), new Vector2(230, 64), 32, "Label");
        UIKit.AddShadow(label, DS.WhiteSide, new Vector2(0, -7));
        DS.T(label.transform, DestName, 32, DS.Taupe, new Vector2(0, 1), new Vector2(210, 52));

        UIKit.MakeButton(circle, () =>
        {
            if (PopupOpen || MapBusy) return;
            Say($"남은 사건은 {left}개예요!\n느낌표를 눌러 출동해요!");
        });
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
