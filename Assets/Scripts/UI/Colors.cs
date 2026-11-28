using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// Colors — 게임에서 쓰는 색 모음. 색을 바꾸고 싶으면 이 파일만 고치면 된다.
//
//   Pal   기본 색 (글자·배경·주황 강조·초록 정답·빨강 경고 등) + Hex("RRGGBB") 변환 도우미
//   DS    UI 디자인(크림·갈색 톤) 부품 색: 버튼 앞면/옆면, 수첩 종이, 리본, 별, 칩 …
//         "○○Side" = 입체 버튼의 아래 두께 색, "○○Face" = 윗면 색
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>기본 색 팔레트</summary>
public static class Pal
{
    public static readonly Color Bg = Hex("FFF6E5");
    public static readonly Color Navy = Hex("2E3A59");
    public static readonly Color Text = Hex("2B2B2B");
    public static readonly Color SubText = Hex("7B8190");
    public static readonly Color Orange = Hex("FF8A3D");
    public static readonly Color Yellow = Hex("FFD34E");
    public static readonly Color Blue = Hex("4A90E2");
    public static readonly Color Sky = Hex("CDE9FF");
    public static readonly Color Green = Hex("43B05C");
    public static readonly Color Red = Hex("E5484D");
    public static readonly Color Grey = Hex("9AA0AA");
    public static readonly Color LightGrey = Hex("E4E6EB");
    public static readonly Color Cream = Hex("FFFDF8");
    public static readonly Color Floor = Hex("EAD9BC");
    public static readonly Color Wall = Hex("DCEBF5");
    public static readonly Color Staff = Hex("3B5BA9");
    public static readonly Color Brown = Hex("7A4E2D");

    public static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out var c);
        return c;
    }

    public static Color A(this Color c, float a) { c.a = a; return c; }
}

/// <summary>UI 디자인(크림·갈색 톤) 부품 색</summary>
public static partial class DS
{
    public static readonly Color Cream = Pal.Hex("FEE4BB");      // 팝업 뒤 배경, 대사 상자
    public static readonly Color CreamLight = Pal.Hex("FCF5EF"); // S01 아래쪽 둥근 면
    public static readonly Color Paper = Pal.Hex("FFFAF6");      // 수첩·클립보드 종이
    public static readonly Color PaperBack = Pal.Hex("EDE3DA");
    public static readonly Color Brown = Pal.Hex("955F3F");      // 제목 글자
    public static readonly Color TitleBrown = Pal.Hex("976445"); // 게임 화면 위쪽 제목 (게임 1·2 디자인 제목 그림과 같은 색)
    public static readonly Color BrownSoft = Pal.Hex("B47A5B");  // 본문 글자
    public static readonly Color Taupe = Pal.Hex("A3887A");      // 흰 버튼 글자·아이콘
    public static readonly Color OrangeFace = Pal.Hex("FCCB80");
    public static readonly Color OrangeSide = Pal.Hex("F9B550");
    public static readonly Color BrownBtn = Pal.Hex("BA8770");
    public static readonly Color BrownBtnSide = Pal.Hex("9C573C");
    public static readonly Color WhiteSide = Pal.Hex("E6DFD7");
    public static readonly Color YellowFace = Pal.Hex("FFCF3D");
    public static readonly Color YellowSide = Pal.Hex("F2A21C");
    public static readonly Color Green = Pal.Hex("94B582");
    public static readonly Color GreenDark = Pal.Hex("6B9858");
    public static readonly Color ChipOn = Pal.Hex("84B679");
    public static readonly Color ChipOnLine = Pal.Hex("6E9365");
    public static readonly Color ChipOff = Pal.Hex("E8F5E1");
    public static readonly Color ChipOffText = Pal.Hex("7F9C70");
    public static readonly Color Ribbon = Pal.Hex("FFAD5E");
    public static readonly Color RibbonDark = Pal.Hex("F39A4C");
    public static readonly Color Note = Pal.Hex("FDDCA6");
    public static readonly Color NoteLine = Pal.Hex("FDCF8A");
    public static readonly Color Clip = Pal.Hex("B88A72");
    public static readonly Color ClipSide = Pal.Hex("A0573A");
    public static readonly Color ClipMetal = Pal.Hex("E2DAD6");
    public static readonly Color StarOn = Pal.Hex("FFAD5E");
    public static readonly Color StarOff = Pal.Hex("E8DFDA");
    public static readonly Color Dash = Pal.Hex("FDE3C2");
    public static readonly Color Pink = Pal.Hex("FDE3DC");
    public static readonly Color DialogTab = Pal.Hex("FDD08C");
    public static readonly Color RingOrange = Pal.Hex("FFC774");
    public static readonly Color NumBrown = Pal.Hex("B5785A");
    public static readonly Color IntroBg = Pal.Hex("FCEFE6");

    /// <summary>수첩 팝업 뒤: 크림색으로 거의 가림</summary>
    public static readonly Color DimCream = new Color(0.996f, 0.894f, 0.733f, 0.95f);
    /// <summary>힌트·클립보드 뒤: 게임 화면이 비치는 반투명</summary>
    public static readonly Color DimDark = new Color(0.25f, 0.16f, 0.1f, 0.45f);
}
