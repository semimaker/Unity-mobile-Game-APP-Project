using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [G01] 대합실 사람 그림 = 시민 캐릭터 (Game/Citizen/scene1 의 CH_1 ~ CH_6)
//
//   기준 시안: Game/Game map/Platform two/GAME1.png
//     · 왼쪽 노란 의자에 앉은 아저씨 CH_1
//     · 걸어 다니는 엄마와 아이 CH_2 (안전) · 캐리어를 끄는 아이 CH_4 (위험)
//     · 노란 선 위 두 아이 CH_5 (한 그림에 두 명 → CH_5a 남자아이 · CH_5b 여자아이로 나눠 씀, 위험)
//     · 걸어 다니는 여자아이 CH_3 (안전) · 휴대폰 보며 에스컬레이터 타는 남자아이 CH_6 (위험)
//
//   규칙
//     · 모든 인물은 한 명씩, 한 번만 나온다 (Scene.cs BuildCast)
//     · 그림이 없으면(레이어를 아직 풀지 않음) 예전 인물 그림(CharacterArt.Build)을 쓴다
//     · 시민 그림은 부위별 레이어 조립 → CitizenRig 로 가는 쪽을 보고 팔·다리·머리를 움직인다 (AnimateCitizen)
//
//   쓰는 곳
//     · Scene.cs  NewPerson      → LookAvailable / IsAdultLook / CitizenHeightFor / BuildLook
//     · Move.cs   Animate        → AnimateCitizen
//     · G01FindDanger.cs Build   → BuildBenchSitter
// ─────────────────────────────────────────────────────────────────────────────
public partial class G01FindDanger
{
    // ------------------------------------------------------------ 크기 (GAME1 시안에 맞춘 값)
    const float CitizenFrontH = 250f;    // 맨 앞줄(안전선 넘은 자리) 어른 키
    const float CitizenBackH = 200f;     // 맨 뒷줄(벽 쪽 걷는 줄) 어른 키
    const float CitizenKidScale = 0.78f; // 아이 키 = 어른 키 × 이 값

    // ------------------------------------------------------------ 의자에 앉은 아저씨 (bg_Map 의 노란 의자 자리, 장면 좌표)
    const float BenchSitterH = 145f;     // 앉은 그림 전체 키 (발 ~ 머리)
    const float BenchSitterX = -410f;    // 의자 가운데 (장면 x −403) 조금 왼쪽
    const float BenchFloorY = 52f;       // 의자 앞 바닥 (발이 닿는 곳)

    /// <summary>그 인물의 레이어(ArtLayers/CH_n)가 있는지 — 없으면 예전 인물 그림을 쓴다</summary>
    static bool LookAvailable(string look) => DesignLayers.Load(PsdOf(look)) != null;

    /// <summary>인물 이름 → PSD 이름 (CH_5a · CH_5b → CH_5)</summary>
    static string PsdOf(string look) => look.StartsWith("CH_5") ? "CH_5" : look;

    /// <summary>어른 그림인지 (어른 키로 그림) — CH_1 아저씨 · CH_2 엄마(아이 손을 잡고 있음)</summary>
    static bool IsAdultLook(string look) => look == "CH_1" || look == "CH_2";

    /// <summary>줄(발 위치)에 따른 시민 어른 키: 앞줄일수록 크게 (멀고 가까움)</summary>
    float CitizenHeightFor(float lane) =>
        Mathf.Lerp(CitizenFrontH, CitizenBackH, Mathf.InverseLerp(CrossLane, WalkLanes[0], lane));

    // ------------------------------------------------------------ 그림 만들기
    /// <summary>
    /// 시민 그림 조립 (가운데 기준 · 전체 키 h). CH_5a/b 는 CH_5 의 한 아이 레이어만.
    /// 팔·다리·머리가 움직이고 가는 쪽을 보도록 CitizenRig 를 붙인다 (그림이 원래 보는 쪽: CH_5b 만 왼쪽, 나머지 오른쪽/정면).
    /// </summary>
    static RectTransform BuildLook(RectTransform parent, string look, float h)
    {
        var fig = look switch
        {
            "CH_5a" => CharacterArt.BuildCitizen(parent, "CH_5", h, n => n.StartsWith("CH_5-1")),  // 모자 쓴 남자아이 (CH_5-1 레이어, 오른쪽을 봄)
            "CH_5b" => CharacterArt.BuildCitizen(parent, "CH_5", h, n => !n.StartsWith("CH_5-1")), // 머리 묶은 여자아이 (CH_5_ 레이어, 왼쪽을 봄)
            _ => CharacterArt.BuildCitizen(parent, look, h),
        };
        CitizenRig.Attach(fig, NaturalFacing(look));
        return fig;
    }

    /// <summary>그림이 원래 보는 쪽 (+1 오른쪽 · −1 왼쪽) — 얼굴 그림을 보고 정한 값: 머리 묶은 여자아이 CH_5b 만 왼쪽, 나머지는 오른쪽(또는 정면)</summary>
    static int NaturalFacing(string look) => look == "CH_5b" ? -1 : 1;

    /// <summary>
    /// 왼쪽 노란 의자에 앉아 있는 아저씨 CH_1 (원래 앉은 자세 그림). 누를 수 없는 장식이고, 숨 쉬듯 아주 살짝 들썩이며
    /// 고개를 천천히 갸웃·눈을 깜빡인다. actors 층에 넣어 다른 사람들과 함께 앞뒤 순서가 정해진다 (SortActors).
    /// </summary>
    void BuildBenchSitter()
    {
        var fig = CharacterArt.BuildCitizen(actors, "CH_1", BenchSitterH);
        if (fig == null) return;
        fig.name = "BenchSitter";
        fig.anchoredPosition = new Vector2(BenchSitterX, BenchFloorY + BenchSitterH / 2f);
        var bob = fig.gameObject.AddComponent<UIBob>();
        bob.amp = 1.5f;
        bob.speed = 2f;
        CitizenRig.Attach(fig, 0, auto: true); // 앉아 있음: 걷지 않고 고개·눈만
    }

    // ------------------------------------------------------------ 걷기 모션
    /// <summary>
    /// 시민 그림 걷기 모션: 가는 쪽(p.dir)을 보고, 팔·다리를 번갈아 흔들며 머리를 끄덕인다 (CitizenRig) + 걸음마다 몸이 통통.
    /// 서 있으면 팔·다리가 제자리로 돌아오고 고개만 천천히 갸웃.
    /// (안전선 · 에스컬레이터 동작은 이 뒤에 MovePerson / MoveRider 가 덮어쓴다)
    /// </summary>
    void AnimateCitizen(Person p, float dt, float period)
    {
        if (p.fig == null) return;
        bool moving = period > 0f;
        if (p.rig != null)
        {
            p.rig.Face(p.dir);
            p.rig.walking = moving;
            if (moving) p.rig.stepPeriod = period;
            p.rig.Step(dt);
            p.fig.localRotation = Quaternion.identity;
            p.fig.anchoredPosition = new Vector2(0, moving ? Mathf.Abs(Mathf.Sin(p.rig.Phase)) * p.h * 0.025f : 0f);
            return;
        }
        // 움직임 장치를 못 붙인 그림: 몸 전체 뒤뚱뒤뚱
        if (moving)
        {
            p.animT += dt;
            if (p.animT >= period) { p.animT = 0f; p.step = (p.step + 1) & 3; }
        }
        else p.step = 0;
        p.fig.localRotation = Quaternion.Euler(0, 0, moving ? (p.step < 2 ? 4f : -4f) : 0f);
        p.fig.anchoredPosition = new Vector2(0, moving && (p.step & 1) == 1 ? p.h * 0.03f : 0f);
    }
}
