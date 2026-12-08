using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// WorldMap — 역 지도(M01)의 바닥 그림을 월드(SpriteRenderer)로 그린다.
//
// - UI Image/Backgrounds/Map 그림이 있으면: 그 그림 한 장을 지도 영역에 맞춰 깐다 (코드 그림은 생략).
// - 없으면: 크림 바닥·기차역 건물·네 사건 장소·X자 길·가운데 출발 게이트·나무를 도형으로 그린다.
// - 지도 영역(위치·크기)은 씬의 Map 스프라이트(Sprites/Main Page/Map.png) 크기를 기준으로 한다.
// - 좌표 (u, v) = 지도 정규화 좌표: 왼쪽 위 (0,0) ~ 오른쪽 아래 (1,1). 크기는 "지도 높이 = 1" 기준.
//
//   ┌──────────── 기차역 건물 ────────────┐
//   │  2번 승강장(북서)          건널목(북동) │
//   │            ╲  출발 게이트 ╱            │
//   │            ╱   (가운데)   ╲            │
//   │  안내센터(남서)        1번 승강장(남동) │
//   └────────────────────────────────────┘
//
// 그리는 순서: sortingOrder = 지도 기준값 + layer(0~9). 길 점은 +10, 플레이어는 +20.
// ─────────────────────────────────────────────────────────────────────────────
public partial class WorldMap
{
    readonly Rect map;
    readonly Transform root;
    readonly int baseOrder;
    readonly List<(SpriteRenderer sr, Color c)> parts = new List<(SpriteRenderer, Color)>();

    /// <summary>지도 높이 = 1 단위 (가로는 약 1.78)</summary>
    float H => map.height;

    /// <summary>지도 그리기 준비 (mapRect = 지도 영역, baseOrder = 그리기 순서 시작값)</summary>
    public WorldMap(Rect mapRect, int baseOrder)
    {
        map = mapRect;
        this.baseOrder = baseOrder;
        root = new GameObject("WorldMap").transform;
    }

    /// <summary>지도 정규화 좌표(왼쪽 위 0,0) → 월드</summary>
    public Vector2 W(float u, float v) => new Vector2(map.x + map.width * u, map.y + map.height * (1f - v));

    /// <summary>지도 전체 색을 곱한다: 해결한 사건이 늘수록 살짝 흐린 색 → 원래 색 (GameManager.MapTint)</summary>
    public void SetTint(Color tint)
    {
        this.tint = tint;
        foreach (var (sr, c) in parts)
            if (sr != null) sr.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);
    }
    Color tint = Color.white; // 지금 지도 전체에 곱한 색 (SetTint)

    /// <summary>그림 하나의 기본 색을 바꾼다 (지도 전체 색 SetTint 를 다시 칠해도 유지됨) — 예: 꺼진 비상벨</summary>
    void SetPartColor(SpriteRenderer sr, Color c)
    {
        for (int i = 0; i < parts.Count; i++)
            if (parts[i].sr == sr) parts[i] = (sr, c);
        sr.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);
    }

    // ------------------------------------------------------------ 도형
    /// <summary>둥근 사각형 (월드 좌표·크기). layer가 클수록 위에 그려짐 (0~9)</summary>
    SpriteRenderer Box(Vector2 pos, Vector2 size, float radius, Color c, int layer, float rot = 0f, string name = "Box")
    {
        radius = Mathf.Clamp(radius, 0.001f, Mathf.Min(size.x, size.y) / 2f);
        float k = radius / 0.24f; // Rounded 스프라이트 모서리 = 24px / 100ppu
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0);
        go.transform.rotation = Quaternion.Euler(0, 0, rot);
        go.transform.localScale = new Vector3(k, k, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = UIKit.Rounded;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = size / k;
        return Add(sr, c, layer);
    }

    /// <summary>둥근 사각형 (지도 좌표 u,v + 지도 높이 기준 크기)</summary>
    SpriteRenderer BoxUV(float u, float v, float w, float h, float r, Color c, int layer, float rot = 0f, string name = "Box")
        => Box(W(u, v), new Vector2(w, h) * H, r * H, c, layer, rot, name);

    /// <summary>지도 위 타원 (u,v = 지도 안 0~1 위치)</summary>
    SpriteRenderer Disc(float u, float v, float dw, float dh, Color c, int layer, string name = "Disc")
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        var p = W(u, v);
        go.transform.position = new Vector3(p.x, p.y, 0);
        go.transform.localScale = new Vector3(dw * H / 1.28f, dh * H / 1.28f, 1); // Circle 스프라이트 = 1.28 유닛
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = UIKit.Circle;
        return Add(sr, c, layer);
    }

    /// <summary>작은 인물 (새 탐정 그림). (u, v) = 발 위치, h = 지도 높이 기준 키, look = CharacterArt.NpcSprite 번호</summary>
    SpriteRenderer Person(float u, float v, float h, int look, int layer, bool flip)
    {
        var spr = CharacterArt.NpcSprite(look);
        if (spr == null) return null;
        var go = new GameObject("Person");
        go.transform.SetParent(root, false);
        var p = W(u, v);
        go.transform.position = new Vector3(p.x, p.y, 0); // 피벗 = 발밑
        float k = h * H / (spr.rect.height / spr.pixelsPerUnit);
        go.transform.localScale = new Vector3(k, k, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.flipX = flip;
        return Add(sr, Color.white, layer);
    }

    /// <summary>그림에 색·그리기 순서를 정해 줌</summary>
    SpriteRenderer Add(SpriteRenderer sr, Color c, int layer)
    {
        sr.color = c;
        sr.sortingOrder = baseOrder + layer;
        parts.Add((sr, c));
        return sr;
    }

    // ------------------------------------------------------------ 지도 그리기
    /// <summary>지도를 (다시) 그린다. 그림을 바꾼 뒤 다시 불러도 된다.</summary>
    /// <param name="nodes">길 지점 (정규화 좌표): 0 가운데, 1 북서, 2 남동, 3 남서, 4 북동</param>
    /// <param name="edges">길 = 지점 번호 쌍</param>
    public void Build(Vector2[] nodes, Vector2Int[] edges)
    {
        // 이전에 그린 것 지우기
        for (int i = root.childCount - 1; i >= 0; i--) Object.Destroy(root.GetChild(i).gameObject);
        parts.Clear();

        // 교체용 지도 그림이 있으면 그 그림 한 장만 지도 영역에 맞춰 깐다
        var art = ArtLibrary.Sprite(ArtLibrary.Slot.MapBackground);
        if (art != null)
        {
            var go = new GameObject("MapImage");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(map.center.x, map.center.y, 0);
            go.transform.localScale = new Vector3(map.width / (art.rect.width / art.pixelsPerUnit),
                map.height / (art.rect.height / art.pixelsPerUnit), 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = art;
            Add(sr, Color.white, 0);
            return;
        }

        float aspect = map.width / map.height;

        // 0. 바닥 (따뜻한 크림) + 큰 타일 무늬
        BoxUV(0.5f, 0.5f, aspect + 0.04f, 1.04f, 0.01f, Pal.Hex("FBEBD3"), 0, 0, "Ground");
        for (int i = 0; i < 18; i++)
            for (int j = 0; j < 10; j++)
                if ((i + j) % 2 == 0)
                    BoxUV((i + 0.5f) / 18f, (j + 0.5f) / 10f, aspect / 18f - 0.006f, 0.094f, 0.012f, Pal.Hex("F8E3C6"), 1, 0, "Tile");

        // 1. 위쪽 기차역 건물
        BoxUV(0.5f, 0.1f, 1.02f, 0.17f, 0.03f, Pal.Hex("E9D5BE"), 2, 0, "StationShadow");
        BoxUV(0.5f, 0.095f, 1.0f, 0.16f, 0.03f, DS.Paper, 3, 0, "Station");
        BoxUV(0.5f, 0.02f, 1.06f, 0.06f, 0.03f, DS.Ribbon, 4, 0, "Roof");
        BoxUV(0.5f, 0.005f, 1.04f, 0.015f, 0.007f, DS.RibbonDark, 5, 0, "RoofLine");
        // 창문: 건물(폭 1.0) 안에서 문 양쪽으로 3개씩 같은 간격·같은 높이로 정렬
        // (가로 간격도 지도 높이 기준 단위로 계산해야 건물 밖으로 벌어지지 않음)
        foreach (float dx in new[] { -0.39f, -0.265f, -0.14f, 0.14f, 0.265f, 0.39f })
        {
            float u = OffU(0.5f, dx);
            BoxUV(u, 0.105f, 0.09f, 0.072f, 0.014f, Pal.Hex("E6D3BD"), 4, 0, "WindowFrame");
            BoxUV(u, 0.105f, 0.075f, 0.058f, 0.01f, Pal.Hex("CFEAFB"), 5, 0, "Window");
        }
        // 가운데 큰 문 + 시계
        BoxUV(0.5f, 0.12f, 0.12f, 0.11f, 0.03f, DS.BrownBtn, 4, 0, "Door");
        BoxUV(0.5f, 0.135f, 0.006f, 0.09f, 0.003f, DS.BrownBtnSide, 5, 0, "DoorLine");
        Disc(0.5f, 0.045f, 0.05f, 0.05f, Color.white, 5, "Clock");
        BoxUV(0.5f, 0.039f, 0.004f, 0.016f, 0.002f, DS.Brown, 6, 0, "Hand");
        BoxUV(0.505f, 0.045f, 0.014f, 0.004f, 0.002f, DS.Brown, 6, 0, "Hand");

        // 2. 네 사건 장소 (연한 색 바닥판 + 소품)
        Zone(0.2f, 0.37f, Pal.Hex("FDE3C8"), Pal.Hex("F1C79C"));   // 북서 2번 승강장
        Zone(0.8f, 0.37f, Pal.Hex("E8F5E1"), Pal.Hex("BFD8B0"));   // 북동 건널목
        Zone(0.2f, 0.82f, Pal.Hex("E4EEF8"), Pal.Hex("C3D6EA"));   // 남서 안내센터
        Zone(0.8f, 0.82f, Pal.Hex("FDF0D0"), Pal.Hex("F0D594"));   // 남동 승강장
        HallProps();
        CrossingProps();
        InfoProps();
        PlatformProps();

        // 3. X자 길 (밝은 종이색 띠 + 테두리)
        foreach (var e in edges)
        {
            Vector2 a = W(nodes[e.x].x, nodes[e.x].y), b = W(nodes[e.y].x, nodes[e.y].y);
            Vector2 mid = (a + b) / 2f, d = b - a;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float len = d.magnitude + 0.08f * H;
            Box(mid, new Vector2(len, 0.095f * H), 0.047f * H, Pal.Hex("EFD3B0"), 5, ang, "PathEdge");
            Box(mid, new Vector2(len - 0.012f * H, 0.075f * H), 0.037f * H, DS.Paper, 6, ang, "Path");
        }

        // 4. 가운데 광장 + 출발 게이트 (플레이어 뒤)
        var c = nodes[0];
        Disc(c.x, c.y, 0.3f, 0.3f, Pal.Hex("EFD3B0"), 6, "PlazaEdge");
        Disc(c.x, c.y, 0.28f, 0.28f, DS.Paper, 7, "Plaza");
        Disc(c.x, c.y, 0.18f, 0.18f, Pal.Hex("FDEBD2"), 7, "PlazaIn");
        BoxUV(c.x - 0.085f, c.y - 0.09f, 0.03f, 0.14f, 0.012f, DS.BrownBtn, 8, 0, "GatePillar");
        BoxUV(c.x + 0.085f, c.y - 0.09f, 0.03f, 0.14f, 0.012f, DS.BrownBtn, 8, 0, "GatePillar");
        BoxUV(c.x, c.y - 0.165f, 0.23f, 0.05f, 0.02f, DS.Ribbon, 9, 0, "GateRoof");
        BoxUV(c.x, c.y - 0.15f, 0.21f, 0.008f, 0.004f, DS.RibbonDark, 9, 0, "GateLine");

        // 5. 나무·화분 (가장자리)
        foreach (var t in new[] { new Vector2(0.035f, 0.6f), new Vector2(0.965f, 0.6f), new Vector2(0.39f, 0.95f), new Vector2(0.61f, 0.95f),
                     new Vector2(0.4f, 0.3f), new Vector2(0.6f, 0.3f), new Vector2(0.035f, 0.2f), new Vector2(0.965f, 0.2f) })
            Tree(t.x, t.y);
    }

    /// <summary>게임 구역 바닥 판 (그림자 + 테두리 + 면)</summary>
    void Zone(float u, float v, Color fill, Color line)
    {
        BoxUV(u, v + 0.01f, 0.46f, 0.3f, 0.06f, new Color(0.6f, 0.4f, 0.2f, 0.12f), 2, 0, "ZoneShadow");
        BoxUV(u, v, 0.46f, 0.3f, 0.06f, line, 2, 0, "ZoneEdge");
        BoxUV(u, v, 0.44f, 0.28f, 0.05f, fill, 3, 0, "Zone");
    }

    /// <summary>나무 한 그루 (그림자 + 줄기 + 잎)</summary>
    void Tree(float u, float v)
    {
        Disc(u + 0.005f, v + 0.03f, 0.08f, 0.03f, new Color(0.45f, 0.3f, 0.15f, 0.18f), 3, "TreeShadow");
        BoxUV(u, v + 0.01f, 0.014f, 0.04f, 0.006f, Pal.Hex("A87754"), 4, 0, "Trunk");
        Disc(u, v - 0.02f, 0.075f, 0.075f, DS.GreenDark, 4, "Leaves");
        Disc(u - 0.006f, v - 0.026f, 0.06f, 0.06f, DS.Green, 5, "Leaves");
        Disc(u - 0.016f, v - 0.038f, 0.018f, 0.018f, Pal.Hex("B6D3A6"), 5, "Shine");
    }

    // 북서 2번 승강장 (움직이는 안전탐정): 선로 + 노란 안전선 + 오가는 사람들
    void HallProps()
    {
        BoxUV(0.2f, 0.255f, 0.42f, 0.06f, 0.01f, Pal.Hex("C9B6A2"), 4, 0, "TrackBed");
        BoxUV(0.2f, 0.245f, 0.42f, 0.007f, 0.003f, Pal.Hex("8E7A69"), 5, 0, "Rail");
        BoxUV(0.2f, 0.268f, 0.42f, 0.007f, 0.003f, Pal.Hex("8E7A69"), 5, 0, "Rail");
        BoxUV(0.2f, 0.3f, 0.42f, 0.014f, 0.006f, Pal.Hex("FFD02F"), 5, 0, "YellowLine");
        // 작은 사람들 (탐정 그림)
        Vector2[] at = { new(0.1f, 0.36f), new(0.15f, 0.4f), new(0.3f, 0.35f), new(0.33f, 0.44f) };
        for (int i = 0; i < at.Length; i++)
            Person(at[i].x, at[i].y + 0.03f, 0.085f, i, 6, i % 2 == 1);
        // 번호판 "2"
        Disc(0.32f, 0.29f, 0.05f, 0.05f, Pal.Hex("0A54A6"), 6, "PlatformNo");
        BoxUV(0.32f, 0.29f, 0.012f, 0.03f, 0.004f, Color.white, 7, 0, "No");
    }

    // 북동 건널목: 선로 + 침목 + 차단기
    void CrossingProps()
    {
        for (int i = 0; i < 9; i++)
            BoxUV(0.69f + i * 0.027f, 0.29f, 0.014f, 0.06f, 0.004f, Pal.Hex("C9A27F"), 4, 0, "Sleeper");
        BoxUV(0.8f, 0.272f, 0.4f, 0.008f, 0.004f, Pal.Hex("7E6A5A"), 5, 0, "Rail");
        BoxUV(0.8f, 0.308f, 0.4f, 0.008f, 0.004f, Pal.Hex("7E6A5A"), 5, 0, "Rail");
        for (int i = 0; i < 4; i++)
            BoxUV(0.88f + (i - 1.5f) * 0.012f, 0.29f, 0.012f, 0.07f, 0.003f, Color.white, 6, 0, "Zebra");
        BoxUV(0.71f, 0.36f, 0.01f, 0.08f, 0.004f, Pal.Hex("5A5F68"), 5, 0, "Pole");
        for (int i = 0; i < 4; i++)
            BoxUV(0.722f + i * 0.012f, 0.345f, 0.022f, 0.012f, 0.003f, i % 2 == 0 ? Pal.Red : Color.white, 6, 0, "Bar");
        Disc(0.71f, 0.32f, 0.024f, 0.024f, Pal.Red, 6, "Lamp");
    }

    // 남서 안내센터: 안내 데스크 + i 표지
    void InfoProps()
    {
        BoxUV(0.11f, 0.76f, 0.15f, 0.055f, 0.015f, DS.BrownBtnSide, 4, 0, "DeskSide");
        BoxUV(0.11f, 0.752f, 0.15f, 0.045f, 0.015f, DS.BrownBtn, 5, 0, "Desk");
        Disc(0.11f, 0.7f, 0.055f, 0.055f, Pal.Hex("4A90E2"), 5, "InfoSign");
        BoxUV(0.11f, 0.706f, 0.008f, 0.022f, 0.004f, Color.white, 6, 0, "i");
        Disc(0.11f, 0.688f, 0.009f, 0.009f, Color.white, 6, "iDot");
        BoxUV(0.33f, 0.9f, 0.08f, 0.04f, 0.012f, DS.BrownBtn, 5, 0, "Bench");
    }

    // 남동 승강장: 노란 안전선 + 선로 + 작은 열차
    void PlatformProps()
    {
        BoxUV(0.8f, 0.915f, 0.44f, 0.014f, 0.006f, Pal.Hex("FFD02F"), 5, 0, "YellowLine");
        BoxUV(0.8f, 0.965f, 0.46f, 0.07f, 0.01f, Pal.Hex("C9B6A2"), 4, 0, "TrackBed");
        BoxUV(0.86f, 0.955f, 0.24f, 0.06f, 0.025f, Color.white, 5, 0, "Train");
        BoxUV(0.86f, 0.965f, 0.24f, 0.01f, 0.005f, Pal.Hex("0A54A6"), 6, 0, "Stripe");
        // 창문: 열차(폭 0.24) 안에서 4개를 같은 간격으로 정렬
        foreach (float dx in new[] { -0.084f, -0.028f, 0.028f, 0.084f })
            BoxUV(OffU(0.86f, dx), 0.944f, 0.04f, 0.018f, 0.005f, Pal.Hex("9CCBEA"), 6, 0, "TrainWin");
    }

    /// <summary>가로 위치 u에서 지도 높이 기준 거리 dx만큼 옮긴 u (크기와 같은 단위로 간격을 맞추기 위함)</summary>
    float OffU(float u, float dx) => u + dx * map.height / map.width;
}
