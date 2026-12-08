using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// CharacterArt — 화면(UI)에 사람을 세우는 도구.
//
// ■ 누가 어떤 그림인가 (그림 파일은 ArtLibrary 슬롯, 바꾸면 바로 적용)
//   플레이어 탐정   Characters/Detective0~2 (S01에서 고른 GameState.Character)
//   메인 화면·엄마  Characters/MainPage
//   손님·아이       플레이어가 고르지 않은 탐정 두 명을 번갈아 씀 (+ 옷 색을 옅게 섞어 구분)
//   역무원          위와 같은 그림 + 가슴에 남색 "역무원" 이름표
//
// ■ 주요 함수
//   BuildDetective(부모, 키, 탐정번호)   고른 탐정 전신
//   Portrait(동그라미 Image, 탐정번호)   동그라미 안에 얼굴 (프로필·자막)
//   Build(부모, 키, -1, …, 방향, 색)    일반 인물 (미니게임). 자식 "Body" 를 Pose 로 움직인다.
//   BuildStaff / BuildMom               역무원 / 엄마
//   Pose(Body, 방향, 걸음)              왼쪽이면 좌우 뒤집기 + 걸음마다 통통
//
// 모든 그림은 발이 아래에 닿게 놓이고, 발밑에 옅은 그림자가 깔린다.
// ─────────────────────────────────────────────────────────────────────────────
public static class CharacterArt
{
    /// <summary>바라보는 방향 (걷기·뒤집기에 사용)</summary>
    public const int Down = 0, Left = 1, Up = 2, Right = 3;

    /// <summary>지도 위 캐릭터 키 계산에 쓰는 기준 길이(월드 유닛). PlayerController 가 이 값 × 배율로 키를 정한다.</summary>
    public const float BaseUnitHeight = 0.33f;

    // 미니게임에서 인물 역할을 구분하는 색 (그림에 22% 만 섞는다)
    public static readonly Color StaffTint = new Color(0.55f, 0.65f, 1f);
    public static readonly Color KidTint = new Color(1f, 0.95f, 0.75f);
    public static readonly Color MomTint = new Color(1f, 0.75f, 0.8f);

    // ============================================================ 그림 가져오기
    /// <summary>고른 탐정 그림 (0 똑똑 · 1 반짝 · 2 꼼꼼). 피벗 = 발밑. 파일이 없으면 null.</summary>
    public static Sprite Detective(int character) => ArtLibrary.Sprite(ArtLibrary.Slot.Detective(character), true);

    /// <summary>메인 화면 캐릭터 (없으면 꼼꼼탐정)</summary>
    public static Sprite MainPageDetective() =>
        ArtLibrary.Sprite(ArtLibrary.Slot.MainPage, true) ?? Detective(2);

    /// <summary>인물 그림 번호 → 그림. 0~2 = 탐정 3명, 3 = 메인 화면 캐릭터</summary>
    public static Sprite NpcSprite(int look)
    {
        int k = ((look % 4) + 4) % 4;
        return k == 3 ? MainPageDetective() : Detective(k);
    }

    static float Aspect(Sprite s) => s != null ? s.rect.width / s.rect.height : 0.6f;

    // ============================================================ 플레이어 탐정
    /// <summary>고른 탐정 전신. 크기 = (키 × 그림 비율, 키). 그림이 없으면 투명.</summary>
    public static RectTransform BuildDetective(Transform parent, float height, int character, string name = "Detective")
    {
        var spr = Detective(character);
        var root = Figure(parent, height, spr, Color.white, name, out _);
        return root;
    }

    /// <summary>동그라미(Image) 안에 모자 쓴 얼굴이 꽉 차게 보이는 초상화. 다시 부르면 이전 얼굴을 지우고 새로 그린다.</summary>
    public static RectTransform Portrait(Image circle, int character)
    {
        // 동그라미 밖으로 그림·그림자가 새지 않도록 마스크를 씌운다
        foreach (var s in circle.GetComponents<Shadow>()) s.enabled = false;
        if (circle.GetComponent<Mask>() == null) circle.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        foreach (Transform c in circle.transform) if (c.name == "Portrait") Object.Destroy(c.gameObject);

        // 그림 위쪽 약 55%(모자~턱)가 동그라미를 채우도록 키를 지름의 1.75배로 키우고 아래로 내린다
        var spr = Detective(character);
        float H = circle.rectTransform.sizeDelta.x * 1.75f;
        var root = UIKit.Rect(circle.transform, "Portrait");
        root.sizeDelta = new Vector2(H * Aspect(spr), H);
        root.anchoredPosition = new Vector2(0, -H * 0.2f);
        var art = UIKit.Img(root, spr != null ? Color.white : Color.clear, spr, "Art");
        art.preserveAspect = true;
        art.rectTransform.Stretch();
        return root;
    }

    // ============================================================ 시민 캐릭터 (Game/Citizen/scene1 CH_1~CH_6)
    /// <summary>
    /// 시민 캐릭터 그림(CH_n.psd → ArtLayers/CH_n 레이어)을 조립한 사람 한 명. 가운데 기준 · 전체 키 height
    /// (반환 rect = 그림 전체 크기 · 가운데 피벗). 레이어가 없으면 null.
    /// </summary>
    public static RectTransform BuildCitizen(Transform parent, string psd, float height, System.Func<string, bool> include = null)
    {
        if (string.IsNullOrEmpty(psd)) return null;
        var d = DesignLayers.Load(psd);
        if (d == null) return null;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (var it in d.Items)
        {
            if (!it.Visible || (include != null && !include(it.Name))) continue;
            minX = Mathf.Min(minX, it.X); minY = Mathf.Min(minY, it.Y);
            maxX = Mathf.Max(maxX, it.X + it.W); maxY = Mathf.Max(maxY, it.Y + it.H);
        }
        if (maxX <= minX || maxY <= minY) return null;
        float w = maxX - minX, h = maxY - minY, k = height / h;
        float cx = (minX + maxX) / 2f, cy = (minY + maxY) / 2f;
        var fig = UIKit.Rect(parent, "Citizen_" + psd).Place(Vector2.zero, new Vector2(w * k, height));
        var art = UIKit.Rect(fig, "Art").Place(Vector2.zero, new Vector2(w, h));
        art.localScale = new Vector3(k, k, 1f);
        foreach (var it in d.Items)
        {
            if (!it.Visible || (include != null && !include(it.Name))) continue;
            var img = UIKit.Img(art, Color.white, d.Sprite(it.Name), it.Name);
            img.raycastTarget = false;
            img.rectTransform.Place(new Vector2(it.X + it.W / 2f - cx, cy - (it.Y + it.H / 2f)), new Vector2(it.W, it.H));
        }
        return fig;
    }

    // ============================================================ 미니게임 인물
    static int npcCounter;

    /// <summary>다음 일반 인물 그림: 플레이어가 고르지 않은 탐정 두 명을 번갈아 (엄마 그림 3번은 제외)</summary>
    static int NextNpcLook()
    {
        for (int t = 0; t < 3; t++)
        {
            int k = npcCounter++ % 3;
            if (k != GameState.Character) return k;
        }
        return 0;
    }

    /// <summary>
    /// 인물 하나를 만든다. character 0~2 = 고른 탐정(BuildDetective 와 같음), -1 = 일반 인물.
    /// 일반 인물은 자식 "Body"(Image) 를 가지므로 Pose 로 방향·걸음을 바꿀 수 있다.
    /// tint == MomTint 이면 엄마 그림을 쓴다.
    /// </summary>
    public static RectTransform Build(Transform parent, float height, int character, int dir = Down, Color? tint = null, string name = "Character")
    {
        if (character >= 0) return BuildDetective(parent, height, character, name);
        bool mom = tint.HasValue && tint.Value == MomTint;
        return BuildNpc(parent, height, mom ? 3 : NextNpcLook(), dir, tint, name);
    }

    /// <summary>일반 인물: look = NpcSprite 번호</summary>
    public static RectTransform BuildNpc(Transform parent, float height, int look, int dir = Down, Color? tint = null, string name = "Character")
    {
        Color c = tint.HasValue ? Color.Lerp(Color.white, tint.Value, 0.22f) : Color.white;
        var root = Figure(parent, height, NpcSprite(look), c, name, out var body);
        body.name = "Body";
        Pose(body, dir);
        return root;
    }

    /// <summary>역무원: 역무원 색 옷의 인물 (가슴 명찰 없음)</summary>
    public static RectTransform BuildStaff(Transform parent, float height, int dir = Down, string name = "Staff")
        => Build(parent, height, -1, dir, StaffTint, name);

    /// <summary>엄마(보호자): 메인 화면 캐릭터 그림</summary>
    public static RectTransform BuildMom(Transform parent, float height, int dir = Down, string name = "Mom")
        => BuildNpc(parent, height, 3, dir, MomTint, name);

    /// <summary>걷는 모습: 왼쪽을 보면 좌우 뒤집고, 걸음(step 1·3)마다 살짝 위로 튄다.</summary>
    public static void Pose(Image body, int dir, int step = 0)
    {
        if (body == null) return;
        var rt = body.rectTransform;
        rt.localScale = new Vector3(dir == Left ? -1f : 1f, 1f, 1f);
        rt.anchoredPosition = new Vector2(0f, (step & 1) == 1 ? rt.rect.height * 0.035f : 0f);
    }

    /// <summary>그림 + 발밑 그림자를 가진 인물 틀 (공통)</summary>
    static RectTransform Figure(Transform parent, float height, Sprite spr, Color color, string name, out Image art)
    {
        float w = height * Aspect(spr);
        var root = UIKit.Rect(parent, name);
        root.sizeDelta = new Vector2(w, height);
        var shadow = UIKit.Img(root, new Color(0.45f, 0.3f, 0.18f, 0.15f), UIKit.Circle, "GroundShadow");
        shadow.rectTransform.Place(new Vector2(0, -height * 0.485f), new Vector2(w * 0.8f, height * 0.06f));
        art = UIKit.Img(root, spr != null ? color : Color.clear, spr, "Art");
        art.preserveAspect = true;
        art.rectTransform.Stretch();
        return root;
    }

    // ============================================================ 보상
    /// <summary>"안전 승차권" 스티커 아이콘 (사건 4개를 모두 해결하면 받음 — 지도 프로필·엔딩)</summary>
    public static RectTransform StickerIcon(Transform parent, float size)
    {
        var root = UIKit.Rect(parent, "Sticker");
        root.sizeDelta = new Vector2(size, size);
        var t = UIKit.Box(root, Pal.Yellow, Vector2.zero, new Vector2(size * 0.95f, size * 0.55f), 10);
        t.rectTransform.localRotation = Quaternion.Euler(0, 0, 8);
        UIKit.AddOutline(t, Pal.Orange, new Vector2(3, -3));
        UIKit.TxtAt(t.transform, "안전\n승차권", Mathf.RoundToInt(size * 0.15f), Pal.Navy, Vector2.zero, new Vector2(size, size * 0.5f));
        return root;
    }
}
