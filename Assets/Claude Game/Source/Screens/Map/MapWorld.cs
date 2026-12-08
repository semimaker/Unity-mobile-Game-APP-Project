using System;
using System.Collections;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [역 지도 월드] 지도 위에 실제로 존재하는 것들 — 지도 그림, 길, 플레이어, 카메라 — 을 준비하고
//               느낌표를 눌렀을 때 탐정을 걸어가게 한다. (화면 UI는 Screens/Map/MapScreen.cs)
//
// ■ 지도 그림 두 가지
//   - 디자인 지도: Game/Main Page/Map_Smart.psd 가 있으면 그 바탕·지도 그림·사이렌을 월드에 깐다 (WorldMap.Design).
//     화면 위 버튼·오른쪽 아래 탐정(고른 탐정)·말풍선은 MapScreen 이 UI 로 올린다.
//   - 코드 지도: 디자인 지도가 없을 때 도형으로 그린 지도 (WorldMap).
//   장소 위치와 걷는 길(지점·연결)은 Screens/Map/MapRoute.cs — 장소를 옮기려면 그 파일의 숫자만 바꾸면 된다.
//
// ■ 걷기 흐름 (방향키 없음)
//   느낌표(또는 노란 삼각형) 클릭 → GoToSpot → WalkThen(길 따라 걷기 · 건널목 차단기 · 안내센터는 건물을 지나서 — MapWalk.cs)
//   → 삼각형 지점에 도착하고 잠깐 멈춘 뒤 GAME OPEN 창(MapScreen) — 도착하기 전에는 화면이 바뀌지 않는다
//   → [게임 시작] → 바로 미니게임 → 끝나면 지도에서 PlaceAtGate(출발 게이트에 바로 복귀)
//   ([취소]·뒤로가기를 누르면 ReturnToCenter: 그 자리에서 스르륵 사라졌다가 출발 게이트에서 나타남 — 걸어서 돌아오지 않음)
//
// ■ 씬 준비물 (없으면 코드가 대신 만든다)
//   - 이름에 "Map" 이 들어간 SpriteRenderer: 지도 크기·위치 기준 (화면에서는 숨김)
//   - Camera: CameraFollow 를 붙여 플레이어를 따라감
//   - PlayerController: 없으면 CreateRuntimePlayer 가 만든다
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    // 길 지점·연결·길 찾기는 Screens/Map/MapRoute.cs (디자인 지도 / 코드 지도 두 벌)

    // ============================================================ 월드 상태
    DesignLayers designMap;                     // 디자인 지도(Map_Smart.psd). 없으면 null → 코드로 그린 지도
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
    bool MapBusy => gateEntering || walkTarget >= 0 || (player != null && player.AutoWalking);
    /// <summary>지도 화면이 지금 열려 있는지 — 지도 장식(열차·나무·가로등 등)은 이때만 움직인다</summary>
    public static bool MapShown => I != null && I.Current == Scr.Map;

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
            designMap = DetectiveDesign.LoadMain(ArtLibrary.Design.MapDetective);
            ChooseRoute(designMap != null);
            mapRect = MapAreaFrom(mapSr.bounds);
            routeWorld = new Vector2[RouteUV.Length];
            for (int i = 0; i < RouteUV.Length; i++) routeWorld[i] = UvToWorld(RouteUV[i]);
            for (int i = 0; i < 4; i++) spotWorld[i] = routeWorld[SpotNode[i]];
            destWorld = routeWorld[DestNode];
            playerStart = routeWorld[StartNode];
            if (player != null) player.Teleport(playerStart);

            worldMap = new WorldMap(mapRect, mapSr.sortingOrder);
            BuildWorldArt();
            mapSr.enabled = false; // 원래 Map.png 는 크기 기준으로만 사용
            if (designMap == null) BuildRouteDots(); // 디자인 지도는 그림에 길이 그려져 있어 발자국 점을 찍지 않음
        }

        if (cam != null)
        {
            follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            if (player != null) follow.target = player.transform;
            if (mapSr != null) follow.SetBounds(CameraView(), MapGroundColor); // 지도(디자인 지도는 지도 그림 영역)가 화면에 맞게 (MapRoute.CameraView)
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

    /// <summary>코드로 그린 지도의 길 위에 주황 점선(발자국)을 찍는다 (디자인 지도에는 찍지 않음)</summary>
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
        ResetGateEntering();
        if (player != null) player.Teleport(playerStart);
        if (follow != null) { follow.ResetZoom(); follow.SnapToTarget(); }
        SetMapTint(MapTint(0));
    }

    /// <summary>지도 화면을 열 때: 고른 탐정 그림 적용 + 해결한 만큼 지도 색 회복</summary>
    void RefreshWorld()
    {
        ResetGateEntering(); // 게이트로 들어가다 만 흔적 지우기 (MapScreen.Gate)
        if (player != null) player.SetCharacterSprite(CharacterArt.Detective(GameState.Character));
        if (player != null && follow != null) follow.targetLift = player.HeightWorld * 0.5f; // 탐정 위치는 발끝 → 카메라는 몸 가운데를 비춤
        SetMapTint(MapTint(GameState.CompletedCount));
        // 디자인 지도의 사이렌: 아직 해결하지 않은 장소만 켜 둔다 (MapRoute.SirenGame)
        worldMap?.SetSirens(n => n < 0 || n >= SirenGame.Length || SirenGame[n] < 0 || !GameState.Completed[SirenGame[n]]);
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
        BuildWorldArt();
        RefreshWorld();
    }

    /// <summary>지도 바닥 그림: 디자인 지도(바탕·지도 그림·사이렌, WorldMap.Design)가 있으면 그것, 없으면 코드로 그린 지도</summary>
    void BuildWorldArt()
    {
        if (designMap != null) worldMap.BuildDesign(designMap);
        else worldMap.Build(RouteUV, RouteEdges);
    }

    /// <summary>처음 지도 밝기 (1 = 원래 색). 해결할수록 원래 색으로 돌아온다 — 너무 어둡지 않게 아주 살짝만 흐리게</summary>
    static readonly Color MapStartTint = new Color(0.96f, 0.95f, 0.95f);

    /// <summary>아주 살짝 흐린 역 → 해결할수록 원래 색으로 (0개 = MapStartTint, 4개 = 원래 색)</summary>
    static Color MapTint(int completed) =>
        Color.Lerp(MapStartTint, Color.white, completed / 4f);

    // ============================================================ 느낌표 → 걷기 → GAME OPEN
    /// <summary>장소 i 로 걸어간 뒤 "GAME OPEN" 창을 연다 (MapScreen.ShowGameOpen)</summary>
    void GoToSpot(int i)
    {
        if (!worldReady) { ShowGameOpen(i); return; }
        Say($"{GameState.Places[i]}{RoParticle(GameState.Places[i])} 출동!\n({GameState.CaseNames[i]})");
        SayGoTo(GameState.Places[i]);   // 오른쪽 아래 탐정 말풍선: "안내센터로 GO! GO!" (MapScreen.Design)
        worldMap?.PassTrainNow();      // 느낌표를 누르면 열차도 한 대 바로 지나감 (건널목을 지나는 길이면 MapWalk 가 도착 시각에 맞춰 다시 조정)
        // 노란 삼각형 지점까지 실제로 걸어간 뒤, 잠깐 멈췄다가 GAME OPEN (도착 전에 화면이 바뀌지 않음)
        WalkThen(i, SpotNode[i], () => ShowGameOpen(i), ArrivePause);
    }

    /// <summary>GAME OPEN 에서 [취소]·뒤로가기: 걸어오지 않고 출발 게이트로 스르륵 옮긴다 (ReturnToGateRoutine)</summary>
    void ReturnToCenter()
    {
        if (!worldReady || player == null || walkTarget >= 0) return;
        if (Vector2.Distance(player.transform.position, routeWorld[StartNode]) < 0.01f) { if (follow != null) follow.ResetZoom(); return; }
        walkTarget = ReturnTarget;                       // 돌아오는 동안 다른 장소를 누를 수 없음
        SetMapHint(null);                                // 말풍선은 원래 문구로
        StartCoroutine(ReturnToGateRoutine());
    }

    /// <summary>
    /// 걸어서 돌아오지 않고 출발 게이트로 자연스럽게 옮긴다:
    /// 탐정이 그 자리에서 스르륵 사라짐 → 건널목·건물 연출 정리 · 게이트로 옮기고 지도 전체 보기 → 게이트에서 스르륵 나타남
    /// </summary>
    IEnumerator ReturnToGateRoutine()
    {
        yield return Tween(0.3f, t => player.SetFade(1f - t, 1f - 0.15f * t));
        ResetWalkScene();
        player.Teleport(routeWorld[StartNode]);         // 카메라는 스냅하지 않고 지도 전체 보기로 부드럽게 물러남
        if (follow != null) follow.ResetZoom();
        player.SetFade(0f, 0.85f);
        yield return Tween(0.35f, t => player.SetFade(t, 0.85f + 0.15f * t));
        player.SetFade(1f);
        walkTarget = -1;
    }

    /// <summary>탐정을 출발 게이트(가운데)에 바로 세운다 — 카메라도 함께 옮겨 화면이 미끄러지지 않게 (게임을 마친 뒤)</summary>
    void PlaceAtGate()
    {
        if (!worldReady || player == null) return;
        player.Teleport(routeWorld[StartNode]);
        if (follow != null) follow.SnapToTarget();
    }

    /// <summary>
    /// 걷기 속도: 지도 크기에 맞춘 일정한 속도 (MapRoute.WalkSpeedRatio). 먼 곳은 그만큼 오래 걸어간다 —
    /// 먼 곳이라고 빨라지지 않아, 길을 따라 실제로 걸어가는 모습이 보인다.
    /// </summary>
    float WalkSpeed => mapRect.width * WalkSpeedRatio;

}
