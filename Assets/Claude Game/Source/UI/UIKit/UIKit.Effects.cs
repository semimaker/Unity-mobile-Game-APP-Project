using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// UIKit (효과) — 그림·글자에 붙이는 입체감·그림자·테두리.
//   Shade / Gradient   위→아래 색 변화 (Shade = 아래로 어둡게)
//   AddShine           둥근 도형 왼쪽 위 반짝임 · AddDepth 두께(옆면) + 바닥 그림자 · Darken 색 어둡게
//   AddShadow / AddOutline  그림자·테두리를 한 줄로
//   MaskFlat           마스크로 쓰는 도형의 두께를 뒤로 빼기 · TitleStyle 제목 글자(흰 테두리 + 그림자)
//   Add<T>             컴포넌트 추가 (두께 효과가 항상 마지막에 오도록 순서를 맞춤)
// ─────────────────────────────────────────────────────────────────────────────
public static partial class UIKit
{
    /// <summary>
    /// 입체 음영: 위는 원래 색, 아래로 갈수록 어둡게 (정점 색으로 계산 → 텍스처 방향과 무관하게 항상 위가 밝음)
    /// </summary>
    public static VGradientFx Shade(Graphic g, float bottom = 0.8f, float top = 1f)
        => Gradient(g, new Color(top, top, top, 1f), new Color(bottom, bottom, bottom, 1f));

    /// <summary>
    /// 세로 그라데이션: 위 색 → 아래 색. 그림 색에 곱해진다 (흰 그림이면 그 색 그대로, 1보다 큰 값 = 더 밝게).
    /// 예) UIKit.Gradient(벽, Pal.Hex("F8F1E6"), Pal.Hex("EDE1D0"))
    /// </summary>
    public static VGradientFx Gradient(Component g, Color top, Color bottom)
    {
        var fx = g.Add<VGradientFx>();
        fx.top = top;
        fx.bottom = bottom;
        return fx;
    }

    /// <summary>둥근 도형 왼쪽 위의 빛 반사 (도형으로 그려서 방향이 뒤집히지 않음)</summary>
    public static void AddShine(RectTransform parent, float d)
    {
        var s = Img(parent, new Color(1f, 1f, 1f, 0.5f), Circle, "Shine");
        s.rectTransform.Place(new Vector2(-d * 0.18f, d * 0.24f), new Vector2(d * 0.36f, d * 0.2f));
        s.rectTransform.localRotation = Quaternion.Euler(0, 0, 28f);
    }

    /// <summary>입체 두께(같은 색의 어두운 옆면) + 바닥 그림자</summary>
    public static void AddDepth(Graphic g, float depth, bool dropShadow)
    {
        var side = g.gameObject.AddComponent<DepthShadow>();
        side.effectColor = Darken(g.color, 0.72f);
        side.effectDistance = new Vector2(0, -depth);
        if (dropShadow)
        {
            var drop = g.gameObject.AddComponent<DepthShadow>();
            drop.effectColor = new Color(0.1f, 0.15f, 0.3f, 0.16f);
            drop.effectDistance = new Vector2(0, -depth - 8f);
        }
    }

    public static Color Darken(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

    /// <summary>그림자 한 줄로 붙이기: AddShadow(그림, 색, new Vector2(0, -6)) = 6px 아래 그림자</summary>
    public static Shadow AddShadow(Component g, Color color, Vector2 offset)
    {
        var s = g.Add<Shadow>();
        s.effectColor = color;
        s.effectDistance = offset;
        return s;
    }

    /// <summary>테두리 한 줄로 붙이기: AddOutline(그림, 색, new Vector2(4, -4)) = 4px 테두리</summary>
    public static Outline AddOutline(Component g, Color color, Vector2 offset)
    {
        var o = g.Add<Outline>();
        o.effectColor = color;
        o.effectDistance = offset;
        return o;
    }

    /// <summary>
    /// 마스크로 쓰는 도형은 두께/그림자를 빼야 내용이 도형 밖으로 새지 않는다.
    /// 대신 마스크 뒤에 따로 두께 판을 깔아 입체감을 유지한다.
    /// </summary>
    public static Mask MaskFlat(Image im, bool keepDepthBehind = true)
    {
        float depth = 0;
        foreach (var s in im.GetComponents<Shadow>())
            if (s is DepthShadow || s.GetType() == typeof(Shadow))
            {
                depth = Mathf.Max(depth, -s.effectDistance.y);
                s.enabled = false;
            }
        if (keepDepthBehind && depth > 0)
        {
            var back = Img(im.transform.parent, im.color, im.sprite, im.name + "_Depth");
            back.pixelsPerUnitMultiplier = im.pixelsPerUnitMultiplier;
            var rt = back.rectTransform;
            rt.anchorMin = im.rectTransform.anchorMin;
            rt.anchorMax = im.rectTransform.anchorMax;
            rt.pivot = im.rectTransform.pivot;
            rt.sizeDelta = im.rectTransform.sizeDelta;
            rt.anchoredPosition = im.rectTransform.anchoredPosition;
            rt.localRotation = im.rectTransform.localRotation;
            rt.SetSiblingIndex(im.transform.GetSiblingIndex());
            AddDepth(back, Mathf.Min(depth, 10f), true);
            back.color = Darken(im.color, 0.72f);
            // 두께 판은 아래로만 보이도록 살짝 내림
            rt.anchoredPosition += new Vector2(0, -Mathf.Min(depth, 10f));
        }
        var m = im.gameObject.AddComponent<Mask>();
        m.showMaskGraphic = true;
        return m;
    }

    /// <summary>제목용 글자 스타일: 흰 테두리 + 아래 그림자 (shadow 생략 = 남색 그림자). DS.TitleText 도 이것을 쓴다.</summary>
    public static Text TitleStyle(Text t, Color? shadow = null, float drop = 7f)
    {
        var ol = t.gameObject.AddComponent<Outline>();
        ol.effectColor = Color.white;
        ol.effectDistance = new Vector2(4, -4);
        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = shadow ?? new Color(0.1f, 0.15f, 0.3f, 0.35f);
        sh.effectDistance = new Vector2(0, -drop);
        return t;
    }
    /// <summary>
    /// 컴포넌트 추가. 테두리·그림자 같은 효과를 추가할 때는 입체 두께(DepthShadow)가 항상 맨 마지막에
    /// 적용되도록 순서를 다시 맞춘다. (그렇지 않으면 테두리가 두께·그림자까지 둘러싸 프레임이 어긋나 보임)
    /// </summary>
    public static T Add<T>(this Component c) where T : Component
    {
        var go = c.gameObject;
        if (!typeof(BaseMeshEffect).IsAssignableFrom(typeof(T)) || typeof(T) == typeof(DepthShadow))
            return go.AddComponent<T>();
        var depths = go.GetComponents<DepthShadow>();
        if (depths.Length == 0) return go.AddComponent<T>();
        var saved = new System.Collections.Generic.List<(Color color, Vector2 dist)>();
        foreach (var d in depths)
        {
            saved.Add((d.effectColor, d.effectDistance));
            UnityEngine.Object.DestroyImmediate(d);
        }
        var added = go.AddComponent<T>();
        foreach (var s in saved)
        {
            var d = go.AddComponent<DepthShadow>();
            d.effectColor = s.color;
            d.effectDistance = s.dist;
        }
        return added;
    }
}
