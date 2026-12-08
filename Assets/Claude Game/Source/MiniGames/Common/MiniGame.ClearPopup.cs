using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [11 정답 창] 문제 하나를 맞혔을 때 띄우는 칭찬 카드 (Popup_Flow.md — 11_Popup_Clear_GameN → [다음] → 다음 문제)
//
//   그림: Game/Game map/Platform two/Popup_Clear_Game1.psd (ArtLayers/Popup_Clear_Game1)
//     popup_Game1_Run       헤더 "잘했어요!"  · 뛰어다니면 다칠 수 있어요
//     popup_Game1_Escalator 헤더 "멋져요!"    · 에스컬레이터 밖으로 몸을 내밀면 …
//     popup_Game1_YellowLine 헤더 "대단해요!" · 노란선 뒤에 서요
//     btn_Next              [다음]
//   · 헤더는 몇 번째로 맞혔는지 순서대로 (잘했어요 → 멋져요 → 대단해요). 카드에 그려진 헤더와 다르면 리본 위에 덮어 쓴다.
//   · 카드의 회색 "그래픽 위치" 칸에는 맞힌 인물 그림을 넣는다.
//   · 게임2 처럼 전용 PSD 가 없으면 같은 카드에 본문 글자만 덮어 써서 쓴다 (body 를 넘기면).
//   · 그림이 아예 없으면 코드로 그린 클립보드 창.
// ─────────────────────────────────────────────────────────────────────────────
public partial class MiniGame
{
    /// <summary>맞힌 순서대로 붙이는 헤더 (Popup_Flow.md)</summary>
    protected static readonly string[] ClearHeaders = { "잘했어요!", "멋져요!", "대단해요!" };

    /// <summary>n 번째(1부터) 정답의 헤더</summary>
    protected static string ClearHeader(int n) => ClearHeaders[Mathf.Max(0, n - 1) % ClearHeaders.Length];

    /// <summary>헤더 순서에 맞는 카드 레이어 (헤더가 그림과 같아서 덮어 쓸 필요가 없음) — 게임2 처럼 본문을 덮어 쓸 때</summary>
    protected static string ClearCardFor(int n) => ClearCards[Mathf.Max(0, n - 1) % ClearCards.Length];

    static readonly string[] ClearCards = { "popup_Game1_Run", "popup_Game1_Escalator", "popup_Game1_YellowLine" };

    // 카드에 그려진 헤더 (같으면 덮어 쓰지 않음)
    static readonly Dictionary<string, string> BakedHeader = new Dictionary<string, string>
    {
        { "popup_Game1_Run", "잘했어요!" }, { "popup_Game1_Escalator", "멋져요!" }, { "popup_Game1_YellowLine", "대단해요!" },
    };

    // 카드(1452×796) 안 자리 — 카드 그림 픽셀을 재서 맞춘 값 (가운데 기준)
    static readonly Vector2 ClearRibbonText = new Vector2(-23.5f, 320f), ClearRibbonTextSize = new Vector2(292, 84);
    static readonly Vector2 ClearBody = new Vector2(194f, 28f), ClearBodySize = new Vector2(792, 290);
    static readonly Vector2 ClearSlot = new Vector2(-414f, -3.5f), ClearSlotSize = new Vector2(274, 345);
    static readonly Color ClearRibbon = Pal.Hex("94B184"), ClearPaper = Pal.Hex("FAFBF8"), ClearInk = Pal.Hex("7A6152");

    /// <summary>
    /// 정답 칭찬 카드를 띄운다. [다음](Enter)을 누르면 닫히고 onNext.
    ///   card   카드 레이어 (popup_Game1_Run / _Escalator / _YellowLine)
    ///   header 헤더 (ClearHeader(n))
    ///   body   본문을 바꿀 때만 (null 이면 카드에 그려진 문구 그대로)
    ///   speech 읽어 줄 문구 (자막)
    ///   figure 그래픽 칸에 넣을 인물 그림을 만드는 함수 (부모, 키) → 그림 (없으면 칸을 비워 둠)
    /// </summary>
    protected void ShowClearPopup(string card, string header, string body, string speech,
        Func<RectTransform, float, RectTransform> figure, Action onNext)
    {
        Sfx.Play(Sfx.Correct, 0.7f);
        if (!string.IsNullOrEmpty(speech)) gm.Say(speech.Replace("\n", " "));
        var d = DesignLayers.Load(ArtLibrary.Design.ClearGame1);
        if (d == null || !d.Has(card))
        {
            // 그림이 없을 때: 코드 클립보드 (헤더 / 본문 / [다음])
            var paper = gm.ClipboardPopup(header, "", body ?? speech ?? "");
            DS.Btn(paper, "다음", new Vector2(0, -218), new Vector2(317, 119), DS.Kind.Orange, () =>
            {
                gm.ClosePopupOf(paper);
                onNext?.Invoke();
            }, 46);
            gm.MarkDefaultLabel("다음");
            return;
        }

        var layers = gm.OpenDesignPopup(d, out var root);
        foreach (var name in ClearCards) DesignLayers.Show(layers, name, name == card);
        var cardRt = layers[card].rectTransform;
        var font = ArtLibrary.TitleFont();

        // 헤더: 그림과 다르면 리본 위 글자만 덮어 씀
        if (!BakedHeader.TryGetValue(card, out var baked) || baked != header)
        {
            var cover = UIKit.Img(cardRt, ClearRibbon, null, "HeaderCover");
            cover.raycastTarget = false;
            cover.rectTransform.Place(ClearRibbonText, ClearRibbonTextSize);
            var t = DS.T(cover.transform, header, 62, Pal.Hex("FFF9EE"), Vector2.zero, ClearRibbonTextSize);
            if (font != null) { t.font = font; t.fontStyle = FontStyle.Normal; }
            t.raycastTarget = false;
        }

        // 본문: 다른 게임(게임2)은 문구를 덮어 씀
        if (body != null)
        {
            var cover = UIKit.Img(cardRt, ClearPaper, null, "BodyCover");
            cover.raycastTarget = false;
            cover.rectTransform.Place(ClearBody, ClearBodySize);
            var t = DS.T(cover.transform, body, 50, ClearInk, Vector2.zero, ClearBodySize);
            if (font != null) { t.font = font; t.fontStyle = FontStyle.Normal; }
            t.lineSpacing = 1.3f;
            t.raycastTarget = false;
        }

        // 그래픽 칸: 회색 자리표시를 종이색으로 덮고 맞힌 인물 그림
        var slot = UIKit.Img(cardRt, ClearPaper, null, "GraphicSlot");
        slot.raycastTarget = false;
        slot.rectTransform.Place(ClearSlot, ClearSlotSize);
        var fig = figure?.Invoke(slot.rectTransform, ClearSlotSize.y - 40f);
        if (fig != null)
        {
            fig.anchoredPosition = Vector2.zero;
            float w = fig.sizeDelta.x;
            if (w > ClearSlotSize.x - 20f) fig.localScale *= (ClearSlotSize.x - 20f) / w; // 넓은 그림(가방 든 아이 등)은 칸 폭에 맞춤
            var rig = fig.GetComponent<CitizenRig>();
            if (rig != null) { rig.auto = true; rig.walking = false; } // 서서 고개 갸웃 · 눈 깜빡임
        }

        layers.TryGetValue("btn_Next", out var next);
        var btn = DesignLayers.OnClick(next, () =>
        {
            gm.ClosePopup(root);
            onNext?.Invoke();
        });
        gm.MarkDefault(btn); // Enter / 스페이스로도 [다음]
    }
}
