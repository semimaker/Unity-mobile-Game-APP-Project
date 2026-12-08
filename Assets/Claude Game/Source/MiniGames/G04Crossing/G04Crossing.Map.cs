using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// G04 — 9×7 격자 맵 + 오른쪽 안내 카드·방향 버튼 그리기.
/// 시안: Game/Game map/Crossing Game/Crossing game.png
///   왼쪽 황토 틀 안의 크림 타일 · 나무 타일(장애물) · 선로 줄 + 가운데 줄무늬 건널목 · 나무 팻말 신호기 · 초록 깃발 도착
///   오른쪽 위 연두 안내 카드("천천히 이동해요") · 흰 네모 방향 버튼 4개 · "방향키로도 움직일 수 있어요"
/// </summary>
public partial class G04Crossing
{
    // 시안 색
    static readonly Color FrameCol = Pal.Hex("C1B396");
    static readonly Color FloorCol = Pal.Hex("EFE6D3");
    static readonly Color TreeTileCol = Pal.Hex("BAC69B");
    static readonly Color LeafCol = Pal.Hex("93A96F");
    static readonly Color LeafDark = Pal.Hex("748B5C");
    static readonly Color WoodCol = Pal.Hex("A47D61");
    static readonly Color BoardText = Pal.Hex("8C6249");

    // 오른쪽 조작 영역 (area 기준)
    static readonly Vector2 PadCenter = new Vector2(540, 0);
    const float PadStep = 125f, PadSize = 112f;

    Text infoTitle, infoSub;

    // ------------------------------------------------------------ 맵
    void BuildGrid()
    {
        var frame = DS.Flat(area, FrameCol, GridPos, new Vector2(W * Cell + 40, H * Cell + 40), 26, "GridFrame");
        // 타일 사이 줄눈 = 틀과 같은 색 (타일을 조금 작게 그려 사이가 보이게)
        var gim = UIKit.Img(frame.transform, FrameCol, null, "Grid");
        gim.rectTransform.Place(Vector2.zero, new Vector2(W * Cell, H * Cell));
        gim.Add<RectMask2D>();
        grid = gim.rectTransform;

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var c = new Vector2Int(x, y);
                var pos = CellPos(c);
                switch (At(c))
                {
                    case '.':
                        Tile(pos, FloorCol);
                        break;
                    case 'X':
                        TreeTile(pos);
                        break;
                    case '=':
                        Rail(pos);
                        break;
                    case 'C':
                        CrossingTile(pos);
                        break;
                    case 'P':
                        Tile(pos, FloorCol);
                        SignalPost(pos);
                        break;
                    case 'D':
                        Tile(pos, FloorCol);
                        DS.Flat(grid, Pal.Hex("7F6A55"), pos + new Vector2(-12, 4), new Vector2(5, 52), 2, "FlagPole");
                        DS.Flat(grid, LeafCol, pos + new Vector2(6, 18), new Vector2(32, 22), 3, "Flag");
                        DS.T(grid, "도착", 18, BoardText, pos + new Vector2(0, -30), new Vector2(Cell, 26));
                        break;
                }
            }

        // 시작 지점 표시
        DS.T(grid, "출발", 18, BoardText, CellPos(Start) + new Vector2(0, -36), new Vector2(Cell, 26));

        // 차단봉 (건널목 위/아래)
        barrierTop = Barrier(CellPos(Crossing) + new Vector2(-Cell / 2, Cell / 2 + 4));
        barrierBottom = Barrier(CellPos(Crossing) + new Vector2(-Cell / 2, -Cell / 2 - 4));

        // 기차 (평소에는 격자 밖 — 경보 때 건널목을 지나감)
        train = UIKit.Train(grid, Vector2.zero, Cell * 4.5f, Cell * 0.85f, true);
        train.anchoredPosition = new Vector2(-W * Cell, CellPos(Crossing).y);

        BuildChests(); // 엄마 찾으러 가는 길의 여유 칸에 보물상자 (G04Crossing.Chest.cs)
        pathLayer = UIKit.Rect(grid, "PathDots").Stretch(); // 엄마(→ 도착)까지 길 안내 점 (G04Crossing.Result.cs RefreshPathDots)
        hintLayer = UIKit.Rect(grid, "Hints").Stretch();
        actors = UIKit.Rect(grid, "Actors").Stretch();
        RaiseChestHits(); // 보물상자 누르는 자리는 캐릭터보다 위 (탐정이 상자 칸에 서 있어도 누를 수 있게)
    }

    /// <summary>둥근 크림 바닥 타일</summary>
    void Tile(Vector2 pos, Color c) => DS.Flat(grid, c, pos, new Vector2(Cell - 8, Cell - 8), 12, "Floor");

    /// <summary>장애물: 연두 타일 위 둥근 나무 (지나갈 수 없음)</summary>
    void TreeTile(Vector2 pos)
    {
        Tile(pos, TreeTileCol);
        UIKit.Img(grid, new Color(0.3f, 0.35f, 0.2f, 0.18f), UIKit.Circle, "Shadow").rectTransform.Place(pos + new Vector2(0, -30), new Vector2(46, 12));
        DS.Flat(grid, WoodCol, pos + new Vector2(0, -20), new Vector2(10, 22), 4, "Trunk");
        UIKit.Img(grid, LeafDark, UIKit.Circle, "Leaves").rectTransform.Place(pos + new Vector2(0, 6), new Vector2(54, 54));
        UIKit.Img(grid, LeafCol, UIKit.Circle, "Leaves").rectTransform.Place(pos + new Vector2(-2, 10), new Vector2(46, 46));
        UIKit.Img(grid, Pal.Hex("A9BC85"), UIKit.Circle, "Shine").rectTransform.Place(pos + new Vector2(-10, 20), new Vector2(14, 10));
    }

    /// <summary>선로 칸: 회갈색 자갈 바닥 + 밝은 침목 + 레일 두 줄 (칸 사이 틈 없이 이어짐)</summary>
    void Rail(Vector2 pos)
    {
        UIKit.Img(grid, Pal.Hex("B7A48E"), null, "Ballast").rectTransform.Place(pos, new Vector2(Cell, Cell - 8));
        for (int i = 0; i < 3; i++)
            DS.Flat(grid, Pal.Hex("D2BFA9"), pos + new Vector2(-30 + i * 30, 0), new Vector2(12, Cell * 0.62f), 3, "Tie");
        foreach (float y in new[] { 14f, -14f })
            UIKit.Img(grid, Pal.Hex("8F7A66"), null, "Rail").rectTransform.Place(pos + new Vector2(0, y), new Vector2(Cell, 5));
    }

    /// <summary>건널목 칸: 모래색 바탕 + 크림색 가로 줄무늬</summary>
    void CrossingTile(Vector2 pos)
    {
        DS.Flat(grid, Pal.Hex("DEC597"), pos, new Vector2(Cell - 8, Cell - 8), 6, "Crossing");
        for (int i = 0; i < 3; i++)
            DS.Flat(grid, Pal.Hex("FDF6DD"), pos + new Vector2(0, 22 - i * 22), new Vector2(Cell - 22, 9), 3, "Zebra");
    }

    /// <summary>신호기(통과 불가): 나무 팻말 + 기둥 + 경보등 두 개 (경보 때 빨갛게 깜빡임 — SetLights)</summary>
    void SignalPost(Vector2 pos)
    {
        UIKit.Img(grid, new Color(0.3f, 0.25f, 0.2f, 0.16f), UIKit.Circle, "Shadow").rectTransform.Place(pos + new Vector2(0, -34), new Vector2(44, 10));
        DS.Flat(grid, Pal.Hex("958A7D"), pos + new Vector2(0, -12), new Vector2(8, 46), 3, "Pole");
        DS.Flat(grid, WoodCol, pos + new Vector2(0, 18), new Vector2(64, 22), 6, "Board");
        DS.Flat(grid, Pal.Hex("8A6650"), pos + new Vector2(0, 11), new Vector2(64, 6), 3, "BoardEdge");
        foreach (float dx in new[] { -13f, 13f })
        {
            // 경보 때 퍼지는 붉은 빛 (평소 투명 — UpdateFlash 가 왼쪽·오른쪽 번갈아 켬)
            var glow = UIKit.Img(grid, new Color(1f, 0.25f, 0.2f, 0f), UIKit.Glow, "LightGlow");
            glow.rectTransform.Place(pos + new Vector2(dx, -8), new Vector2(64, 64));
            signalGlows.Add(glow);
            signalLights.Add(UIKit.Dot(grid, Pal.Hex("5A2A2A"), pos + new Vector2(dx, -8), 16, "Light"));
        }
    }

    /// <summary>건널목 차단기 막대 (pivotPos 기준으로 회전)</summary>
    RectTransform Barrier(Vector2 pivotPos)
    {
        var b = UIKit.Rect(grid, "Barrier");
        b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f);
        b.pivot = new Vector2(0, 0.5f);
        b.sizeDelta = new Vector2(Cell, 10);
        b.anchoredPosition = pivotPos;
        for (int i = 0; i < 4; i++)
        {
            var seg = UIKit.Img(b, i % 2 == 0 ? Pal.Red : Color.white, null, "Seg");
            seg.rectTransform.anchorMin = new Vector2(i / 4f, 0);
            seg.rectTransform.anchorMax = new Vector2((i + 1) / 4f, 1);
            seg.rectTransform.sizeDelta = Vector2.zero;
        }
        // 차단봉 위 작은 경고등 두 개 (경보 때 번갈아 깜빡 — UpdateFlash)
        foreach (float x in new[] { -6f, 30f })
        {
            var lamp = UIKit.Dot(b, Pal.Hex("6A2A2A"), new Vector2(x, 0), 9, "BarLamp");
            barrierLamps.Add(lamp);
        }
        b.localRotation = Quaternion.Euler(0, 0, 80); // 올라간 상태
        return b;
    }

    // ------------------------------------------------------------ 오른쪽: 안내 카드 · 방향 버튼
    /// <summary>안내 카드 + 흰 네모 방향 버튼 4개 + 방향키 안내 + [엄마 손 잡기]</summary>
    void BuildPad()
    {
        // 연두 안내 카드 (지금 할 일 — UpdateUI 가 상황에 맞게 바꿈)
        var info = DS.Flat(area, Pal.Hex("EFF2DF"), new Vector2(PadCenter.x, 300), new Vector2(490, 125), 22, "InfoCard");
        infoTitle = DS.T(info.transform, "천천히 이동해요", 34, Pal.Hex("6E8A57"), new Vector2(0, 20), new Vector2(460, 50));
        infoSub = DS.T(info.transform, "엄마를 먼저 찾아가요", 24, Pal.Hex("7F5036"), new Vector2(0, -26), new Vector2(460, 40));

        Pad(PadCenter + new Vector2(0, PadStep), 0, new Vector2Int(0, -1));
        Pad(PadCenter + new Vector2(0, -PadStep), 180, new Vector2Int(0, 1));
        Pad(PadCenter + new Vector2(-PadStep, 0), 90, new Vector2Int(-1, 0));
        Pad(PadCenter + new Vector2(PadStep, 0), -90, new Vector2Int(1, 0));

        DS.T(area, "방향키로도 움직일 수 있어요", 26, DS.BrownSoft, PadCenter + new Vector2(0, -245), new Vector2(480, 40));

        handBtn = DS.Btn(area, "엄마 손 잡기", PadCenter + new Vector2(0, -340), new Vector2(330, 104), DS.Kind.Orange, HoldHand, 40);
        handBtn.Add<UIPulse>().amount = 0.05f;
    }

    /// <summary>흰 네모 방향 버튼 하나 (아래 그림자 + 갈색 화살표, 누르면 그 방향으로 Move). angle 0 = 위.</summary>
    void Pad(Vector2 pos, float angle, Vector2Int dir)
    {
        DS.Flat(area, Pal.Hex("E4DACE"), pos + new Vector2(0, -7), new Vector2(PadSize, PadSize), 28, "PadShadow");
        var face = DS.Flat(area, Color.white, pos, new Vector2(PadSize, PadSize), 28, "Pad");
        UIKit.Arrow(face.transform, BoardText, Vector2.zero, 46, angle).raycastTarget = false;
        padBtns[dir] = UIKit.MakeButton(face, () => Move(dir));
    }

    /// <summary>안내 카드 글자 바꾸기</summary>
    void SetInfo(string title, string sub)
    {
        if (infoTitle != null) infoTitle.text = title;
        if (infoSub != null) infoSub.text = sub;
    }
}
