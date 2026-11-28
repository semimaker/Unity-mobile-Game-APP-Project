using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>G04 — 9×7 격자 맵(길·선로·건널목·목적지) 그리기</summary>
public partial class G04Crossing
{
    // ------------------------------------------------------------ 맵
    void BuildGrid()
    {
        var frame = UIKit.Box(area, DS.Clip, GridPos, new Vector2(W * Cell + 20, H * Cell + 20), 20, "GridFrame");
        // 타일 사이 줄눈 색 (타일을 조금 작게 그려 사이가 보이게)
        var gim = UIKit.Img(frame.transform, Pal.Hex("BFAE8C"), null, "Grid");
        gim.rectTransform.Place(Vector2.zero, new Vector2(W * Cell, H * Cell));
        gim.Add<RectMask2D>();
        grid = gim.rectTransform;

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var c = new Vector2Int(x, y);
                var pos = CellPos(c);
                char t = At(c);
                Color floor = (x + y) % 2 == 0 ? Pal.Hex("F4EAD6") : Pal.Hex("ECDDC2");
                switch (t)
                {
                    case '.':
                        Tile(pos, floor);
                        break;
                    case 'X':
                        Tile(pos, floor);
                        UIKit.Img(grid, new Color(0, 0, 0, 0.18f), UIKit.Circle, "Shadow").rectTransform.Place(pos + new Vector2(6, -30), new Vector2(Cell * 0.85f, Cell * 0.3f));
                        if ((x * 3 + y) % 2 == 0)
                        {
                            // 화분 + 덤불 (입체)
                            UIKit.Box(grid, Pal.Hex("B5683C"), pos + new Vector2(0, -14), new Vector2(Cell * 0.72f, Cell * 0.44f), 12, "Pot");
                            UIKit.Box(grid, Pal.Hex("8E4C2A"), pos + new Vector2(0, 6), new Vector2(Cell * 0.8f, Cell * 0.12f), 6, "PotRim");
                            UIKit.Dot(grid, Pal.Hex("3F8F3A"), pos + new Vector2(-16, 18), Cell * 0.46f, "Bush");
                            UIKit.Dot(grid, Pal.Hex("4FA34A"), pos + new Vector2(16, 22), Cell * 0.44f, "Bush");
                            UIKit.Dot(grid, Pal.Hex("5DB556"), pos + new Vector2(0, 32), Cell * 0.4f, "Bush");
                        }
                        else
                        {
                            // 돌 블록 벽 (입체)
                            UIKit.Box(grid, Pal.Hex("9AA1AB"), pos + new Vector2(0, -2), new Vector2(Cell * 0.86f, Cell * 0.7f), 12, "Block");
                            UIKit.Box(grid, Pal.Hex("B4BAC3"), pos + new Vector2(0, 16), new Vector2(Cell * 0.86f, Cell * 0.18f), 8, "BlockTop");
                        }
                        break;
                    case '=':
                        Rail(pos);
                        break;
                    case 'C':
                    {
                        var asphalt = UIKit.Img(grid, Pal.Hex("7D828C"), null, "Crossing");
                        asphalt.rectTransform.Place(pos, new Vector2(Cell, Cell));
                        UIKit.Shade(asphalt, 0.82f);
                        for (int i = 0; i < 4; i++)
                            UIKit.Box(grid, Color.white, pos + new Vector2(-33 + i * 22, 0), new Vector2(12, Cell * 0.85f), 3, "Zebra");
                        break;
                    }
                    case 'P':
                        Tile(pos, floor);
                        UIKit.Img(grid, new Color(0, 0, 0, 0.18f), UIKit.Circle, "Shadow").rectTransform.Place(pos + new Vector2(6, -38), new Vector2(Cell * 0.5f, Cell * 0.16f));
                        UIKit.Box(grid, Pal.Hex("3A3F48"), pos + new Vector2(0, -10), new Vector2(10, Cell * 0.7f), 3, "Pole");
                        var x1 = UIKit.Box(grid, Color.white, pos + new Vector2(0, 22), new Vector2(62, 12), 3, "Sign");
                        x1.rectTransform.localRotation = Quaternion.Euler(0, 0, 30);
                        var x2 = UIKit.Box(grid, Color.white, pos + new Vector2(0, 22), new Vector2(62, 12), 3, "Sign");
                        x2.rectTransform.localRotation = Quaternion.Euler(0, 0, -30);
                        signalLights.Add(UIKit.Dot(grid, Pal.Hex("5A2A2A"), pos + new Vector2(-16, -4), 22, "Light"));
                        signalLights.Add(UIKit.Dot(grid, Pal.Hex("5A2A2A"), pos + new Vector2(16, -4), 22, "Light"));
                        break;
                    case 'D':
                    {
                        var grass = UIKit.Img(grid, Pal.Hex("A9DB84"), UIKit.Clay, "Dest");
                        grass.pixelsPerUnitMultiplier = 3f;
                        grass.rectTransform.Place(pos, new Vector2(Cell - 4, Cell - 4));
                        UIKit.Shade(grass, 0.82f);
                        UIKit.Box(grid, Pal.Hex("3A3F48"), pos + new Vector2(-18, 2), new Vector2(6, 64), 2, "FlagPole");
                        UIKit.Box(grid, Pal.Red, pos + new Vector2(2, 22), new Vector2(36, 24), 3, "Flag");
                        UIKit.TxtAt(grid, "도착", 22, Pal.Navy, pos + new Vector2(0, -32), new Vector2(Cell, 30));
                        break;
                    }
                }
            }

        // 시작 지점 표시
        UIKit.TxtAt(grid, "출발", 22, Pal.SubText, CellPos(Start) + new Vector2(0, -36), new Vector2(Cell, 26));

        // 차단봉 (건널목 위/아래)
        barrierTop = Barrier(CellPos(Crossing) + new Vector2(-Cell / 2, Cell / 2 + 4));
        barrierBottom = Barrier(CellPos(Crossing) + new Vector2(-Cell / 2, -Cell / 2 - 4));

        // 기차 (평소에는 화면 밖)
        // KTX 스타일 열차 (건널목을 지나감)
        train = UIKit.Train(grid, Vector2.zero, Cell * 4.5f, Cell * 0.85f, true);
        train.anchoredPosition = new Vector2(-W * Cell, CellPos(Crossing).y);

        hintLayer = UIKit.Rect(grid, "Hints").Stretch();
        actors = UIKit.Rect(grid, "Actors").Stretch();
    }

    /// <summary>살짝 솟은 바닥 타일 (위는 밝고 아래는 어두운 입체 음영)</summary>
    void Tile(Vector2 pos, Color c)
    {
        var t = UIKit.Img(grid, c, UIKit.Clay, "Floor");
        t.pixelsPerUnitMultiplier = 3f;
        t.rectTransform.Place(pos, new Vector2(Cell - 4, Cell - 4));
        UIKit.Shade(t, 0.86f);
    }

    /// <summary>입체 선로: 자갈 바닥 + 침목 + 윤이 나는 레일</summary>
    void Rail(Vector2 pos)
    {
        var bed = UIKit.Img(grid, Pal.Hex("7A746E"), null, "Ballast");
        bed.rectTransform.Place(pos, new Vector2(Cell, Cell));
        UIKit.Shade(bed, 0.75f);
        for (int i = 0; i < 6; i++)
            UIKit.Img(grid, Pal.Hex("948D86"), UIKit.Circle, "Stone").rectTransform.Place(pos + new Vector2(-34 + i * 14, (i % 2 == 0 ? 30 : -32)), new Vector2(9, 7));
        for (int i = 0; i < 3; i++)
            UIKit.Box(grid, Pal.Hex("8A5A3B"), pos + new Vector2(-30 + i * 30, 0), new Vector2(14, Cell * 0.8f), 3, "Tie");
        foreach (float y in new[] { 18f, -18f })
        {
            UIKit.Img(grid, Pal.Hex("6E7480"), null, "RailBase").rectTransform.Place(pos + new Vector2(0, y - 3), new Vector2(Cell, 5));
            UIKit.Img(grid, Pal.Hex("D9DEE5"), null, "RailTop").rectTransform.Place(pos + new Vector2(0, y + 1), new Vector2(Cell, 4));
        }
    }

    /// <summary>건널목 차단기 막대 (pivotPos 기준으로 회전)</summary>
    RectTransform Barrier(Vector2 pivotPos)
    {
        var b = UIKit.Rect(grid, "Barrier");
        b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f);
        b.pivot = new Vector2(0, 0.5f);
        b.sizeDelta = new Vector2(Cell, 12);
        b.anchoredPosition = pivotPos;
        for (int i = 0; i < 4; i++)
        {
            var seg = UIKit.Img(b, i % 2 == 0 ? Pal.Red : Color.white, null, "Seg");
            seg.rectTransform.anchorMin = new Vector2(i / 4f, 0);
            seg.rectTransform.anchorMax = new Vector2((i + 1) / 4f, 1);
            seg.rectTransform.sizeDelta = Vector2.zero;
        }
        b.localRotation = Quaternion.Euler(0, 0, 80); // 올라간 상태
        return b;
    }

    /// <summary>오른쪽 방향 버튼 4개 (▲▼◀▶)</summary>
    void BuildPad()
    {
        Vector2 c = new Vector2(690, -90);
        Pad(c + new Vector2(0, 115), "▲", new Vector2Int(0, -1));
        Pad(c + new Vector2(0, -115), "▼", new Vector2Int(0, 1));
        Pad(c + new Vector2(-115, 0), "◀", new Vector2Int(-1, 0));
        Pad(c + new Vector2(115, 0), "▶", new Vector2Int(1, 0));

        handBtn = UIKit.Btn(area, "엄마 손 잡기", new Vector2(690, 230), new Vector2(330, 120), Pal.Orange, Color.white, HoldHand, 42);
        handBtn.Add<UIPulse>().amount = 0.05f;
    }

    /// <summary>방향 버튼 하나 (누르면 그 방향으로 Move)</summary>
    void Pad(Vector2 pos, string glyph, Vector2Int dir)
    {
        var b = UIKit.RoundBtn(area, glyph, pos, 110, DS.BrownBtn, Color.white, () => Move(dir), null, 44);
        padBtns[dir] = b;
    }

    /// <summary>왼쪽 범례 상자 (칸 색 설명)</summary>
    void BuildLegend()
    {
        var box = UIKit.Box(area, Color.white, new Vector2(-790, 40), new Vector2(240, 420), 24, "Legend");
        UIKit.AddOutline(box, Pal.LightGrey, new Vector2(2, -2));
        UIKit.TxtAt(box.transform, "지도 보기", 28, Pal.Text, new Vector2(0, 170), new Vector2(220, 40));
        CharacterArt.Build(box.transform, 60, GameState.Character).anchoredPosition = new Vector2(-70, 105);
        UIKit.TxtAt(box.transform, "나와 친구", 24, Pal.Text, new Vector2(30, 105), new Vector2(140, 40), TextAnchor.MiddleLeft);
        CharacterArt.BuildMom(box.transform, 60).anchoredPosition = new Vector2(-70, 35);
        UIKit.TxtAt(box.transform, "엄마", 24, Pal.Text, new Vector2(30, 35), new Vector2(140, 40), TextAnchor.MiddleLeft);
        var cr = UIKit.Box(box.transform, Pal.Hex("8A8F98"), new Vector2(-70, -35), new Vector2(54, 54), 6);
        UIKit.Box(cr.transform, Color.white, new Vector2(-12, 0), new Vector2(8, 46), 2);
        UIKit.Box(cr.transform, Color.white, new Vector2(4, 0), new Vector2(8, 46), 2);
        UIKit.TxtAt(box.transform, "건널목", 24, Pal.Text, new Vector2(30, -35), new Vector2(140, 40), TextAnchor.MiddleLeft);
        var d = UIKit.Box(box.transform, Pal.Hex("BFE3A8"), new Vector2(-70, -105), new Vector2(54, 54), 6);
        UIKit.Box(d.transform, Pal.Red, new Vector2(4, 8), new Vector2(26, 16), 3);
        UIKit.TxtAt(box.transform, "도착", 24, Pal.Text, new Vector2(30, -105), new Vector2(140, 40), TextAnchor.MiddleLeft);
        // 늘 보이는 안전 수칙 카드
        var rules = UIKit.Box(area, Pal.Hex("E9F7E6"), new Vector2(-790, -275), new Vector2(240, 170), 24, "SafetyRules");
        UIKit.AddOutline(rules, Pal.Green, new Vector2(3, -3));
        UIKit.TxtAt(rules.transform, "꼭 지켜요!", 26, Pal.Green, new Vector2(0, 58), new Vector2(220, 36));
        UIKit.TxtAt(rules.transform, "① 엄마 손 꼭 잡기\n② 경보 울리면 멈추기\n③ 선로에 안 들어가기", 22, Pal.Navy,
            new Vector2(4, -18), new Vector2(220, 110), TextAnchor.MiddleLeft);
    }
}
