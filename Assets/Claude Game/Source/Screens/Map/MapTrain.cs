using UnityEngine;

/// <summary>
/// 지도 위를 지나가는 열차 (WorldMap.Design 이 만든다).
/// 평소에는 나오지 않고, 장소 느낌표를 누를 때마다 한 대씩(PassNow · 건널목 길이면 ArriveAt) → 왼쪽 역 건물 안쪽 선로에서 나와 오른쪽 지도 밖으로 달려간다 (항상 왼쪽 → 오른쪽).
///   - 역 건물 쪽에서는 건물 벽 뒤에서 쑥 나오고(WorldMap 의 가림 마스크), 오른쪽 지도 끝에서는 서서히 사라진다.
///   - 건널목 근처를 달리는 동안 경보등이 번갈아 깜빡이고 "땡땡" 소리.
///   - 탐정이 건널목을 건너는 중이면(WorldMap.CrossingHold) 건널목 앞 정지선에서 천천히 멈췄다가, 건너고 나면 다시 출발.
///     이미 건널목 위를 지나는 중이면 멈추지 않고 지나간다 (OnCrossing — 탐정이 기다림).
///   - 안전 교육 열차: 탐정이 건널목을 지나는 길을 걸으면 도착 시각에 맞춰 열차를 불러(ArriveAt) 정지선 앞에 세운다.
/// 지도 화면이 열려 있을 때만 움직인다 (미니게임 중에는 멈추고 소리도 없음).
/// </summary>
public class MapTrain : MonoBehaviour
{
    WorldMap map;
    Transform[] cars;
    SpriteRenderer[][] parts;
    float[][] baseAlpha;
    float fromX, toX, speed, x, wait, curSpeed;
    bool running;
    float blinkT, bellT;   // 경보등 번갈아 깜빡임 · 땡땡 소리 다시 울리기까지
    int phase;
    bool alarm;

    /// <summary>지금 달리는 중(지도 위에 있음)인지</summary>
    public bool Running => running;
    /// <summary>열차 칸들 (바람 계산용)</summary>
    public Transform[] Cars => cars;
    /// <summary>달리는 방향: 항상 오른쪽(+1)</summary>
    public float Dir => 1f;
    /// <summary>지금 속도 / 원래 속도 (멈춤 0 ~ 1) — 멈춰 있으면 바람도 없다</summary>
    public float SpeedFactor => speed > 0f ? curSpeed / speed : 0f;

    /// <summary>열차 맨 앞(오른쪽 끝) PSD x</summary>
    float Front => x + (cars.Length - 1) * WorldMap.CarPitch + WorldMap.CarHalf;
    /// <summary>열차 맨 뒤(왼쪽 끝) PSD x</summary>
    float Rear => x - WorldMap.CarHalf;
    /// <summary>열차가 건널목 위(정지선을 넘어 건널목을 다 빠져나가기 전)에 있는지 — 이때는 탐정이 기다린다</summary>
    public bool OnCrossing => running && Front > WorldMap.StopLineX + 1f && Rear < WorldMap.CrossingClearX;
    /// <summary>정지선 앞 가까이(지도에 보이는 구간)에서 아직 달리며 다가오는 중인지</summary>
    public bool Approaching => running && curSpeed > 1f && Front <= WorldMap.StopLineX + 1f && Front > WorldMap.StopLineX - 900f;
    /// <summary>정지선 앞에 멈춰 서 있는지</summary>
    public bool Waiting => running && curSpeed <= 1f && Front <= WorldMap.StopLineX + 1f && Front > WorldMap.StopLineX - 40f;

    /// <summary>map = 위치 계산 · cars = 칸들 · fromPx(왼쪽 출발)→toPx(오른쪽 끝) = 첫 칸(맨 왼쪽) PSD x 범위 · speedPx = 초당 PSD 픽셀</summary>
    public void Setup(WorldMap worldMap, Transform[] trainCars, float fromPx, float toPx, float speedPx)
    {
        map = worldMap; cars = trainCars; fromX = fromPx; toX = toPx; speed = speedPx;
        parts = new SpriteRenderer[cars.Length][];
        baseAlpha = new float[cars.Length][];
        for (int i = 0; i < cars.Length; i++)
        {
            parts[i] = cars[i].GetComponentsInChildren<SpriteRenderer>(true);
            baseAlpha[i] = new float[parts[i].Length];
            for (int j = 0; j < parts[i].Length; j++) baseAlpha[i][j] = parts[i][j].color.a;
        }
        wait = float.PositiveInfinity; // 저절로 나오지 않음 — 느낌표를 누르면 나옴
    }

    void Update()
    {
        if (map == null) return;
        if (!GameManager.MapShown) { SetAlarm(false); curSpeed = 0f; return; }
        float dt = Time.unscaledDeltaTime;
        if (!running)
        {
            curSpeed = 0f;
            if ((wait -= dt) > 0f) return;
            running = true;
            x = fromX;
            curSpeed = speed;
            if (summoned) { summoned = false; Sfx.Play(Sfx.Train, 0.35f); } // 탐정을 위해 부른 열차: 덜컹덜컹 소리와 함께 출발
        }
        // 탐정이 건널목을 건너는 중이면 정지선 앞에서 서서히 멈춤 (이미 정지선을 넘었으면 그대로 지나감)
        float target = speed, accel = speed * 1.6f;              // 가속·감속 (PSD 픽셀/초²)
        bool braking = map.CrossingHold && Front <= WorldMap.StopLineX + 1f;
        if (braking) // 남은 거리 안에 꼭 멈출 수 있는 속도 (v = √(2·a·d))
            target = Mathf.Min(speed, Mathf.Sqrt(2f * accel * Mathf.Max(0f, WorldMap.StopLineX - Front)));
        curSpeed = Mathf.MoveTowards(curSpeed, target, accel * dt);
        x += curSpeed * dt;
        if (braking && Front > WorldMap.StopLineX) { x -= Front - WorldMap.StopLineX; curSpeed = 0f; } // 정지선에 딱 멈춤

        Vector2 p = map.TrainPos(x);
        transform.position = new Vector3(p.x, p.y, transform.position.z);
        if (x >= toX)
        {
            running = false;
            wait = nextWait >= 0f ? nextWait : float.PositiveInfinity;   // 불러 둔 열차가 있으면 곧바로 다음 열차, 없으면 다시 부를 때까지 쉼
            nextWait = -1f;
        }
        UpdateAlarm(dt);
    }

    // ------------------------------------------------------------ 건널목 안전 교육용 열차 부르기
    bool summoned;          // 지금 기다리는 다음 열차가 탐정을 위해 부른 열차인지
    float nextWait = -1f;   // 지금 열차가 지도를 빠져나간 뒤 다음 열차까지 (음수 = 다시 부를 때까지 안 나옴)

    /// <summary>출발부터 정지선에 멈추기까지 걸리는 시간 (초, 끝에서 서서히 멈추는 시간 포함)</summary>
    float TimeToStopLine => (WorldMap.StopLineX - (fromX + (cars.Length - 1) * WorldMap.CarPitch + WorldMap.CarHalf)) / speed + 0.6f;

    /// <summary>
    /// 지금 바로 열차 한 대를 지나가게 한다 (장소 느낌표를 누를 때, MapWorld.GoToSpot).
    /// 쉬는 중이면 곧바로 출발, 이미 달리는 중이면 빠져나간 뒤 곧바로 다음 열차.
    /// </summary>
    public void PassNow()
    {
        if (!running) { wait = 0f; summoned = true; }
        else if (nextWait < 0f) nextWait = 0.3f;
    }

    /// <summary>
    /// 탐정이 seconds 초 뒤 건널목 차단기 앞에 도착할 때, 열차도 그때 맞춰 건널목 앞(정지선)에 도착하도록 출발시킨다
    /// (MapWalk 가 건널목을 지나는 길을 걷기 시작할 때 부름 — 열차는 CrossingHold 로 정지선에 멈춰 기다린다).
    ///   - 쉬는 중이면: 출발 시각을 앞당김
    ///   - 이미 정지선 앞을 달리는 중이면: 그대로 와서 멈춤
    ///   - 이미 건널목을 지났으면: 빠져나간 뒤 곧바로 다음 열차를 보냄
    /// </summary>
    public void ArriveAt(float seconds)
    {
        if (!running)
        {
            wait = Mathf.Max(0f, seconds - TimeToStopLine);
            summoned = true;
        }
        else if (Front > WorldMap.StopLineX + 1f)
        {
            nextWait = 0.3f;
            summoned = true;
        }
    }

    /// <summary>
    /// 열차가 달리면서(멈춰 있지 않을 때) 건널목 근처면 경보: 0.5초마다 등을 번갈아 켜고, 땡땡 소리를 이어서 울린다.
    /// 탐정이 건너려고 열차를 세웠을 때는 경보를 끈다 (차단기가 올라가 있는 동안 경보가 울리면 헷갈림).
    /// </summary>
    void UpdateAlarm(float dt)
    {
        bool near = false;
        if (running && curSpeed > speed * 0.2f && !map.CrossingHold)
            foreach (var c in cars)
                if (map.NearCrossing(c.position.x) && map.TrainAlpha(c.position.x) > 0.05f) { near = true; break; }
        if (!near) { SetAlarm(false); return; }
        if (!alarm) { alarm = true; blinkT = 0f; bellT = 0f; phase = 0; }
        if ((blinkT -= dt) <= 0f) { blinkT = 0.5f; phase = 1 - phase; map.SetCrossingAlarm(true, phase); }
        if ((bellT -= dt) <= 0f) { bellT = 1.7f; Sfx.Play(Sfx.Bell, 0.18f); }
    }

    /// <summary>경보 켜짐/꺼짐 상태만 바꾼다 (끌 때는 두 등을 모두 끔)</summary>
    void SetAlarm(bool on)
    {
        if (alarm == on) return;
        alarm = on;
        if (!on) map.SetCrossingAlarm(false, 0);
    }

    /// <summary>
    /// 투명도는 매 프레임 마지막에 맞춘다 — 지도 색을 다시 칠할 때(WorldMap.SetTint) 쉬고 있는 열차가 잠깐 보이지 않도록.
    /// </summary>
    void LateUpdate()
    {
        if (map == null) return;
        if (!running) { SetAlpha(-1, 0f); return; }
        for (int i = 0; i < cars.Length; i++) SetAlpha(i, map.TrainAlpha(cars[i].position.x));
    }

    /// <summary>칸 i 의 투명도 (i = -1 이면 모든 칸). 색은 그대로 두고 투명도만 바꾼다.</summary>
    void SetAlpha(int i, float a)
    {
        for (int c = 0; c < cars.Length; c++)
        {
            if (i >= 0 && c != i) continue;
            for (int j = 0; j < parts[c].Length; j++)
            {
                if (parts[c][j] == null) continue;
                var col = parts[c][j].color;
                col.a = baseAlpha[c][j] * a;
                parts[c][j].color = col;
            }
        }
    }
}
