using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [공통 배경] 미니게임·프롤로그·엔딩 화면 뒤에 까는 배경 (NewScreen 에 Pal.Bg 를 주면 자동으로 깔림).
//   Art/Backgrounds/Game 그림이 있으면 그 그림, 없으면 크림 하늘·구름·깃발·언덕·선로를 코드로 그린다.
//   가운데는 게임 내용이 올라오므로 장식은 가장자리에만 둔다.
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    /// <summary>
    /// 게임·엔딩 화면 배경. Art/Backgrounds/Game 그림이 있으면 화면에 꽉 채우고,
    /// 없으면 크림 하늘 · 물방울 벽지 · 해 · 구름 · 깃발 줄 · 언덕 · 나무 · 선로를 코드로 그린다.
    /// </summary>
    void BuildSkyBackdrop(RectTransform rt)
    {
        var bg = ArtLibrary.Sprite(ArtLibrary.Slot.GameBackground);
        if (bg != null)
        {
            UIKit.CoverImage(rt, bg, "BackgroundImage");
            // 글자와 버튼이 잘 보이도록 살짝 밝게 덮음
            UIKit.Img(rt, new Color(1, 1, 1, 0.25f), null, "Veil").rectTransform.Stretch();
            return;
        }

        // 기본 배경: 메인 화면과 이어지는 따뜻한 크림 하늘 + 연초록 언덕.
        // 가운데는 게임 그림·카드가 올라오므로 비워 두고, 장식은 가장자리에만 옅게 둔다.

        // 1. 하늘 (위 살구색 → 아래 밝은 크림)
        var sky = UIKit.Img(rt, Color.white, null, "Sky");
        sky.rectTransform.Stretch();
        UIKit.Gradient(sky, Pal.Hex("FFE3B8"), Pal.Hex("FFF7EC"));

        // 2. 옅은 물방울 벽지 무늬 (수첩 점선 테두리와 같은 색)
        var pat = UIKit.Rect(rt, "Pattern").Place(Vector2.zero, new Vector2(2600, 1500));
        for (int ix = -13; ix <= 13; ix++)
            for (int iy = -7; iy <= 7; iy++)
                if (((ix + iy) & 1) == 0)
                    UIKit.Img(pat, DS.Dash.A(0.7f), UIKit.Circle, "Dot").rectTransform.Place(new Vector2(ix * 96, iy * 96), new Vector2(14, 14));

        // 3. 해 빛 + 구름 (위쪽 양옆)
        var glow = UIKit.Img(rt, Pal.Hex("FFF1CF").A(0.9f), UIKit.Glow, "SunGlow");
        glow.rectTransform.Place(new Vector2(200, -200), new Vector2(560, 560), new Vector2(0, 1));
        glow.Add<UIPulse>().amount = 0.04f;
        var c1 = UIKit.Cloud(rt, new Vector2(-560, 300), 0.5f);
        c1.Add<UIBob>().amp = 5;
        var c2 = UIKit.Cloud(rt, new Vector2(700, 250), 0.42f);
        var b2 = c2.Add<UIBob>();
        b2.amp = 4;
        b2.phase = 1.7f;

        // 4. 위쪽 축제 깃발 줄 (주황 · 초록 · 노랑 · 분홍 마름모)
        var bunting = UIKit.Rect(rt, "Bunting").Place(new Vector2(0, -10), new Vector2(2200, 120), new Vector2(0.5f, 1));
        Color[] flagColors = { DS.Ribbon, DS.ChipOn, DS.NoteLine, Pal.Hex("F6B5A8") };
        Vector2 Sag(float x) => new Vector2(x, -18 - 34f * (1f - (x / 1100f) * (x / 1100f)));
        for (int i = 0; i < 28; i++)
        {
            float x0 = -1100 + i * (2200f / 28f), x1 = x0 + 2200f / 28f;
            Vector2 a = Sag(x0), b = Sag(x1), d = b - a;
            var line = DS.Flat(bunting, DS.Taupe.A(0.6f), (a + b) / 2, new Vector2(d.magnitude + 2, 3), 1.5f, "String");
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            var flag = DS.Flat(bunting, flagColors[i % flagColors.Length].A(0.85f), (a + b) / 2 + new Vector2(0, -16), new Vector2(26, 26), 4, "Flag");
            flag.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        // 5. 아래 연초록 언덕 (메인 화면과 같은 색)
        var hillBack = UIKit.Img(rt, Pal.Hex("DDEBCB"), DS.BigCircle, "HillBack");
        hillBack.rectTransform.Place(new Vector2(780, 150 - 2400), new Vector2(4800, 4800), new Vector2(0.5f, 0));
        var hill = UIKit.Img(rt, Pal.Hex("CFE3B8"), DS.BigCircle, "Hill");
        hill.rectTransform.Place(new Vector2(-640, 110 - 2700), new Vector2(5400, 5400), new Vector2(0.5f, 0));

        // 6. 양쪽 아래 나무 (가운데는 비움)
        foreach (var t in new[] { new Vector2(-860, 150), new Vector2(-760, 125), new Vector2(770, 140), new Vector2(870, 160) })
        {
            var trunk = DS.Flat(rt, Pal.Hex("B48663"), Vector2.zero, new Vector2(16, 52), 7, "Trunk");
            trunk.rectTransform.Anchor(new Vector2(0.5f, 0), t + new Vector2(0, -38));
            var leafB = UIKit.Img(rt, Pal.Hex("A9C995"), UIKit.Circle, "Leaves");
            leafB.rectTransform.Place(t + new Vector2(0, 8), new Vector2(92, 92), new Vector2(0.5f, 0));
            var leaf = UIKit.Img(rt, Pal.Hex("BFD9AA"), UIKit.Circle, "Leaves");
            leaf.rectTransform.Place(t + new Vector2(-6, 14), new Vector2(74, 74), new Vector2(0.5f, 0));
        }

        // 7. 맨 아래 선로 (메인 화면·지도와 같은 갈색 선로)
        UIKit.Img(rt, Pal.Hex("EAD7BF"), null, "TrackBed").rectTransform.BottomBand(34);
        var sleepers = UIKit.Rect(rt, "Sleepers").Place(new Vector2(0, 17), new Vector2(2600, 34), new Vector2(0.5f, 0));
        for (int i = 0; i < 36; i++)
            DS.Flat(sleepers, Pal.Hex("D8BC9C"), new Vector2(-1300 + i * 74, 0), new Vector2(16, 30), 4, "Sleeper");
        foreach (float y in new[] { 7f, 23f }) // 두 줄 레일 (두께 4)
            UIKit.Img(rt, Pal.Hex("B39580"), null, "Rail").rectTransform.BottomBand(4, y);
    }
}
