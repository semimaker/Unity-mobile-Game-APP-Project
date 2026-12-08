using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [역 지도 길] 탐정이 걸어 다니는 길(지점 + 연결)과 길 찾기. 지도 그림이 두 가지라 길도 두 벌이다.
//
//   ■ 디자인 지도 (Game/Main Page/Map_Smart.psd 가 있을 때) — 위치는 PSD 좌표(1920×1080, 발 위치)
//       0 출발 게이트 ─(갈색 아스팔트 길 1~7)─ 8 건널목 장소(응급벨 앞) ─ 9 ─ 10 ─ 11 건널목 남쪽 ═(건널목)═ 12 북쪽 ─ 13 ─ 14 2번 승강장
//                          └ 4 ─ 15 가로등 옆 ─ 16 계단 아래 ─ 17 계단 위 ─ 18 1번 승강장
//       19 안내센터: 길로 잇지 않음 — 출발 게이트 건물 자동문으로 들어가 2층 옆문으로 나와 걸어감 (MapWalk)
//     탐정은 선로를 가로지르지 않고 건널목(11→12)으로만 건넌다 (철도 안전 게임이므로 — 차단기·열차 연출은 MapWalk).
//     장소를 옮기려면 DesignRoutePx 의 숫자만 바꾸면 된다 (지도 위 PSD 좌표 그대로).
//
//   ■ 코드로 그린 지도 (디자인 지도가 없을 때) — 가운데 출발 게이트에서 네 장소로 X자 길
//
//   길 찾기: 지금 위치에서 가장 가까운 지점부터 목표 지점까지 가장 짧은 길(연결을 따라)을 고른다.
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    // ------------------------------------------------------------ 디자인 지도의 길 (PSD 좌표)
    static readonly Vector2[] DesignRoutePx =
    {
        new(470, 860),   // 0 출발 게이트 (광장, 자동문 앞)
        new(590, 888),   // 1 ┐ 갈색 아스팔트 길 (구불구불한 길 가운데선을 재서 맞춤)
        new(690, 884),   // 2 │
        new(760, 822),   // 3 │
        new(850, 793),   // 4 │ 가로등 아래 갈림길 (→ 1번 승강장 계단)
        new(1000, 805),  // 5 │
        new(1080, 798),  // 6 │
        new(1135, 770),  // 7 ┘
        new(1163, 752),  // 8 건널목 장소: 응급벨(사이렌3) 바로 앞            — G04
        new(1228, 736),  // 9  길이 위로 꺾임
        new(1253, 700),  // 10
        new(1272, 655),  // 11 건널목 남쪽 (차단기 앞에서 기다리는 곳)
        new(1296, 450),  // 12 건널목 북쪽 (차단기 너머)
        new(1165, 440),  // 13 위쪽 승강장 동쪽 끝
        new(930, 395),   // 14 2번 승강장 (사이렌2 지붕 아래)             — G01
        new(800, 748),   // 15 가로등 옆 풀밭
        new(730, 668),   // 16 1번 승강장 계단 아래
        new(752, 604),   // 17 계단 위
        new(860, 610),   // 18 1번 승강장                                  — G02
        new(660, 655),   // 19 안내센터 (응급벨 사이렌1 옆, 데크 위)       — G03 (길 없음: 건물을 지나 감, MapWalk)
    };
    static readonly Vector2Int[] DesignRouteEdges =
    {
        new(0, 1), new(1, 2), new(2, 3), new(3, 4), new(4, 5), new(5, 6), new(6, 7), new(7, 8),     // 아스팔트 길
        new(8, 9), new(9, 10), new(10, 11), new(11, 12), new(12, 13), new(13, 14),                  // 건널목 → 2번 승강장
        new(4, 15), new(15, 16), new(16, 17), new(17, 18),                                         // 가로등 → 계단 → 1번 승강장
    };
    /// <summary>미니게임 번호 → 지점 (0 2번 승강장 · 1 1번 승강장 · 2 안내센터 · 3 건널목)</summary>
    static readonly int[] DesignSpotNode = { 14, 18, 19, 8 };
    /// <summary>건널목 양쪽 지점 (이 사이를 지날 때 차단기·열차 연출, MapWalk.CrossRoutine) · 안내센터 지점</summary>
    const int CrossS = 11, CrossN = 12, GuideNode = 19;
    /// <summary>
    /// 디자인 지도에서 카메라가 보여 줄 영역 (PSD 좌표) — 지도 그림(img_Map) 둘레의 빈 풀밭을 덜 보이게 해
    /// 평소에도 지도가 약 1.2배 크게 보인다. 더 크게 하려면 이 영역을 줄인다 (높이가 작을수록 크게 보임).
    /// </summary>
    static readonly Rect DesignViewPx = new Rect(132, 95, 1368, 905);
    /// <summary>탐정이 걸어가는 동안 카메라가 다가가는 정도 (지도 전체 보기 대비, 0.8 = 약 1.25배)</summary>
    const float WalkZoom = 0.8f;
    /// <summary>걷는 속도 = 지도 너비의 몇 배 / 초 (0.14 ≈ 지도를 가로지르는 데 약 7초)</summary>
    const float WalkSpeedRatio = 0.14f;
    /// <summary>삼각형 지점에 도착한 뒤 GAME OPEN 창이 뜨기까지 잠깐 쉬는 시간 (초)</summary>
    const float ArrivePause = 0.45f;

    /// <summary>카메라가 보여 줄 월드 영역 (디자인 지도: DesignViewPx, 코드 지도: 지도 전체)</summary>
    Rect CameraView()
    {
        if (designMap == null) return mapRect;
        Vector2 a = UvToWorld(new Vector2(DesignViewPx.xMin / 1920f, DesignViewPx.yMax / 1080f)); // 왼쪽 아래
        Vector2 b = UvToWorld(new Vector2(DesignViewPx.xMax / 1920f, DesignViewPx.yMin / 1080f)); // 오른쪽 위
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    /// <summary>지도 그림의 사이렌 번호(Siren1~3) → 미니게임 번호. 해결한 장소의 비상벨은 불이 꺼진다 (WorldMap.SetSirens). (1번 승강장은 사이렌 없음)</summary>
    static readonly int[] SirenGame = { -1, 2, 0, 3 }; // Siren1 안내센터 · Siren2 2번 승강장 · Siren3 건널목

    // ------------------------------------------------------------ 코드로 그린 지도의 길 (정규화 좌표, 왼쪽 위 0,0)
    static readonly Vector2[] CodeRouteUV =
    {
        new(0.50f, 0.62f), // 0 가운데 (출발 게이트)
        new(0.22f, 0.42f), // 1 북서 2번 승강장 (G01)
        new(0.79f, 0.85f), // 2 남동 1번 승강장 (G02)
        new(0.22f, 0.85f), // 3 남서 안내센터  (G03)
        new(0.79f, 0.42f), // 4 북동 건널목    (G04)
    };
    static readonly Vector2Int[] CodeRouteEdges = { new(0, 1), new(0, 2), new(0, 3), new(0, 4) };
    static readonly int[] CodeSpotNode = { 1, 2, 3, 4 };

    // ------------------------------------------------------------ 지금 쓰는 길
    const int StartNode = 0, DestNode = 0; // 출발 위치 = 최종 도착지 = 출발 게이트
    const string DestName = "출발 게이트";
    Vector2[] RouteUV = CodeRouteUV;        // 정규화 좌표 (왼쪽 위 0,0)
    Vector2Int[] RouteEdges = CodeRouteEdges;
    int[] SpotNode = CodeSpotNode;

    /// <summary>지도 종류에 맞는 길을 고른다 (SetupWorld). design = 디자인 지도(PSD) 사용</summary>
    void ChooseRoute(bool design)
    {
        if (!design) { RouteUV = CodeRouteUV; RouteEdges = CodeRouteEdges; SpotNode = CodeSpotNode; return; }
        RouteUV = new Vector2[DesignRoutePx.Length];
        for (int i = 0; i < RouteUV.Length; i++) RouteUV[i] = new Vector2(DesignRoutePx[i].x / 1920f, DesignRoutePx[i].y / 1080f);
        RouteEdges = DesignRouteEdges;
        SpotNode = DesignSpotNode;
    }

    /// <summary>점 p 에서 가장 가까운 길 지점</summary>
    int NearestNode(Vector2 p)
    {
        int best = 0;
        for (int i = 1; i < routeWorld.Length; i++)
            if ((routeWorld[i] - p).sqrMagnitude < (routeWorld[best] - p).sqrMagnitude) best = i;
        return best;
    }

    /// <summary>
    /// 지금 위치 → 목표 지점까지 걸을 좌표 목록 (길을 따라 가장 짧게, 다익스트라).
    /// 지금 위치가 가장 가까운 지점과 다르면 먼저 그 지점으로 간다.
    /// </summary>
    Vector2[] PathTo(int goal)
    {
        Vector2 p = player.transform.position;
        int start = NearestNode(p);
        int n = routeWorld.Length;
        var dist = new float[n];
        var prev = new int[n];
        var done = new bool[n];
        for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
        dist[start] = 0f;
        for (int k = 0; k < n; k++)
        {
            int u = -1;
            for (int i = 0; i < n; i++) if (!done[i] && (u < 0 || dist[i] < dist[u])) u = i;
            if (u < 0 || dist[u] == float.MaxValue) break;
            done[u] = true;
            foreach (var e in RouteEdges)
            {
                int v = e.x == u ? e.y : e.y == u ? e.x : -1;
                if (v < 0) continue;
                float d = dist[u] + Vector2.Distance(routeWorld[u], routeWorld[v]);
                if (d < dist[v]) { dist[v] = d; prev[v] = u; }
            }
        }
        var nodes = new List<Vector2>();
        for (int v = goal; v >= 0; v = prev[v]) { nodes.Insert(0, routeWorld[v]); if (v == start) break; }
        if (nodes.Count > 0 && Vector2.Distance(p, nodes[0]) < 0.01f) nodes.RemoveAt(0); // 이미 출발 지점에 서 있음
        if (nodes.Count == 0) nodes.Add(routeWorld[goal]);
        return nodes.ToArray();
    }
}
