using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// G04 — 게임 시작 전 사건 안내 팝업.
///   그림: Game/Game map/Crossing Game/Guide message_Card.png
///         (디자이너 시안 Guide message.png 에서 카드만 오려 내고, 탐정 자리는 비워 둔 그림)
///   그 위에 고른 탐정을 올리고, 그림 속 [출동!] 버튼 자리에 누름 영역을 둔다 (Enter / 스페이스도 됨).
///   그림이 없으면 코드로 그린 공통 팝업(MiniGame.ShowIntroPopup).
/// </summary>
public partial class G04Crossing
{
    const string GuideCardArt = "Guide message_Card";
    // 그림(1060×796)을 1920×1080 화면에서 시안과 같은 크기로 (시안 1804 → 1920 = 1.064배)
    const float GuideCardScale = 1.064f;

    protected override bool ShowIntroCustom()
    {
        var art = ArtLibrary.ByName(GuideCardArt);
        if (art == null) return ShowIntroPopup();

        var layer = gm.OpenLayer(DS.DimDark);
        Vector2 size = new Vector2(art.rect.width, art.rect.height) * GuideCardScale;
        var card = UIKit.Img(layer, Color.white, art, "GuideMessageCard");
        card.rectTransform.Place(new Vector2(0, -10), size);
        StartCoroutine(UIKit.PopIn(card.rectTransform, 0.3f));

        // 그림 좌표(왼쪽 위 기준 px) → 카드 가운데 기준 UI 좌표
        Vector2 At(float px, float py) => new Vector2(px - art.rect.width / 2f, art.rect.height / 2f - py) * GuideCardScale;

        // 비워 둔 자리(그림 197, 305)에 고른 탐정
        var det = CharacterArt.BuildDetective(card.transform, 220 * GuideCardScale, GameState.Character);
        det.anchoredPosition = At(197, 305);
        det.Add<UIBob>().amp = 6;

        // 그림 속 [출동!] 버튼 자리 (그림 377~683 × 674~759) → 투명 누름 영역 (클릭음 + 출동)
        var hit = UIKit.Img(card.transform, Color.clear, null, "Btn_출동!");
        hit.rectTransform.Place(At(530, 716), new Vector2(306, 85) * GuideCardScale);
        var go = UIKit.MakeButton(hit, () =>
        {
            gm.ClosePopupOf(card);
            StartPlay();
        });
        gm.MarkDefault(go); // Enter / 스페이스 = 출동!

        Sfx.Play(Sfx.Alert, 0.5f);
        return true;
    }
}
