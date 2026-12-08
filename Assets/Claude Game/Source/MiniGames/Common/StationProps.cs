using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// StationProps — 승강장 그림에 공통으로 들어가는 소품 (G01 위험 찾기 · G02 안전 탑승이 함께 씀)
//   Sign         흰 역 이름판 (파란 테두리 + 파란 동그라미 표시 + 글자)
//   LedBoard     검은 전광판 (주황 글자가 깜빡임)
//   Floor        승강장 바닥 (부모 아래쪽 띠 + 크림색 그라데이션 + 세로 타일 줄)
//   SafetyLine   노란 점자 안전선 (노란 띠 + 점 무늬)
//   좌표는 부모(승강장 패널) 가운데 기준.
// ─────────────────────────────────────────────────────────────────────────────
public static class StationProps
{
    static readonly Color Blue = Pal.Hex("0A54A6");

    /// <summary>역 이름판: size 높이에 맞춰 테두리·동그라미·글자 크기를 정한다</summary>
    public static Image Sign(RectTransform parent, Vector2 pos, Vector2 size, string text, int fontSize)
    {
        var sign = DS.Flat(parent, Color.white, pos, size, size.y * 0.25f, "StationSign");
        UIKit.AddOutline(sign, Blue, size.y >= 60 ? new Vector2(4, -4) : new Vector2(3, -3));
        float markD = size.y * 0.6f, markX = -size.x / 2 + size.y * 0.55f;
        DS.Flat(sign.transform, Blue, new Vector2(markX, 0), new Vector2(markD, markD), markD / 2, "Mark");
        // 글자는 동그라미 오른쪽부터 이름판 끝까지
        float left = markX + markD / 2 + 8, right = size.x / 2 - 10;
        DS.T(sign.transform, text, fontSize, DS.Brown, new Vector2((left + right) / 2, 0), new Vector2(right - left, size.y - 12));
        return sign;
    }

    /// <summary>전광판: 검은 판 + 깜빡이는 주황 글자</summary>
    public static Image LedBoard(RectTransform parent, Vector2 pos, Vector2 size, string text, int fontSize)
    {
        var led = DS.Flat(parent, Pal.Hex("2B2622"), pos, size, size.y * 0.2f, "LedBoard");
        var t = DS.T(led.transform, text, fontSize, Pal.Hex("FFB23F"), Vector2.zero, size * 0.92f);
        t.Add<UIBlink>().min = 0.55f;
        return led;
    }

    /// <summary>
    /// 승강장 바닥: 부모 아래쪽부터 height 높이의 띠. tiles 개 세로 줄을 x0 부터 120 간격으로,
    /// tileY(가운데)·tileH(길이) 위치에 그린다.
    /// </summary>
    public static Image Floor(RectTransform parent, float height, int tiles, float x0, float tileY, float tileH)
    {
        var floor = UIKit.Img(parent, Color.white, null, "Floor");
        floor.rectTransform.BottomBand(height);
        UIKit.Gradient(floor, Pal.Hex("EFE3D0"), Pal.Hex("E0CFB6"));
        for (int i = 0; i < tiles; i++)
            DS.Flat(parent, Pal.Hex("D8C6AA"), new Vector2(x0 + i * 120, tileY), new Vector2(3, tileH), 1, "Tile");
        return floor;
    }

    /// <summary>노란 점자 안전선: 높이 y, 폭 width, 띠 두께 thick. 점은 x0 부터 24 간격으로 bumps 개</summary>
    public static void SafetyLine(RectTransform parent, float y, float width, float thick, int bumps, float x0)
    {
        DS.Flat(parent, Pal.Hex("FFD02F"), new Vector2(0, y), new Vector2(width, thick), 3, "SafetyLine");
        for (int i = 0; i < bumps; i++)
            UIKit.Img(parent, Pal.Hex("E8B800"), UIKit.Circle, "Bump").rectTransform.Place(new Vector2(x0 + i * 24, y), new Vector2(9, 9));
    }
}
