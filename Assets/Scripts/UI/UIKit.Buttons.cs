using System;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// UIKit (버튼) — 코드로 그리는 입체 버튼과, 모든 버튼이 공유하는 기본 설정.
//   MakeButton  버튼 기본 설정 (클릭음 + onClick, 키보드 이동 끔)  ← DS.Btn · DesignLayers.OnClick 도 사용
//   Pressable   입체 버튼 (옆면 두께 + 바닥 그림자 + 누르면 내려감)
//   Btn         알약 버튼 (글자)  · RoundBtn  동그란 아이콘 버튼 (← → + − 는 도형으로 그림)
// ─────────────────────────────────────────────────────────────────────────────
public static partial class UIKit
{
    /// <summary>버튼 바닥 그림자 색 (모든 입체 버튼 공통)</summary>
    static readonly Color ButtonDrop = new Color(0.1f, 0.15f, 0.3f, 0.2f);

    /// <summary>
    /// 버튼 기본 설정: 누르면 클릭음 + onClick, 키보드/패드 이동(Navigation)은 끔.
    /// 코드 버튼(UIKit.Btn · RoundBtn · DS.Btn · DS.Chip)과 디자인 레이어 버튼(DesignLayers.OnClick)이 모두 이것을 쓴다.
    /// </summary>
    public static Button MakeButton(Graphic target, Action onClick, float clickVolume = 0.4f)
    {
        target.raycastTarget = true;
        var b = target.gameObject.AddComponent<Button>();
        b.targetGraphic = target;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(() =>
        {
            Sfx.Play(Sfx.Click, clickVolume);
            onClick?.Invoke();
        });
        return b;
    }

    /// <summary>
    /// 입체 버튼으로 만든다: 어두운 옆면(두께 depth) + 바닥 그림자(dropColor, 옆면보다 dropExtra 더 아래)
    /// + 누르면 실제로 내려가는 효과(Press3D). 누른 색·꺼진 색도 여기서 맞춘다.
    /// </summary>
    public static Button Pressable(Image im, Color sideColor, float depth, Color dropColor, float dropExtra, Action onClick)
    {
        var side = im.gameObject.AddComponent<Shadow>();
        side.effectColor = sideColor;
        side.effectDistance = new Vector2(0, -depth);
        var drop = im.gameObject.AddComponent<Shadow>();
        drop.effectColor = dropColor;
        drop.effectDistance = new Vector2(0, -depth - dropExtra);
        var b = MakeButton(im, onClick);
        var cb = b.colors;
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.92f, 0.92f, 0.92f);
        cb.disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.6f);
        b.colors = cb;
        im.gameObject.AddComponent<Press3D>().Setup(b, side, drop, depth);
        return b;
    }

    /// <summary>
    /// 입체(점토) 알약 버튼: 둥근 면 + 아래쪽 두께 + 바닥 그림자 + 윗부분 광택.
    /// 누르면 실제로 눌리듯 아래로 내려간다.
    /// </summary>
    public static Button Btn(Transform parent, string label, Vector2 pos, Vector2 size, Color bg, Color fg,
        Action onClick, int fontSize = 40, Vector2? anchor = null, bool outline = false)
    {
        var im = Img(parent, bg, Clay, "Btn_" + label);
        im.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, size.y / 2f);
        im.raycastTarget = true;
        im.rectTransform.Place(pos, size, anchor);
        Shade(im, 0.78f);
        float depth = Mathf.Clamp(size.y * 0.09f, 5f, 12f);
        // 옆면(흰 버튼은 회색) + 바닥 그림자 + 누르면 내려가는 버튼
        var b = Pressable(im, outline ? Pal.Hex("C9CED8") : Darken(bg, 0.7f), depth, ButtonDrop, 9f, onClick);
        AddGloss(im.rectTransform, size, true);
        if (!string.IsNullOrEmpty(label))
        {
            // 알약 모양 버튼: 양 끝 둥근 부분을 피해 글자를 배치
            var t = Txt(im.transform, label, fontSize, fg);
            float padX = Mathf.Min(size.y * 0.32f, 48f);
            t.rectTransform.Stretch(padX, 10, padX, 10);
            var ts = t.gameObject.AddComponent<Shadow>();
            ts.effectColor = fg.grayscale > 0.6f ? new Color(0, 0, 0, 0.25f) : new Color(1, 1, 1, 0.6f);
            ts.effectDistance = new Vector2(0, -3);
        }
        return b;
    }

    /// <summary>윗부분 광택 (빛을 받은 듯한 하이라이트)</summary>
    static void AddGloss(RectTransform parent, Vector2 size, bool pill)
    {
        var g = Img(parent, new Color(1, 1, 1, 0.32f), Rounded, "Gloss");
        float h = size.y * 0.3f;
        g.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, h / 2f);
        float inset = pill ? size.y * 0.35f : size.y * 0.18f;
        g.rectTransform.anchorMin = new Vector2(0, 1);
        g.rectTransform.anchorMax = new Vector2(1, 1);
        g.rectTransform.pivot = new Vector2(0.5f, 1);
        g.rectTransform.offsetMin = new Vector2(inset, -size.y * 0.1f - h);
        g.rectTransform.offsetMax = new Vector2(-inset, -size.y * 0.1f);
    }

    /// <summary>입체 원형 아이콘 버튼 (뒤로가기, 화살표 등)</summary>
    public static Button RoundBtn(Transform parent, string glyph, Vector2 pos, float d, Color bg, Color fg,
        Action onClick, Vector2? anchor = null, int fontSize = 48)
    {
        var im = Img(parent, bg, Ball, "RoundBtn");
        im.raycastTarget = true;
        im.rectTransform.Place(pos, new Vector2(d, d), anchor);
        Shade(im, 0.76f);
        float depth = Mathf.Clamp(d * 0.07f, 5f, 11f);
        var b = Pressable(im, Darken(bg, 0.68f), depth, ButtonDrop, 8f, onClick);
        AddShine(im.rectTransform, d);
        // 화살표 기호는 글꼴에 따라 원 가운데에서 벗어나므로 도형으로 정중앙에 그린다
        float arrowAngle = glyph == "←" || glyph == "◀" ? 90f : glyph == "→" || glyph == "▶" ? -90f
            : glyph == "↑" || glyph == "▲" ? 0f : glyph == "↓" || glyph == "▼" ? 180f : float.NaN;
        if (!float.IsNaN(arrowAngle))
        {
            Arrow(im.transform, fg, Vector2.zero, d * 0.5f, arrowAngle);
            return b;
        }
        if (glyph == "+" || glyph == "−" || glyph == "-")
        {
            // 더하기/빼기도 도형으로 정중앙에
            Bar(im.rectTransform, fg, Vector2.zero, d * 0.1f, d * 0.45f, 90f);             // 가로 막대
            if (glyph == "+") Bar(im.rectTransform, fg, Vector2.zero, d * 0.1f, d * 0.45f, 0f); // 세로 막대
            return b;
        }
        var t = Txt(im.transform, glyph, fontSize, fg);
        t.rectTransform.Stretch(d * 0.15f, d * 0.15f, d * 0.15f, d * 0.15f);
        var ts = t.gameObject.AddComponent<Shadow>();
        ts.effectColor = new Color(0, 0, 0, 0.25f);
        ts.effectDistance = new Vector2(0, -3);
        return b;
    }
}
