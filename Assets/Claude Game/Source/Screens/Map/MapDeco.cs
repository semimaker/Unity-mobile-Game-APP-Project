using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 지도 장식의 움직임 (WorldMap.Deco 가 만들고 등록한다). 지도 화면이 열려 있을 때만 움직인다.
///   - 식물: 평소 살랑살랑 · 열차가 가까이 지나가면 바람 방향으로 크게 흔들림 · 누르면 젤리처럼 통통 + 잎/꽃잎이 날림
///   - 가로등: 꺼져 있다가 가끔 깜빡깜빡 켜지고, 몇 초 뒤 스르륵 꺼짐
///   - 경광등: 붉은 빛줄기 2개가 빙글빙글 돌고, 빛이 앞을 비출 때마다 번쩍
/// 색(지도 처음 밝기 → 원래 색 · 꺼진 비상벨)은 WorldMap 이 정하므로, 여기서는 투명도만 바꾼다.
/// </summary>
public class MapDeco : MonoBehaviour
{
    public enum Kind { Tree, Bush, Flower }

    class Plant
    {
        public Transform pivot; public SpriteRenderer sr; public Kind kind;
        public float height, phase, wobble, wobbleT, sway;
    }
    class Lamp { public SpriteRenderer glow, bulb; public float baseGlow, baseBulb, t, level; public int state; }
    class Beacon { public Transform rotor; public SpriteRenderer halo; public SpriteRenderer[] beams; public float baseHalo, baseBeam, angle; }

    WorldMap map;
    readonly List<Plant> plants = new List<Plant>();
    readonly List<Lamp> lamps = new List<Lamp>();
    readonly List<Beacon> beacons = new List<Beacon>();
    readonly List<(Transform t, SpriteRenderer sr, Vector3 v, float life)> bits = new List<(Transform, SpriteRenderer, Vector3, float)>();

    // 흔들림 세기 (도)
    const float IdleSway = 1.2f;       // 평소 살랑살랑
    const float WindSway = 9f;         // 열차 바람이 가장 셀 때
    const float TapSway = 14f;         // 눌렀을 때 첫 흔들림
    const float BeaconSpeed = 260f;    // 경광등 빛줄기 회전 (도/초)

    /// <summary>지도 연결 (바람 세기·방향을 물어볼 곳)</summary>
    public void Setup(WorldMap worldMap) => map = worldMap;

    /// <summary>화단 청소 로봇들 (누르기를 식물보다 먼저 넘겨줌 — 이 파일 아래 MapRobots)</summary>
    public MapRobots robots;

    /// <summary>흔들릴 식물 등록: pivot = 밑동 축, height = 그림 높이(잎 날림 크기 계산용)</summary>
    public void AddPlant(Transform pivot, SpriteRenderer sr, Kind kind, float height) =>
        plants.Add(new Plant { pivot = pivot, sr = sr, kind = kind, height = height, phase = Random.Range(0f, 10f) });

    /// <summary>가로등 등록: 번짐·전구 (처음엔 꺼 두고, 몇 초 뒤 첫 깜빡임)</summary>
    public void AddLamp(SpriteRenderer glow, SpriteRenderer bulb)
    {
        var l = new Lamp { glow = glow, bulb = bulb, baseGlow = glow.color.a, baseBulb = bulb.color.a, t = Random.Range(1.5f, 6f) };
        lamps.Add(l);
        SetA(glow, 0f); SetA(bulb, 0f);
    }

    /// <summary>경광등 등록: rotor = 빛줄기를 돌리는 축, n = 사이렌 번호(셋이 같은 각도로 돌지 않게 시작 각도를 다르게)</summary>
    public void AddBeacon(Transform rotor, SpriteRenderer halo, SpriteRenderer[] beams, int n) =>
        beacons.Add(new Beacon { rotor = rotor, halo = halo, beams = beams, baseHalo = halo.color.a, baseBeam = beams[0].color.a, angle = n * 120f });

    void Update()
    {
        if (map == null || !GameManager.MapShown) return;
        float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
        HandleTap();
        UpdatePlants(dt, now);
        UpdateLamps(dt);
        UpdateBeacons(dt);
        UpdateBits(dt);
    }

    // ------------------------------------------------------------ 식물
    void UpdatePlants(float dt, float now)
    {
        float dir = map.TrainDir;
        foreach (var p in plants)
        {
            if (p.pivot == null) continue;
            float k = p.kind == Kind.Tree ? 1f : p.kind == Kind.Bush ? 0.7f : 1.3f;   // 꽃은 가볍게 더 흔들림
            float wind = map.TrainWind(p.pivot.position);
            // 바람: 열차 방향으로 기울면서(-dir: 오른쪽으로 불면 시계 방향) 빠르게 파르르
            float target = -dir * wind * WindSway * k * (0.75f + 0.25f * Mathf.Sin(now * 9f + p.phase));
            p.sway = Mathf.Lerp(p.sway, target, 1f - Mathf.Exp(-dt * 4f));
            float idle = Mathf.Sin(now * (1.3f + 0.2f * k) + p.phase) * IdleSway * k;
            // 눌렀을 때: 점점 줄어드는 출렁임
            float tap = 0f, squash = 0f;
            if (p.wobbleT > 0f)
            {
                p.wobbleT = Mathf.Max(0f, p.wobbleT - dt);
                float e = p.wobbleT / 1.1f;
                tap = Mathf.Sin((1.1f - p.wobbleT) * 22f) * TapSway * e * e * k;
                squash = Mathf.Sin((1.1f - p.wobbleT) * 26f) * 0.12f * e * e;
            }
            p.pivot.localRotation = Quaternion.Euler(0, 0, idle + p.sway + tap);
            p.pivot.localScale = new Vector3(1f - squash, 1f + squash, 1f);
        }
    }

    /// <summary>화면을 누르면: 버튼이 아닌 곳이고 식물 그림 위면 그 식물이 통통 (가장 앞의 하나)</summary>
    void HandleTap()
    {
        var ptr = Pointer.current;
        if (ptr == null || !ptr.press.wasPressedThisFrame) return;
        if (GameManager.I.PopupOpen) return;
        Vector2 screen = ptr.position.ReadValue();
        if (OverButton(screen)) return;
        var cam = Camera.main;
        if (cam == null) return;
        Vector2 w = cam.ScreenToWorldPoint(screen);
        if (robots != null && robots.TryTap(w)) return; // 로봇을 눌렀으면 안전 수칙 말하기 (식물보다 먼저)
        Plant best = null;
        foreach (var p in plants)
        {
            if (p.sr == null || !p.sr.bounds.Contains(new Vector3(w.x, w.y, p.sr.bounds.center.z))) continue;
            if (best == null || p.pivot.position.y < best.pivot.position.y) best = p; // 아래쪽(앞)에 있는 것
        }
        if (best == null) return;
        best.wobbleT = 1.1f;
        Sfx.Play(best.kind == Kind.Flower ? Sfx.Sparkle : Sfx.Click, 0.3f);
        Burst(best);
    }

    /// <summary>누른 곳에 버튼(느낌표·삼각형·메뉴 등)이 있는지</summary>
    static bool OverButton(Vector2 screen)
    {
        var es = EventSystem.current;
        if (es == null) return false;
        var hits = new List<RaycastResult>();
        es.RaycastAll(new PointerEventData(es) { position = screen }, hits);
        foreach (var h in hits)
            if (h.gameObject.GetComponentInParent<UnityEngine.UI.Selectable>() != null || h.gameObject.GetComponentInParent<Clickable>() != null)
                return true;
        return false;
    }

    /// <summary>잎(나무·덤불) 또는 꽃잎(꽃) 몇 장이 위로 톡 튀어 날아가며 사라진다</summary>
    void Burst(Plant p)
    {
        int n = p.kind == Kind.Flower ? 5 : 6;
        Vector3 top = p.sr.bounds.center + new Vector3(0, p.sr.bounds.extents.y * 0.5f, 0);
        Color c = p.kind == Kind.Flower ? new Color(1f, 1f, 1f, 1f) : new Color(0.55f, 0.68f, 0.38f, 1f);
        if (p.kind == Kind.Flower) c *= p.sr.color;
        float u = p.height * 0.09f;
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Leaf");
            go.transform.SetParent(transform, false);
            go.transform.position = top + new Vector3(Random.Range(-1f, 1f) * u * 2f, Random.Range(-0.5f, 0.5f) * u, -0.05f);
            go.transform.localScale = Vector3.one * u / (UIKit.Circle.rect.width / UIKit.Circle.pixelsPerUnit) * Random.Range(0.6f, 1f);
            go.transform.localScale = new Vector3(go.transform.localScale.x, go.transform.localScale.y * 0.6f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = UIKit.Circle;
            sr.color = c;
            sr.sortingOrder = p.sr.sortingOrder + 6;
            var v = new Vector3(Random.Range(-1f, 1f) * u * 5f, Random.Range(3f, 6f) * u, 0);
            bits.Add((go.transform, sr, v, 0.9f));
        }
    }

    /// <summary>날아가는 잎·꽃잎: 위로 톡 튄 뒤 천천히 떨어지며 돌고 사라짐</summary>
    void UpdateBits(float dt)
    {
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i];
            if (b.t == null) { bits.RemoveAt(i); continue; }
            b.life -= dt;
            b.v += new Vector3(0, -b.v.magnitude * 1.6f * dt, 0);            // 천천히 떨어짐
            b.t.position += b.v * dt;
            b.t.Rotate(0, 0, 360f * dt);
            var c = b.sr.color; c.a = Mathf.Clamp01(b.life / 0.4f); b.sr.color = c;
            if (b.life <= 0f) { Destroy(b.t.gameObject); bits.RemoveAt(i); continue; }
            bits[i] = b;
        }
    }

    // ------------------------------------------------------------ 가로등
    // state: 0 꺼짐(기다림) → 1 깜빡이며 켜지는 중 → 2 켜짐 → 3 스르륵 꺼지는 중
    void UpdateLamps(float dt)
    {
        foreach (var l in lamps)
        {
            if (l.glow == null) continue;
            l.t -= dt;
            switch (l.state)
            {
                case 0: l.level = 0f; if (l.t <= 0f) { l.state = 1; l.t = 0.6f; } break;
                case 1: l.level = Mathf.Repeat(l.t, 0.2f) > 0.1f ? 1f : 0.25f; if (l.t <= 0f) { l.state = 2; l.t = Random.Range(3f, 6f); } break;
                case 2: l.level = 1f; if (l.t <= 0f) { l.state = 3; l.t = 0.8f; } break;
                default: l.level = Mathf.Clamp01(l.t / 0.8f); if (l.t <= 0f) { l.state = 0; l.t = Random.Range(4f, 9f); } break;
            }
            SetA(l.glow, l.baseGlow * l.level);
            SetA(l.bulb, l.baseBulb * l.level);
        }
    }

    // ------------------------------------------------------------ 경광등
    void UpdateBeacons(float dt)
    {
        foreach (var b in beacons)
        {
            if (b.rotor == null) continue;
            b.angle = Mathf.Repeat(b.angle + BeaconSpeed * dt, 360f);
            b.rotor.localRotation = Quaternion.Euler(0, 0, b.angle);
            // 빛줄기가 앞(아래쪽 = 보는 사람 쪽)을 향할 때 가장 밝게 번쩍
            float face = Mathf.Max(Mathf.Cos((b.angle + 90f) * Mathf.Deg2Rad), Mathf.Cos((b.angle - 90f) * Mathf.Deg2Rad));
            float flash = Mathf.Pow(Mathf.Clamp01(face), 6f);
            if (b.halo != null) SetA(b.halo, b.baseHalo * (0.25f + 0.75f * flash));
            foreach (var s in b.beams) if (s != null) SetA(s, b.baseBeam * (0.6f + 0.4f * flash));
        }
    }

    /// <summary>색은 그대로 두고 투명도만 바꾼다</summary>
    static void SetA(SpriteRenderer sr, float a)
    {
        if (sr == null) return;
        var c = sr.color; c.a = a; sr.color = c;
    }
}


// ============================================================ 화단 청소 + 안전 수칙 교육 로봇
/// <summary>
/// 역 지도 바깥 뜰(화단)을 서성이며 청소하는 귀여운 로봇들 (WorldMap.Deco 가 만들고 MapDeco 가 누르기를 넘겨준다).
///   · 평소: 뜰 안의 화단 자리(path)를 골라 통통 걸어가서, 도착하면 대걸레로 싹싹 청소(먼지가 폴폴) → 다음 자리로.
///   · 누르면: 깡총 뛰고, 머리 위 말풍선으로 철도 안전 수칙을 하나 골라 말한다 ("철도를 이용할 때에는 ~해야 돼!").
///     같은 말이 연달아 나오지 않게 수칙을 섞어서 차례로 꺼낸다 (로봇 여러 대가 같은 주머니를 씀).
///   · 그림: Map_CleanerRobot.png (원본 Cleaner Robot.png 를 지도 스티커 풍으로 다듬은 것 — 흰 테두리 · 볼터치). 왼쪽을 보는 그림.
///   · 색(지도 밝기)은 WorldMap 이 정하므로 여기서는 위치·회전·크기·좌우만 바꾼다.
/// </summary>
public class MapRobots : MonoBehaviour
{
    static readonly string[] Rules =
    {
        "노란 안전선 뒤에서\n열차를 기다려야 돼!",
        "역 안에서는 뛰지 않고\n천천히 걸어야 돼!",
        "내리는 사람이 먼저 내린 뒤에\n타야 돼!",
        "열차와 승강장 사이 틈을\n조심해야 돼!",
        "에스컬레이터에서는\n손잡이를 꼭 잡아야 돼!",
        "건널목 경보가 울리면\n멈춰서 기다려야 돼!",
        "선로 안으로는\n절대 들어가지 않아야 돼!",
        "열차 문이 닫힐 때는\n뛰어들지 않아야 돼!",
        "보호자의 손을\n꼭 잡고 다녀야 돼!",
        "승강장에서는\n공놀이를 하지 않아야 돼!",
        "출입문에 기대거나\n손을 대지 않아야 돼!",
        "위험한 걸 보면\n역무원에게 바로 알려야 돼!",
    };
    const string RuleHead = "철도를 이용할 때에는";

    const float WalkSpeedPx = 46f;     // 걷는 속도 (PSD 픽셀/초)
    const float TalkTime = 4.5f;       // 말풍선이 떠 있는 시간
    static readonly Color[] DustCols = { new Color(1f, 1f, 1f, 0.9f), new Color(1f, 0.95f, 0.7f, 0.9f), new Color(0.85f, 0.95f, 0.8f, 0.9f) };

    class Robot
    {
        public Transform root, body;
        public SpriteRenderer sr;
        public Vector2[] path;
        public int wp = -1, state;     // state 0 걷기 · 1 청소 · 2 말하기
        public float timer, animT, phase, dustT, hopT;
        public RectTransform bubble;
        public float bubbleLeft;
        public RectTransform tag;      // 발밑 이름표 "안전 로봇" + 머리 위 "청결 유지중!" (지도 UI 층)
        public RectTransform hint;
    }

    readonly List<Robot> robots = new List<Robot>();
    readonly List<(Transform t, SpriteRenderer sr, Vector3 v, float life, float max, Color c)> dust =
        new List<(Transform, SpriteRenderer, Vector3, float, float, Color)>();
    System.Func<float, float> zOf;     // 월드 y → 그리기 깊이 (아래쪽일수록 앞, 식물과 같은 규칙)
    float height, speed;               // 로봇 키 · 걷는 속도 (월드)
    readonly List<int> bag = new List<int>();

    /// <summary>zOfWorldY = 깊이 계산, robotHeight = 로봇 키(월드), pxPerUnit = PSD 픽셀 1개의 월드 길이</summary>
    public void Setup(System.Func<float, float> zOfWorldY, float robotHeight, float pxLen)
    {
        zOf = zOfWorldY;
        height = robotHeight;
        speed = WalkSpeedPx * pxLen;
    }

    /// <summary>로봇 한 대: body = 그림(흔들림용 자식), path = 뜰 안 화단 자리들(월드)</summary>
    public void AddRobot(Transform root, Transform body, SpriteRenderer sr, Vector2[] path)
    {
        var r = new Robot { root = root, body = body, sr = sr, path = path, phase = Random.Range(0f, 10f) };
        r.wp = Random.Range(0, path.Length);
        Vector2 p = path[r.wp];
        root.position = new Vector3(p.x, p.y, zOf(p.y));
        r.state = 1;                                   // 처음엔 제자리 청소부터
        r.timer = Random.Range(1f, 3f);
        robots.Add(r);
    }

    void Update()
    {
        bool shown = GameManager.MapShown;
        foreach (var r in robots)
        {
            if (r.bubble != null) r.bubble.gameObject.SetActive(shown);
            if (r.tag != null) r.tag.gameObject.SetActive(shown);
            if (r.hint != null) r.hint.gameObject.SetActive(shown && r.state != 2 && r.bubble == null); // 말하는 중엔 숨김
        }
        if (!shown) return;
        float dt = Time.unscaledDeltaTime;
        foreach (var r in robots) if (r.root != null) Step(r, dt);
        UpdateDust(dt);
    }

    void LateUpdate()
    {
        if (!GameManager.MapShown) return;
        foreach (var r in robots) { PlaceBubble(r, Time.unscaledDeltaTime); PlaceTags(r); }
    }

    /// <summary>
    /// 로봇 UI: 발밑 이름표 "안전 로봇"(흰 알약 + 하늘색 점) · 머리 위 "오늘도 깨끗한 도시 청결 유지중!" 작은 말풍선(통통).
    /// 지도 UI 층(MapTalkLayer)에 처음 한 번 만들고, 매 프레임 로봇을 따라간다.
    /// </summary>
    void PlaceTags(Robot r)
    {
        if (r.sr == null || GameManager.I == null) return;
        if (r.tag == null)
        {
            var layer = GameManager.I.MapTalkLayer();
            if (layer == null) return;
            r.tag = UIKit.Rect(layer, "RobotTag").Place(Vector2.zero, new Vector2(128, 36));
            var pill = DS.Flat(r.tag, Color.white, Vector2.zero, new Vector2(128, 36), 18, "Pill");
            UIKit.AddOutline(pill, Pal.Hex("E6D5C4"), new Vector2(2, -3));
            UIKit.Dot(r.tag, Pal.Hex("7EC8E3"), new Vector2(-46, 0), 14, "Icon");
            DS.T(r.tag, "안전 로봇", 20, DS.Brown, new Vector2(10, 0), new Vector2(100, 32));

            r.hint = UIKit.Rect(layer, "RobotHint").Place(Vector2.zero, new Vector2(196, 64));
            var tail = DS.Flat(r.hint, Pal.Hex("FFD166"), new Vector2(0, -28), new Vector2(18, 18), 3, "Tail");
            tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            DS.Flat(r.hint, Pal.Hex("FFD166"), Vector2.zero, new Vector2(196, 64), 22, "Box");
            DS.T(r.hint, "오늘도 깨끗한 도시\n청결 유지중!", 19, DS.Brown, Vector2.zero, new Vector2(188, 60));
            var bob = r.hint.Add<UIBob>(); bob.amp = 5f; bob.speed = 4f; bob.phase = r.phase;
            foreach (var g in r.tag.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
            foreach (var g in r.hint.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        }
        var lay = r.tag.parent as RectTransform;
        var feet = GameManager.I.MapWorldToLayer(lay, r.root.position);
        r.tag.anchoredPosition = feet + new Vector2(0, -22);
        // 머리 위 힌트: UIBob 이 anchoredPosition 을 덮어쓰므로 부모(빈 자리표)를 옮긴다
        if (r.hint.parent == lay)
        {
            var holder = UIKit.Rect(lay, "RobotHintHolder").Place(Vector2.zero, Vector2.zero);
            r.hint.SetParent(holder, false);
            r.hint.anchoredPosition = Vector2.zero;
        }
        var head = GameManager.I.MapWorldToLayer(lay, new Vector2(r.root.position.x, r.sr.bounds.max.y));
        ((RectTransform)r.hint.parent).anchoredPosition = head + new Vector2(0, 42);
    }

    /// <summary>지도를 다시 그려 로봇이 없어지면 UI 층에 남은 말풍선도 지운다</summary>
    void OnDestroy()
    {
        foreach (var r in robots)
        {
            if (r.bubble != null) Destroy(r.bubble.gameObject);
            if (r.tag != null) Destroy(r.tag.gameObject);
            if (r.hint != null) Destroy(r.hint.parent.gameObject);
        }
    }

    // ------------------------------------------------------------ 움직임
    void Step(Robot r, float dt)
    {
        r.animT += dt;
        float t = r.animT + r.phase;
        float bob = 0f, rot = 0f, sx = 0f;

        if (r.state == 0) // 걷기: 통통 + 살짝 갸웃
        {
            Vector2 pos = r.root.position, goal = r.path[r.wp];
            Vector2 next = Vector2.MoveTowards(pos, goal, speed * dt);
            r.root.position = new Vector3(next.x, next.y, zOf(next.y));
            if (Mathf.Abs(goal.x - pos.x) > 0.0001f) r.sr.flipX = goal.x > pos.x; // 그림은 왼쪽을 봄 → 오른쪽으로 갈 땐 뒤집기
            bob = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.06f;
            rot = Mathf.Sin(t * 9f) * 3f;
            if ((next - goal).sqrMagnitude < 1e-8f) { r.state = 1; r.timer = Random.Range(2.5f, 4.5f); }
        }
        else if (r.state == 1) // 청소: 대걸레를 앞뒤로 싹싹 + 먼지 폴폴
        {
            float face = r.sr.flipX ? 1f : -1f;
            sx = Mathf.Sin(t * 11f) * 0.05f * face;
            rot = Mathf.Sin(t * 11f) * 4f * -face;
            bob = Mathf.Abs(Mathf.Sin(t * 11f)) * 0.015f;
            if ((r.dustT -= dt) <= 0f) { r.dustT = 0.22f; Dust(r, face); }
            if ((r.timer -= dt) <= 0f) NextSpot(r);
        }
        else // 말하기: 깡총 뛴 뒤 신나게 몸을 좌우로
        {
            bob = Mathf.Abs(Mathf.Sin(t * 5f)) * 0.03f;
            rot = Mathf.Sin(t * 5f) * 5f;
            if ((r.timer -= dt) <= 0f) { r.state = 0; if (r.wp < 0) NextSpot(r); }
        }

        // 깡총 (누른 직후 0.45초): 위로 뛰고 내려오며 납작
        float hop = 0f, squash = 0f;
        if (r.hopT > 0f)
        {
            r.hopT = Mathf.Max(0f, r.hopT - dt);
            float k = 1f - r.hopT / 0.45f;
            hop = Mathf.Sin(k * Mathf.PI) * 0.22f;
            squash = Mathf.Sin(k * Mathf.PI * 2f) * 0.08f;
        }
        r.body.localPosition = new Vector3(sx * height, (bob + hop) * height, 0f);
        r.body.localRotation = Quaternion.Euler(0, 0, rot);
        r.body.localScale = new Vector3(1f + squash, 1f - squash, 1f);
    }

    /// <summary>다음 화단 자리 고르기 (방금 자리 말고)</summary>
    void NextSpot(Robot r)
    {
        int n = r.path.Length, next = r.wp;
        if (n > 1) while (next == r.wp) next = Random.Range(0, n);
        r.wp = Mathf.Max(0, next);
        r.state = 0;
    }

    /// <summary>대걸레 쪽 바닥에서 먼지 한 톨 (위로 폴폴 떠오르며 사라짐)</summary>
    void Dust(Robot r, float face)
    {
        var go = new GameObject("RobotDust");
        go.transform.SetParent(transform, false);
        Vector3 p = r.root.position + new Vector3(face * height * 0.36f + Random.Range(-0.04f, 0.04f) * height, height * 0.03f, -0.0001f);
        go.transform.position = p;
        float s = height * Random.Range(0.06f, 0.1f) / (UIKit.Circle.rect.width / UIKit.Circle.pixelsPerUnit);
        go.transform.localScale = new Vector3(s, s, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = UIKit.Circle;
        var c = DustCols[Random.Range(0, DustCols.Length)];
        sr.color = c;
        sr.sortingOrder = r.sr.sortingOrder;
        var v = new Vector3(face * Random.Range(0.05f, 0.25f), Random.Range(0.25f, 0.45f), 0f) * height;
        float life = Random.Range(0.5f, 0.8f);
        dust.Add((go.transform, sr, v, life, life, c));
    }

    void UpdateDust(float dt)
    {
        for (int i = dust.Count - 1; i >= 0; i--)
        {
            var d = dust[i];
            d.life -= dt;
            if (d.t == null || d.life <= 0f) { if (d.t != null) Destroy(d.t.gameObject); dust.RemoveAt(i); continue; }
            d.t.position += d.v * dt;
            d.t.localScale *= 1f + dt * 0.8f;
            var c = d.c; c.a *= d.life / d.max;
            d.sr.color = c;
            dust[i] = d;
        }
    }

    // ------------------------------------------------------------ 누르기 · 말풍선
    /// <summary>MapDeco.HandleTap 이 부름: 누른 곳(월드)에 로봇이 있으면 수칙을 말하고 true</summary>
    public bool TryTap(Vector2 w)
    {
        Robot best = null;
        foreach (var r in robots)
        {
            if (r.sr == null) continue;
            var b = r.sr.bounds;
            // 그림 테두리 안쪽 가운데 부분만 (투명한 가장자리를 눌러도 반응하지 않게 조금 좁힘)
            b.Expand(new Vector3(-b.size.x * 0.2f, -b.size.y * 0.1f, 0f));
            if (!b.Contains(new Vector3(w.x, w.y, b.center.z))) continue;
            if (best == null || r.root.position.y < best.root.position.y) best = r; // 아래쪽(앞)에 있는 것
        }
        if (best == null) return false;
        Talk(best);
        return true;
    }

    /// <summary>수칙 하나를 섞인 순서대로 꺼낸다 (모두 쓰면 다시 섞음, 방금 말과 연달아 같지 않게)</summary>
    string NextRule()
    {
        if (bag.Count == 0)
        {
            for (int i = 0; i < Rules.Length; i++) bag.Add(i);
            for (int i = bag.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
        }
        int k = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        return Rules[k];
    }

    void Talk(Robot r)
    {
        r.state = 2;
        r.timer = TalkTime;
        r.hopT = 0.45f;
        Sfx.Play(Sfx.Talk, 0.4f);
        Sfx.Play(Sfx.Sparkle, 0.25f);
        string rule = NextRule();

        if (r.bubble != null) Destroy(r.bubble.gameObject);
        r.bubble = null;
        var layer = GameManager.I != null ? GameManager.I.MapTalkLayer() : null;
        if (layer == null) { GameManager.I?.Say(RuleHead + " " + rule.Replace("\n", " ")); return; }

        // 말풍선: 흰 둥근 상자 + 꼬리 + 파란 머리말 한 줄 + 수칙 두 줄
        const int fs = 26;
        int longest = RuleHead.Length;
        foreach (var line in rule.Split('\n')) longest = Mathf.Max(longest, line.Length);
        float w = Mathf.Clamp(longest * fs * 0.95f + 56f, 300f, 560f);
        const float h = 132f;
        var root = UIKit.Rect(layer, "RobotTalk").Place(Vector2.zero, new Vector2(w, h));
        var tail = DS.Flat(root, Color.white, new Vector2(0, -h / 2f + 2f), new Vector2(22, 22), 4, "Tail");
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.AddOutline(tail, Pal.Hex("E6D5C4"), new Vector2(2, -3));
        var box = DS.Flat(root, Color.white, Vector2.zero, new Vector2(w, h), 30, "Bubble");
        UIKit.AddOutline(box, Pal.Hex("E6D5C4"), new Vector2(3, -4));
        DS.T(root, RuleHead, fs - 2, Pal.Hex("5B8FC7"), new Vector2(0, 38), new Vector2(w - 30, 34));
        DS.T(root, rule, fs, DS.Brown, new Vector2(0, -14), new Vector2(w - 30, 74)).lineSpacing = 1.1f;
        foreach (var g in root.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        r.bubble = root;
        r.bubbleLeft = TalkTime;
        PlaceBubble(r, 0f);
        GameManager.I.StartCoroutine(UIKit.PopIn(root, 0.25f));
    }

    /// <summary>말풍선을 로봇 머리 위에 붙여 따라가게 하고, 시간이 다 되면 스르륵 사라지게</summary>
    void PlaceBubble(Robot r, float dt)
    {
        if (r.bubble == null) return;
        r.bubbleLeft -= dt;
        if (r.bubbleLeft <= 0f || r.sr == null) { Destroy(r.bubble.gameObject); r.bubble = null; return; }
        var layer = r.bubble.parent as RectTransform;
        var head = new Vector2(r.root.position.x, r.sr.bounds.max.y);
        var p = GameManager.I.MapWorldToLayer(layer, head);
        r.bubble.anchoredPosition = p + new Vector2(0, r.bubble.sizeDelta.y / 2f + 14f);
        var cg = r.bubble.GetComponent<CanvasGroup>();
        if (cg == null) cg = r.bubble.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = Mathf.Clamp01(r.bubbleLeft / 0.4f);
    }
}