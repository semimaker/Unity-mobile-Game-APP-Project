using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WorldMap — 건널목 (디자인 지도 전용).
///   - 경보등: 열차가 달려서 가까이 오면 신호기 빨간 등 두 개가 번갈아 깜빡임 (MapTrain 이 SetCrossingAlarm 을 부름)
///   - 차단기: 지도 그림의 빨강·흰 막대 두 개(북쪽·남쪽)를 오려 낸 그림(MapDeco/Map_Deco_Barrier*.png)으로 바꿔 올려,
///     왼쪽 기둥을 축으로 위로 올라가게 한다 (SetBarrier). 원래 자리는 길 색 메움판(_Patch)으로 덮음.
///   - 탐정이 건너는 동안(CrossingHold) 열차는 정지선(StopLineX) 앞에 멈춘다 (MapTrain).
/// 탐정이 건너는 순서는 MapWalk.CrossRoutine.
/// </summary>
public partial class WorldMap
{
    public const float CrossingX = 1290f;        // 건널목(차도) 가운데 PSD x
    public const float StopLineX = 1205f;        // 열차 맨 앞이 멈추는 곳 (건널목 왼쪽 끝 조금 앞)
    public const float CrossingClearX = 1345f;   // 열차 맨 뒤가 여기를 지나야 건널목이 비었다고 봄
    const float AlarmRange = 420f;               // 열차 어느 칸이든 건널목에서 이 거리 안이면 경보 (PSD 픽셀)
    static readonly Vector2[] LampPx = { new(1182, 600), new(1218, 600) }; // 지도 그림의 건널목 신호기 빨간 등 두 개

    // 차단기: 이름, 그림 자리(PSD x, y, 너비, 높이), 축(왼쪽 기둥 쪽 끝 가운데), 그리는 층
    static readonly (string name, float x, float y, float w, float h, float px, float py, int layer)[] BarrierPx =
    {
        ("BarrierN", 1255, 464, 84, 36, 1258, 476, 2),  // 북쪽 (선로 너머)
        ("BarrierS", 1240, 608, 82, 34, 1244, 621, 5),  // 남쪽 (선로 앞 — 열차보다 앞에 그림)
    };
    const float BarrierUpAngle = 78f;            // 다 올라갔을 때 각도

    readonly List<SpriteRenderer>[] lamps = { new List<SpriteRenderer>(), new List<SpriteRenderer>() };
    readonly List<Transform> barrierPivots = new List<Transform>();

    /// <summary>탐정이 건널목을 건너는 중 — 열차는 정지선 앞에서 멈춘다</summary>
    public bool CrossingHold { get; set; }
    /// <summary>열차가 건널목 위를 지나는 중인지 (이때는 탐정이 기다린다)</summary>
    public bool TrainOnCrossing => train != null && train.OnCrossing;
    /// <summary>열차가 건널목 쪽으로 다가오며 정지선 앞에서 멈추는 중인지 (탐정은 멈출 때까지 기다린다)</summary>
    public bool TrainArriving => train != null && train.Approaching;
    /// <summary>열차가 정지선 앞에 멈춰 기다리는 중인지</summary>
    public bool TrainWaiting => train != null && train.Waiting;
    /// <summary>탐정이 seconds 초 뒤 건널목에 도착할 때 열차도 맞춰 건널목 앞에 오도록 부른다 (MapTrain.ArriveAt)</summary>
    public void SummonTrain(float seconds) { if (train != null) train.ArriveAt(seconds); }
    /// <summary>지금 바로 열차 한 대를 지나가게 한다 (장소 느낌표를 눌렀을 때)</summary>
    public void PassTrainNow() { if (train != null) train.PassNow(); }
    /// <summary>차단기를 움직일 수 있는지 (오려 낸 그림이 있을 때)</summary>
    public bool HasBarriers => barrierPivots.Count > 0;

    /// <summary>건널목 만들기 (BuildDesign 이 부름): 경보등 + 차단기</summary>
    void BuildCrossing()
    {
        CrossingHold = false;
        BuildCrossingLamps();
        BuildBarriers();
    }

    /// <summary>건널목 신호기의 빨간 등 두 개 위에 켜질 불빛 (평소엔 꺼짐, SetCrossingAlarm 으로 번갈아 켬)</summary>
    void BuildCrossingLamps()
    {
        for (int i = 0; i < 2; i++)
        {
            lamps[i].Clear();
            foreach (var (spr, d, col) in new[] { (UIKit.Glow, 46f, new Color(1f, 0.25f, 0.2f, 0.85f)), (UIKit.Circle, 15f, Pal.Hex("FF3B30")) })
            {
                var sr = Blob(root, spr, LampPx[i], d, col, 6, "CrossingLamp" + i);
                sr.gameObject.SetActive(false);
                lamps[i].Add(sr);
            }
        }
    }

    /// <summary>건널목 경보: on 이면 두 등을 phase(0/1)에 따라 번갈아 켠다, 아니면 모두 끔</summary>
    public void SetCrossingAlarm(bool on, int phase)
    {
        for (int i = 0; i < 2; i++)
            foreach (var sr in lamps[i])
                if (sr != null) sr.gameObject.SetActive(on && i == phase);
    }

    /// <summary>열차 칸의 월드 x 가 건널목 경보 범위 안인지</summary>
    public bool NearCrossing(float worldX) => Mathf.Abs(PsdX(worldX) - CrossingX) < AlarmRange;

    /// <summary>차단기 막대 두 개: 메움판(원래 자리 덮기) + 왼쪽 끝을 축으로 도는 막대 그림</summary>
    void BuildBarriers()
    {
        barrierPivots.Clear();
        foreach (var b in BarrierPx)
        {
            var arm = ArtLibrary.ByName("Map_Deco_" + b.name);
            var patch = ArtLibrary.ByName("Map_Deco_" + b.name + "_Patch");
            if (arm == null || patch == null) continue;
            var ps = PlaceSprite(root, patch, new Rect(b.x, b.y, b.w, b.h), 1);
            ps.transform.position += new Vector3(0, 0, -0.0012f);       // 지도 그림·식물 메움판 위
            var pivot = new GameObject("Pivot_" + b.name).transform;
            pivot.SetParent(root, false);
            var p = Px(b.px, b.py);
            pivot.position = new Vector3(p.x, p.y, 0);
            PlaceSprite(pivot, arm, new Rect(b.x, b.y, b.w, b.h), b.layer);
            barrierPivots.Add(pivot);
        }
    }

    /// <summary>차단기 열린 정도 0(내려옴) ~ 1(다 올라감)</summary>
    public void SetBarrier(float open)
    {
        float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open)) * BarrierUpAngle;
        foreach (var p in barrierPivots) if (p != null) p.localRotation = Quaternion.Euler(0, 0, a);
    }
}
