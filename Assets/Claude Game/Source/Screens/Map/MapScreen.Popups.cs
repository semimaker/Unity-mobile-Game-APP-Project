using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 M01 팝업] 역 지도에서 뜨는 창들 (지도 화면 본체는 MapScreen.cs)
//   ShowGameOpen  탐정이 장소에 도착하면: "GAME OPEN — ○○ 게임을 시작할게요!" [취소] [게임 시작]
//                 (게임 시작 뒤의 사건 안내 카드는 MiniGames/Common/MiniGame.UI.cs — 게임1은 Popup_StageSelect_Game1 디자인)
//   ShowHowTo     07 "탐정 활동 방법" (프롤로그 뒤 지도에 처음 올 때 · [게임 방법] 버튼)
//   ShowMapPrompt 지도 시작 안내: 화면을 살짝 흐리게 + 가운데 흰 버튼("느낌표를 누르면 탐정이 출동해요!")
//                 누르는 동안 주황 → 떼면 흰색으로 돌아오며 버튼과 흐림이 함께 사라지고 바로 플레이
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    /// <summary>
    /// "GAME OPEN" 창: 탐정이 장소에 도착하면 이 게임을 시작한다고 알려 준다.
    /// [게임 시작](Enter) → 바로 미니게임(사건 안내 카드) / [취소] → 탐정이 가운데로 돌아감.
    /// </summary>
    void ShowGameOpen(int i)
    {
        // 디자인 PSD(09_Popup_StageSelect)는 아직 뒤로가기 버튼만 있다 → 넓은 수첩 + 그 뒤로가기 버튼을 [취소] 로 쓴다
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

    /// <summary>지도 시작 안내의 흐린 막 (살짝 밝게 덮어 지도가 흐릿하게 보임)</summary>
    static readonly Color PromptVeil = new Color(1f, 0.97f, 0.92f, 0.6f);
    /// <summary>버튼을 누르고 있는 동안의 주황색</summary>
    static readonly Color PromptPressed = Pal.Hex("F9A54B");

    /// <summary>
    /// 지도 시작 안내: 화면 전체를 살짝 흐리게 덮고, 가운데에 흰 안내 버튼을 띄운다.
    /// 누르고 있는 동안 주황색 → 손을 떼면 흰색으로 돌아오면서 버튼과 흐린 막이 함께 스르륵 사라진다 → 지도에서 바로 플레이.
    /// (프롤로그 뒤 지도에 처음 들어올 때)
    /// </summary>
    void ShowMapPrompt(string text)
    {
        var root = OpenLayer(PromptVeil);
        bool closing = false;
        var btn = DS.Btn(root, text, Vector2.zero, new Vector2(900, 150), DS.Kind.White, () =>
        {
            if (closing) return;
            closing = true;
            StartCoroutine(FadeOutPrompt(root));
        }, 46);
        var cb = btn.colors;
        cb.pressedColor = PromptPressed;            // 흰 면 × 주황 = 누르는 동안 주황 바탕
        cb.highlightedColor = Color.white;
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.06f;
        btn.colors = cb;
        StartCoroutine(UIKit.PopIn(btn.transform, 0.35f));
        Sfx.Play(Sfx.Sparkle, 0.35f);
        MarkDefaultLabel(text);                     // Enter 키로도 누를 수 있게
    }

    /// <summary>안내 버튼을 놓은 뒤: 흰색으로 돌아온 버튼과 흐린 막을 함께 0.35초 동안 사라지게 하고 닫는다</summary>
    System.Collections.IEnumerator FadeOutPrompt(RectTransform root)
    {
        Sfx.Play(Sfx.Click, 0.5f);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = true;                // 사라지는 동안 지도가 눌리지 않게
        for (float t = 0f; t < 0.35f && root != null; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / 0.35f;
            yield return null;
        }
        if (root != null) ClosePopup(root.gameObject);
    }
}
