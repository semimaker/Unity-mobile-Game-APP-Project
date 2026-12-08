using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 M01 팝업] 역 지도에서 뜨는 창들 (지도 화면 본체는 MapScreen.cs)
//   ShowGameOpen  탐정이 장소에 도착하면: "GAME OPEN — ○○에 도착했어요! ○○ 게임을 시작할게요!" [취소] [게임 시작]
//                 그림 Game/Game map/GAME OPEN_Card.png (ShowGameOpenArt) · 없으면 코드로 그린 수첩
//                 (게임 시작 뒤의 사건 안내 카드는 MiniGames/Common/MiniGame.UI.cs — 게임1은 Popup_StageSelect_Game1 디자인)
//   ShowHowTo     07 "탐정 활동 방법" (프롤로그 뒤 지도에 처음 올 때 · 지도 [게임 방법] 버튼)
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    /// <summary>
    /// "GAME OPEN" 창: 탐정이 장소에 도착하면 이 게임을 시작한다고 알려 준다.
    /// [게임 시작](Enter) → 바로 미니게임(사건 안내 카드) / [취소] → 탐정이 가운데로 돌아감.
    /// </summary>
    void ShowGameOpen(int i)
    {
        if (ShowGameOpenArt(i)) return;
        // (그림이 없을 때) 디자인 PSD(09_Popup_StageSelect)는 아직 뒤로가기 버튼만 있다 → 넓은 수첩 + 그 뒤로가기 버튼을 [취소] 로 쓴다
        var stageUi = DesignLayers.Load(ArtLibrary.Design.StageSelect);
        var paper = NotebookPopup("GAME OPEN", null, stageUi != null);
        DS.T(paper, GameState.Places[i], 36, DS.BrownSoft, new Vector2(0, 140), new Vector2(800, 54));
        DS.T(paper, $"{GameState.CaseNames[i]}\n게임을 시작할게요!", 46, DS.Brown, new Vector2(0, 30), new Vector2(900, 150))
            .lineSpacing = 1.3f;
        System.Action cancel = () => { ClosePopupOf(paper); ReturnToCenter(); };
        if (stageUi != null)
        {
            var stage = UIKit.Rect(paper.parent.parent, "StageSelectUI").Place(Vector2.zero, new Vector2(1920, 1080));
            var layers = stageUi.Build(stage);
            layers.TryGetValue("btn_Back", out var back);
            DesignLayers.OnClick(back, cancel);
        }
        else DS.Btn(paper, "취소", new Vector2(-172, -216), new Vector2(317, 119), DS.Kind.White, cancel, 44);
        DS.Btn(paper, "게임 시작", new Vector2(stageUi != null ? 0 : 172, -216), new Vector2(317, 119), DS.Kind.Orange, () =>
        {
            ClosePopupOf(paper);
            OnSpot(i); // 화면 전환 효과 없이 바로 사건 안내 카드로
        }, 44);
        MarkDefaultLabel("게임 시작");
        Sfx.Play(Sfx.Bell, 0.5f);
        Say("게임을 시작할까요?");
    }

    // ------------------------------------------------------------ GAME OPEN 디자인 그림
    const string GameOpenArt = "GAME OPEN_Card";
    const float GameOpenScale = 1.064f; // 그림(1061×795) → 1920×1080 화면에서 사건 안내 카드와 같은 크기

    /// <summary>
    /// "GAME OPEN" 창 (그림: Game/Game map/GAME OPEN_Card.png — 시안 GAME OPEN.png 에서 카드만 오리고
    /// 장소마다 달라지는 부제·탐정 자리는 비워 둔 그림). 세 장소(대합실·승강장·건널목) 공통.
    ///   빈 자리에 "○○에 도착했어요!" · "○○ 사건 게임을 시작할게요!" · 고른 탐정을 올리고,
    ///   그림 속 [취소]·[게임 시작] 버튼 자리에 누름 영역을 둔다. 그림이 없으면 false (코드로 그린 수첩).
    /// </summary>
    bool ShowGameOpenArt(int i)
    {
        var art = ArtLibrary.ByName(GameOpenArt);
        if (art == null) return false;

        var layer = OpenLayer(DS.DimDark);
        Vector2 size = new Vector2(art.rect.width, art.rect.height) * GameOpenScale;
        var card = UIKit.Img(layer, Color.white, art, "GameOpenCard");
        card.rectTransform.Place(new Vector2(0, -10), size);
        StartCoroutine(UIKit.PopIn(card.rectTransform, 0.3f));

        // 그림 좌표(왼쪽 위 기준 px) → 카드 가운데 기준 UI 좌표
        Vector2 At(float px, float py) => new Vector2(px - art.rect.width / 2f, art.rect.height / 2f - py) * GameOpenScale;
        Color brown = Pal.Hex("8C6249");

        DS.T(card.transform, $"{GameState.Places[i]}에 도착했어요!", 40, Pal.Hex("E8964F"), At(530, 242), new Vector2(900, 60));
        DS.T(card.transform, $"{GameState.CaseNames[i]} 게임을 시작할게요!", 32, brown, At(530, 296), new Vector2(940, 50));

        var det = CharacterArt.BuildDetective(card.transform, 170 * GameOpenScale, GameState.Character);
        det.anchoredPosition = At(530, 425);
        det.Add<UIBob>().amp = 6;

        // 그림 속 버튼 자리 → 투명 누름 영역 (클릭음 포함)
        System.Action cancel = () => { ClosePopupOf(card); ReturnToCenter(); };
        System.Action start = () => { ClosePopupOf(card); OnSpot(i); }; // 화면 전환 효과 없이 바로 사건 안내 카드로
        var cancelHit = UIKit.Img(card.transform, Color.clear, null, "Btn_취소");
        cancelHit.rectTransform.Place(At(330, 662), new Vector2(287, 110) * GameOpenScale);
        UIKit.MakeButton(cancelHit, () => cancel());
        var startHit = UIKit.Img(card.transform, Color.clear, null, "Btn_게임 시작");
        startHit.rectTransform.Place(At(701, 662), new Vector2(343, 110) * GameOpenScale);
        MarkDefault(UIKit.MakeButton(startHit, () => start())); // Enter / 스페이스 = 게임 시작

        Sfx.Play(Sfx.Bell, 0.5f);
        Say($"{GameState.Places[i]}에 도착했어요!\n게임을 시작할까요?");
        return true;
    }

    /// <summary>
    /// 07 "탐정 활동 방법" 창 — 프롤로그를 마치고 지도에 처음 들어올 때, 그리고 지도의 [게임 방법] 버튼.
    /// 디자인 PSD(07_Map_Popup_DetectiveGuide)가 있으면 그 레이어로, 없으면 코드로 그린 수첩. [확인했어요] → onDone.
    /// </summary>
    void ShowHowTo(System.Action onDone = null)
    {
        var design = DesignLayers.Load(ArtLibrary.Design.DetectiveGuide);
        if (design != null) { DesignNotice(design, "btn_OK", onDone); return; }
        var paper = NotebookPopup("탐정 활동 방법", null, true, onDone == null);
        string[] steps =
        {
            "지도에서 사건이 일어난 곳의 느낌표(!)를 눌러요.",
            "어떤 일이 일어났는지 살펴보고 안전한 방법을 찾아 문제를 해결해요.",
            "사건을 모두 해결하고 기차역 안전 탐정이 되어주세요!",
        };
        for (int i = 0; i < 3; i++)
        {
            float y = 87 - i * 68;
            UIKit.Img(paper, DS.NumBrown, UIKit.Circle, "Num").rectTransform.Place(new Vector2(-500, y), new Vector2(42, 42));
            DS.T(paper, (i + 1).ToString(), 28, Color.white, new Vector2(-500, y + 1), new Vector2(42, 42));
            DS.T(paper, steps[i], 34, DS.BrownSoft, new Vector2(-470 + 520, y), new Vector2(1040, 56), TextAnchor.MiddleLeft);
        }
        DS.Btn(paper, "확인했어요", new Vector2(0, -216), new Vector2(317, 119), DS.Kind.Orange,
            () => { ClosePopupOf(paper); onDone?.Invoke(); }, 42);
        MarkDefaultLabel("확인했어요");
    }
}
