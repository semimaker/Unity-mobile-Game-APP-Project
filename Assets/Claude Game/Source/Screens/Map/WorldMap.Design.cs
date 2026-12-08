using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WorldMap — 디자인 지도(Game/Main Page/Map_Smart.psd)를 레이어 단위로 월드에 깐다. (그림 한 장 통째로 붙이지 않음)
///   bg_Map        바탕 (지도 영역 전체)
///   img_Map       역·승강장·선로·건널목이 그려진 지도 그림
///   SirenN_img_Light / SirenN_img_Glow   장소를 알리는 사이렌 — 불빛(Glow)은 깜빡이고, 해결한 장소는 불이 꺼진다 — 돔은 어둡게 남음 (SetSirens)
///   + 지나가는 입체 열차 (BuildTrain · BuildCar, 움직임은 MapTrain.cs): 역 건물 안에서 나와 오른쪽 지도 밖으로
///   + 건널목 경보등·차단기 (WorldMap.Crossing.cs) · 흔들리는 나무·꽃·가로등·경광등 (WorldMap.Deco.cs)
///   + 승강장 지붕 가림판 (Map_PlatformRoofFront.png): 열차가 지붕 뒤로 지나가게
///   + 출발 게이트 자동문 (WorldMap.Gate.cs)
/// 위치·크기는 PSD 좌표 그대로: 지도 영역(16:9) = PSD 캔버스(1920×1080).
/// 화면 위에 고정되는 버튼·탐정·말풍선은 여기서 그리지 않는다 (MapScreen 이 UI 로 올림 — IsWorldLayer 로 구분).
/// </summary>
public partial class WorldMap
{
    /// <summary>사이렌 번호(1~3) → 그 사이렌의 불빛 그림들</summary>
    readonly Dictionary<int, List<SpriteRenderer>> sirens = new Dictionary<int, List<SpriteRenderer>>();

    /// <summary>월드에 까는 레이어인지 (바탕·지도 그림·사이렌). 나머지는 화면 UI.</summary>
    public static bool IsWorldLayer(string name) => name == "bg_Map" || name == "img_Map" || name.StartsWith("Siren");

    /// <summary>디자인 지도를 (다시) 깐다. 그림이 바뀐 뒤 다시 불러도 된다.</summary>
    public void BuildDesign(DesignLayers design)
    {
        for (int i = root.childCount - 1; i >= 0; i--) Object.Destroy(root.GetChild(i).gameObject);
        parts.Clear();
        sirens.Clear();
        foreach (var it in design.Items)
        {
            if (!it.Visible || !IsWorldLayer(it.Name)) continue;
            var spr = design.Sprite(it.Name);
            if (spr == null) continue;
            var go = new GameObject(it.Name);
            go.transform.SetParent(root, false);
            var p = W((it.X + it.W / 2f) / 1920f, (it.Y + it.H / 2f) / 1080f); // PSD 가운데 → 지도 좌표
            go.transform.position = new Vector3(p.x, p.y, 0);
            go.transform.localScale = new Vector3(
                map.width * it.W / 1920f / (spr.rect.width / spr.pixelsPerUnit),
                map.height * it.H / 1080f / (spr.rect.height / spr.pixelsPerUnit), 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            // 그리는 순서: 바탕 0 · 지도 1 · (열차 2~4 · 지붕 가림판 5) · 사이렌 6 · 불빛 7
            int layer = it.Name == "bg_Map" ? 0 : it.Name == "img_Map" ? 1 : it.Name.EndsWith("_Glow") ? 7 : 6;
            Add(sr, Color.white, layer);
            if (it.Name.StartsWith("Siren"))
            {
                int n = it.Name.Length > 5 && char.IsDigit(it.Name[5]) ? it.Name[5] - '0' : 0; // "Siren1_…" → 1
                if (!sirens.TryGetValue(n, out var list)) sirens[n] = list = new List<SpriteRenderer>();
                list.Add(sr);
                if (it.Name.EndsWith("_Glow")) { var b = go.AddComponent<SpriteBlink>(); b.speed = 5f + n; }
            }
        }
        BuildTrain();
        BuildRoofFront();
        BuildCrossing();   // 건널목 경보등 · 차단기 (WorldMap.Crossing)
        BuildGateDoor();   // 출발 게이트 자동문 · 건물 불빛 (WorldMap.Gate — 평소 숨김/꺼짐)
        BuildDeco();       // 흔들리는 나무·꽃 · 가로등 · 응급벨 경광등 (WorldMap.Deco — 사이렌 다음에 만들어야 함)
    }

    /// <summary>꺼진 비상벨 돔의 색 (빨간 돔에 곱함 → 불 꺼진 어두운 빨강)</summary>
    static readonly Color SirenOffColor = new Color(0.72f, 0.6f, 0.6f);

    /// <summary>경광등 돔의 실제 월드 범위. 해결 후 불이 꺼져도 같은 범위를 반환한다.</summary>
    public bool TryGetSirenBounds(int number, out Bounds bounds)
    {
        bounds = default;
        if (!sirens.TryGetValue(number, out var lights)) return false;
        foreach (var sr in lights)
        {
            if (sr == null || !sr.name.EndsWith("_Light")) continue;
            bounds = sr.bounds;
            return true;
        }
        return false;
    }

    /// <summary>
    /// 비상벨 켜기/끄기 — on(사이렌 번호) 가 false 면 그 장소 사건을 해결한 것: 불을 끈다.
    ///   켜짐: 빨간 돔(_Light) + 깜빡이는 빛(_Glow) + 경광등 빛줄기·번짐(WorldMap.Deco)
    ///   꺼짐: 돔은 제자리에 남기고 어둡게, 빛·경광등은 모두 끔
    /// </summary>
    public void SetSirens(System.Func<int, bool> on)
    {
        foreach (var kv in sirens)
        {
            bool lit = on(kv.Key);
            foreach (var sr in kv.Value)
            {
                if (sr == null) continue;
                if (sr.name.EndsWith("_Light")) { SetPartColor(sr, lit ? Color.white : SirenOffColor); sr.gameObject.SetActive(true); }
                else sr.gameObject.SetActive(lit);
            }
        }
    }

    // ------------------------------------------------------------ 지나가는 열차
    // 선로 중심선 (PSD 좌표): y = TrackY0 + TrackSlope × (x − TrackX0). 지도 그림의 선로를 재서 맞춘 값.
    const float TrackX0 = 487f, TrackY0 = 424f, TrackSlope = 0.146f;
    const float CarLen = 170f, CarH = 60f, CarGap = 8f; // 한 칸 크기 (PSD 픽셀) — 지붕 윗면까지 포함한 높이
    public const float CarPitch = CarLen + CarGap, CarHalf = CarLen / 2f;
    const int Cars = 3;
    const float TrainSpeedPx = 330f;                    // 초당 PSD 픽셀 (지도를 지나가는 데 약 4~5초)
    // 왼쪽: 역 건물(탑) 벽 뒤에서 선로가 나오는 곳 — 이보다 왼쪽은 가림 마스크로 안 보임 (건물 안에서 쑥 나옴)
    const float TrainEmergeX = 470f;
    // 오른쪽: 지도 끝에서 서서히 사라지는 구간 (PSD x)
    const float RightOut = 1500f, RightIn = 1400f;

    MapTrain train;

    /// <summary>선로 위 PSD x 의 월드 위치</summary>
    Vector2 OnTrack(float x) => Px(x, TrackY0 + TrackSlope * (x - TrackX0));

    // 열차 색 — 지도 그림(파스텔 · 푸른 회색 지붕 · 크림색 건물)에 맞춘 색
    static readonly Color TrainLine = Pal.Hex("6B7F99");    // 둘레 선
    static readonly Color TrainBody = Pal.Hex("FBF8F3");    // 옆면
    static readonly Color TrainShade = Pal.Hex("E9E2D8");   // 옆면 아래쪽 그늘
    static readonly Color TrainRoof = Pal.Hex("DCE5EE");    // 지붕 윗면 (빛을 받아 밝음)
    static readonly Color TrainCrease = Pal.Hex("AFC0D2");  // 지붕과 옆면이 꺾이는 모서리
    static readonly Color TrainGlass = Pal.Hex("5E7896");   // 창문
    static readonly Color TrainStripe = Pal.Hex("5B8FC7");  // 파란 띠
    static readonly Color TrainAccent = Pal.Hex("F2A35E");  // 주황 가는 띠 (지도 벤치 색)
    static readonly Color TrainUnder = Pal.Hex("56637A");   // 바닥 기계
    static readonly Color TrainWheel = Pal.Hex("39414F");   // 바퀴 대차

    /// <summary>
    /// 3량 열차를 만들어 선로를 따라 지나가게 한다 (MapTrain — 장소 느낌표를 누를 때마다 한 대).
    /// 위에서 비스듬히 내려다본 입체 모양: 밝은 지붕 윗면 + 꺾이는 모서리 + 옆면(창문·문·띠) + 어두운 바닥·바퀴 + 땅 그림자.
    /// 선로 기울기만큼 기울어 있고, 양쪽 끝 칸에 앞 유리·전조등이 있다.
    /// 왼쪽 역 건물 안에서 나와 오른쪽 지도 밖으로 달린다 (MapTrain — 항상 왼쪽 → 오른쪽).
    /// </summary>
    void BuildTrain()
    {
        var t = new GameObject("Train").transform;
        t.SetParent(root, false);
        Vector2 a = OnTrack(0f), b = OnTrack(100f);
        t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg); // 선로 기울기
        var cars = new Transform[Cars];
        for (int c = 0; c < Cars; c++)
        {
            var car = new GameObject("Car" + c).transform;
            car.SetParent(t, false);
            car.localPosition = new Vector3(c * PxLen(CarPitch), 0, 0); // 뒤칸일수록 오른쪽
            BuildCar(car, c == 0 ? -1 : c == Cars - 1 ? 1 : 0, c < Cars - 1, -1); // 승객 없이 기차만 지나감
            cars[c] = car;
        }
        BuildTrainMask(t);
        train = t.gameObject.AddComponent<MapTrain>();
        // 출발: 모든 칸이 건물 벽 뒤(마스크 밖) · 끝: 모든 칸이 오른쪽 지도 밖
        train.Setup(this, cars, TrainEmergeX - CarHalf - (Cars - 1) * CarPitch - 20f, RightOut + CarHalf + 20f, TrainSpeedPx);
    }

    /// <summary>
    /// 가림 마스크: 역 건물 벽(TrainEmergeX)보다 오른쪽만 열차가 보이게 한다 → 열차가 건물 안 선로에서 쑥 나오는 모습.
    /// (흰 네모 스프라이트로 만든 SpriteMask. 열차 그림만 이 마스크를 따른다)
    /// </summary>
    void BuildTrainMask(Transform t)
    {
        var tex = Texture2D.whiteTexture;
        var spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, 0.5f), tex.width); // 1×1 유닛, 왼쪽 가운데 기준
        var go = new GameObject("TrainMask");
        go.transform.SetParent(root, false);
        var p = Px(TrainEmergeX, 540f);
        go.transform.position = new Vector3(p.x, p.y, 0);
        go.transform.localScale = new Vector3(PxLen(1920f), PxLen(1080f), 1f);
        go.AddComponent<SpriteMask>().sprite = spr;
        foreach (var sr in t.GetComponentsInChildren<SpriteRenderer>(true)) sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
    }

    /// <summary>
    /// 열차 한 칸 (칸 가운데 기준, PSD 픽셀 단위로 적음 · 위가 +y). 아래에서 위 순서로 겹쳐 그린다.
    /// nose = 앞 유리가 붙는 끝 (-1 왼쪽 · 1 오른쪽 · 0 없음), link = 다음 칸과 잇는 연결부,
    /// rider = 이 칸 지붕 끝에 걸터앉는 탐정 (고르지 않은 탐정 중 몇 번째, -1 = 없음 · 아래 BuildRoofRiders)
    /// </summary>
    void BuildCar(Transform car, int nose, bool link, int rider = -1)
    {
        int n = 0; // 같은 층 안에서 겹치는 순서 (클수록 위)
        void P(float x, float y, float w, float h, float r, Color col, int layer = 3) =>
            Piece(car, new Vector2(PxLen(x), PxLen(y)), new Vector2(PxLen(w), PxLen(h)), PxLen(r), col, layer, n++);
        float L = CarLen, hl = CarLen / 2f;

        P(5, -31, L + 6, 20, 10, new Color(0.24f, 0.2f, 0.16f, 0.2f), 2);    // 땅 그림자 (오른쪽 아래로 살짝)
        if (link) P(hl + CarGap / 2f, -4, CarGap + 10, 32, 3, TrainUnder);  // 칸 사이 연결부
        P(-L * 0.3f, -29, 36, 12, 5, TrainWheel);                            // 바퀴 대차 (앞·뒤)
        P(L * 0.3f, -29, 36, 12, 5, TrainWheel);
        P(0, 0, L + 4, CarH + 4, 17, TrainLine);                             // 둘레 선
        P(0, -22, L - 4, 14, 7, TrainUnder);                                 // 바닥 기계
        P(0, -4, L - 4, 34, 9, TrainBody);                                   // 옆면
        P(0, -15, L - 4, 10, 4, TrainShade);                                 // 옆면 아래 그늘
        P(0, -12, L - 4, 5, 2, TrainStripe);                                 // 파란 띠
        P(0, -16.5f, L - 4, 2, 1, TrainAccent);                              // 주황 가는 띠
        foreach (float x in new[] { -60f, -32f, 32f, 60f })                  // 창문 + 유리 반사
        {
            P(x, 2, 22, 13, 3, TrainGlass);
            P(x - 5, 3, 4, 10, 2, new Color(1f, 1f, 1f, 0.4f));
        }
        P(0, -2, 20, 27, 3, TrainCrease);                                    // 가운데 문
        P(0, 4, 13, 11, 2, TrainGlass);
        P(0, 14, L - 4, 5, 2, TrainCrease);                                  // 지붕 모서리 (꺾이는 곳)
        P(0, 22, L - 10, 15, 7, TrainRoof);                                  // 지붕 윗면
        P(0, 26, L - 36, 3, 1.5f, new Color(1f, 1f, 1f, 0.7f));              // 지붕 빛 받은 줄
        foreach (float x in rider >= 0 ? new[] { -52f } : new[] { -40f, 40f }) // 지붕 위 냉방기 (탐정이 앉는 칸은 뒤쪽 하나만)
        {
            P(x, 21, 30, 9, 3, Pal.Hex("B9C5D2"));
            P(x, 23.5f, 26, 2.5f, 1, Pal.Hex("E8EEF4"));
        }
        if (nose != 0)
        {
            float s = nose;
            P(s * (hl - 9), 1, 12, 24, 4, TrainGlass);                          // 앞 유리
            P(s * (hl - 11), 4, 3, 14, 1.5f, new Color(1f, 1f, 1f, 0.45f));
            P(s * (hl - 6), -14, 6, 5, 2.5f, Pal.Hex("FFE7A0"), 4);             // 전조등
        }
        if (rider >= 0) n = BuildRoofRiders(car, n, rider);                 // 지붕 끝에 걸터앉아 신나게 가는 탐정 (이 파일 아래 BuildRoofRiders)
    }

    /// <summary>열차 지붕에 걸터앉은 탐정들 (칸마다 하나, 건널목 인사 연출에 씀)</summary>
    public MapTrainRiders[] TrainRiders => train != null ? train.GetComponentsInChildren<MapTrainRiders>() : new MapTrainRiders[0];

    /// <summary>MapTrain 이 부름: 앞칸 PSD x → 월드 위치</summary>
    public Vector2 TrainPos(float x) => OnTrack(x);

    /// <summary>MapTrain 이 부름: 칸의 월드 x → 보이는 정도 (오른쪽 지도 끝에서 0. 왼쪽 건물 쪽은 마스크가 가림)</summary>
    public float TrainAlpha(float worldX) => Mathf.Clamp01((RightOut - PsdX(worldX)) / (RightOut - RightIn));

    /// <summary>
    /// 역 쪽 승강장 지붕 가림판 (Map_PlatformRoofFront.png — 지도 그림에서 지붕만 오려 낸 것, PSD 700,462 · 322×128).
    /// 지붕이 선로보다 앞에 있어서, 열차가 지붕 뒤로 지나가게 열차 위에 덮는다. 지도 그림이 바뀌면 다시 오려야 한다.
    /// </summary>
    void BuildRoofFront()
    {
        var spr = ArtLibrary.ByName("Map_PlatformRoofFront");
        if (spr == null) return;
        var go = new GameObject("PlatformRoofFront");
        go.transform.SetParent(root, false);
        var p = Px(700f + 322f / 2f, 462f + 128f / 2f);
        go.transform.position = new Vector3(p.x, p.y, 0);
        go.transform.localScale = new Vector3(PxLen(322f) / (spr.rect.width / spr.pixelsPerUnit), PxLen(128f) / (spr.rect.height / spr.pixelsPerUnit), 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        Add(sr, Color.white, 5);
    }
}

// ============================================================ 열차 지붕 끝에 걸터앉아 가는 시민 (칸마다 한 명)
/// <summary>
/// 지도 열차 맨 뒤·맨 앞 칸 지붕 끝(옆면과 꺾이는 모서리)에 시민 캐릭터가 한 명씩 걸터앉아, 달리는 열차와 함께 신나게 간다.
///   · 그림: Game/Citizen 의 CH_3(여자아이) · CH_6(남자아이) — 에디터가 풀어 둔 레이어(ArtLayers/CH_n)를 조립한다.
///   · 다리 레이어(_Leg_L/R)는 엉덩이(다리 위 끝)를 축으로 달랑달랑, 나머지(머리·몸·팔)는 지붕 모서리에 앉은 윗몸. (휴대폰 레이어는 뺌)
///   · 움직임은 MapTrainRiders: 다리 달랑달랑 · 덜컹덜컹 통통 · 바람에 몸이 살짝 뒤로 · 번갈아 "와아!" (다리 번쩍 + 별) · 바람 줄 · 건널목 인사.
/// 좌표는 칸 가운데 기준 PSD 픽셀 (BuildCar 와 같음: 지붕 모서리 y 14, 옆면 −21~13). 그리는 순서(stack)는 BuildCar 에서 이어 받는다.
/// </summary>
public partial class WorldMap
{
    const float RiderFullH = 100f;                          // 사람 전체 키 (PSD 픽셀) — 윗몸 + 늘어뜨린 다리 (칸마다 한 명, 크게)
    const float RiderSeatY = 14f;                           // 엉덩이가 걸치는 곳 = 지붕과 옆면이 꺾이는 모서리
    const float RiderX = 14f;                               // 칸 가운데에서 살짝 앞(오른쪽 = 진행 방향)
    static readonly string[] RiderCitizen = { "CH_3", "CH_6" }; // 맨 뒤 칸 · 맨 앞 칸에 타는 시민
    static readonly Color RiderBack = new Color(0.30f, 0.36f, 0.48f, 0.35f); // 뒤 그림자 (밝은 열차 위에서도 또렷하게)
    static readonly Color RiderStar = Pal.Hex("FFD966");
    static readonly Color RiderWind = new Color(1f, 1f, 1f, 0.75f);

    /// <summary>칸 지붕 모서리에 시민 한 명을 걸터앉힌다 (바람 줄 → 그림자 → 다리·윗몸 → 별). 반환 = 다음 stack 번호.</summary>
    int BuildRoofRiders(Transform car, int n, int slot)
    {
        string psd = RiderCitizen[Mathf.Clamp(slot, 0, RiderCitizen.Length - 1)];
        var d = DesignLayers.Load(psd);
        if (d == null) { Debug.LogWarning($"[지도 열차] {psd} 레이어가 없어 지붕 위 승객을 그리지 않습니다 (ArtLayers/{psd})"); return n; }

        // 쓸 레이어 (보이는 것만, 휴대폰 제외) · 전체 범위 · 엉덩이 높이(= 다리 위 끝)
        var items = new System.Collections.Generic.List<DesignLayers.Item>();
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, hip = float.MaxValue;
        foreach (var it in d.Items)
        {
            if (!it.Visible || it.Name.Contains("_Phone")) continue;
            items.Add(it);
            minX = Mathf.Min(minX, it.X); maxX = Mathf.Max(maxX, it.X + it.W);
            minY = Mathf.Min(minY, it.Y); maxY = Mathf.Max(maxY, it.Y + it.H);
            if (it.Name.Contains("_Leg")) hip = Mathf.Min(hip, it.Y);
        }
        if (items.Count == 0) return n;
        float totalH = maxY - minY, midX = (minX + maxX) / 2f;
        if (hip == float.MaxValue) hip = minY + totalH * 0.68f;
        hip += 4f;                                                   // 다리 위 끝이 몸에 살짝 묻히도록
        float upperH = RiderFullH * (hip - minY) / totalH;           // 윗몸 높이 (PSD 픽셀)

        Transform P(float x, float y, float w, float h, float r, Color col)
        {
            int before = car.childCount;
            Piece(car, PxV(x, y), PxV(w, h), PxLen(r), col, 3, n++);
            return car.GetChild(before);
        }
        float px = RiderX;
        // 뒤(왼쪽)로 흩날리는 바람 줄 두 개 · 몸 뒤 옅은 그림자
        var winds = new[]
        {
            P(px - 24, RiderSeatY + upperH * 0.75f, 14, 2.2f, 1.1f, RiderWind),
            P(px - 28, RiderSeatY + upperH * 0.4f, 10, 2.2f, 1.1f, RiderWind),
        };
        P(px + 2, RiderSeatY + upperH * 0.45f, RiderFullH * 0.62f, upperH * 0.95f, RiderFullH * 0.25f, RiderBack);

        // 사람 = 엉덩이 자리(루트) + 윗몸 묶음 + 다리 묶음 (둘 다 축 = 엉덩이). 레이어 1px = PxLen(RiderFullH)/totalH
        var root = new GameObject("RoofRider_" + psd).transform;
        root.SetParent(car, false);
        root.localPosition = new Vector3(PxLen(px), PxLen(RiderSeatY), -0.0005f * n++);
        float g = PxLen(RiderFullH) * 100f / totalH;                 // 레이어 그림 = 100 px/유닛
        var upper = new GameObject("Upper").transform;
        upper.SetParent(root, false);
        upper.localScale = new Vector3(g, g, 1f);
        var legs = new GameObject("Legs").transform;
        legs.SetParent(root, false);
        legs.localPosition = new Vector3(0f, 0f, 0.0002f);           // 다리는 윗몸보다 뒤 (몸이 다리 위 끝을 덮음)
        legs.localScale = new Vector3(g, g, 1f);
        SpriteRenderer head = null;
        for (int i = 0; i < items.Count; i++)                         // PSD 레이어 순서 = 뒤 → 앞
        {
            var it = items[i];
            bool leg = it.Name.Contains("_Leg");
            var go = new GameObject(it.Name);
            go.transform.SetParent(leg ? legs : upper, false);
            float cx = it.X + it.W / 2f, cy = it.Y + it.H / 2f;
            go.transform.localPosition = new Vector3((cx - midX) / 100f, (hip - cy) / 100f, -0.00001f * i);
            var sr = Add(go.AddComponent<SpriteRenderer>(), Color.white, 3);
            sr.sprite = d.Sprite(it.Name);
            if (it.Name.Contains("_Head")) head = sr;
        }

        // "와아!" 할 때 머리 위로 톡 튀어나오는 별 두 개
        var stars = new[]
        {
            P(px - 12, RiderSeatY + upperH + 6, 7, 7, 3.5f, RiderStar),
            P(px + 13, RiderSeatY + upperH + 2, 5, 5, 2.5f, RiderStar),
        };
        car.gameObject.AddComponent<MapTrainRiders>().Setup(new[] { root }, new[] { upper }, new[] { legs }, new[] { head }, stars, winds, PxLen(RiderFullH), slot);
        return n;
    }
}

/// <summary>
/// 지도 열차 지붕 모서리에 걸터앉은 시민(칸마다 한 명)을 달리는 열차 위에서 신나게 움직인다.
///   · 다리는 엉덩이를 축으로 앞뒤로 달랑달랑, "와아!" 할 땐 번쩍 차올림. 진행 방향을 계속 봄.
///   · 열차가 빠를수록 덜컹임·바람(몸 뒤로 젖힘, 바람 줄)이 커지고, 정지선에 멈추면 잦아든다 (MapTrain.SpeedFactor).
///   · 건널목에서 탐정과 인사(Greet): 몸을 좌우로 크게 흔들며 통통.
///   · 투명도는 MapTrain 이 칸마다 맞추므로 여기서는 위치·회전·크기만 바꾼다.
/// </summary>
public class MapTrainRiders : MonoBehaviour
{
    Transform[] roots, uppers, legs;
    SpriteRenderer[] heads;
    Transform[] stars, winds;
    Vector3[] basePos, starScale, windScale, windPos;
    float height;          // 사람 전체 키 (월드)
    MapTrain train;

    const float CheerEvery = 2.6f, CheerLen = 0.55f;
    int slot;              // 몇 번째 승객인지 (움직임을 서로 엇갈리게)
    float greetT;          // > 0 이면 건널목 앞 탐정에게 손 흔들며 인사 중 (Greet)

    /// <summary>seconds 동안 건널목 쪽(오른쪽 앞)을 보며 몸을 크게 흔들고 통통 뛰며 인사</summary>
    public void Greet(float seconds) => greetT = seconds;

    /// <summary>승객 머리 위 (말풍선 자리, 월드) — 없으면 칸 위치</summary>
    public Vector3 HeadPos(int i = 0)
    {
        if (roots == null || i >= roots.Length || heads[i] == null) return transform.position;
        var b = heads[i].bounds;
        return new Vector3(b.center.x, b.max.y, roots[i].position.z);
    }

    public void Setup(Transform[] riderRoots, Transform[] upperTs, Transform[] legTs, SpriteRenderer[] headSrs, Transform[] starTs, Transform[] windTs,
        float fullHeight, int riderSlot = 0)
    {
        slot = riderSlot;
        roots = riderRoots; uppers = upperTs; legs = legTs; heads = headSrs; stars = starTs; winds = windTs;
        height = fullHeight;
        basePos = new Vector3[roots.Length];
        for (int i = 0; i < roots.Length; i++) basePos[i] = roots[i].localPosition;
        starScale = new Vector3[stars.Length];
        for (int i = 0; i < stars.Length; i++) { starScale[i] = stars[i].localScale; stars[i].localScale = Vector3.zero; }
        windScale = new Vector3[winds.Length];
        windPos = new Vector3[winds.Length];
        for (int i = 0; i < winds.Length; i++) { windScale[i] = winds[i].localScale; windPos[i] = winds[i].localPosition; }
    }

    void Update()
    {
        if (roots == null || !GameManager.MapShown) return;
        if (train == null) train = GetComponentInParent<MapTrain>();
        float speed = train != null ? train.SpeedFactor : 1f;
        float t = Time.unscaledTime;
        if (greetT > 0f) greetT -= Time.unscaledDeltaTime;
        float greet = Mathf.Clamp01(greetT / 0.3f);

        for (int i = 0; i < roots.Length; i++)
        {
            var tr = roots[i];
            float ph = (i + slot) * 1.7f;
            // 번갈아 "와아!" (0 → 1 → 0) — 인사 중에는 계속 신나게 통통
            float c = Mathf.Repeat(t + (i + slot) * CheerEvery * 0.5f, CheerEvery);
            float cheer = c < CheerLen ? Mathf.Sin(c / CheerLen * Mathf.PI) : 0f;
            if (greet > 0f) cheer = Mathf.Max(cheer, Mathf.Abs(Mathf.Sin(t * 6f + ph)) * greet);
            // 덜컹덜컹 (달릴 때만 크게)
            float bump = Mathf.Abs(Mathf.Sin(t * 9f + ph)) * 0.025f * (0.3f + 0.7f * speed);
            float sway = Mathf.Sin(t * 3.2f + ph) * 3f;
            float lean = 6f * speed;                  // 바람에 몸이 살짝 뒤로 (오른쪽을 보고 있으니 + 회전 = 뒤로)
            tr.localPosition = basePos[i] + new Vector3(0f, (bump + cheer * 0.1f) * height, 0f);
            float wave = greet > 0f ? Mathf.Sin(t * 10f + ph) * 16f * greet : 0f;       // 인사: 몸을 좌우로 크게 흔듦
            if (uppers[i] != null) uppers[i].localRotation = Quaternion.Euler(0, 0, lean + sway - cheer * 10f + wave); // 신날 땐 앞으로 몸을 쭉
            tr.localScale = new Vector3(1f - cheer * 0.05f, 1f + cheer * 0.08f, 1f);
            // 다리 달랑달랑 (엉덩이 축) — "와아!" 땐 앞으로(오른쪽) 번쩍 차올림
            float swing = Mathf.Sin(t * 5.5f + ph * 2f) * 14f;
            if (legs[i] != null) legs[i].localRotation = Quaternion.Euler(0, 0, swing + cheer * 40f);

            for (int k = 0; k < 2; k++)
            {
                var s = stars[i * 2 + k];
                if (s == null) continue;
                float pop = Mathf.Clamp01(cheer * 1.6f - k * 0.25f);
                s.localScale = starScale[i * 2 + k] * pop;
                s.localRotation = Quaternion.Euler(0, 0, t * 180f + k * 45f);
            }
        }
        // 바람 줄: 빠를수록 길고 뚜렷하게, 뒤로 흘러감
        for (int i = 0; i < winds.Length; i++)
        {
            if (winds[i] == null) continue;
            float flow = Mathf.Repeat(t * 2.2f + i * 0.37f, 1f);
            winds[i].localScale = new Vector3(windScale[i].x * speed * (1f - flow * 0.6f), windScale[i].y * (speed > 0.05f ? 1f : 0f), 1f);
            winds[i].localPosition = windPos[i] + new Vector3(-flow * height * 0.2f, 0f, 0f);
        }
    }
}
