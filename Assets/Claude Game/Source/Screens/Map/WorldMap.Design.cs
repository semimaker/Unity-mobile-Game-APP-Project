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
            BuildCar(car, c == 0 ? -1 : c == Cars - 1 ? 1 : 0, c < Cars - 1);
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
    /// nose = 앞 유리가 붙는 끝 (-1 왼쪽 · 1 오른쪽 · 0 없음), link = 다음 칸과 잇는 연결부
    /// </summary>
    void BuildCar(Transform car, int nose, bool link)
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
        foreach (float x in new[] { -40f, 40f })                             // 지붕 위 냉방기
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
    }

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

