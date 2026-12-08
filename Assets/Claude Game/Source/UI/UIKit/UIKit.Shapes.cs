using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// UIKit (도형) — 글자·텍스처 대신 막대·원을 조립해 그리는 모양. 방향이 항상 정확하고 색을 바꾸기 쉽다.
//   Train       옆에서 본 기차 (지도·프롤로그 장식)
//   Cloud       점토 구름
//   Arrow       화살표 (0 = 위, 90 = 왼쪽, -90 = 오른쪽, 180 = 아래)
//   StarShape   반짝이 별 · CrossShape  X 표시
//   Halo        인물 뒤 후광 (부드러운 빛 + 천천히 도는 빛줄기 + 숨쉬는 고리 + 반짝이) — 프롤로그 역무원
//   HeroBurst   히어로 등장 (모이는 집중선 + 몸 뒤 세로 역광 + 발밑 충격파) — 프롤로그 "자 출동하자!"
// ─────────────────────────────────────────────────────────────────────────────
public static partial class UIKit
{
    /// <summary>
    /// 히어로 등장 효과 (Halo 의 부드러운 빛과 달리 날카롭고 힘 있는 느낌). 인물보다 먼저 만들어야 뒤에 그려진다.
    ///   center = 인물 몸 가운데 · clear = 인물 둘레에 비워 둘 반지름 (집중선이 인물을 가리지 않게)
    ///   feet = 발밑 위치 (충격파 고리) · rim = 몸 뒤 역광 색
    /// 구성: 바깥에서 인물로 모이는 집중선(살짝 떨림) + 몸 뒤 세로 역광 + 발밑에서 퍼지는 충격파 고리
    /// </summary>
    public static RectTransform HeroBurst(Transform parent, Vector2 center, float clear, Vector2 feet, Color rim)
    {
        var root = Rect(parent, "HeroBurst").Stretch();

        // 1) 집중선: 바깥이 굵고 인물 쪽이 뾰족한 흰 선. 길이·굵기·시작 거리를 조금씩 달리해 손으로 그린 만화 느낌
        var lines = Rect(root, "FocusLines").Place(center, Vector2.zero);
        var rnd = new System.Random(7); // 매번 같은 모양
        const int n = 40;
        for (int i = 0; i < n; i++)
        {
            float ang = i * 360f / n + (float)(rnd.NextDouble() * 6 - 3);
            float start = clear + (float)rnd.NextDouble() * 140f;
            float len = 1100f + (float)rnd.NextDouble() * 300f;
            float width = 22f + (float)rnd.NextDouble() * 46f;
            var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            var l = Img(lines, Color.white.A(0.35f + (float)rnd.NextDouble() * 0.35f), Spike, "Line");
            l.rectTransform.Place(Vector2.zero, new Vector2(len, width));
            l.rectTransform.pivot = new Vector2(0f, 0.5f);   // 뾰족한 끝이 인물 쪽
            l.rectTransform.anchoredPosition = dir * start;
            l.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
        }
        var shake = lines.gameObject.AddComponent<UIPulse>(); shake.amount = 0.025f; shake.speed = 9f; // 긴장감 있는 떨림

        // 2) 몸 뒤 세로 역광: 둥근 후광 대신 인물 실루엣을 따라 위아래로 긴 빛
        var back = Img(root, rim.A(0.9f), Glow, "RimLight");
        back.rectTransform.Place(center, new Vector2(clear * 2.6f, clear * 3.4f));
        var bp = back.gameObject.AddComponent<UIPulse>(); bp.amount = 0.05f; bp.speed = 2.5f;
        Img(root, Color.white.A(0.85f), Glow, "RimCore").rectTransform.Place(center + new Vector2(0, clear * 0.1f), new Vector2(clear * 1.5f, clear * 2.4f));

        // 3) 발밑 충격파: 납작한 고리 두 개가 엇갈려 퍼져 나감
        for (int i = 0; i < 2; i++)
        {
            var ring = Img(root, Color.white.A(0.8f), Ring, "Shockwave");
            ring.rectTransform.Place(feet, new Vector2(clear * 2.2f, clear * 0.5f));
            var rp = ring.gameObject.AddComponent<UIRipple>(); rp.period = 1.8f; rp.offset = i * 0.9f;
        }
        return root;
    }

    /// <summary>
    /// 인물 뒤에서 빛이 퍼져 나오는 후광. 인물보다 먼저 만들어야 인물 뒤에 그려진다.
    ///   center = 빛의 중심 (보통 인물 머리 뒤) · radius = 빛줄기 길이 · tint = 빛 색 (따뜻한 노랑 등)
    /// </summary>
    public static RectTransform Halo(Transform parent, Vector2 center, float radius, Color tint)
    {
        var root = Rect(parent, "Halo").Place(center, Vector2.zero);

        // 1) 화면을 은은하게 밝히는 큰 빛
        Img(root, Color.Lerp(tint, Color.white, 0.6f).A(0.9f), Glow, "WideGlow").rectTransform.Place(Vector2.zero, Vector2.one * radius * 2.4f);

        // 2) 빛줄기: 긴 줄·짧은 줄을 번갈아 둥글게 펼치고, 묶음째 천천히 돌린다
        var rays = Rect(root, "Rays").Place(Vector2.zero, Vector2.zero);
        rays.gameObject.AddComponent<UISpin>().speed = 6f;
        const int n = 16;
        for (int i = 0; i < n; i++)
        {
            bool longRay = i % 2 == 0;
            float len = radius * (longRay ? 1.15f : 0.8f);
            var r = Img(rays, Color.white.A(longRay ? 0.6f : 0.42f), Beam, "Ray");
            r.rectTransform.Place(Vector2.zero, new Vector2(len, len * (longRay ? 0.34f : 0.28f)));
            r.rectTransform.pivot = new Vector2(0f, 0.5f);   // 중심에서 바깥으로 뻗도록
            r.rectTransform.anchoredPosition = Vector2.zero;
            r.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 360f / n);
        }

        // 3) 중심의 밝은 빛 + 숨쉬듯 커졌다 작아지는 고리
        var core = Img(root, Color.Lerp(tint, Color.white, 0.35f), Glow, "CoreGlow");
        core.rectTransform.Place(Vector2.zero, Vector2.one * radius * 1.1f);
        var cp = core.gameObject.AddComponent<UIPulse>(); cp.amount = 0.06f; cp.speed = 2f;
        var ring = Img(root, Color.white.A(0.55f), Ring, "HaloRing");
        ring.rectTransform.Place(Vector2.zero, Vector2.one * radius * 0.62f);
        var rp = ring.gameObject.AddComponent<UIPulse>(); rp.amount = 0.04f; rp.speed = 2f;

        // 4) 주변에서 반짝이는 작은 빛 알갱이
        for (int i = 0; i < 8; i++)
        {
            float ang = (i * 45f + 20f) * Mathf.Deg2Rad;
            float dist = radius * (i % 2 == 0 ? 0.55f : 0.78f);
            var s = Img(root, Color.white, Glow, "Sparkle");
            s.rectTransform.Place(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist, Vector2.one * (i % 2 == 0 ? 46f : 30f));
            s.gameObject.AddComponent<CanvasGroup>();
            var bl = s.gameObject.AddComponent<UIBlink>(); bl.speed = 3f + i * 0.6f; bl.min = 0.1f;
        }
        return root;
    }

    /// <summary>
    /// 코레일 KTX 스타일 고속열차 (로고 없음): 흰 차체 + 유선형 앞머리 + 남색 창문 띠 + 파란 줄무늬 + 대차·바퀴.
    /// faceRight=false면 왼쪽을 향한다. 반환한 RectTransform을 움직이면 열차가 달린다.
    /// </summary>
    public static RectTransform Train(Transform parent, Vector2 pos, float length, float height, bool faceRight = true)
    {
        Color white = new Color(0.97f, 0.98f, 1f);
        Color navy = new Color(0.12f, 0.17f, 0.3f);
        Color blue = new Color(0.04f, 0.33f, 0.68f);
        Color sky = new Color(0.55f, 0.82f, 0.98f);
        Color grey = new Color(0.32f, 0.35f, 0.4f);
        float L = length, h = height;

        var root = Rect(parent, "KTX").Place(pos, new Vector2(L, h));
        if (!faceRight) root.localScale = new Vector3(-1, 1, 1);
        float noseLen = Mathf.Min(h * 1.6f, L * 0.35f);
        float bodyLeft = -L / 2, bodyRight = L / 2 - noseLen * 0.5f;
        float bodyW = bodyRight - bodyLeft, bodyCx = (bodyLeft + bodyRight) / 2;

        // 대차 + 바퀴
        Box(root, grey, new Vector2(0, -h * 0.4f), new Vector2(L * 0.86f, h * 0.14f), h * 0.05f, "Bogie");
        int wheels = Mathf.Max(2, Mathf.RoundToInt(L / (h * 0.9f)));
        for (int i = 0; i < wheels; i++)
        {
            float x = Mathf.Lerp(-L * 0.38f, L * 0.36f, wheels == 1 ? 0.5f : i / (float)(wheels - 1));
            var w = Img(root, new Color(0.15f, 0.15f, 0.18f), Ball, "Wheel");
            w.rectTransform.Place(new Vector2(x, -h * 0.44f), new Vector2(h * 0.2f, h * 0.2f));
        }

        // 차체 + 유선형 앞머리
        var body = Box(root, white, new Vector2(bodyCx, h * 0.02f), new Vector2(bodyW, h * 0.76f), h * 0.18f, "Body");
        var nose = Img(root, white, Ball, "Nose");
        nose.rectTransform.Place(new Vector2(bodyRight, h * -0.02f), new Vector2(noseLen, h * 0.68f));
        Shade(nose, 0.82f);
        // 창문 띠 + 창문
        float bandL = bodyLeft + h * 0.18f, bandR = bodyRight - h * 0.15f;
        Box(root, navy, new Vector2((bandL + bandR) / 2, h * 0.14f), new Vector2(bandR - bandL, h * 0.2f), h * 0.08f, "WindowBand");
        int wins = Mathf.Max(1, Mathf.FloorToInt((bandR - bandL) / (h * 0.42f)));
        for (int i = 0; i < wins; i++)
        {
            float x = Mathf.Lerp(bandL + h * 0.22f, bandR - h * 0.22f, wins == 1 ? 0.5f : i / (float)(wins - 1));
            Box(root, sky, new Vector2(x, h * 0.14f), new Vector2(h * 0.26f, h * 0.13f), h * 0.04f, "Window");
        }
        // 앞 유리창 (앞머리 위쪽)
        var ws = Img(root, navy, Circle, "Windshield");
        ws.rectTransform.Place(new Vector2(bodyRight + noseLen * 0.12f, h * 0.12f), new Vector2(noseLen * 0.46f, h * 0.2f));
        ws.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f);
        // 파란 줄무늬 + 하늘색 가는 선 (차체에서 앞머리까지)
        Box(root, blue, new Vector2(bodyCx + noseLen * 0.15f, -h * 0.12f), new Vector2(bodyW + noseLen * 0.3f, h * 0.09f), h * 0.04f, "Stripe");
        Box(root, sky, new Vector2(bodyCx + noseLen * 0.1f, -h * 0.2f), new Vector2(bodyW + noseLen * 0.2f, h * 0.03f), h * 0.015f, "Line");
        // 출입문
        float doorX = bodyLeft + bodyW * 0.18f;
        var door = Img(root, new Color(0.85f, 0.88f, 0.93f), Rounded, "Door");
        door.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, h * 0.04f);
        door.rectTransform.Place(new Vector2(doorX, h * 0.02f), new Vector2(h * 0.22f, h * 0.6f));
        door.transform.SetSiblingIndex(body.transform.GetSiblingIndex() + 1);
        // 전조등
        var lamp = Img(root, new Color(1f, 0.92f, 0.5f), Circle, "HeadLight");
        lamp.rectTransform.Place(new Vector2(L / 2 - noseLen * 0.18f, -h * 0.14f), new Vector2(h * 0.09f, h * 0.06f));
        // 지붕 위 집전 장치
        Box(root, grey, new Vector2(bodyCx - bodyW * 0.15f, h * 0.44f), new Vector2(h * 0.5f, h * 0.06f), h * 0.02f, "Pantograph");
        return root;
    }

    /// <summary>점토 구름 (시작 화면과 같은 입체 구름)</summary>
    public static RectTransform Cloud(Transform parent, Vector2 pos, float scale)
    {
        var r = Rect(parent, "Cloud").Place(pos, new Vector2(260, 130) * scale);
        var shadow = Img(r, new Color(0.3f, 0.45f, 0.65f, 0.12f), Rounded, "CloudShadow");
        shadow.rectTransform.Place(new Vector2(6, -46) * scale, new Vector2(250, 40) * scale);
        Img(r, Color.white, Ball, "Puff").rectTransform.Place(new Vector2(-70, -12) * scale, new Vector2(110, 110) * scale);
        Img(r, Color.white, Ball, "Puff").rectTransform.Place(new Vector2(70, -14) * scale, new Vector2(100, 100) * scale);
        Img(r, Color.white, Ball, "Puff").rectTransform.Place(new Vector2(0, 14) * scale, new Vector2(150, 150) * scale);
        var bottom = Img(r, Color.white, Clay, "Base");
        bottom.pixelsPerUnitMultiplier = 24f / (40f * scale);
        bottom.rectTransform.Place(new Vector2(0, -30) * scale, new Vector2(240, 80) * scale);
        return r;
    }


    /// <summary>
    /// 화살표 (회전 0 = 위쪽). 텍스처 방향에 영향받지 않도록 막대와 꺾쇠 도형으로 만든다.
    /// angleDeg: 반시계 방향 회전 (-90 = 오른쪽, 90 = 왼쪽, 180 = 아래).
    /// </summary>
    public static Image Arrow(Transform parent, Color c, Vector2 pos, float size, float angleDeg, Color? outline = null)
    {
        var root = Img(parent, new Color(1, 1, 1, 0), null, "Arrow");
        root.rectTransform.Place(pos, new Vector2(size, size));
        root.rectTransform.localRotation = Quaternion.Euler(0, 0, angleDeg);
        root.gameObject.AddComponent<CanvasGroup>(); // 깜빡임 등은 화살표 전체에 적용
        if (outline.HasValue) ArrowShape(root.rectTransform, outline.Value, size, size * 0.07f);
        ArrowShape(root.rectTransform, c, size, 0f);
        return root;
    }

    /// <summary>화살표 몸통 + 꺾쇠 막대 (grow = 테두리용으로 두껍게)</summary>
    static void ArrowShape(RectTransform r, Color c, float s, float grow)
    {
        float t = s * 0.22f + grow * 2f;           // 막대 굵기
        Vector2 apex = new Vector2(0, s * 0.46f);  // 화살 끝 (위쪽)
        // 몸통: 아래에서 위로
        Bar(r, c, new Vector2(0, -s * 0.08f), t, s * 0.84f + grow * 2f, 0f);
        // 꺾쇠: 끝에서 왼쪽 아래 / 오른쪽 아래로 뻗는 두 막대
        float arm = s * 0.52f + grow * 2f;
        float k = 0.7071f * arm * 0.5f;
        Bar(r, c, apex + new Vector2(-k, -k), t, arm, -45f);
        Bar(r, c, apex + new Vector2(k, -k), t, arm, 45f);
    }

    /// <summary>둥근 막대 하나 (가운데·두께·길이·회전)</summary>
    static void Bar(RectTransform parent, Color c, Vector2 center, float thickness, float length, float rot)
    {
        var b = Img(parent, c, Rounded, "Bar");
        b.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, thickness / 2f);
        b.rectTransform.Place(center, new Vector2(thickness, length));
        b.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
    }

    /// <summary>반짝이 별 모양 (글자 대신 도형으로 그림)</summary>
    public static RectTransform StarShape(Transform parent, Color c, Vector2 pos, float size)
    {
        var r = Rect(parent, "Star").Place(pos, new Vector2(size, size));
        Box(r, c, Vector2.zero, new Vector2(size * 0.2f, size), size * 0.1f, "V");
        Box(r, c, Vector2.zero, new Vector2(size, size * 0.2f), size * 0.1f, "H");
        var d1 = Box(r, c, Vector2.zero, new Vector2(size * 0.14f, size * 0.6f), size * 0.07f, "D1");
        d1.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        var d2 = Box(r, c, Vector2.zero, new Vector2(size * 0.14f, size * 0.6f), size * 0.07f, "D2");
        d2.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
        return r;
    }

    /// <summary>X 표시 (도형)</summary>
    public static RectTransform CrossShape(Transform parent, Color c, Vector2 pos, float size)
    {
        var r = Rect(parent, "Cross").Place(pos, new Vector2(size, size));
        var a = Box(r, c, Vector2.zero, new Vector2(size * 0.2f, size), size * 0.1f, "A");
        a.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        var b = Box(r, c, Vector2.zero, new Vector2(size * 0.2f, size), size * 0.1f, "B");
        b.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
        return r;
    }
}
