using UnityEngine;
using UnityEngine.UI;

/// <summary>G01 — 승강장 그림(코드 승강장) + 등장인물 만들기 (모두 한 명씩, 한 번만)</summary>
public partial class G01FindDanger
{
    // ------------------------------------------------------------ 승강장 그림
    /// <summary>승강장 배경: 벽·천장·기둥·역 이름판·전광판·역무실 문·바닥·안전선·선로</summary>
    void BuildPlatform(RectTransform p)
    {
        // 벽 (크림) + 천장
        var wall = UIKit.Img(p, Color.white, null, "Wall");
        wall.rectTransform.Stretch(0, 0, 0, PanelSize.y / 2 - FloorTop);
        UIKit.Gradient(wall, Pal.Hex("F8F1E6"), Pal.Hex("EDE1D0"));
        DS.Flat(p, Pal.Hex("D9C6AE"), new Vector2(0, 262), new Vector2(PanelSize.x + 20, 40), 4, "Ceiling");
        for (int i = 0; i < 8; i++)
            DS.Flat(p, Color.white, new Vector2(-700 + i * 200, 244), new Vector2(120, 8), 4, "Light");
        // 기둥
        foreach (float x in new[] { -620f, 0f, 620f })
            DS.Flat(p, Pal.Hex("E8DACA"), new Vector2(x, 140), new Vector2(46, 200), 10, "Pillar");
        // 역 이름판 · 전광판 (StationProps)
        StationProps.Sign(p, new Vector2(-330, 165), new Vector2(400, 76), GameState.Station + " · 대합실", 32);
        StationProps.LedBoard(p, new Vector2(330, 170), new Vector2(380, 60), "열차가 곧 도착합니다", 24);
        // 역무실 문 (관리원이 나오는 곳)
        DS.Flat(p, DS.BrownBtn, new Vector2(700, 95), new Vector2(96, 110), 14, "StaffDoor");
        DS.Flat(p, Color.white, new Vector2(700, 168), new Vector2(110, 32), 10, "StaffSign");
        DS.T(p, "역무실", 20, DS.Brown, new Vector2(700, 168), new Vector2(100, 28));

        // 바닥 (타일)
        StationProps.Floor(p, PanelSize.y / 2 + FloorTop, 13, -720, (FloorTop + LineY) / 2, FloorTop - LineY);

        // 노란 점자 안전선
        StationProps.SafetyLine(p, LineY, PanelSize.x + 20, 22, 66, -780);
        // 승강장 끝 + 선로
        DS.Flat(p, Color.white, new Vector2(0, EdgeY + 4), new Vector2(PanelSize.x + 20, 8), 2, "Edge");
        UIKit.Img(p, Pal.Hex("8E7A69"), null, "TrackPit").rectTransform.BottomBand(PanelSize.y / 2 + EdgeY);
        for (int i = 0; i < 26; i++)
            DS.Flat(p, Pal.Hex("A88F78"), new Vector2(-780 + i * 62, -232), new Vector2(20, 70), 4, "Sleeper");
        DS.Flat(p, Pal.Hex("D9D2CA"), new Vector2(0, -212), new Vector2(PanelSize.x + 20, 8), 3, "Rail");
        DS.Flat(p, Pal.Hex("D9D2CA"), new Vector2(0, -252), new Vector2(PanelSize.x + 20, 8), 3, "Rail");
    }

    // ------------------------------------------------------------ 등장인물
    /// <summary>
    /// 등장인물을 한 명씩 만든다 (GAME1 시안 자리 근처에서 시작). 같은 인물은 다시 만들지 않는다.
    ///   안전: 엄마와 아이 CH_2 · 여자아이 CH_3 (좌우로만)
    ///   위험: 캐리어 아이 CH_4 (핑크 바닥 안 이리저리) · 노란 선 위 CH_5a/CH_5b (좌우로) · 휴대폰 아이 CH_6 (에스컬레이터, Escalator.cs)
    /// </summary>
    void BuildCast()
    {
        // 엄마와 아이: 가운데 줄, 왼쪽 구역에서 좌우로 천천히
        var mom = NewPerson(Kind.Family, "CH_2", WalkLanes[1]);
        SetRange(mom, -HalfW + 100f, -140f, -HalfW * 0.62f, Random.Range(55f, 65f));

        // 여자아이: 뒤쪽 줄에서 좌우로 천천히 (에스컬레이터 뒤로는 가지 않음)
        var girl = NewPerson(Kind.Walk, "CH_3", WalkLanes[0]);
        SetRange(girl, -HalfW * 0.35f, RightLimit(girl.lane), RightLimit(girl.lane) - 60f, Random.Range(60f, 75f));

        // 캐리어 아이: 핑크 바닥 안 어디든, 좌우 끝에 닿으면 반대로 · 위아래로도 바닥 안에서만
        var bag = NewPerson(Kind.Luggage, "CH_4", Mathf.Lerp(FloorBottom, FloorTop, 0.55f));
        bag.minLane = FloorBottom;
        bag.maxLane = FloorTop - 70f;     // 발이 바닥 위쪽 끝에 닿아도 머리가 벽에 너무 붙지 않게
        bag.laneGoal = bag.lane;
        bag.baseLane = bag.lane;
        SetRange(bag, -HalfW + 90f, HalfW - 90f, -HalfW * 0.3f, Random.Range(140f, 160f));

        // 노란 선 위 두 아이: 남자아이는 왼쪽 절반, 여자아이는 오른쪽 절반 (가운데 별 상자 아래는 피함)
        float gap = Mathf.Max(StopGap, 40f) + 40f;
        var boy = NewPerson(Kind.LineCross, "CH_5a", OnLineLane);
        SetRange(boy, -HalfW + 90f, -gap, -HalfW * 0.25f, Random.Range(95f, 115f));
        var girl2 = NewPerson(Kind.LineCross, "CH_5b", OnLineLane);
        SetRange(girl2, gap, HalfW - 90f, HalfW * 0.3f, Random.Range(95f, 115f));
        girl2.dir = -boy.dir;

        // 휴대폰 아이: 오른쪽에서 나와 에스컬레이터 (Escalator.cs). 에스컬레이터가 없는 코드 승강장에서는 노란 선 오른쪽 끝을 오감.
        if (designEscalator) SpawnRider();
        else
        {
            var phone = NewPerson(Kind.Ride, "CH_6", WalkLanes[2]);
            SetRange(phone, HalfW * 0.2f, HalfW - 90f, HalfW * 0.5f, 120f);
        }
    }

    /// <summary>좌우로 오가는 범위 · 시작 x · 속도 · 처음 가는 방향 (무작위)</summary>
    static void SetRange(Person p, float minX, float maxX, float startX, float speed)
    {
        p.minX = Mathf.Min(minX, maxX);
        p.maxX = Mathf.Max(minX, maxX);
        p.x = Mathf.Clamp(startX, p.minX, p.maxX);
        p.speed = speed;
        p.dir = Random.value < 0.5f ? 1 : -1;
    }

    /// <summary>이 줄에서 갈 수 있는 오른쪽 끝 (뒤쪽 줄은 에스컬레이터 뒤로 가려지지 않게 그 앞까지)</summary>
    float RightLimit(float lane) => BehindEscalator(lane) ? EscFadeStart - 40f : HalfW - 90f;

    /// <summary>줄(발 위치)에 따른 예전 인물 그림 키 (시민 그림이 없을 때만 — 시민 그림은 Citizens.cs CitizenHeightFor)</summary>
    float HeightFor(float lane) => Mathf.Lerp(155f, 118f, Mathf.InverseLerp(CrossLane, WalkLanes[0], lane));

    /// <summary>
    /// 사람 한 명 만들기: 누르는 자리(투명 상자) + 그림(시민 그림 look, 없으면 예전 인물 그림) + 소품 자리(Extras).
    /// 키는 줄(발 위치)에 따라 — 멀수록 작게, 아이는 어른보다 작게.
    /// </summary>
    Person NewPerson(Kind kind, string look, float lane)
    {
        var p = new Person
        {
            kind = kind,
            unsafeAct = kind == Kind.LineCross || kind == Kind.Luggage || kind == Kind.Ride,
            lane = lane,
            dir = 1,
            phase = Random.Range(0f, 6f),
        };

        bool citizenArt = LookAvailable(look);
        bool kid = !IsAdultLook(look);
        p.h = citizenArt
            ? CitizenHeightFor(lane) * (kid ? CitizenKidScale : 1f)
            : HeightFor(lane) * (kid ? 0.74f : 1f);

        var hit = UIKit.Img(actors, new Color(1, 1, 1, 0), null, look);
        hit.raycastTarget = true;
        hit.rectTransform.Place(Vector2.zero, new Vector2(p.h * 0.8f, p.h));
        hit.Add<Clickable>().onClick = e => OnPerson(p, e);
        p.rt = hit.rectTransform;
        p.fig = citizenArt ? BuildLook(p.rt, look, p.h) : null;
        p.citizen = p.fig != null;
        p.look = look;
        p.rig = p.citizen ? p.fig.GetComponent<CitizenRig>() : null;
        if (!p.citizen) p.fig = CharacterArt.Build(p.rt, p.h, -1, CharacterArt.Down, Clothes[Random.Range(0, Clothes.Length)]);
        p.fig.anchoredPosition = Vector2.zero;
        var b = p.fig.Find("Body");
        if (b != null) p.body = b.GetComponent<Image>();
        p.extras = UIKit.Rect(p.rt, "Extras").Stretch();
        people.Add(p);
        Place(p);
        return p;
    }

    /// <summary>사람의 현재 x·줄 위치·크기를 화면 좌표로 옮김</summary>
    void Place(Person p)
    {
        p.rt.localScale = new Vector3(p.scale, p.scale, 1f);
        p.rt.anchoredPosition = new Vector2(p.x, p.lane + p.h * p.scale / 2f);
    }
}
