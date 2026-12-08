using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [디자인 팝업] 디자이너 PSD 로 만든 창을 띄운다 (GameManager.Overlay 의 팝업 층 위).
//   OpenDesignPopup  PSD 레이어를 그대로 배치한 팝업 (버튼 연결·상태 레이어는 부른 쪽에서)
//   DesignNotice     버튼 하나짜리 PSD 안내 창 (02 보호자 안내사항 · 07 탐정 활동 방법)
//   QuitConfirm      05 "정말 그만두시겠어요?" 창 — 캐릭터 선택 [취소] · 지도 뒤로가기 · 미니게임 뒤로가기 공용
//   PauseMenu        미니게임 뒤로가기 → 먼저 "잠깐 멈췄어요" [다시하기]·[계속하기] + 작은 "게임 그만두기 ›" (같은 틀) → QuitConfirm
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    /// <summary>
    /// 디자이너 PSD(레이어로 풀어 둔 것) 를 팝업으로 연다. 레이어 이름 → Image 를 돌려주므로
    /// 부른 쪽에서 DesignLayers.OnClick 으로 버튼을 연결하고, 상태 레이어를 켜고 끈다. root = 닫을 때 ClosePopup(root).
    /// </summary>
    public Dictionary<string, Image> OpenDesignPopup(DesignLayers design, out GameObject root)
    {
        var layer = OpenLayer(DS.DimCream);
        root = layer.gameObject;
        var stage = UIKit.Rect(layer, "Design_" + design.Psd).Place(Vector2.zero, new Vector2(1920, 1080));
        var layers = design.Build(stage);
        StartCoroutine(UIKit.PopIn(stage));
        return layers;
    }

    /// <summary>
    /// 버튼 하나짜리 디자인 팝업 (보호자 안내사항 · 탐정 활동 방법): 그 버튼(또는 Enter)을 누르면 닫히고 onDone.
    /// </summary>
    public void DesignNotice(DesignLayers design, string buttonLayer, Action onDone)
    {
        var layers = OpenDesignPopup(design, out var root);
        // PSD에 그려진 '총 4개' 문구는 현재 게임 수를 사용하는 UI 텍스트로 대체한다.
        if (design.Psd == ArtLibrary.Design.ParentNotice && layers.TryGetValue("popup_ParentNotice", out var notice))
        {
            var cover = UIKit.Img(notice.transform, Pal.Hex("FFFBF8"), null, "GuardianNoticeText");
            cover.rectTransform.Place(Vector2.zero, new Vector2(850, 250));
            cover.raycastTarget = false;
            var text = DS.T(cover.transform, GuardianNoticeBody, 36, Pal.Hex("B97E5E"),
                Vector2.zero, new Vector2(830, 240));
            var font = ArtLibrary.TitleFont();
            if (font != null) { text.font = font; text.fontStyle = FontStyle.Normal; }
            text.lineSpacing = 1.2f;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 24;
            text.resizeTextMaxSize = 36;
            text.raycastTarget = false;
        }
        layers.TryGetValue(buttonLayer, out var btnImg);
        MarkDefault(DesignLayers.OnClick(btnImg, () => { ClosePopup(root); onDone?.Invoke(); }));
    }

    /// <summary>
    /// 05_Popup_QuitConfirm "정말 그만두시겠어요?"
    ///   [그만두기] btn_Quit → 창을 닫고 onQuit (메인 화면 / 지도로 등)
    ///   [계속하기] btn_Continue(Enter) → 창만 닫기 (안전한 쪽이 기본)
    /// PSD 가 없을 때만 코드로 그린 수첩(Confirm)을 대신 띄운다.
    /// </summary>
    public void QuitConfirm(Action onQuit)
    {
        if (PopupOpen) return;
        var design = DesignLayers.Load(ArtLibrary.Design.QuitConfirm);
        if (design == null)
        {
            Confirm("정말 그만두시겠어요?",
                "게임을 그만두면 지금까지 진행한 내용이 사라져요.\n다시 시작할 때는 처음부터 해야 해요.",
                "그만두기", onQuit, "계속하기", null, true);
            return;
        }
        var layers = OpenDesignPopup(design, out var root);
        layers.TryGetValue("btn_Quit", out var quit);
        layers.TryGetValue("btn_Continue", out var cont);
        DesignLayers.OnClick(quit, () => { ClosePopup(root); onQuit?.Invoke(); });
        MarkDefault(DesignLayers.OnClick(cont, () => ClosePopup(root)));
    }

    // ============================================================ 일시정지 창 (미니게임 뒤로가기)
    /// <summary>
    /// "잠깐 멈췄어요" 창 — 05 "정말 그만두시겠어요?" 와 같은 틀(05_Popup_QuitConfirm 그림)에 문구만 바꾸고:
    ///   [다시하기] (원래 [그만두기] 자리) → 창을 닫고 onRetry (이 게임을 처음부터)
    ///   [계속하기](Enter) → 창만 닫고 이어서 하기
    ///   아래 작은 글자 "게임 그만두기 ›" → 창을 닫고 05 "정말 그만두시겠어요?" (QuitConfirm(onQuit)) — 한 번 더 확인
    /// 창이 열려 있는 동안 게임 제한 시간·결정 시간은 멈춘다 (팝업이 열려 있으면 MiniGame 이 시간을 세지 않음).
    /// 그림이 없으면 코드로 그린 수첩.
    /// </summary>
    public void PauseMenu(Action onRetry, Action onQuit)
    {
        if (PopupOpen) return;
        const string title = "잠깐 멈췄어요";
        const string body = "[계속하기]를 누르면 이어서 할 수 있어요.\n[다시하기]를 누르면 이 게임을 처음부터 해요.";

        var design = DesignLayers.Load(ArtLibrary.Design.QuitConfirm);
        if (design == null)
        {
            var paper = NotebookPopup(title, body);
            DS.Btn(paper, "다시하기", new Vector2(-172, -190), new Vector2(317, 119), DS.Kind.White,
                () => { ClosePopupOf(paper); onRetry?.Invoke(); }, 44);
            DS.Btn(paper, "계속하기", new Vector2(172, -190), new Vector2(317, 119), DS.Kind.Yellow,
                () => ClosePopupOf(paper), 44);
            QuitLink(paper, new Vector2(0, -290), () => { ClosePopupOf(paper); QuitConfirm(onQuit); }, null);
            MarkDefaultLabel("계속하기");
            return;
        }

        var layers = OpenDesignPopup(design, out var root);
        var font = ArtLibrary.TitleFont();

        // 틀 그림의 제목·본문 자리를 종이색으로 덮고 새 문구 (그림 1102×880: 제목 y212~268 · 본문 y397~483)
        if (layers.TryGetValue("popup_QuitConfirm", out var frame))
        {
            var cover = UIKit.Img(frame.transform, Pal.Hex("FFFBF8"), null, "PauseText");
            cover.rectTransform.Place(new Vector2(0, 92), new Vector2(800, 305));
            cover.raycastTarget = false;
            var t = DS.T(frame.transform, title, 64, Pal.Hex("976445"), new Vector2(0, 200), new Vector2(800, 80));
            var b = DS.T(frame.transform, body, 34, Pal.Hex("B8876D"), new Vector2(0, 0), new Vector2(820, 110));
            b.lineSpacing = 1.3f;
            foreach (var txt in new[] { t, b })
            {
                txt.raycastTarget = false;
                if (font != null) { txt.font = font; txt.fontStyle = FontStyle.Normal; }
            }
        }

        // 큰 버튼 2개: 원래 [그만두기] 자리에 [다시하기], 오른쪽 [계속하기] — 아래 작은 글자 버튼이 들어가도록 조금 위로
        layers.TryGetValue("btn_Quit", out var quit);
        layers.TryGetValue("btn_Continue", out var cont);
        const float lift = 34f;
        Image retry = null;
        if (quit != null)
        {
            // [다시하기] = [그만두기] 그림에서 글자만 덮고 바꿔 씀
            var hide = UIKit.Img(quit.transform, Color.white, null, "HideText");
            hide.rectTransform.Place(new Vector2(-3, 8), new Vector2(184, 52));
            hide.raycastTarget = false;
            var rt = DS.T(quit.transform, "다시하기", 46, Pal.Hex("A78E7F"), new Vector2(-3, 8), new Vector2(260, 60));
            rt.raycastTarget = false;
            if (font != null) { rt.font = font; rt.fontStyle = FontStyle.Normal; }
            quit.name = "btn_Retry";
            retry = quit;
            retry.rectTransform.anchoredPosition += new Vector2(0, lift);
        }
        if (cont != null) cont.rectTransform.anchoredPosition += new Vector2(0, lift);

        DesignLayers.OnClick(retry, () => { ClosePopup(root); onRetry?.Invoke(); });
        MarkDefault(DesignLayers.OnClick(cont, () => ClosePopup(root))); // Enter = 계속하기 (안전한 쪽이 기본)

        // 아래 작은 글자 버튼: "게임 그만두기 ›" → 05 "정말 그만두시겠어요?"
        float by = (retry != null ? retry.rectTransform.anchoredPosition.y : -200f) - 64f - 40f;
        var stage = retry != null ? retry.transform.parent : (cont != null ? cont.transform.parent : null);
        if (stage != null) QuitLink(stage, new Vector2(0, by), () => { ClosePopup(root); QuitConfirm(onQuit); }, font);
    }

    /// <summary>작은 글자 버튼 "게임 그만두기 ›" (밑줄 + 넓은 누름 영역)</summary>
    void QuitLink(Transform parent, Vector2 pos, Action onClick, Font font)
    {
        var hit = UIKit.Img(parent, Color.clear, null, "btn_QuitLink");
        hit.rectTransform.Place(pos, new Vector2(320, 56));
        var t = DS.T(hit.transform, "게임 그만두기 ›", 30, Pal.Hex("B8876D"), Vector2.zero, new Vector2(320, 44));
        t.raycastTarget = false;
        if (font != null) { t.font = font; t.fontStyle = FontStyle.Normal; }
        var line = UIKit.Img(hit.transform, Pal.Hex("D9BBA8"), null, "Underline");
        line.rectTransform.Place(new Vector2(0, -20), new Vector2(236, 3));
        line.raycastTarget = false;
        UIKit.MakeButton(hit, onClick);
    }
}
