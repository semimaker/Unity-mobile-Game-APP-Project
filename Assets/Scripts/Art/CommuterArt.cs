using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// CommuterArt — 출근하는 직장인 (프롤로그 첫 장면 "오늘도 기차역에는…" 의 사람들).
//
// ■ 그림 4종 (variant 0~3)
//   0 남색 정장 + 넥타이 + 서류 가방      1 베이지 코트 + 긴 머리 + 어깨 가방
//   2 회색 정장 + 넥타이 + 커피 컵        3 남색 재킷·치마 + 단발 + 손가방
//
// ■ 그림 교체: Art/Characters/Commuter0~3.png 를 넣으면 코드 그림 대신 그 그림을 쓴다 (ArtLibrary).
//
// ■ 사용
//   var c = CommuterArt.Build(부모, 키, 번호, 왼쪽으로가나);
//   c.Add<UIWalkAcross>().speed = -120;   // 화면을 가로질러 걷게 하기 (UIComponents)
//
//   구조: 루트(위치·걷기 이동) └ Figure(몸 그림 + 통통 튀는 걸음 UIBob)
//   표정은 웃지 않는 보통 얼굴 — 바쁘게 출근하는 분위기.
// ─────────────────────────────────────────────────────────────────────────────
public static class CommuterArt
{
    static readonly Color Skin = Pal.Hex("F6D7BC");
    static readonly Color Hair = Pal.Hex("4A3428");
    static readonly Color Shoe = Pal.Hex("3B2F2A");
    static readonly Color Shirt = Color.white;

    // variant 별 옷 색: 윗옷, 바지(또는 치마), 넥타이
    static readonly Color[] Jacket = { Pal.Hex("2F3E5C"), Pal.Hex("D9BE94"), Pal.Hex("6B6E75"), Pal.Hex("34466B") };
    static readonly Color[] Pants  = { Pal.Hex("27324A"), Pal.Hex("4E4A55"), Pal.Hex("55585E"), Pal.Hex("2B3854") };
    static readonly Color[] Tie    = { Pal.Hex("B8423C"), Color.clear, Pal.Hex("3C6EB8"), Color.clear };

    /// <summary>
    /// 직장인 한 명을 만든다. height = 키(px), variant = 0~3, facingLeft = 왼쪽을 보고 걷는지(좌우 뒤집기).
    /// 크기는 (키 × 0.45, 키). 발이 루트 아래쪽 끝에 닿는다.
    /// </summary>
    public static RectTransform Build(Transform parent, float height, int variant, bool facingLeft)
    {
        int v = ((variant % 4) + 4) % 4;
        float H = height;
        var root = UIKit.Rect(parent, "Commuter" + v);
        root.sizeDelta = new Vector2(H * 0.45f, H);

        // 발밑 그림자 (걸어도 움직이지 않음)
        Part(root, new Color(0.3f, 0.2f, 0.12f, 0.16f), new Vector2(0, -0.49f * H), new Vector2(0.36f * H, 0.05f * H), 1f, "Shadow");

        var fig = UIKit.Rect(root, "Figure").Stretch();
        fig.localScale = new Vector3(facingLeft ? -1f : 1f, 1f, 1f);
        var bob = fig.gameObject.AddComponent<UIBob>(); // 걸음마다 살짝 위아래
        bob.amp = H * 0.012f;
        bob.speed = 11f;
        bob.phase = v * 1.3f;

        var art = ArtLibrary.Sprite(ArtLibrary.Slot.Commuter(v), true);
        if (art != null)
        {
            var im = UIKit.Img(fig, Color.white, art, "Art");
            im.preserveAspect = true;
            im.rectTransform.Stretch();
            return root;
        }

        DrawBody(fig, H, v);
        return root;
    }

    /// <summary>코드로 그리는 직장인 (뒤에 있는 것부터 순서대로)</summary>
    static void DrawBody(RectTransform f, float H, int v)
    {
        bool woman = v == 1 || v == 3;
        Color jacket = Jacket[v], pants = Pants[v];

        // 긴 머리 (머리 뒤로 내려옴) — 코트 여자
        if (v == 1) Part(f, Hair, new Vector2(0, 0.2f * H), new Vector2(0.27f * H, 0.3f * H), 0.4f, "LongHair");

        // 다리·신발 (치마 차림은 살색 다리)
        Color leg = v == 3 ? Skin : pants;
        Part(f, leg, new Vector2(-0.055f * H, -0.33f * H), new Vector2(0.085f * H, 0.28f * H), 0.3f, "LegL");
        Part(f, leg, new Vector2(0.055f * H, -0.33f * H), new Vector2(0.085f * H, 0.28f * H), 0.3f, "LegR");
        Part(f, Shoe, new Vector2(-0.065f * H, -0.465f * H), new Vector2(0.12f * H, 0.05f * H), 0.5f, "ShoeL");
        Part(f, Shoe, new Vector2(0.065f * H, -0.465f * H), new Vector2(0.12f * H, 0.05f * H), 0.5f, "ShoeR");
        if (v == 3) Part(f, pants, new Vector2(0, -0.235f * H), new Vector2(0.27f * H, 0.15f * H), 0.15f, "Skirt");

        // 팔 (몸 뒤) + 손
        foreach (int s in new[] { -1, 1 })
        {
            var arm = Part(f, UIKit.Darken(jacket, 0.9f), new Vector2(s * 0.165f * H, -0.07f * H), new Vector2(0.07f * H, 0.28f * H), 0.5f, "Arm");
            arm.rectTransform.localRotation = Quaternion.Euler(0, 0, s * 5f);
            Part(f, Skin, new Vector2(s * 0.18f * H, -0.215f * H), new Vector2(0.065f * H, 0.065f * H), 1f, "Hand");
        }

        // 윗옷 (코트는 더 길게) + 셔츠 깃 + 넥타이 + 단추
        float coatLen = v == 1 ? 0.46f : 0.34f;
        Part(f, jacket, new Vector2(0, 0.11f * H - coatLen * H / 2), new Vector2(0.3f * H, coatLen * H), 0.2f, "Jacket");
        Part(f, Shirt, new Vector2(0, 0.075f * H), new Vector2(0.085f * H, 0.1f * H), 0.3f, "Shirt");
        if (Tie[v].a > 0) Part(f, Tie[v], new Vector2(0, 0.045f * H), new Vector2(0.03f * H, 0.11f * H), 0.4f, "Tie");
        else Part(f, UIKit.Darken(jacket, 0.8f), new Vector2(0, -0.04f * H), new Vector2(0.025f * H, 0.025f * H), 1f, "Button");

        // 목 + 얼굴 + 머리카락
        Part(f, Skin, new Vector2(0, 0.135f * H), new Vector2(0.06f * H, 0.05f * H), 0.3f, "Neck");
        Part(f, Hair, new Vector2(0, 0.305f * H), new Vector2(0.25f * H, 0.2f * H), 1f, "HairTop");
        Part(f, Skin, new Vector2(0, 0.26f * H), new Vector2(0.22f * H, 0.22f * H), 1f, "Face");
        Part(f, Hair, new Vector2(0, 0.345f * H), new Vector2(woman ? 0.25f * H : 0.22f * H, 0.08f * H), 0.5f, "Bangs");
        if (v == 3) // 단발 옆머리
            foreach (int s in new[] { -1, 1 })
                Part(f, Hair, new Vector2(s * 0.11f * H, 0.24f * H), new Vector2(0.06f * H, 0.16f * H), 0.5f, "SideHair");

        // 보통 표정: 점 눈 + 짧은 일자 입 (웃지 않음)
        foreach (int s in new[] { -1, 1 })
            Part(f, Hair, new Vector2(s * 0.045f * H, 0.265f * H), new Vector2(0.024f * H, 0.024f * H), 1f, "Eye");
        Part(f, Pal.Hex("B9806A"), new Vector2(0, 0.205f * H), new Vector2(0.045f * H, 0.009f * H), 0.5f, "Mouth");

        // 들고 있는 것 (앞쪽 손 = 오른쪽)
        switch (v)
        {
            case 0: // 서류 가방
                Part(f, Pal.Hex("6B4A33"), new Vector2(0.2f * H, -0.29f * H), new Vector2(0.15f * H, 0.11f * H), 0.15f, "Briefcase");
                Part(f, Pal.Hex("6B4A33"), new Vector2(0.2f * H, -0.225f * H), new Vector2(0.05f * H, 0.02f * H), 0.5f, "Handle");
                break;
            case 1: // 어깨 가방 (끈이 몸을 가로지름)
                var strap = Part(f, Pal.Hex("7A4B3A"), new Vector2(0.02f * H, -0.02f * H), new Vector2(0.025f * H, 0.36f * H), 0.5f, "Strap");
                strap.rectTransform.localRotation = Quaternion.Euler(0, 0, 32f);
                Part(f, Pal.Hex("8E5A44"), new Vector2(0.15f * H, -0.18f * H), new Vector2(0.13f * H, 0.1f * H), 0.3f, "Bag");
                break;
            case 2: // 커피 컵
                Part(f, Color.white, new Vector2(0.185f * H, -0.18f * H), new Vector2(0.06f * H, 0.08f * H), 0.2f, "Cup");
                Part(f, Pal.Hex("8C5A3C"), new Vector2(0.185f * H, -0.18f * H), new Vector2(0.06f * H, 0.025f * H), 0.2f, "CupBand");
                break;
            default: // 손가방
                Part(f, Pal.Hex("C97B5A"), new Vector2(0.2f * H, -0.27f * H), new Vector2(0.12f * H, 0.1f * H), 0.25f, "Handbag");
                break;
        }
    }

    /// <summary>둥근 도형 하나. round = 모서리 둥글기 (1 = 원/타원, 0.2 = 살짝 둥근 사각형)</summary>
    static Image Part(RectTransform parent, Color c, Vector2 pos, Vector2 size, float round, string name)
    {
        Image im;
        if (round >= 1f) im = UIKit.Img(parent, c, UIKit.Circle, name);
        else
        {
            im = UIKit.Img(parent, c, UIKit.Rounded, name);
            im.type = Image.Type.Sliced;
            float r = Mathf.Max(1f, Mathf.Min(size.x, size.y) * round);
            im.pixelsPerUnitMultiplier = 24f / r;
        }
        im.rectTransform.Place(pos, size);
        return im;
    }
}
