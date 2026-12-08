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
