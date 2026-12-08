using UnityEngine;

/// <summary>
/// WorldMap — 디자인 지도(PSD) 좌표 도우미. 지도 위 장식들(열차·건널목·자동문·나무 등)이 함께 쓴다.
///   지도 영역(16:9, 월드) = PSD 캔버스(1920×1080). PSD 좌표는 왼쪽 위가 (0,0), y 는 아래로 커진다.
///   - Px / PxLen / PxV / PsdX : PSD 좌표·길이 ↔ 월드
///   - PlaceSprite : 그림을 PSD 자리(사각형)에 맞춰 놓기
///   - Blob        : 둥근 빛(번짐·전구) 하나
///   - Piece       : 둥근 사각형 부품 (열차 칸·자동문을 도형으로 그릴 때)
/// 그리는 순서는 Add(layer) — 같은 층 안에서는 z 를 아주 조금 당겨 위에 그린다 (카메라가 z 순서로 그림).
/// </summary>
public partial class WorldMap
{
    /// <summary>PSD 좌표 → 월드</summary>
    Vector2 Px(float x, float y) => W(x / 1920f, y / 1080f);
    /// <summary>PSD 픽셀 → 월드 길이</summary>
    float PxLen(float px) => map.width * px / 1920f;
    /// <summary>PSD 크기 → 월드 크기</summary>
    Vector2 PxV(float w, float h) => new Vector2(PxLen(w), PxLen(h));
    /// <summary>월드 x → PSD x</summary>
    float PsdX(float worldX) => (worldX - map.x) / map.width * 1920f;

    /// <summary>그림을 PSD 자리(px)에 맞춰 놓는다</summary>
    SpriteRenderer PlaceSprite(Transform parent, Sprite spr, Rect px, int layer)
    {
        var go = new GameObject(spr.name);
        go.transform.SetParent(parent, false);
        var p = Px(px.x + px.width / 2f, px.y + px.height / 2f);
        go.transform.position = new Vector3(p.x, p.y, 0);
        go.transform.localScale = new Vector3(PxLen(px.width) / (spr.rect.width / spr.pixelsPerUnit), PxLen(px.height) / (spr.rect.height / spr.pixelsPerUnit), 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        Add(sr, Color.white, layer);
        return sr;
    }

    /// <summary>둥근 빛 하나 (PSD 가운데·지름)</summary>
    SpriteRenderer Blob(Transform parent, Sprite spr, Vector2 cPx, float dPx, Color c, int layer, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var p = Px(cPx.x, cPx.y);
        go.transform.position = new Vector3(p.x, p.y, 0);
        float s = PxLen(dPx) / (spr.rect.width / spr.pixelsPerUnit);
        go.transform.localScale = new Vector3(s, s, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        Add(sr, c, layer);
        return sr;
    }

    /// <summary>
    /// 둥근 사각형 부품 (열차·자동문) (부모 기준 위치·크기, 월드 단위).
    /// stack = 같은 그리기 층 안에서 겹치는 순서 — 클수록 카메라 쪽으로 아주 조금 당겨서 위에 그려진다.
    /// </summary>
    void Piece(Transform parent, Vector2 pos, Vector2 size, float radius, Color c, int layer, int stack = 0)
    {
        radius = Mathf.Clamp(radius, 0.001f, Mathf.Min(size.x, size.y) / 2f);
        float k = radius / 0.24f; // Rounded 스프라이트 모서리 = 24px / 100ppu
        var go = new GameObject("Part");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, -0.0005f * stack);
        go.transform.localScale = new Vector3(k, k, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = UIKit.Rounded;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = size / k;
        Add(sr, c, layer);
    }
}
