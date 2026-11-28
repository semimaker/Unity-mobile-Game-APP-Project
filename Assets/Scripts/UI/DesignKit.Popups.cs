using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// DS 팝업 틀 — 팝업의 "종이" 모양만 그린다 (열고 닫기는 GameManager.Overlay 가 담당).
//   Notebook   스프링 수첩 (초록 표지 + 크림 종이 + 위쪽 고리)
//   Clipboard  클립보드 (결과창)
//   HintNote   힌트 포스트잇
//   BlobTitle  클립보드 제목 말풍선 · CloudBubble 구름 말풍선 · Magnifier 돋보기 그림
//   모두 "내용을 올릴 종이" RectTransform 을 돌려준다 (가운데 기준 좌표로 배치).
// ─────────────────────────────────────────────────────────────────────────────
public static partial class DS
{
    // ------------------------------------------------------------ 팝업 틀
    /// <summary>
    /// 스프링 수첩: 초록 표지 + 크림 종이 + 점선 테두리 + 위쪽 스프링 고리.
    /// 반환값: 종이 RectTransform (가운데 기준으로 내용 배치)
    /// </summary>
    public static RectTransform Notebook(Transform parent, Vector2 size, int rings)
    {
        var root = UIKit.Rect(parent, "Notebook").Place(new Vector2(0, 20), size);
        Flat(root, GreenDark, new Vector2(0, -18), size, 90, "CoverSide");
        var cover = Flat(root, Green, Vector2.zero, size, 90, "Cover");
        UIKit.Gradient(cover, new Color(1.02f, 1.02f, 1.02f, 1), new Color(0.94f, 0.96f, 0.94f, 1));

        Vector2 ps = size - new Vector2(64, 78);
        var back = Flat(root, PaperBack, new Vector2(6, -4), ps + new Vector2(4, 0), 66, "PaperBack");
        back.rectTransform.localRotation = Quaternion.Euler(0, 0, 0.8f);
        var paper = Flat(root, Paper, new Vector2(-2, 6), ps, 66, "Paper");
        Dashes(paper.rectTransform, ps - new Vector2(88, 88), 46f);

        // 스프링 고리
        const float spacing = 273f;
        float holeY = size.y / 2 - 75;
        for (int i = 0; i < rings; i++)
        {
            float x = (i - (rings - 1) / 2f) * spacing;
            UIKit.Img(root, Pal.Hex("E3E1E0"), UIKit.Circle, "Hole").rectTransform.Place(new Vector2(x, holeY), new Vector2(58, 58));
            UIKit.Img(root, Pal.Hex("CBC7C5"), UIKit.Circle, "HoleIn").rectTransform.Place(new Vector2(x, holeY + 2), new Vector2(38, 38));
            var ring = Flat(root, RingOrange, new Vector2(x + 4, holeY + 62), new Vector2(64, 136), 32, "Ring");
            UIKit.Gradient(ring, new Color(1.06f, 1.06f, 1.06f, 1), new Color(0.97f, 0.95f, 0.92f, 1));
            Flat(ring.transform, Pal.Hex("FFE0AA"), new Vector2(8, 8), new Vector2(16, 84), 8, "Shine");
        }
        return paper.rectTransform;
    }

    /// <summary>둥근 사각형 둘레를 따라 점선</summary>
    static void Dashes(RectTransform parent, Vector2 size, float r)
    {
        float w = size.x, h = size.y;
        r = Mathf.Min(r, Mathf.Min(w, h) / 2f);
        float sx = w - 2 * r, sy = h - 2 * r, arc = Mathf.PI * r / 2f;
        float total = 2 * sx + 2 * sy + 4 * arc;
        const float dash = 42f, gap = 32f;
        int n = Mathf.Max(4, Mathf.RoundToInt(total / (dash + gap)));
        float step = total / n;
        var root = UIKit.Rect(parent, "Dashes").Place(Vector2.zero, size);
        for (int i = 0; i < n; i++)
        {
            float s = i * step + step / 2f;
            PerimeterPoint(w, h, r, sx, sy, arc, s, out var p, out float ang);
            var d = UIKit.Img(root, Dash, UIKit.Rounded, "Dash");
            d.pixelsPerUnitMultiplier = 24f / 4f;
            d.rectTransform.Place(p, new Vector2(Mathf.Min(dash, step * 0.6f), 8));
            d.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
        }
    }

    /// <summary>둥근 사각형 둘레를 따라 s 만큼 간 위치와 방향 (점선 배치용)</summary>
    static void PerimeterPoint(float w, float h, float r, float sx, float sy, float arc, float s, out Vector2 p, out float ang)
    {
        float hw = w / 2f, hh = h / 2f;
        // 위 (왼→오), 오른쪽 위 모서리, 오른쪽 (위→아래), 오른쪽 아래, 아래 (오→왼), 왼쪽 아래, 왼쪽 (아래→위), 왼쪽 위
        if (s < sx) { p = new Vector2(-hw + r + s, hh); ang = 0; return; }
        s -= sx;
        if (s < arc) { Arc(new Vector2(hw - r, hh - r), r, 90f - s / arc * 90f, out p, out ang); return; }
        s -= arc;
        if (s < sy) { p = new Vector2(hw, hh - r - s); ang = 90; return; }
        s -= sy;
        if (s < arc) { Arc(new Vector2(hw - r, -hh + r), r, -s / arc * 90f, out p, out ang); return; }
        s -= arc;
        if (s < sx) { p = new Vector2(hw - r - s, -hh); ang = 0; return; }
        s -= sx;
        if (s < arc) { Arc(new Vector2(-hw + r, -hh + r), r, -90f - s / arc * 90f, out p, out ang); return; }
        s -= arc;
        if (s < sy) { p = new Vector2(-hw, -hh + r + s); ang = 90; return; }
        s -= sy;
        Arc(new Vector2(-hw + r, hh - r), r, 180f - Mathf.Min(s, arc) / arc * 90f, out p, out ang);
    }

    /// <summary>모서리 원호 위의 위치와 방향</summary>
    static void Arc(Vector2 c, float r, float deg, out Vector2 p, out float ang)
    {
        float a = deg * Mathf.Deg2Rad;
        p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        ang = deg + 90f;
    }

    /// <summary>
    /// 클립보드 결과창: 갈색 판 + 종이 + 위쪽 집게 + 모서리 나사.
    /// 반환값: 종이 RectTransform
    /// </summary>
    public static RectTransform Clipboard(Transform parent, Vector2 size)
    {
        var root = UIKit.Rect(parent, "Clipboard").Place(new Vector2(0, 10), size);
        Flat(root, ClipSide, new Vector2(0, -20), size, 110, "BoardSide");
        Flat(root, Pal.Hex("C99A82"), new Vector2(0, -8), size, 110, "BoardRim");
        Flat(root, Clip, Vector2.zero, size, 110, "Board");
        var paper = Flat(root, Paper, new Vector2(0, -6), size - new Vector2(74, 84), 84, "Paper");
        foreach (var sp in new[] { new Vector2(-size.x / 2 + 140, size.y / 2 - 150), new Vector2(size.x / 2 - 140, size.y / 2 - 150),
                     new Vector2(-size.x / 2 + 120, -size.y / 2 + 135), new Vector2(size.x / 2 - 120, -size.y / 2 + 135) })
            UIKit.Img(root, Pal.Hex("EDE3D8"), UIKit.Circle, "Screw").rectTransform.Place(sp, new Vector2(48, 44));

        // 집게
        UIKit.Img(root, ClipMetal, UIKit.Circle, "ClipTab").rectTransform.Place(new Vector2(0, size.y / 2 + 6), new Vector2(124, 124));
        Flat(root, Pal.Hex("D3C9C3"), new Vector2(0, size.y / 2 - 52), new Vector2(444, 112), 32, "ClipSide");
        Flat(root, ClipMetal, new Vector2(0, size.y / 2 - 42), new Vector2(444, 108), 32, "ClipPlate");
        UIKit.Img(root, Pal.Hex("B3A8A4"), UIKit.Circle, "ClipHole").rectTransform.Place(new Vector2(0, size.y / 2 + 22), new Vector2(54, 44));
        return paper.rectTransform;
    }

    /// <summary>분홍 구름 띠 위의 제목 ("사건 해결!")</summary>
    public static void BlobTitle(Transform parent, string text, Vector2 pos)
    {
        float w = text.Length * 58 + 90;
        Flat(parent, Pink, pos + new Vector2(-w / 2 + 10, -14), new Vector2(70, 44), 22, "Puff");
        Flat(parent, Pink, pos + new Vector2(w / 2 - 10, 10), new Vector2(70, 44), 22, "Puff");
        Flat(parent, Pink, pos, new Vector2(w, 96), 40, "Blob");
        T(parent, text, 62, Brown, pos + new Vector2(0, 2), new Vector2(w, 90));
    }

    /// <summary>포스트잇 힌트: 노란 종이 + 주황 "힌트" 테이프</summary>
    public static RectTransform HintNote(Transform parent, Vector2 size)
    {
        var root = UIKit.Rect(parent, "HintNote").Place(new Vector2(0, 10), size);
        var shadow = Flat(root, new Color(0.4f, 0.25f, 0.1f, 0.12f), new Vector2(10, -14), size, 80, "Shadow");
        shadow.rectTransform.localRotation = Quaternion.Euler(0, 0, -2.2f);
        var note = Flat(root, NoteLine, Vector2.zero, size, 80, "NoteRim");
        note.rectTransform.localRotation = Quaternion.Euler(0, 0, -2.2f);
        var inner = Flat(note.transform, Note, Vector2.zero, size - new Vector2(16, 16), 74, "Note");
        UIKit.Gradient(inner, new Color(1.01f, 1.01f, 1.01f, 1), new Color(1.02f, 1.03f, 1.03f, 1));
        // 접힌 모서리
        var curl = Flat(note.transform, Pal.Hex("FCD7A0"), new Vector2(size.x / 2 - 90, -size.y / 2 + 90), new Vector2(150, 150), 60, "Curl");
        curl.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        var tab = Flat(root, Ribbon, new Vector2(-14, size.y / 2 - 10), new Vector2(390, 150), 14, "Tab");
        tab.rectTransform.localRotation = Quaternion.Euler(0, 0, 3.5f);
        T(tab.transform, "힌트", 62, Color.white, new Vector2(0, 2), new Vector2(300, 100));
        return root;
    }

    // ------------------------------------------------------------ 사건 안내 카드
    /// <summary>탐정의 구름 말풍선 + 분홍 강조 문구</summary>
    public static RectTransform CloudBubble(Transform parent, Vector2 pos, string text, string highlight)
    {
        var root = UIKit.Rect(parent, "CloudBubble").Place(pos, new Vector2(600, 480));
        var puffs = new List<Vector3>
        {
            new(-170, 100, 250), new(0, 150, 290), new(170, 100, 250), new(-215, -30, 250),
            new(215, -30, 250), new(-120, -140, 250), new(120, -140, 250), new(0, 0, 430),
        };
        Color line = Pal.Hex("CDA88E");
        foreach (var p in puffs)
            UIKit.Img(root, line, UIKit.Circle, "PuffLine").rectTransform.Place(new Vector2(p.x, p.y), new Vector2(p.z + 12, p.z + 12));
        UIKit.Img(root, line, UIKit.Circle, "TailLine").rectTransform.Place(new Vector2(-170, -270), new Vector2(70, 70));
        UIKit.Img(root, line, UIKit.Circle, "TailLine").rectTransform.Place(new Vector2(-215, -320), new Vector2(46, 46));
        foreach (var p in puffs)
            UIKit.Img(root, Color.white, UIKit.Circle, "Puff").rectTransform.Place(new Vector2(p.x, p.y), new Vector2(p.z, p.z));
        UIKit.Img(root, Color.white, UIKit.Circle, "Tail").rectTransform.Place(new Vector2(-170, -270), new Vector2(58, 58));
        UIKit.Img(root, Color.white, UIKit.Circle, "Tail").rectTransform.Place(new Vector2(-215, -320), new Vector2(34, 34));
        T(root, text, 40, Brown, new Vector2(0, 50), new Vector2(470, 210));
        if (!string.IsNullOrEmpty(highlight))
        {
            float w = highlight.Length * 46 + 60;
            Flat(root, Pal.Hex("FCD9D6"), new Vector2(0, -110), new Vector2(w, 76), 30, "Highlight");
            T(root, highlight, 46, Brown, new Vector2(0, -108), new Vector2(w, 70));
        }
        return root;
    }

    /// <summary>돋보기 아이콘</summary>
    public static RectTransform Magnifier(Transform parent, Vector2 pos, float d)
    {
        var r = UIKit.Rect(parent, "Magnifier").Place(pos, new Vector2(d, d));
        var h = Flat(r, Pal.Hex("8C5A3C"), new Vector2(d * 0.3f, -d * 0.3f), new Vector2(d * 0.16f, d * 0.46f), d * 0.08f, "Handle");
        h.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.Img(r, Pal.Hex("8C5A3C"), UIKit.Circle, "Rim").rectTransform.Place(new Vector2(-d * 0.08f, d * 0.08f), new Vector2(d * 0.72f, d * 0.72f));
        UIKit.Img(r, Pal.Hex("CFEAFB"), UIKit.Circle, "Glass").rectTransform.Place(new Vector2(-d * 0.08f, d * 0.08f), new Vector2(d * 0.56f, d * 0.56f));
        UIKit.Img(r, new Color(1, 1, 1, 0.8f), UIKit.Circle, "Shine").rectTransform.Place(new Vector2(-d * 0.2f, d * 0.2f), new Vector2(d * 0.14f, d * 0.14f));
        return r;
    }
}
