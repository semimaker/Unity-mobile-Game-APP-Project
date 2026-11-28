using System;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [역 지도 월드] 지도 위에 실제로 존재하는 것들 — 지도 그림, X자 길, 플레이어, 카메라 — 을 준비하고
//               느낌표를 눌렀을 때 탐정을 걸어가게 한다. (화면 UI는 Screens/MapScreen.cs)
//
// ■ 지도 배치 (정규화 좌표, 왼쪽 위 0,0)
//     북서 2번 승강장(G01)          북동 건널목(G04)
//                   ╲            ╱
//                    가운데 = 출발 게이트 (시작 위치이자 최종 도착지)
//                   ╱            ╲
//     남서 안내센터(G03)            남동 1번 승강장(G02)
//   장소 위치를 옮기려면 RouteUV 의 숫자만 바꾸면 된다.
//
// ■ 걷기 흐름 (방향키 없음)
//   느낌표 클릭 → GoToSpot → WalkThen(길 따라 걷기, 최대 1.3초) → GAME OPEN 창(MapScreen)
//   → [게임 시작] → 바로 미니게임 → 끝나면 지도에서 PlaceAtGate(출발 게이트에 바로 복귀)
//   ([취소]를 누르면 ReturnToCenter 로 가운데까지 걸어서 돌아옴)
//
// ■ 씬 준비물 (없으면 코드가 대신 만든다)
//   - 이름에 "Map" 이 들어간 SpriteRenderer: 지도 크기·위치 기준 (화면에서는 숨김)
//   - Camera: CameraFollow 를 붙여 플레이어를 따라감
//   - PlayerController: 없으면 CreateRuntimePlayer 가 만든다
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    // ============================================================ 지도 위 위치
    static readonly Vector2[] RouteUV =
    {
        new Vector2(0.50f, 0.62f), // 0 가운데 (출발 위치 = 출발 게이트)
        new Vector2(0.22f, 0.42f), // 1 북서: 어디가 위험할까요?        (G01)
        new Vector2(0.79f, 0.85f), // 2 남동: 안전하게 기차를 타보자!    (G02)
        new Vector2(0.22f, 0.85f), // 3 남서: 삐용삐용! 도움이 필요해요! (G03)
        new Vector2(0.79f, 0.42f), // 4 북동: 기차 안에서는 어떻게 해야 할까? (G04)
    };
    /// <summary>X자 길: 가운데(0)에서 네 장소로</summary>
    static readonly Vector2Int[] RouteEdges = { new(0, 1), new(0, 2), new(0, 3), new(0, 4) };
    const int StartNode = 0, DestNode = 0;
    /// <summary>미니게임 번호 → 길 지점 번호 (게임 0 북서, 1 남동, 2 남서, 3 북동)</summary>
    static readonly int[] SpotNode = { 1, 2, 3, 4 };
    const string DestName = "출발 게이트";

    // ============================================================ 월드 상태
    WorldMap worldMap;
    Vector2[] routeWorld;                       // RouteUV 를 월드 좌표로 바꾼 것
    readonly Vector2[] spotWorld = new Vector2[4];
    Vector2 destWorld;

    PlayerController player;
    CameraFollow follow;
    SpriteRenderer mapSr;                       // 씬의 Map 스프라이트 (크기 기준)
    Camera cam;
    Rect mapRect;                               // 지도 영역 (월드)
    Vector2 playerStart;
    bool worldReady;                            // 플레이어·지도·카메라가 모두 준비됐는지

    // 걷기 상태
    const int ReturnTarget = 98; // [취소] 뒤 가운데로 돌아오는 중
    int walkTarget = -1;      // 지금 걸어가는 곳 (장소 번호, ReturnTarget = 가운데로 복귀, -1 = 없음)
    bool returnToCenter;      // 미니게임에서 지도로 돌아오면 출발 게이트에 바로 세울지
    bool MapBusy => walkTarget >= 0 || (player != null && player.AutoWalking);

    // ============================================================ 준비 (게임 시작 시 한 번)
    void SetupWorld()
    {
        player = FindAnyObjectByType<PlayerController>();
        cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        mapSr = FindMapSprite();
        HideStraySceneSprites();

        if (player == null && mapSr != null) player = CreateRuntimePlayer();
        if (player != null) player.SetSortingOrder((mapSr != null ? mapSr.sortingOrder : 0) + 20);

        if (mapSr != null)
        {
            mapRect = MapAreaFrom(mapSr.bounds);
            routeWorld = new Vector2[RouteUV.Length];
            for (int i = 0; i < RouteUV.Length; i++) routeWorld[i] = UvToWorld(RouteUV[i]);
            for (int i = 0; i < 4; i++) spotWorld[i] = routeWorld[SpotNode[i]];
            destWorld = routeWorld[DestNode];
            playerStart = routeWorld[StartNode];
            if (player != null) player.Teleport(playerStart);

            worldMap = new WorldMap(mapRect, mapSr.sortingOrder);
            worldMap.Build(RouteUV, RouteEdges);
            mapSr.enabled = false; // 원래 Map.png 는 크기 기준으로만 사용
            BuildRouteDots();
        }

        if (cam != null)
        {
            follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            if (player != null) follow.target = player.transform;
            if (mapSr != null) follow.SetBounds(mapRect, MapGroundColor); // 지도 전체가 화면에 맞게 (CameraFollow)
            follow.SnapToTarget();
        }

        worldReady = player != null && mapSr != null && cam != null;
        if (!worldReady)
            Debug.LogWarning("[World] 지도/카메라를 찾지 못해 역 지도 이동 없이 진행합니다.");
    }

    /// <summary>지도 스프라이트 = 이름에 "Map" 이 들어간 것 우선, 없으면 가장 큰 SpriteRenderer</summary>
    SpriteRenderer FindMapSprite()
    {
        SpriteRenderer found = null;
        float best = 0;
        bool bestIsMap = false;
        foreach (var sr in FindObjectsByType<SpriteRenderer>())
        {
            if (player != null && sr.transform.IsChildOf(player.transform)) continue;
            float area = sr.bounds.size.x * sr.bounds.size.y;
            bool isMap = sr.name.IndexOf("map", StringComparison.OrdinalIgnoreCase) >= 0;
            if ((isMap && !bestIsMap) || (isMap == bestIsMap && area > best)) { best = area; found = sr; bestIsMap = isMap; }
        }
        return found;
    }

    /// <summary>지도 바닥색 (WorldMap 의 바닥과 같은 색) — 화면 비율이 달라 지도 밖이 보일 때 그 부분을 이 색으로 채운다</summary>
    static readonly Color MapGroundColor = Pal.Hex("FBEBD3");

    /// <summary>
    /// 지도 영역 = 씬의 Map 스프라이트와 같은 가운데·같은 높이, 가로는 화면 비율(16:9)에 맞춘다.
    /// 씬에서 Map 을 가로세로 다르게 늘려 놓아도 지도가 찌그러지지 않고, 카메라가 화면에 딱 맞게 보여 준다.
    /// </summary>
    static Rect MapAreaFrom(Bounds b)
    {
        float h = b.size.y, w = h * 16f / 9f;
        return new Rect(b.center.x - w / 2f, b.center.y - h / 2f, w, h);
    }

    /// <summary>씬에 끌어다 놓은 다른 그림(캐릭터 이미지 등)은 지도 위에 겹치므로 숨긴다. 타일맵은 그대로.</summary>
    void HideStraySceneSprites()
    {
        foreach (var sr in FindObjectsByType<SpriteRenderer>())
        {
            if (sr == mapSr || (player != null && sr.transform.IsChildOf(player.transform))) continue;
            if (sr.GetComponentInParent<Grid>() != null) continue;
            sr.enabled = false;
            Debug.Log($"[World] 씬의 그림 '{sr.name}' 을(를) 숨겼습니다 (캐릭터는 코드에서 그림).");
        }
    }

    /// <summary>씬에 플레이어가 없을 때 지도 위 탐정을 만든다. 키 ≈ 지도 높이의 13%.</summary>
    PlayerController CreateRuntimePlayer()
    {
        var go = new GameObject("Player (runtime)");
        var b = mapSr.bounds;
        go.transform.position = new Vector3(b.center.x, b.center.y, 0f); // WorldMap 그림과 같은 z (카메라 앞)
        var pc = go.AddComponent<PlayerController>();
        go.transform.localScale = Vector3.one * (b.size.y * 0.13f / (CharacterArt.BaseUnitHeight * 1.6f));
        return pc;
    }

    /// <summary>지도 정규화 좌표(왼쪽 위 0,0) → 월드 좌표</summary>
    Vector2 UvToWorld(Vector2 uv) =>
        new Vector2(mapRect.x + mapRect.width * uv.x, mapRect.y + mapRect.height * (1f - uv.y));

    /// <summary>X자 길 위에 주황 점선(발자국)을 찍는다</summary>
    void BuildRouteDots()
    {
        var root = new GameObject("RouteDots").transform;
        float spacing = mapRect.width * 0.016f;
        float dot = mapRect.width * 0.008f;
        foreach (var e in RouteEdges)
        {
            Vector2 a = routeWorld[e.x], b = routeWorld[e.y];
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / spacing));
            for (int i = 0; i <= n; i++)
            {
                var go = new GameObject("Dot");
                go.transform.SetParent(root, false);
                go.transform.position = Vector2.Lerp(a, b, i / (float)n);
                go.transform.localScale = Vector3.one * (dot / 1.28f); // Circle 스프라이트 = 1.28 유닛
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = UIKit.Circle;
                sr.color = Pal.Hex("F4A65E");
                sr.sortingOrder = mapSr.sortingOrder + 10;
            }
        }
    }

    // ============================================================ 상태 반영
    /// <summary>메인 화면으로 돌아갈 때: 플레이어를 출발 위치로, 카메라 줌 원래대로, 지도는 회색</summary>
    void ResetWorld()
    {
        walkTarget = -1;
        returnToCenter = false;
        if (player != null) player.Teleport(playerStart);
        if (follow != null) { follow.ResetZoom(); follow.SnapToTarget(); }
        SetMapTint(MapTint(0));
    }

    /// <summary>지도 화면을 열 때: 고른 탐정 그림 적용 + 해결한 만큼 지도 색 회복</summary>
    void RefreshWorld()
    {
        if (player != null) player.SetCharacterSprite(CharacterArt.Detective(GameState.Character));
        SetMapTint(MapTint(GameState.CompletedCount));
    }

    /// <summary>지도 색을 바꾸고, 화면 비율이 달라 지도 밖이 보일 때의 바탕색도 같은 톤으로 맞춘다</summary>
    void SetMapTint(Color tint)
    {
        worldMap?.SetTint(tint);
        if (cam != null) cam.backgroundColor = MapGroundColor * tint;
    }

    /// <summary>그림 교체(ArtLibrary.Changed) 시 지도 바닥 그림을 다시 그린다</summary>
    void RebuildWorldArt()
    {
        if (worldMap == null) return;
        worldMap.Build(RouteUV, RouteEdges);
        RefreshWorld();
    }

    /// <summary>회색으로 멈춘 역 → 해결할수록 원래 색으로 (0개 = 연회색, 4개 = 원래 색)</summary>
    static Color MapTint(int completed) =>
        Color.Lerp(new Color(0.8f, 0.78f, 0.78f), Color.white, completed / 4f);

    // ============================================================ 느낌표 → 걷기 → GAME OPEN
    /// <summary>장소 i 로 걸어간 뒤 "GAME OPEN" 창을 연다 (MapScreen.ShowGameOpen)</summary>
    void GoToSpot(int i)
    {
        if (!worldReady) { ShowGameOpen(i); return; }
        Say($"{GameState.Places[i]}(으)로 출동!\n({GameState.CaseNames[i]})");
        WalkThen(i, spotWorld[i], () => ShowGameOpen(i));
    }

    /// <summary>탐정을 가운데(출발 게이트)로 걸어 돌아오게 한다 (GAME OPEN 에서 [취소])</summary>
    void ReturnToCenter()
    {
        if (!worldReady || player == null) return;
        if (Vector2.Distance(player.transform.position, routeWorld[StartNode]) < 0.01f) return;
        WalkThen(ReturnTarget, routeWorld[StartNode], () => { });
    }

    /// <summary>탐정을 출발 게이트(가운데)에 바로 세운다 — 카메라도 함께 옮겨 화면이 미끄러지지 않게 (게임을 마친 뒤)</summary>
    void PlaceAtGate()
    {
        if (!worldReady || player == null) return;
        player.Teleport(routeWorld[StartNode]);
        if (follow != null) follow.SnapToTarget();
    }

    /// <summary>goal 까지 길을 따라 걷고, 도착하면 onArrive. 걷는 동안 화면이 바뀌거나 창이 열리면 취소.</summary>
    void WalkThen(int target, Vector2 goal, Action onArrive)
    {
        walkTarget = target;
        var path = PathTo(goal);
        player.WalkPath(path, WalkSpeedFor(path), () =>
        {
            walkTarget = -1;
            if (Current != Scr.Map || PopupOpen) return;
            onArrive();
        });
    }

    /// <summary>지금 위치 → (다른 갈래에 있으면 가운데를 거쳐) → 목표 지점</summary>
    Vector2[] PathTo(Vector2 goal)
    {
        Vector2 p = player.transform.position;
        Vector2 center = routeWorld[StartNode];
        float eps = Mathf.Max(0.6f, mapRect.width * 0.005f);
        bool sameBranch = DistToSegment(p, center, goal) < eps || Vector2.Distance(p, center) < eps;
        return sameBranch ? new[] { goal } : new[] { center, goal };
    }

    /// <summary>점 p 와 선분 a-b 사이 거리</summary>
    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    /// <summary>걷기 속도: 기본 속도보다 느리지 않게, 길이 길면 1.3초 안에 도착하도록 빠르게</summary>
    float WalkSpeedFor(Vector2[] path)
    {
        float len = 0;
        Vector2 p = player.transform.position;
        foreach (var q in path) { len += Vector2.Distance(p, q); p = q; }
        return Mathf.Max(player.MoveSpeed, len / 1.3f);
    }

}
