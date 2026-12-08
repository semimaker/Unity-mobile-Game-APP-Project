using UnityEngine;

// UIKit (스프라이트) — 그림 파일 없이 코드로 만드는 기본 텍스처: 둥근 사각형·원·고리·빛·점토·공.
// 처음 쓸 때 한 번 만들어 두고 재사용한다 (Play 를 다시 시작하면 다시 만듦).
public static partial class UIKit
{
    // ---------------------------------------------------------------- 절차적 스프라이트
    public static Sprite Rounded => rounded != null ? rounded : (rounded = MakeRounded(64, 24));
    public static Sprite Circle => circle != null ? circle : (circle = MakeCircle(128, 0f));
    public static Sprite Ring => ring != null ? ring : (ring = MakeCircle(128, 12f));
    public static Sprite Glow => glow != null ? glow : (glow = MakeGlow(128));
    static Sprite clay, ball;
    /// <summary>점토 느낌 둥근 사각형: 위는 밝고 아래로 갈수록 살짝 어두움 (9-slice)</summary>
    public static Sprite Clay => clay != null ? clay : (clay = MakeClay(64, 24));
    /// <summary>점토 공: 왼쪽 위에서 빛을 받은 입체 원</summary>
    public static Sprite Ball => ball != null ? ball : (ball = MakeBall(256));

    /// <summary>점토 둥근 사각형 텍스처 생성</summary>
    static Sprite MakeClay(int size, int r)
    {
        var t = NewTex(size, size);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255);
                // 가장자리만 살짝 어둡게(둥글게 부푼 느낌). 위아래 음영은 VGradientFx(정점 색)로 처리.
                float edge = Mathf.Clamp01((d - (r - 6f)) / 6f);
                float v = 1f - edge * 0.08f;
                byte l = (byte)(Mathf.Clamp01(v) * 255);
                px[y * size + x] = new Color32(l, l, l, a);
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
            SpriteMeshType.FullRect, new Vector4(r, r, r, r));
    }

    /// <summary>점토 공 텍스처 생성</summary>
    static Sprite MakeBall(int size)
    {
        var t = NewTex(size, size);
        var px = new Color32[size * size];
        float rad = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - rad) / rad, ny = (y + 0.5f - rad) / rad;
                float r2 = nx * nx + ny * ny;
                float a = Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * rad + 0.5f);
                float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - r2));
                // 가운데가 밝고 가장자리가 어두운 대칭 음영 (방향성 빛은 정점 색 + 반사 도형으로)
                float l = Mathf.Clamp01(0.8f + 0.2f * nz);
                // 흰 광택이 색과 섞이도록 밝기만 저장 (Image 색과 곱해짐)
                px[y * size + x] = new Color(l, l, l, a);
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
    }

    static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    /// <summary>둥근 사각형 텍스처 생성 (9-slice)</summary>
    static Sprite MakeRounded(int size, int r)
    {
        var t = NewTex(size, size);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
            SpriteMeshType.FullRect, new Vector4(r, r, r, r));
    }

    /// <summary>원(thickness 0) 또는 고리 텍스처 생성</summary>
    static Sprite MakeCircle(int size, float thickness)
    {
        var t = NewTex(size, size);
        var px = new Color32[size * size];
        float rad = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(rad, rad));
                float a = Mathf.Clamp01(rad - d);
                if (thickness > 0) a *= Mathf.Clamp01(d - (rad - thickness));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
    }

    /// <summary>가운데가 밝고 가장자리로 사라지는 빛 텍스처 생성</summary>
    static Sprite beam;
    /// <summary>빛줄기: 왼쪽 끝(가운데 점)에서 오른쪽으로 갈수록 넓어지며 희미해지는 쐐기 모양. pivot = 왼쪽 가운데</summary>
    public static Sprite Beam => beam != null ? beam : (beam = MakeBeam(256, 128));

    /// <summary>빛줄기 텍스처 생성: 가장자리는 부드럽게, 끝으로 갈수록 투명하게</summary>
    static Sprite MakeBeam(int w, int h)
    {
        var t = NewTex(w, h);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;                       // 0 = 시작점, 1 = 끝
                float v = Mathf.Abs((y + 0.5f) / h * 2f - 1f);  // 0 = 가운데 줄, 1 = 위·아래 끝
                float half = 0.15f + 0.85f * u;                 // 끝으로 갈수록 넓어짐
                float edge = Mathf.Clamp01((half - v) / (half * 0.7f));
                float along = Mathf.Pow(1f - u, 1.4f) * Mathf.Clamp01(u / 0.06f);
                float a = edge * edge * along;
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), 100);
    }

    static Sprite spike;
    /// <summary>집중선: 왼쪽 끝이 바늘처럼 뾰족하고 오른쪽으로 갈수록 굵어지는 삼각형. pivot = 왼쪽 가운데 (뾰족한 끝)</summary>
    public static Sprite Spike => spike != null ? spike : (spike = MakeSpike(256, 64));

    /// <summary>집중선 텍스처 생성: 가장자리는 또렷하게(1~2px만 부드럽게), 뾰족한 끝은 살짝 투명하게</summary>
    static Sprite MakeSpike(int w, int h)
    {
        var t = NewTex(w, h);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dy = Mathf.Abs(y + 0.5f - h / 2f);       // 가운데 줄에서 떨어진 픽셀 수
                float half = u * h / 2f;                       // 끝으로 갈수록 굵어짐
                float a = Mathf.Clamp01(half - dy + 0.5f) * Mathf.Clamp01(u / 0.25f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), 100);
    }

    static Sprite triangle;
    /// <summary>아래를 가리키는 삼각형 (▼, 꼭짓점 = 그림 아래 가운데). 지도에서 장소의 정확한 지점 표시.</summary>
    public static Sprite TriangleDown => triangle != null ? triangle : (triangle = MakeTriangleDown(128));

    /// <summary>▼ 텍스처 생성: 위는 넓고 아래로 갈수록 좁아져 아래 가운데에서 뾰족 (가장자리 부드럽게)</summary>
    static Sprite MakeTriangleDown(int size)
    {
        var t = NewTex(size, size);
        var px = new Color32[size * size];
        float c = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float yy = y + 0.5f;                       // 0 = 아래(꼭짓점) ~ size = 위(밑변)
                float half = yy / size * c;                // 이 높이에서의 반폭
                float a = Mathf.Clamp01(half - Mathf.Abs(x + 0.5f - c) + 0.5f) * Mathf.Clamp01(size - yy + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0f), 100);
    }

    static Sprite MakeGlow(int size)
    {
        var t = NewTex(size, size);
        var px = new Color32[size * size];
        float rad = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(rad, rad)) / rad;
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
    }
}
