using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [지도 걷기] 탐정이 길을 따라 장소까지 걸어가는 순서 (MapRoute 의 길 지점·연결을 따라감).
///   - 보통: 길 지점을 차례로 지나 걷는다 (갈색 아스팔트 길 · 가로등 옆 · 승강장 계단 등은 MapRoute 의 지점 순서대로).
///   - 건널목(CrossS ↔ CrossN)을 지날 때: CrossRoutine
///       열차가 건널목 위를 지나는 중이면 기다림 → 열차는 정지선 앞에 멈춤(CrossingHold) → 차단기가 올라감
///       → 탐정이 안전 수칙을 말함 → 건넘 → 차단기 내려감 → 열차 다시 출발
///   - 안내센터(GuideNode)로 갈 때: 출발 게이트 건물 1층 자동문으로 들어감 → 문 닫힘 → 1층 불 켜짐 → 1층 꺼지고 2층 켜짐
///       → 2층 옆 데크에 스르륵 나타남 (2층 불은 켜진 채) → 안내센터까지 천천히 걸어감
///     안내센터에서 돌아올 때는 거꾸로 건물을 지나 게이트로 나온다.
///   - 걷는 도중 화면이 바뀌거나 창이 열리면 그만두고, 건널목·건물 상태를 원래대로 돌린다 (ResetWalkScene).
/// </summary>
public partial class GameManager
{
    Coroutine walkCo;
    bool walkAborted;

    /// <summary>출발 게이트 자동문이 열리고 닫히는 시간 (초)</summary>
    const float DoorTime = 0.7f;
    /// <summary>문 안으로 드나드는 걸음 (지도 너비 비율/초 — 평소보다 천천히)</summary>
    const float EnterSpeedRatio = 0.06f;
    /// <summary>안내센터로 들어갈 때 걸음 (평소 걸음의 몇 배 — 천천히)</summary>
    const float GuideWalkSlow = 0.55f;
    /// <summary>건널목에서 탐정이 하는 말</summary>
    const string CrossingSafetyLine = "건널목을 건널 때에는 기차가 없는지 확인하고\n차단기가 열렸을 때에만 건너야 안전해요.";

    /// <summary>건물·건널목 연출이 있는 디자인 지도인지</summary>
    bool SceneRoute => designMap != null && worldMap != null && worldMap.HasGateDoor;

    /// <summary>길 지점 goalNode 까지 걷고, 도착하면 pause 초 쉰 뒤 onArrive. (장소 번호 target 은 걷는 동안 다른 입력을 막는 데 씀)</summary>
    void WalkThen(int target, int goalNode, Action onArrive, float pause = 0f)
    {
        walkTarget = target;
        if (follow != null) follow.ZoomTo(WalkZoom); // 걷는 동안 카메라가 다가가 탐정을 따라감 (MapRoute.WalkZoom)
        if (walkCo != null) StopCoroutine(walkCo);
        walkCo = StartCoroutine(WalkRoutine(goalNode, onArrive, pause));
    }

    /// <summary>걷기 전체 순서: (안내센터에서 나갈 때 건물 지나기) → 길 따라 걷기 / 안내센터는 건물 지나기 → 잠깐 쉼 → onArrive</summary>
    IEnumerator WalkRoutine(int goal, Action onArrive, float pause)
    {
        walkAborted = false;
        int here = NearestNode(player.transform.position);
        bool scene = SceneRoute;
        if (scene && here == GuideNode && goal != GuideNode) yield return FromGuideThroughBuilding();   // 안내센터 → 건물 지나 게이트로
        if (!walkAborted)
        {
            if (scene && goal == GuideNode && here != GuideNode) yield return ToGuideThroughBuilding();
            else yield return WalkNodes(goal);
        }
        if (walkAborted || !StillWalking()) { walkTarget = -1; ResetWalkScene(); yield break; }
        if (pause > 0f) yield return new WaitForSecondsRealtime(pause);
        walkTarget = -1;
        if (Current != Scr.Map || PopupOpen) yield break;
        onArrive?.Invoke();
    }

    /// <summary>계속 걸어도 되는지 (화면이 바뀌거나 창이 열리거나 걷기가 취소되면 false → 그만둠)</summary>
    bool StillWalking()
    {
        if (!walkAborted && Current == Scr.Map && !PopupOpen && walkTarget >= 0 && player != null) return true;
        walkAborted = true;
        if (player != null) player.StopAutoWalk();
        return false;
    }

    /// <summary>길을 따라 goal 까지 (건널목 구간은 CrossRoutine 으로)</summary>
    IEnumerator WalkNodes(int goal)
    {
        var nodes = PathNodes(goal);
        var run = new List<Vector2>();
        for (int k = 0; k < nodes.Count; k++)
        {
            int v = nodes[k];
            int prev = k > 0 ? nodes[k - 1] : -1;
            bool crossing = SceneRoute && ((prev == CrossS && v == CrossN) || (prev == CrossN && v == CrossS));
            if (crossing)
            {
                // 안전 교육 열차: 탐정이 건널목 차단기 앞에 도착하는 때에 맞춰 열차도 선로를 달려와 정지선 앞에 멈춘다
                worldMap.CrossingHold = true;
                worldMap.SummonTrain(PathLength(run) / WalkSpeed);
                yield return WalkPoints(run.ToArray(), WalkSpeed); // 건널목 앞까지
                run.Clear();
                if (walkAborted) yield break;
                yield return CrossRoutine(routeWorld[v]);
                if (walkAborted) yield break;
                continue;
            }
            if (k == 0 && Vector2.Distance(player.transform.position, routeWorld[v]) < 0.01f) continue; // 이미 서 있음
            run.Add(routeWorld[v]);
        }
        yield return WalkPoints(run.ToArray(), WalkSpeed);
    }

    /// <summary>좌표들을 차례로 걷는다 (도착하거나 취소될 때까지)</summary>
    /// <summary>지금 위치에서 pts 를 차례로 지나는 거리 (월드 단위) — 건널목까지 걸리는 시간을 미리 계산할 때</summary>
    float PathLength(List<Vector2> pts)
    {
        float len = 0f;
        Vector2 a = player.transform.position;
        foreach (var b in pts) { len += Vector2.Distance(a, b); a = b; }
        return len;
    }

    /// <summary>좌표들을 차례로 걷는다 (도착하거나 취소될 때까지 기다림)</summary>
    IEnumerator WalkPoints(Vector2[] pts, float speed)
    {
        if (pts == null || pts.Length == 0) yield break;
        bool arrived = false;
        player.WalkPath(pts, speed, () => arrived = true);
        while (!arrived) { if (!StillWalking()) yield break; yield return null; }
    }

    /// <summary>지금 위치에서 가장 가까운 지점 → goal 까지 지나는 지점 번호들 (MapRoute.PathTo 와 같은 길)</summary>
    List<int> PathNodes(int goal)
    {
        var pts = PathTo(goal);
        var list = new List<int>();
        int start = NearestNode(player.transform.position);
        list.Add(start);
        foreach (var p in pts)
        {
            int n = NearestNode(p);
            if (list[list.Count - 1] != n) list.Add(n);
        }
        return list;
    }

    // ============================================================ 건널목
    IEnumerator CrossRoutine(Vector2 other)
    {
        worldMap.CrossingHold = true;                      // 열차: 정지선 앞에서 멈춤
        if (worldMap.TrainOnCrossing)
        {
            Say("기차가 지나가고 있어요!\n다 지나갈 때까지 기다려요.");
            while (worldMap.TrainOnCrossing) { if (!StillWalking()) { ResetWalkScene(); yield break; } yield return null; }
        }
        // 안전 교육: 열차가 다가오는 중이면 멈출 때까지 기다림 → 멈춘 열차 앞에서 한마디
        if (worldMap.TrainArriving)
        {
            Say("기차가 오고 있어요!\n기차가 멈출 때까지 기다려요.");
            for (float t = 0f; worldMap.TrainArriving && t < 6f; t += Time.unscaledDeltaTime)
            {
                if (!StillWalking()) { ResetWalkScene(); yield break; }
                yield return null;
            }
        }
        if (worldMap.TrainWaiting)
        {
            Say("기차가 건널목 앞에 멈췄어요!\n차단기가 올라가면 건너요.");
            yield return new WaitForSecondsRealtime(1.3f);
            if (!StillWalking()) { ResetWalkScene(); yield break; }
        }
        // 차단기 올라감
        Sfx.Play(Sfx.Click, 0.35f);
        yield return Tween(0.9f, t => worldMap.SetBarrier(t));
        if (!StillWalking()) { ResetWalkScene(); yield break; }
        Say(CrossingSafetyLine, GameState.Nickname, 3.5f);
        yield return new WaitForSecondsRealtime(1.4f);
        if (!StillWalking()) { ResetWalkScene(); yield break; }
        // 건넘
        yield return WalkPoints(new[] { other }, WalkSpeed);
        if (walkAborted) { ResetWalkScene(); yield break; }
        // 차단기 내려감 → 열차 다시 출발
        yield return Tween(0.9f, t => worldMap.SetBarrier(1f - t));
        worldMap.CrossingHold = false;
    }

    // ============================================================ 안내센터 (건물을 지나서)
    // 가는 길: 1층 자동문 열림 → 들어감 → 1층 문 닫힘 → 1층 불 → 1층 꺼지고 2층 불 → 2층 옆(데크)에 탐정이 스르륵 나타남 → 안내센터로 천천히
    // 오는 길: 그 반대 (데크에서 스르륵 사라짐 → 2층 불 꺼지고 1층 불 → 1층 자동문이 열리며 나옴 → 닫힘)
    // (2층 옆 유리문은 그림이 아주 작아 문 열림 대신 불빛 + 나타나기로 표현)
    IEnumerator ToGuideThroughBuilding()
    {
        yield return WalkNodes(StartNode);                  // 출발 게이트 앞까지
        if (walkAborted) yield break;
        yield return GoIntoGateDoor();                      // 1층 자동문 열림 → 들어가며 사라짐
        if (walkAborted) yield break;
        yield return Tween(DoorTime, t => worldMap.SetGateDoor(1f - t)); // 1층 문 닫힘
        worldMap.ShowGateDoor(false);
        // 1층 불 → 1층 꺼지고 2층 불
        yield return Tween(0.3f, t => worldMap.SetFloorLight(0, t));
        yield return new WaitForSecondsRealtime(0.7f);
        if (!StillWalking()) yield break;
        yield return Tween(0.35f, t => { worldMap.SetFloorLight(0, 1f - t); worldMap.SetFloorLight(1, t); });
        yield return new WaitForSecondsRealtime(0.5f);
        if (!StillWalking()) yield break;
        // 2층 불이 켜진 뒤 바로 데크에 탐정이 스르륵 나타남 (2층 불은 켜 둔 채)
        player.Teleport(worldMap.BuildingExit);
        Sfx.Play(Sfx.Sparkle, 0.3f);
        yield return Tween(0.4f, t => player.SetFade(t, 0.85f + 0.15f * t));
        player.SetFade(1f);
        if (!StillWalking()) yield break;
        yield return WalkPoints(new[] { routeWorld[GuideNode] }, WalkSpeed * GuideWalkSlow);
    }

    /// <summary>안내센터 → 출발 게이트: 데크에서 사라짐 → 2층 불 꺼지고 1층 불 → 1층 자동문으로 나옴 → 문 닫힘</summary>
    IEnumerator FromGuideThroughBuilding()
    {
        worldMap.SetFloorLight(1, 1f);
        yield return WalkPoints(new[] { worldMap.BuildingExit }, WalkSpeed);
        if (walkAborted) yield break;
        yield return Tween(0.35f, t => player.SetFade(1f - t, 1f - 0.15f * t)); // 데크에서 스르륵 사라짐
        yield return Tween(0.35f, t => { worldMap.SetFloorLight(1, 1f - t); worldMap.SetFloorLight(0, t); }); // 2층 → 1층 불
        if (!StillWalking()) yield break;
        // 1층 자동문이 열리고 → 걸어 나옴 → 닫힘
        worldMap.ShowGateDoor(true);
        yield return Tween(DoorTime, t => worldMap.SetGateDoor(t));
        player.Teleport(worldMap.GateInside);
        yield return WalkThroughDoor(worldMap.GateInside, worldMap.GateSill, true);
        if (walkAborted) yield break;
        yield return WalkPoints(new[] { routeWorld[StartNode] }, WalkSpeed);
        if (walkAborted) yield break;
        yield return Tween(DoorTime, t => { worldMap.SetGateDoor(1f - t); worldMap.SetFloorLight(0, 1f - t); });
        worldMap.ShowGateDoor(false);
    }

    /// <summary>
    /// 출발 게이트 자동문으로 들어가기 (안내센터 길 · 4곳 해결 뒤 공용): 문이 열리고 → 문턱까지 → 안으로 걸어가며 작아지고 사라짐.
    /// 문은 열린 채로 둔다 (닫는 건 부른 쪽이 정함).
    /// </summary>
    IEnumerator GoIntoGateDoor()
    {
        worldMap.ShowGateDoor(true);
        Sfx.Play(Sfx.Sparkle, 0.35f);
        yield return Tween(DoorTime, t => worldMap.SetGateDoor(t));
        if (!StillWalking()) yield break;
        yield return WalkPoints(new[] { worldMap.GateSill }, WalkSpeed);
        if (walkAborted) yield break;
        yield return WalkThroughDoor(worldMap.GateSill, worldMap.GateInside, false);
    }

    /// <summary>
    /// 문턱 ↔ 문 안을 천천히 걸으며 서서히 나타나거나(appear) 사라진다. 안쪽일수록 조금 작게(멀어 보이게).
    /// </summary>
    IEnumerator WalkThroughDoor(Vector2 from, Vector2 to, bool appear)
    {
        float total = Mathf.Max(0.001f, Vector2.Distance(from, to));
        bool arrived = false;
        player.WalkPath(new[] { to }, mapRect.width * EnterSpeedRatio, () => arrived = true);
        while (!arrived)
        {
            if (!StillWalking()) yield break;
            float k = Mathf.Clamp01(Vector2.Distance(from, player.transform.position) / total);
            float a = appear ? k : 1f - k;                 // 보이는 정도
            player.SetFade(a, 0.8f + 0.2f * a);
            yield return null;
        }
        player.SetFade(appear ? 1f : 0f, appear ? 1f : 0.8f);
    }

    /// <summary>seconds 동안 0 → 1 을 f 에 넘긴다 (화면 시간과 무관하게)</summary>
    static IEnumerator Tween(float seconds, Action<float> f)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { f(t / seconds); yield return null; }
        f(1f);
    }

    /// <summary>걷기 연출 흔적 지우기: 건널목 차단기 내림 · 열차 다시 달림 · 건물 불 끔 · 자동문 숨김 · 탐정 다시 보이게</summary>
    void ResetWalkScene()
    {
        if (player != null) player.SetFade(1f);
        if (worldMap == null) return;
        worldMap.CrossingHold = false;
        worldMap.SetBarrier(0f);
        worldMap.SetFloorLight(0, 0f);
        worldMap.SetFloorLight(1, 0f);
        worldMap.ShowGateDoor(false);
    }
}
