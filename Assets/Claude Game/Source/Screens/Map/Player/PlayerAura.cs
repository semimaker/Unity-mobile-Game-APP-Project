using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모든 사건을 해결한 탐정 주변에서 뿜어져 나오는 빛 (4곳 해결 뒤 출발 게이트로 갈 때, MapScreen.Gate).
///   - 몸 뒤: 따뜻한 금빛 번짐(숨 쉬듯 커졌다 작아짐) + 빙글빙글 도는 빛줄기 12개 (둥글게 사방으로)
///   - 퍼지는 빛 고리: 몸에서 둥글게 퍼져 나가며 사라지는 고리 3개가 차례로 반복
///   - 몸 앞: 반짝이 가루가 둘레에서 피어올라 사라짐
/// 탐정을 따라다니고, 탐정이 문 안으로 사라지면(SetFade) 빛도 같이 사라진다.
/// </summary>
public class PlayerAura : MonoBehaviour
{
    PlayerController player;
    Transform rays;
    SpriteRenderer halo;
    readonly List<SpriteRenderer> rayParts = new List<SpriteRenderer>();
    readonly List<(Transform t, SpriteRenderer sr, float offset)> rings = new List<(Transform, SpriteRenderer, float)>();
    readonly List<(Transform t, SpriteRenderer sr, Vector3 v, float life)> sparks = new List<(Transform, SpriteRenderer, Vector3, float)>();
    float size, sparkT, age;

    static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
    const int RayCount = 12;
    const float RaySpin = 40f;      // 빛줄기 회전 (도/초)
    const float RingPeriod = 1.4f;  // 빛 고리 하나가 퍼져 사라지는 시간

    /// <summary>탐정 주변에 빛을 켠다 (이미 있으면 그것을 돌려줌)</summary>
    public static PlayerAura Show(PlayerController p)
    {
        if (p == null || p.Body == null) return null;
        var old = FindAnyObjectByType<PlayerAura>();
        if (old != null) return old;
        var aura = new GameObject("PlayerAura").AddComponent<PlayerAura>();
        aura.Build(p);
        return aura;
    }

    /// <summary>빛을 끈다</summary>
    public static void Hide()
    {
        var a = FindAnyObjectByType<PlayerAura>();
        if (a != null) Destroy(a.gameObject);
    }

    /// <summary>빛 부품 만들기: 탐정 키에 맞춘 금빛 번짐 · 빛줄기 12개 · 퍼지는 고리 3개</summary>
    void Build(PlayerController p)
    {
        player = p;
        var b = p.Body.bounds;
        size = Mathf.Max(b.size.x, b.size.y);                      // 탐정 키 정도
        int back = p.Body.sortingOrder - 1;
        halo = Part(transform, UIKit.Glow, size * 2.2f, new Color(Gold.r, Gold.g, Gold.b, 0.7f), back, "Halo");
        rays = new GameObject("Rays").transform;
        rays.SetParent(transform, false);
        for (int i = 0; i < RayCount; i++)
        {
            var r = Part(rays, UIKit.Beam, size * 1.25f, new Color(1f, 0.92f, 0.6f, i % 2 == 0 ? 0.55f : 0.35f), back, "Ray");
            r.transform.localRotation = Quaternion.Euler(0, 0, i * 360f / RayCount);
            r.transform.localScale = new Vector3(r.transform.localScale.x, r.transform.localScale.y * 0.5f, 1f); // 가는 빛줄기
            rayParts.Add(r);
        }
        for (int i = 0; i < 3; i++)
            rings.Add((Part(transform, UIKit.Ring, size, Gold, back, "Ring").transform, null, i / 3f));
        for (int i = 0; i < rings.Count; i++) rings[i] = (rings[i].t, rings[i].t.GetComponent<SpriteRenderer>(), rings[i].offset);
        Sfx.Play(Sfx.Sparkle, 0.6f);
        LateUpdate();
    }

    /// <summary>스프라이트 하나 (지름 d, 월드 단위)</summary>
    static SpriteRenderer Part(Transform parent, Sprite spr, float d, Color c, int order, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        float s = d / (spr.rect.width / spr.pixelsPerUnit);
        go.transform.localScale = new Vector3(s, s, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.color = c;
        sr.sortingOrder = order;
        return sr;
    }

    void LateUpdate()
    {
        if (player == null || player.Body == null) { Destroy(gameObject); return; }
        float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
        age += dt;
        float a = player.Alpha * Mathf.Clamp01(age / 0.5f);           // 처음 0.5초 동안 켜짐 · 탐정과 함께 사라짐
        var c = player.Body.bounds.center;
        transform.position = new Vector3(c.x, c.y, player.transform.position.z + 0.01f);

        // 금빛 번짐: 숨 쉬듯
        float breath = 1f + 0.08f * Mathf.Sin(now * 3f);
        halo.transform.localScale = Vector3.one * (size * 2.2f / (UIKit.Glow.rect.width / UIKit.Glow.pixelsPerUnit)) * breath;
        SetA(halo, 0.7f * a);
        // 빛줄기: 빙글빙글 + 번갈아 반짝
        rays.localRotation = Quaternion.Euler(0, 0, now * RaySpin);
        for (int i = 0; i < rayParts.Count; i++)
            SetA(rayParts[i], (i % 2 == 0 ? 0.55f : 0.35f) * (0.7f + 0.3f * Mathf.Sin(now * 4f + i)) * a);
        // 빛 고리: 몸 크기에서 2.6배까지 퍼지며 사라짐
        float unit = UIKit.Ring.rect.width / UIKit.Ring.pixelsPerUnit;
        foreach (var r in rings)
        {
            float k = Mathf.Repeat(now / RingPeriod + r.offset, 1f);
            r.t.localScale = Vector3.one * size * Mathf.Lerp(0.8f, 2.6f, k) / unit;
            SetA(r.sr, 0.8f * (1f - k) * (1f - k) * a);
        }
        // 반짝이 가루: 둘레에서 피어올라 사라짐
        if ((sparkT -= dt) <= 0f && a > 0.05f)
        {
            sparkT = 0.07f;
            var ang = Random.Range(0f, Mathf.PI * 2f);
            var s = Part(transform, UIKit.Circle, size * Random.Range(0.05f, 0.09f), new Color(1f, 0.97f, 0.75f, 1f), player.Body.sortingOrder + 1, "Spark");
            s.transform.position = transform.position + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.9f, 0) * size * Random.Range(0.45f, 0.7f);
            sparks.Add((s.transform, s, new Vector3(Mathf.Cos(ang) * 0.15f, 0.5f, 0) * size, 0.9f));
        }
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            var p = sparks[i];
            p.life -= dt;
            if (p.t == null || p.life <= 0f) { if (p.t != null) Destroy(p.t.gameObject); sparks.RemoveAt(i); continue; }
            p.t.position += p.v * dt;
            SetA(p.sr, Mathf.Clamp01(p.life / 0.5f) * a);
            sparks[i] = p;
        }
    }

    /// <summary>색은 그대로 두고 투명도만 바꾼다</summary>
    static void SetA(SpriteRenderer sr, float a)
    {
        if (sr == null) return;
        var c = sr.color; c.a = a; sr.color = c;
    }
}
