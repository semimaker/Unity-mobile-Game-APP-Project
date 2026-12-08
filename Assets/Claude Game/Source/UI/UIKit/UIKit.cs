using System;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// UIKit — 코드로 UI(UGUI)를 만드는 기본 도구. 모든 화면이 이 함수들로 만들어진다.
//
//   배치     Rect(빈 영역) · Place(위치·크기) · Anchor(기준점+위치) · Stretch(부모에 꽉 채우기) · BottomBand(아래 띠)
//            ClearChildren(자식 모두 지우기)
//   그림     Img · CoverImage(배경 그림 꽉 채우기) · Box(입체 둥근 사각형) · Dot(입체 원)
//   글자     Txt · TxtAt(위치 지정) · Label · Font(글꼴: Art/UI/Font 가 있으면 그것)
//   버튼     → UIKit.Buttons.cs (MakeButton 공통 설정 · Pressable 입체 · Btn 글자 · RoundBtn 동그란)
//   도형     → UIKit.Shapes.cs  (Train 기차 · Cloud 구름 · Arrow 화살표 · StarShape · CrossShape)
//   효과     → UIKit.Effects.cs (Shade·Gradient·AddShine·AddDepth·AddShadow·AddOutline·MaskFlat·TitleStyle·Add<T>)
//   → 기본 스프라이트(Rounded·Circle·Ring·Glow·Clay·Ball): UIKit.Sprites.cs
//   → 움직임 코루틴(MoveTo·PopIn·Fade·Shake·Delay): UIKit.Tween.cs
//
//   좌표는 1920×1080 캔버스 기준, (0,0) = 부모 가운데.
// ─────────────────────────────────────────────────────────────────────────────
public static partial class UIKit
{
    static Font font;
    static Sprite rounded, circle, ring, glow;

    public static Font Font
    {
        get
        {
            // 글꼴 파일(.ttf/.otf)을 Claude Game/UI Image/Font/Font 로 넣으면 그 글꼴을 사용 (ArtLibrary)
            if (font == null) font = ArtLibrary.Font();
            if (font == null)
            {
                // 한글 글리프가 있는 OS 폰트를 우선 사용
                try
                {
                    font = Font.CreateDynamicFontFromOSFont(new[]
                    {
                        "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR",
                        "Noto Sans KR", "NanumGothic", "Segoe UI Symbol", "Apple Symbols", "Arial"
                    }, 40);
                }
                catch (Exception) { font = null; }
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }
    }

    // ---------------------------------------------------------------- RectTransform 헬퍼
    public static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    /// <summary>위치·크기 정하기 (anchor 생략 = 부모 가운데 기준)</summary>
    public static RectTransform Place(this RectTransform rt, Vector2 pos, Vector2 size, Vector2? anchor = null)
    {
        var a = anchor ?? new Vector2(0.5f, 0.5f);
        rt.anchorMin = rt.anchorMax = a;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    /// <summary>기준점(anchor)을 바꾸고 그 기준으로 위치를 정함. 예) Anchor(new Vector2(0.5f, 1), new Vector2(0, -150)) = 위쪽 가운데에서 150 아래</summary>
    public static RectTransform Anchor(this RectTransform rt, Vector2 anchor, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        return rt;
    }

    /// <summary>자식 오브젝트를 모두 지운다 (다시 그리기 전에 비우기)</summary>
    public static void ClearChildren(this Transform t)
    {
        foreach (Transform c in t) UnityEngine.Object.Destroy(c.gameObject);
    }

    /// <summary>부모에 꽉 채우기 (왼·위·오른·아래 여백)</summary>
    public static RectTransform Stretch(this RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
        return rt;
    }

    /// <summary>부모 아래쪽에 붙는 가로 띠 (폭 = 부모 전체, 높이 height, 아래에서 y 만큼 띄움) — 바닥·선로 등</summary>
    public static RectTransform BottomBand(this RectTransform rt, float height, float y = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(1, 0);
        rt.pivot = new Vector2(0.5f, 0);
        rt.sizeDelta = new Vector2(0, height);
        rt.anchoredPosition = new Vector2(0, y);
        return rt;
    }

    /// <summary>Image 하나 (누름 판정 없음, 9-slice 스프라이트면 자동 Sliced)</summary>
    public static Image Img(Transform parent, Color c, Sprite s = null, string name = "Img")
    {
        var rt = Rect(parent, name);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        if (s != null && s.border.sqrMagnitude > 0) im.type = Image.Type.Sliced;
        return im;
    }

    /// <summary>
    /// 교체용 배경 그림을 부모 영역에 비율 유지한 채 꽉 채운다 (남는 부분은 잘림).
    /// ArtLibrary 의 Backgrounds/* 그림에 사용.
    /// </summary>
    public static Image CoverImage(Transform parent, Sprite s, string name = "CoverImage")
    {
        var holder = Rect(parent, name).Stretch();
        holder.gameObject.AddComponent<RectMask2D>();
        var im = Img(holder, Color.white, s, "Image");
        im.preserveAspect = false;
        var fit = im.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = s.rect.width / s.rect.height;
        return im;
    }

    /// <summary>
    /// 둥근 사각형 Image (모서리 반지름 지정).
    /// 3D 점토 느낌: 위가 밝고 아래가 어두운 음영 + 아래쪽 두께(옆면)와 그림자.
    /// </summary>
    public static Image Box(Transform parent, Color c, Vector2 pos, Vector2 size, float radius = 24f, string name = "Box")
    {
        var im = Img(parent, c, Clay, name);
        im.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, radius);
        im.rectTransform.Place(pos, size);
        float m = Mathf.Min(size.x, size.y);
        Shade(im, m >= 30f ? 0.8f : 0.9f);
        if (m >= 44f && c.a > 0.9f) AddDepth(im, Mathf.Clamp(m * 0.06f, 4f, 10f), m >= 120f);
        return im;
    }

    /// <summary>입체 원 (음영 + 두께 + 반짝임)</summary>
    public static Image Dot(Transform parent, Color c, Vector2 pos, float diameter, string name = "Dot")
    {
        var im = Img(parent, c, Ball, name);
        im.rectTransform.Place(pos, new Vector2(diameter, diameter));
        Shade(im, 0.78f);
        if (diameter >= 44f && c.a > 0.9f) AddDepth(im, Mathf.Clamp(diameter * 0.06f, 3f, 9f), diameter >= 100f);
        if (diameter >= 40f && c.a > 0.9f) AddShine(im.rectTransform, diameter);
        return im;
    }

    /// <summary>글자 (영역에 맞춰 크기를 자동으로 줄임, 기본 굵게·가운데)</summary>
    public static Text Txt(Transform parent, string s, int size, Color c,
        TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold, string name = "Text")
    {
        var rt = Rect(parent, name);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = s;
        t.fontSize = size;
        t.color = c;
        t.alignment = align;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        // 글자가 영역(도형) 밖으로 넘치지 않도록: 영역에 맞춰 자동으로 글자 크기를 줄인다
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMaxSize = size;
        t.resizeTextMinSize = Mathf.Max(14, Mathf.RoundToInt(size * 0.5f));
        t.raycastTarget = false;
        t.supportRichText = true;
        t.lineSpacing = 1.05f;
        return t;
    }

    /// <summary>
    /// 도형(부모) 안에 들어가는 글자. 둥근 모서리에 글자가 걸리지 않도록 안쪽 여백을 둔다.
    /// </summary>
    public static Text Label(Transform box, string s, int size, Color c,
        TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
    {
        var t = Txt(box, s, size, c, align, style, "Label");
        var r = ((RectTransform)box).rect;
        float h = Mathf.Max(1f, Mathf.Min(r.height, r.width));
        float padX = Mathf.Min(h * 0.22f, 40f);
        float padY = Mathf.Min(h * 0.1f, 14f);
        t.rectTransform.Stretch(padX, padY, padX, padY);
        return t;
    }

    /// <summary>위치·영역을 지정한 글자</summary>
    public static Text TxtAt(Transform parent, string s, int size, Color c, Vector2 pos, Vector2 box,
        TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
    {
        var t = Txt(parent, s, size, c, align, style);
        t.rectTransform.Place(pos, box);
        return t;
    }
}
