using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// DS (Design System) — 기획 UI 디자인(크림·갈색 톤)을 옮긴 부품. 화면을 만들 때 이 부품들을 조립한다.
//
//   글자    T(일반 굵은 글자) · TitleText(흰 테두리 제목) · GameTitle(게임 위쪽 갈색 제목 = 게임 1·2 디자인과 같은 모양)
//   도형    Flat(입체 없는 둥근 사각형) · BigCircle(아주 큰 원) · Card(흰 카드)
//   버튼    Btn(입체 버튼: Kind.Orange/White/Brown/Yellow) · Pill(오른쪽 위 알약 버튼 + 아이콘)
//           Back(왼쪽 위 뒤로가기) · Chevron(⌄ 표시) · DrawIcon(Info/Bulb/Skip 아이콘)
//   장식    RibbonTitle(리본 제목) · Stars/SetStars(별 진행 표시) · Chip(지역 칩) · Dialogue(대사 상자)
//   팝업 틀  → DesignKit.Popups.cs (수첩·클립보드·힌트 포스트잇·말풍선·돋보기)
//   색      → Colors.cs
//
//   좌표·크기는 1920×1080 캔버스 기준 픽셀.
//   Btn 의 label 은 버튼 이름("Btn_" + label)이 되어 GameManager.MarkDefaultLabel 로 찾을 수 있다.
// ─────────────────────────────────────────────────────────────────────────────
public static partial class DS
{
    static Sprite bigCircle;
    /// <summary>아주 크게 늘려도 가장자리가 흐려지지 않는 원 (S01 배경 곡선)</summary>
    public static Sprite BigCircle
    {
        get
        {
            if (bigCircle != null) return bigCircle;
            const int size = 1024;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float rad = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - rad, dy = y + 0.5f - rad;
                    float a = Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px);
            t.Apply();
            return bigCircle = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }
    }

    // ------------------------------------------------------------ 기본 도형 / 글자
    /// <summary>입체 효과 없는 둥근 사각형</summary>
    public static Image Flat(Transform parent, Color c, Vector2 pos, Vector2 size, float radius, string name = "Flat")
    {
        var im = UIKit.Img(parent, c, UIKit.Rounded, name);
        radius = Mathf.Min(radius, Mathf.Min(size.x, size.y) / 2f);
        im.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, radius);
        im.rectTransform.Place(pos, size);
        return im;
    }

    /// <summary>DS 기본 글자 (굵게, 줄 간격 1.2)</summary>
    public static Text T(Transform parent, string s, int size, Color c, Vector2 pos, Vector2 box,
        TextAnchor align = TextAnchor.MiddleCenter)
    {
        var t = UIKit.TxtAt(parent, s, size, c, pos, box, align, FontStyle.Bold);
        t.lineSpacing = 1.2f;
        return t;
    }

    /// <summary>
    /// 게임 화면 위쪽 제목 (게임 3·4 처럼 디자인 HUD 그림이 없는 게임).
    /// 게임 1·2 디자인 제목 그림(title_Game*)과 같은 모양: 흰 테두리 없이 갈색(#976445) 둥근 굵은 글자, 높이 약 59px.
    /// 글꼴: Art/UI/TitleFont.ttf (= 나눔스퀘어라운드 ExtraBold, 디자인 제목 그림과 같은 글꼴). 없으면 기본 글꼴을 두껍게.
    /// </summary>
    public static Text GameTitle(Transform parent, string s, Vector2 pos, Vector2 box)
    {
        var font = ArtLibrary.TitleFont();
        if (font == null) // 제목 글꼴이 없을 때: 기본 글꼴을 같은 색 테두리로 두껍게 (비슷하게만 보임)
        {
            var f = T(parent, s, 66, TitleBrown, pos, box);
            UIKit.AddOutline(f, TitleBrown, new Vector2(1.2f, -1.2f)); // 더 두껍게 하면 '를' 같은 글자 속이 메워짐
            return f;
        }
        // 제목 글꼴(나눔스퀘어라운드 ExtraBold = 게임 1·2 디자인 제목과 같은 글꼴) + 획을 1.5px 더 두껍게 → 디자인 그림과 같은 굵기
        var t = T(parent, s, 60, TitleBrown, pos, box);
        t.font = font;
        t.fontStyle = FontStyle.Normal; // 이미 굵은 글꼴이라 가짜 굵게는 끔
        UIKit.AddOutline(t, TitleBrown, new Vector2(1.5f, -1.5f));
        return t;
    }

    /// <summary>제목 글자: 흰 테두리 + 아래 갈색 그림자 (게임 화면 제목)</summary>
    public static Text TitleText(Transform parent, string s, int size, Vector2 pos, Vector2 box)
    {
        return UIKit.TitleStyle(T(parent, s, size, Brown, pos, box), new Color(0.45f, 0.28f, 0.18f, 0.25f), 6f);
    }

    // ------------------------------------------------------------ 버튼
    public enum Kind { Orange, White, Brown, Yellow }

    /// <summary>
    /// 알약 버튼: 면 + 아래쪽 두께(옆면) + 옅은 그림자. 누르면 실제로 눌리듯 내려간다.
    /// 이름은 "Btn_" + 글자 → GameManager.MarkDefaultLabel 로 Enter 기본 버튼 지정 가능.
    /// </summary>
    public static Button Btn(Transform parent, string label, Vector2 pos, Vector2 size, Kind kind, Action onClick,
        int fontSize = 44, Vector2? anchor = null, float radius = -1f)
    {
        Color face, side, fg;
        switch (kind)
        {
            case Kind.White: face = Color.white; side = WhiteSide; fg = Taupe; break;
            case Kind.Brown: face = BrownBtn; side = BrownBtnSide; fg = Color.white; break;
            case Kind.Yellow: face = YellowFace; side = YellowSide; fg = Pal.Hex("7A4A2A"); break;
            default: face = OrangeFace; side = OrangeSide; fg = Pal.Hex("8E5A3A"); break;
        }
        if (radius < 0) radius = size.y * 0.34f;
        var im = UIKit.Img(parent, face, UIKit.Rounded, "Btn_" + label);
        im.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, Mathf.Min(radius, Mathf.Min(size.x, size.y) / 2f));
        im.raycastTarget = true;
        im.rectTransform.Place(pos, size, anchor);
        // 위쪽이 살짝 밝은 면
        UIKit.Gradient(im, new Color(1.05f, 1.05f, 1.05f, 1f), new Color(0.98f, 0.98f, 0.98f, 1f));
        // 옆면(두께) + 옅은 갈색 그림자 + 누르면 내려감 (UIKit.Buttons)
        float depth = Mathf.Clamp(size.y * 0.085f, 5f, 12f);
        var b = UIKit.Pressable(im, side, depth, new Color(0.35f, 0.22f, 0.12f, 0.14f), 5f, onClick);
        if (!string.IsNullOrEmpty(label))
        {
            var t = UIKit.Txt(im.transform, label, fontSize, fg);
            float pad = Mathf.Min(size.y * 0.3f, 40f);
            t.rectTransform.Stretch(pad, 8, pad, 8);
        }
        return b;
    }

    public enum Icon { None, Info, Bulb, Skip }

    /// <summary>
    /// 오른쪽 위 흰 알약 버튼 (안내사항 / 게임 방법 / 힌트 / 건너뛰기): 아이콘 + 글자
    /// </summary>
    public static Button Pill(Transform parent, string label, Icon icon, bool iconRight, Vector2 pos, Vector2 size,
        Vector2 anchor, Action onClick)
    {
        var b = Btn(parent, "", pos, size, Kind.White, onClick, 40, anchor, size.y * 0.36f);
        b.name = "Btn_" + label;
        int fs = Mathf.RoundToInt(size.y * 0.4f);
        float iconD = size.y * 0.42f;
        float tw = label.Length * fs * 0.98f;
        float gap = icon == Icon.None ? 0 : 12f;
        float total = (icon == Icon.None ? 0 : iconD) + gap + tw;
        float start = -total / 2f;
        float iconX = iconRight ? start + tw + gap + iconD / 2f : start + iconD / 2f;
        float textX = iconRight ? start + tw / 2f : start + iconD + gap + tw / 2f;
        T(b.transform, label, fs, Taupe, new Vector2(textX, 2), new Vector2(tw + 20, size.y - 16));
        DrawIcon(b.transform, icon, new Vector2(iconX, 2), iconD, Taupe);
        return b;
    }

    /// <summary>Pill 버튼용 아이콘 (Info i · Bulb 전구 · Skip ▶|)</summary>
    public static void DrawIcon(Transform parent, Icon icon, Vector2 pos, float d, Color c)
    {
        switch (icon)
        {
            case Icon.Info:
                UIKit.Img(parent, c, UIKit.Circle, "InfoIcon").rectTransform.Place(pos, new Vector2(d, d));
                UIKit.Img(parent, Color.white, UIKit.Rounded, "Bar").rectTransform.Place(pos + new Vector2(0, d * 0.08f), new Vector2(d * 0.14f, d * 0.4f));
                UIKit.Img(parent, Color.white, UIKit.Circle, "Dot").rectTransform.Place(pos + new Vector2(0, -d * 0.25f), new Vector2(d * 0.15f, d * 0.15f));
                break;
            case Icon.Bulb:
                UIKit.Img(parent, c, UIKit.Circle, "Bulb").rectTransform.Place(pos + new Vector2(0, d * 0.12f), new Vector2(d * 0.78f, d * 0.78f));
                Flat(parent, c, pos + new Vector2(0, -d * 0.22f), new Vector2(d * 0.4f, d * 0.24f), 3, "Neck");
                Flat(parent, c, pos + new Vector2(0, -d * 0.42f), new Vector2(d * 0.3f, d * 0.12f), 3, "Base");
                break;
            case Icon.Skip:
                var tri = UIKit.Txt(parent, "▶", Mathf.RoundToInt(d * 0.7f), c);
                tri.rectTransform.Place(pos + new Vector2(-d * 0.12f, 0), new Vector2(d, d));
                Flat(parent, c, pos + new Vector2(d * 0.3f, 0), new Vector2(d * 0.12f, d * 0.55f), 2, "Bar");
                break;
        }
    }

    /// <summary>왼쪽 위 뒤로가기 (흰 둥근 네모 + 화살표)</summary>
    public static Button Back(Transform parent, Action onClick)
    {
        var b = Btn(parent, "", new Vector2(168, -145), new Vector2(96, 96), Kind.White, onClick, 40, new Vector2(0, 1), 28);
        b.name = "Btn_Back";
        UIKit.Arrow(b.transform, Taupe, new Vector2(0, 2), 46, 90);
        return b;
    }

    /// <summary>아래 꺾쇠 ⌄ (막대 두 개)</summary>
    public static void Chevron(Transform parent, Vector2 pos, float s, Color c)
    {
        var a = Flat(parent, c, pos + new Vector2(-s * 0.2f, 0), new Vector2(s * 0.55f, s * 0.16f), 4, "ChevA");
        a.rectTransform.localRotation = Quaternion.Euler(0, 0, -40);
        var b = Flat(parent, c, pos + new Vector2(s * 0.2f, 0), new Vector2(s * 0.55f, s * 0.16f), 4, "ChevB");
        b.rectTransform.localRotation = Quaternion.Euler(0, 0, 40);
    }

    /// <summary>흰 카드 (S01 선택 상자)</summary>
    public static Image Card(Transform parent, Vector2 pos, Vector2 size)
    {
        var im = Flat(parent, Color.white, pos, size, 44, "Card");
        UIKit.AddShadow(im, new Color(0.55f, 0.35f, 0.2f, 0.06f), new Vector2(0, -6));
        return im;
    }

    // ------------------------------------------------------------ 리본 / 별 / 칩 / 대사
    /// <summary>주황 리본 제목 ("탐정으로 변신!")</summary>
    public static RectTransform RibbonTitle(Transform parent, string text, Vector2 pos, Vector2 size)
    {
        var root = UIKit.Rect(parent, "Ribbon").Place(pos, size);
        Flat(root, RibbonDark, new Vector2(0, -6), size, 16, "Side");
        var face = Flat(root, Ribbon, Vector2.zero, size, 16, "Face");
        Flat(face.transform, RibbonDark, new Vector2(0, size.y / 2 - 22), new Vector2(size.x - 24, 6), 3, "Line");
        Flat(face.transform, RibbonDark, new Vector2(0, -size.y / 2 + 22), new Vector2(size.x - 24, 6), 3, "Line");
        var t = T(root, text, Mathf.RoundToInt(size.y * 0.42f), Color.white, new Vector2(0, 2), size - new Vector2(80, 30));
        UIKit.AddShadow(t, new Color(0.75f, 0.42f, 0.18f, 0.6f), new Vector2(0, -4));
        return root;
    }

    /// <summary>별 진행 표시 (★ 회색 → 주황)</summary>
    public static Text[] Stars(Transform parent, int n, Vector2 pos, float size, Vector2 anchor)
    {
        var root = UIKit.Rect(parent, "Stars").Place(pos, new Vector2(n * size * 1.05f, size), anchor);
        var arr = new Text[n];
        for (int i = 0; i < n; i++)
        {
            var t = UIKit.Txt(root, "★", Mathf.RoundToInt(size), StarOff);
            t.resizeTextForBestFit = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.rectTransform.Place(new Vector2((i - (n - 1) / 2f) * size * 1.05f, 0), new Vector2(size, size));
            arr[i] = t;
        }
        return arr;
    }

    /// <summary>별 filled 개를 주황으로 (새로 켜지는 별은 톡 튀어나옴)</summary>
    public static void SetStars(Text[] stars, int filled)
    {
        if (stars == null) return;
        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] == null) continue;
            bool on = i < filled;
            if (on && stars[i].color != StarOn && GameManager.I != null)
                GameManager.I.StartCoroutine(UIKit.PopIn(stars[i].transform, 0.3f));
            stars[i].color = on ? StarOn : StarOff;
        }
    }

    /// <summary>지역 선택 칩 (선택: 초록 + 체크 / 미선택: 연초록)</summary>
    public static Image Chip(Transform parent, string label, Vector2 pos, Vector2 size, bool on, Action onClick)
    {
        var im = Flat(parent, on ? ChipOn : ChipOff, pos, size, 40, "Chip_" + label);
        im.raycastTarget = true;
        if (on)
        {
            UIKit.AddOutline(im, ChipOnLine, new Vector2(4, -4));
            T(im.transform, label, 38, Color.white, new Vector2(-24, 0), new Vector2(150, 60));
            UIKit.Img(im.transform, Color.white, UIKit.Circle, "Check").rectTransform.Place(new Vector2(70, 0), new Vector2(38, 38));
            T(im.transform, "✓", 26, ChipOn, new Vector2(70, 0), new Vector2(38, 38));
        }
        else T(im.transform, label, 38, ChipOffText, Vector2.zero, new Vector2(200, 60));
        UIKit.MakeButton(im, onClick).transition = Selectable.Transition.None; // 색 변화 없이 다시 그려서 표시
        return im;
    }

    /// <summary>화면 아래 대사 상자 + 말하는 사람 이름표 + ▼</summary>
    public static Image Dialogue(Transform parent, string speaker, string text, Vector2 pos, Vector2 size, Vector2? anchor = null)
    {
        var root = UIKit.Rect(parent, "Dialogue").Place(pos, size, anchor);
        if (!string.IsNullOrEmpty(speaker))
        {
            float w = speaker.Length * 30 + 70;
            var tab = Flat(root, DialogTab, new Vector2(-size.x / 2 + 40 + w / 2, size.y / 2 + 14), new Vector2(w, 64), 18, "SpeakerTab");
            T(tab.transform, speaker, 28, Pal.Hex("8C5A3C"), new Vector2(0, 10), new Vector2(w - 20, 40));
        }
        var box = Flat(root, Cream, Vector2.zero, size, 44, "Box");
        T(box.transform, text, 40, Brown, Vector2.zero, size - new Vector2(260, 30));
        var arrow = T(box.transform, "▼", 30, Pal.Hex("A0663F"), new Vector2(size.x / 2 - 80, -2), new Vector2(50, 50));
        arrow.gameObject.AddComponent<UIBob>().amp = 4;
        return box;
    }
}
