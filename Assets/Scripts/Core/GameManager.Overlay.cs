using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [오버레이] 화면 위에 겹쳐 뜨는 것들 — 팝업 · 안내 자막 · 토스트(칭찬 문구)
//
// ■ 팝업 (Popups 층)
//   OpenPopup        흰 카드 팝업 (제목 + 본문)               — 설정 창 등
//   Confirm          "정말 그만두시겠어요?" 처럼 버튼 두 개짜리 수첩
//   NotebookPopup    스프링 수첩 (보호자 안내·게임 방법·지역 고르기)
//   ClipboardPopup   클립보드 결과창 (미니게임 결과)
//   HintPopup        힌트 포스트잇
//   팝업이 떠 있는 동안: Enter 는 맨 위 팝업만, 지도 줌·이동 입력은 막힌다 (PopupOpen).
//
// ■ 자막 (Subtitle 층, 화면 아래 흰 상자 + 왼쪽에 고른 탐정 얼굴)
//   Say(문구)         잠깐 보여 주는 안내 (길이에 따라 3~7.5초) + 캐릭터 목소리 효과음
//   SetBaseline(문구) 평소에 깔려 있는 기본 안내 (Say 가 끝나면 다시 보임)
//   Toast(문구)       ★ 칭찬 ★ 문구를 1.6초 강조 (그동안 들어온 Say 는 끝난 뒤 이어서)
//   ClearSubtitle()   모두 지우기 (화면을 덮는 카드를 열 때)
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    // ============================================================ 팝업
    /// <summary>팝업이 하나라도 열려 있는지</summary>
    public bool PopupOpen
    {
        get
        {
            popups.RemoveAll(p => p == null);
            return popups.Count > 0;
        }
    }

    /// <summary>어두운 딤 + 흰 카드 팝업. outsideClose = 바깥을 누르면 닫힘. 카드를 돌려준다.</summary>
    public RectTransform OpenPopup(string title, string body, Vector2 size, bool outsideClose, Action onOutside = null)
    {
        var root = OpenLayer(new Color(0.08f, 0.1f, 0.16f, 0.6f), outsideClose, onOutside);

        var card = UIKit.Box(root, Color.white, Vector2.zero, size, 48, "Card");
        card.raycastTarget = true;
        UIKit.AddOutline(card, Pal.LightGrey, new Vector2(3, -3));

        if (!string.IsNullOrEmpty(title))
            UIKit.TitleStyle(UIKit.TxtAt(card.transform, title, 58, Pal.Navy, new Vector2(0, size.y / 2 - 100), new Vector2(size.x - 80, 90)));
        if (!string.IsNullOrEmpty(body))
        {
            float bodyH = size.y - 360;
            UIKit.TxtAt(card.transform, body, 38, Pal.SubText, new Vector2(0, size.y / 2 - 170 - bodyH / 2),
                new Vector2(size.x - 100, bodyH), TextAnchor.UpperCenter, FontStyle.Normal);
        }
        StartCoroutine(UIKit.PopIn(card.transform));
        return card.rectTransform;
    }

    /// <summary>
    /// 빈 팝업 층(화면을 덮는 딤만). 모든 팝업이 이것 위에 만들어진다 (흰 카드·수첩·클립보드·포스트잇·디자인 PSD).
    /// outsideClose = 딤(바깥)을 누르면 닫히고 onOutside 실행.
    /// </summary>
    public RectTransform OpenLayer(Color dim, bool outsideClose = false, Action onOutside = null)
    {
        var root = UIKit.Rect(popupLayer, "Popup").Stretch();
        var d = UIKit.Img(root, dim, null, "Dim");
        d.rectTransform.Stretch();
        d.raycastTarget = true;
        if (outsideClose) d.Add<Clickable>().onClick = _ => { ClosePopup(root.gameObject); onOutside?.Invoke(); };
        popups.Add(root.gameObject);
        UpdateWorldInput();
        return root;
    }

    /// <summary>팝업 하나 닫기 (root = Open… 이 만든 팝업 층)</summary>
    public void ClosePopup(GameObject root)
    {
        if (root == null) return;
        popups.Remove(root);
        Destroy(root);
        UpdateWorldInput();
    }

    /// <summary>팝업 안의 아무 오브젝트로 그 팝업을 닫는다 (버튼 콜백에서 편리)</summary>
    public void ClosePopupOf(Component child)
    {
        if (child == null) return;
        Transform t = child.transform;
        while (t != null && t.parent != popupLayer) t = t.parent;
        if (t != null) ClosePopup(t.gameObject);
    }

    /// <summary>모든 팝업 닫기 (화면이 바뀔 때)</summary>
    public void CloseAllPopups()
    {
        foreach (var p in popups) if (p != null) Destroy(p);
        popups.Clear();
        idlePopup = null;
        UpdateWorldInput();
    }

    /// <summary>확인 수첩: 왼쪽 흰 버튼 / 오른쪽 주황 버튼. Enter = 오른쪽(보통 "계속하기" 같은 안전한 쪽).</summary>
    public void Confirm(string title, string body, string leftLabel, Action onLeft, string rightLabel, Action onRight, bool outsideClose)
    {
        var paper = NotebookPopup(title, body, false, outsideClose);
        DS.Btn(paper, leftLabel, new Vector2(-172, -216), new Vector2(317, 119), DS.Kind.White,
            () => { ClosePopupOf(paper); onLeft?.Invoke(); }, 44);
        DS.Btn(paper, rightLabel, new Vector2(172, -216), new Vector2(317, 119), DS.Kind.Orange,
            () => { ClosePopupOf(paper); onRight?.Invoke(); }, 44);
        MarkDefaultLabel(rightLabel);
    }

    /// <summary>스프링 수첩. wide = 고리 5개짜리 넓은 수첩. 종이(버튼을 올릴 곳)를 돌려준다.</summary>
    public RectTransform NotebookPopup(string title, string body, bool wide = false, bool outsideClose = false)
    {
        var root = OpenLayer(DS.DimCream, outsideClose);
        var size = wide ? new Vector2(1617, 830) : new Vector2(1100, 830);
        var paper = DS.Notebook(root, size, wide ? 5 : 3);
        StartCoroutine(UIKit.PopIn(paper.parent));
        if (!string.IsNullOrEmpty(title))
            DS.T(paper, title, 58, DS.Brown, new Vector2(0, 222), new Vector2(size.x - 220, 90));
        if (!string.IsNullOrEmpty(body))
            DS.T(paper, body, 34, DS.BrownSoft, new Vector2(0, 40), new Vector2(size.x - 240, 250)).lineSpacing = 1.4f;
        return paper;
    }

    /// <summary>클립보드 결과창: 제목 / 한 줄 / 구분선 / 본문. 종이를 돌려준다.</summary>
    public RectTransform ClipboardPopup(string title, string line, string body)
    {
        var root = OpenLayer(DS.DimDark);
        var paper = DS.Clipboard(root, new Vector2(1175, 832));
        StartCoroutine(UIKit.PopIn(paper.parent));
        DS.BlobTitle(paper, title, new Vector2(0, 222));
        DS.T(paper, line, 38, DS.BrownSoft, new Vector2(0, 112), new Vector2(1000, 60));
        DS.Flat(paper, Pal.Hex("E9E1D6"), new Vector2(0, 56), new Vector2(858, 4), 2, "Divider");
        DS.T(paper, body, 34, DS.Brown, new Vector2(0, -38), new Vector2(1000, 140)).lineSpacing = 1.35f;
        return paper;
    }

    /// <summary>힌트 포스트잇. [확인했어요]를 누르면 닫히고 onOk 실행.</summary>
    public void HintPopup(string text, Action onOk)
    {
        var root = OpenLayer(DS.DimDark);
        var note = DS.HintNote(root, new Vector2(937, 766));
        StartCoroutine(UIKit.PopIn(note));
        DS.T(note, text, 46, DS.Brown, new Vector2(0, 40), new Vector2(780, 270)).lineSpacing = 1.35f;
        DS.Btn(note, "확인했어요", new Vector2(0, -228), new Vector2(317, 119), DS.Kind.White,
            () => { ClosePopupOf(note); onOk?.Invoke(); }, 42);
        MarkDefaultLabel("확인했어요");
        Sfx.Play(Sfx.Sparkle, 0.4f);
    }

    // ============================================================ 자막
    GameObject subBox, subSpeakerBox;
    Image subBg;
    Text subText, subSpeaker;
    RectTransform subMascot;      // 자막 왼쪽 탐정 얼굴 동그라미
    int subMascotChar = -1;       // 지금 그려진 얼굴의 탐정 번호 (바뀔 때만 다시 그림)

    float subUntil = -1f;         // 지금 Say 문구가 사라질 시각 (-1 = 없음)
    float toastUntil = -1f;       // 칭찬 문구가 끝나는 시각
    float lastTalk = -10f;        // 마지막 목소리 효과음 시각
    string pendingText, pendingSpeaker; // 칭찬 문구 중에 들어온 Say (끝나면 보여 줌)
    string subBase = "";          // 기본 안내 문구

    /// <summary>화면 아래 자막 상자를 만든다 (처음 한 번)</summary>
    void BuildSubtitle()
    {
        var box = UIKit.Box(subtitleLayer, Color.white, Vector2.zero, new Vector2(1000, 112), 56, "SubtitleBox");
        box.rectTransform.Anchor(new Vector2(0.5f, 0), new Vector2(0, 68));
        UIKit.AddOutline(box, Pal.Orange, new Vector2(4, -4));
        UIKit.AddShadow(box, new Color(0, 0, 0, 0.15f), new Vector2(0, -6));
        subBg = box;
        subBox = box.gameObject;

        subMascot = UIKit.Dot(box.transform, Pal.Bg, new Vector2(-432, 0), 92, "Mascot").rectTransform;

        subText = UIKit.Txt(box.transform, "", 42, Pal.Text);
        subText.rectTransform.Stretch(130, 10, 48, 10);
        subText.resizeTextMinSize = 26;

        var sp = UIKit.Box(box.transform, Pal.Navy, new Vector2(-300, 96), new Vector2(200, 46), 24, "Speaker");
        subSpeakerBox = sp.gameObject;
        subSpeaker = UIKit.Label(sp.transform, "", 28, Color.white);
        subBox.SetActive(false);
    }

    /// <summary>자막 왼쪽 얼굴을 고른 탐정으로 맞춘다. force = 그림이 바뀌었을 때 강제로 다시 그림.</summary>
    void RefreshMascot(bool force = false)
    {
        if (subMascot == null || (!force && subMascotChar == GameState.Character)) return;
        subMascotChar = GameState.Character;
        CharacterArt.Portrait(subMascot.GetComponent<Image>(), GameState.Character);
    }

    /// <summary>자막 상자에 글자를 보여 줌 (빈 글자면 상자를 숨김, highlight = 칭찬 강조색)</summary>
    void ShowSub(string text, string speaker, bool highlight = false)
    {
        if (subBox == null) return;
        bool show = !string.IsNullOrEmpty(text);
        subBox.SetActive(show);
        if (!show) return;
        RefreshMascot();
        subText.text = text;
        subText.color = highlight ? Pal.Orange : Pal.Text;
        subBg.color = highlight ? Pal.Hex("FFF4D6") : Color.white;
        subSpeakerBox.SetActive(!string.IsNullOrEmpty(speaker));
        subSpeaker.text = speaker ?? "";
        if (highlight) StartCoroutine(UIKit.PopIn(subBox.transform, 0.25f));
    }

    /// <summary>매 프레임: Say 시간이 끝나면 기다리던 문구 또는 기본 안내로 돌아간다</summary>
    void UpdateSubtitle()
    {
        if (subUntil < 0 || Time.unscaledTime < subUntil) return;
        subUntil = -1;
        if (pendingText != null)
        {
            string t = pendingText;
            pendingText = null;
            Say(t, pendingSpeaker);
        }
        else ShowSub(subBase, null);
    }

    /// <summary>자막을 모두 지운다 (화면이 바뀔 때 NewScreen · 화면을 가득 덮는 카드를 열 때)</summary>
    public void ClearSubtitle()
    {
        subBase = "";
        ShowSub("", null);
        subUntil = toastUntil = -1;
        pendingText = null;
    }

    /// <summary>안내 문구를 자막으로 보여 준다. duration &lt; 0 이면 글자 수에 맞춰 3~7.5초.</summary>
    public void Say(string text, string speaker = null, float duration = -1f)
    {
        if (Time.unscaledTime < toastUntil) { pendingText = text; pendingSpeaker = speaker; return; }
        if (duration < 0) duration = Mathf.Clamp(1.8f + text.Length * 0.1f, 3f, 7.5f);
        ShowSub(text, speaker);
        if (GameSettings.VoiceOn && Time.unscaledTime - lastTalk > 0.6f) // 캐릭터 목소리 (설정에서 끌 수 있음)
        {
            lastTalk = Time.unscaledTime;
            Sfx.Play(Sfx.Talk, 0.5f);
        }
        subUntil = Time.unscaledTime + duration;
    }

    /// <summary>평소에 보여 줄 기본 안내 문구</summary>
    public void SetBaseline(string text)
    {
        subBase = text ?? "";
        if (subUntil < 0) ShowSub(subBase, null);
    }

    /// <summary>★ 칭찬/알림 ★ 문구를 자막 상자 안에서 1.6초 강조. (color 인자는 쓰지 않음)</summary>
    public void Toast(string text, Color? color = null)
    {
        ShowSub("★ " + text + " ★", null, true);
        subUntil = toastUntil = Time.unscaledTime + 1.6f;
        pendingText = null;
    }
}
