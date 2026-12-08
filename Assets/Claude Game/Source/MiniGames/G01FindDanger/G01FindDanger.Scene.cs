using UnityEngine;
using UnityEngine.UI;

/// <summary>G01 — 승강장 그림 + 사람(위험/안전 행동) 만들기</summary>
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
        StationProps.Sign(p, new Vector2(-330, 165), new Vector2(400, 76), "안전역 · 2번 승강장", 32);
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

    // ------------------------------------------------------------ 사람 만들기
    float HeightFor(float lane) => Mathf.Lerp(155f, 118f, Mathf.InverseLerp(CrossLane, WalkLanes[0], lane));

    /// <summary>사람 한 명 만들기 (행동 종류 · 줄 위치 · 어린이 여부)</summary>
    Person NewPerson(Kind kind, float lane, bool kid)
    {
        var p = new Person
        {
            kind = kind,
            unsafeAct = kind == Kind.Run || kind == Kind.LineCross || kind == Kind.Ball,
            lane = lane,
            dir = Random.value < 0.5f ? 1 : -1,
            phase = Random.Range(0f, 6f),
        };
        p.h = HeightFor(lane) * (kid ? 0.74f : 1f);
        p.x = -p.dir * (HalfW + 90);
        var hit = UIKit.Img(actors, new Color(1, 1, 1, 0), null, kind.ToString());
        hit.raycastTarget = true;
        hit.rectTransform.Place(Vector2.zero, new Vector2(p.h * 0.8f, p.h));
        hit.Add<Clickable>().onClick = e => OnPerson(p, e);
        p.rt = hit.rectTransform;
        p.fig = CharacterArt.Build(p.rt, p.h, -1, Face(p), Clothes[Random.Range(0, Clothes.Length)]);
        p.fig.anchoredPosition = Vector2.zero;
        var b = p.fig.Find("Body");
        if (b != null) p.body = b.GetComponent<Image>();
        p.extras = UIKit.Rect(p.rt, "Extras").Stretch();
        people.Add(p);
        Place(p);
        return p;
    }

    static int Face(Person p) => p.state == 1 ? CharacterArt.Down : (p.dir > 0 ? CharacterArt.Right : CharacterArt.Left);

    /// <summary>
    /// 멈춰 설 x 위치 (좌우 끝에서 margin 안쪽). 디자인 승강장에서는 가운데 아래 별 상자(StopGap) 뒤에 서서
    /// 가려지지 않도록 가운데를 피한다.
    /// </summary>
    float StopX(float margin)
    {
        float x = Random.Range(-HalfW + margin, HalfW - margin);
        if (Mathf.Abs(x) < StopGap) x = (x < 0 ? -1f : 1f) * Random.Range(StopGap, HalfW - margin);
        return x;
    }

    /// <summary>안전하게 행동하는 사람 등장 (걷기 또는 안전선 뒤에서 기다리기)</summary>
    Person SpawnSafe()
    {
        if (Random.value < 0.3f)
        {
            var w = NewPerson(Kind.Wait, WaitLane, Random.value < 0.25f);
            w.speed = Random.Range(70f, 100f);
            w.stopX = StopX(120);
            w.waitLeft = Random.Range(4f, 8f);
            return w;
        }
        var p = NewPerson(Kind.Walk, WalkLanes[Random.Range(0, WalkLanes.Length)], Random.value < 0.2f);
        p.speed = Random.Range(70f, 115f);
        return p;
    }

    /// <summary>위험한 사람 등장 (뛰기 · 안전선 넘기 · 공놀이를 돌아가며)</summary>
    void SpawnUnsafe()
    {
        if (unsafeBag.Count == 0)
        {
            unsafeBag.AddRange(new[] { Kind.Run, Kind.LineCross, Kind.Ball });
            for (int i = 0; i < unsafeBag.Count; i++) { int j = Random.Range(i, unsafeBag.Count); (unsafeBag[i], unsafeBag[j]) = (unsafeBag[j], unsafeBag[i]); }
        }
        var kind = unsafeBag[0];
        unsafeBag.RemoveAt(0);
        Person p;
        switch (kind)
        {
            case Kind.Run: // 사람들 사이를 뛰어감: 빠름 + 앞으로 기울어짐 + 속도선
                p = NewPerson(kind, WalkLanes[Random.Range(0, WalkLanes.Length)], Random.value < 0.5f);
                p.speed = Random.Range(290f, 340f);
                for (int s = 0; s < 3; s++)
                    DS.Flat(p.extras, DS.Taupe.A(0.8f), new Vector2(-p.dir * (p.h * 0.5f + s * 6), p.h * 0.12f - s * p.h * 0.15f),
                        new Vector2(p.h * 0.3f, 7), 3, "SpeedLine");
                break;
            case Kind.LineCross: // 안전선을 넘어가 승강장 끝에 섬 (몸이 흔들흔들)
                p = NewPerson(kind, CrossLane, false);
                p.speed = Random.Range(80f, 105f);
                p.stopX = StopX(160);
                p.waitLeft = Random.Range(9f, 13f);
                break;
            default: // 공놀이: 아이가 공을 튀기며 천천히 이동
                p = NewPerson(kind, WalkLanes[Random.Range(0, WalkLanes.Length)], true);
                p.speed = Random.Range(40f, 60f);
                p.stopX = Random.Range(-HalfW + 200, HalfW - 200);
                p.waitLeft = Random.Range(3f, 5f);
                var ball = UIKit.Img(p.extras, Pal.Hex("FF7A59"), UIKit.Circle, "Ball");
                ball.rectTransform.Place(Vector2.zero, new Vector2(p.h * 0.3f, p.h * 0.3f));
                DS.Flat(ball.transform, Color.white, Vector2.zero, new Vector2(p.h * 0.3f, p.h * 0.05f), 2, "Stripe");
                p.ball = ball.rectTransform;
                break;
        }
    }

    /// <summary>사람의 현재 x·줄 위치를 화면 좌표로 옮김</summary>
    void Place(Person p)
    {
        p.rt.anchoredPosition = new Vector2(p.x, p.lane + p.h / 2f);
    }
}
