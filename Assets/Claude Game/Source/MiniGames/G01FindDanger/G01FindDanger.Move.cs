using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;

/// <summary>G01 — 매 프레임 사람들 이동·걷기 모션 + 찾은 사람을 데려가는 역무원</summary>
public partial class G01FindDanger
{
    // ------------------------------------------------------------ 매 프레임
    protected override void Update()
    {
        base.Update();
        if (gm == null || finished || gm.PopupOpen) return; // 안내 창·힌트 창이 열려 있으면 모두 멈춤
        float dt = Time.unscaledDeltaTime;

        // 새 사람은 만들지 않는다 (모든 인물은 한 번만) — 에스컬레이터 휴대폰 아이만 다 올라가면 다시 오른쪽에서 (Escalator.cs)
        for (int i = people.Count - 1; i >= 0; i--)
        {
            var p = people[i];
            if (p.rt == null) { people.RemoveAt(i); continue; }
            if (!MovePerson(p, dt))
            {
                Destroy(p.rt.gameObject);
                people.RemoveAt(i);
            }
        }
        for (int i = staffs.Count - 1; i >= 0; i--)
            if (!MoveStaff(staffs[i], dt)) staffs.RemoveAt(i);
        UpdateEscalator(dt); // 휴대폰 아이가 다 올라가 사라졌으면 잠시 뒤 다시 오른쪽에서 (Escalator.cs)

        // 뒤쪽(위) 사람이 먼저 그려지도록 정렬
        SortActors();
    }

    /// <summary>한 사람 움직이기. 없어져야 하면 false (에스컬레이터를 다 올라간 아이).</summary>
    bool MovePerson(Person p, float dt)
    {
        if (p.kind == Kind.Ride && designEscalator) return MoveRider(p, dt); // 에스컬레이터 (Escalator.cs)
        if (p.found && !p.escorted)
        {
            Animate(p, dt, 0f); // 제자리에서 역무원을 기다림
            return true;
        }
        if (p.escorted) return true; // 역무원이 함께 움직임

        if (p.kind == Kind.Luggage) MoveLuggage(p, dt);
        else Pace(p, dt, RightLimitOf(p));

        float period = p.kind switch
        {
            Kind.Family => 0.2f,      // 엄마 손 잡고 천천히
            Kind.LineCross => 0.13f,  // 노란 선 위를 총총
            Kind.Luggage => 0.11f,    // 캐리어를 끌며 바쁘게
            _ => 0.17f,
        };
        Animate(p, dt, period);
        Place(p);
        return true;
    }

    /// <summary>좌우로 오가기: 범위 끝에 닿으면 방향을 바꾼다 (화면 밖으로 나가지 않음)</summary>
    static void Pace(Person p, float dt, float maxX)
    {
        p.x += p.dir * p.speed * dt;
        if (p.x >= maxX) { p.x = maxX; p.dir = -1; }
        else if (p.x <= p.minX) { p.x = p.minX; p.dir = 1; }
    }

    /// <summary>이 사람의 지금 오른쪽 끝 (캐리어 아이는 에스컬레이터 뒤쪽으로 갈 땐 그 앞까지)</summary>
    float RightLimitOf(Person p)
    {
        if (p.kind != Kind.Luggage) return p.maxX;
        bool behind = BehindEscalator(p.lane) || BehindEscalator(p.laneGoal);
        return behind ? Mathf.Min(p.maxX, EscFadeStart - 40f) : p.maxX;
    }

    /// <summary>
    /// 캐리어 아이: 좌우로 오가면서(끝에서 방향 바꿈) 위아래로도 핑크 바닥 안에서 천천히 오르내린다.
    /// 앞뒤로 움직이면 키도 멀고 가까움에 맞게 바뀐다. 에스컬레이터 뒤로는 가지 않는다.
    /// </summary>
    void MoveLuggage(Person p, float dt)
    {
        Pace(p, dt, RightLimitOf(p));
        p.lane = Mathf.MoveTowards(p.lane, p.laneGoal, p.speed * 0.35f * dt);
        if (Mathf.Abs(p.lane - p.laneGoal) < 0.5f)
        {
            float goal = Random.Range(p.minLane, p.maxLane);
            // 지금 에스컬레이터 앞 오른쪽에 있으면 뒤쪽 줄로는 가지 않음 (가려지지 않게)
            if (BehindEscalator(goal) && p.x > EscFadeStart - 40f) goal = Random.Range(p.minLane, EscFrontY - 5f);
            p.laneGoal = goal;
        }
        if (p.citizen) p.scale = CitizenHeightFor(p.lane) / CitizenHeightFor(p.baseLane);
    }

    /// <summary>사람 그림의 걷기 모션 (방향·통통 튀기)</summary>
    void Animate(Person p, float dt, float period)
    {
        if (p.citizen)
        {
            AnimateCitizen(p, dt, period); // 시민 그림: 가는 쪽을 보고 팔·다리·머리를 움직임 (Citizens.cs)
            return;
        }
        if (p.body == null) return;
        int face = p.found || period <= 0f ? CharacterArt.Down : (p.dir > 0 ? CharacterArt.Right : CharacterArt.Left);
        if (period > 0f)
        {
            p.animT += dt;
            if (p.animT >= period) { p.animT = 0f; p.step = (p.step + 1) & 3; }
        }
        else p.step = 0;
        CharacterArt.Pose(p.body, face, p.step); // 새 탐정 그림: 방향 뒤집기 + 걸음 통통
    }

    /// <summary>아래쪽(앞)에 선 사람이 위에 그려지도록 그리기 순서 정렬 (크기가 바뀐 사람도 발 위치로)</summary>
    void SortActors()
    {
        var list = new List<(float y, Transform t)>();
        foreach (Transform c in actors)
        {
            var r = (RectTransform)c;
            list.Add((r.anchoredPosition.y - r.sizeDelta.y * r.localScale.y / 2f, c));
        }
        list.Sort((a, b) => b.y.CompareTo(a.y));
        for (int i = 0; i < list.Count; i++) list[i].t.SetSiblingIndex(i);
    }

    // ------------------------------------------------------------ 관리원
    /// <summary>역무원이 나오고 돌아가는 쪽: 코드 승강장 = 오른쪽(역무실 문), 디자인 승강장 = 왼쪽(오른쪽은 에스컬레이터)</summary>
    int StaffSide => designEscalator ? -1 : 1;

    /// <summary>찾은 사람에게 역무원을 보낸다 (StaffSide 쪽 화면 밖에서 등장)</summary>
    void SendStaff(Person target)
    {
        float h = 150f;
        var s = new Staff { target = target, pos = new Vector2(StaffSide * (HalfW + 80), -20) };
        s.rt = CharacterArt.BuildStaff(actors, h, CharacterArt.Left);
        s.rt.sizeDelta = new Vector2(h * 0.8f, h);
        var b = s.rt.Find("Body");
        if (b != null) s.body = b.GetComponent<Image>();
        staffs.Add(s);
    }

    /// <summary>역무원을 목표 사람에게 한 프레임 이동. 도착하면 true</summary>
    bool MoveStaff(Staff s, float dt)
    {
        if (s.rt == null) return false;
        var p = s.target;
        float h = s.rt.sizeDelta.y;
        int face;
        if (s.state == 0)
        {
            // 찾은 사람 옆(역무원이 나온 쪽)으로 데리러 감
            Vector2 goal = new Vector2(p.x + StaffSide * p.h * 0.55f, p.lane);
            s.pos = Vector2.MoveTowards(s.pos, goal, 300f * dt);
            face = goal.x < s.pos.x - 1 ? CharacterArt.Left : CharacterArt.Right;
            StepStaff(s, dt, 0.12f, face);
            if ((s.pos - goal).sqrMagnitude < 1f)
            {
                s.state = 1;
                s.wait = 0.7f;
                p.escorted = true;
                p.fig.localRotation = Quaternion.identity;
                if (p.extras != null) Destroy(p.extras.gameObject);
            }
        }
        else if (s.state == 1)
        {
            StepStaff(s, dt, 0f, StaffSide > 0 ? CharacterArt.Left : CharacterArt.Right); // 찾은 사람을 바라봄
            s.wait -= dt;
            if (s.wait <= 0f) s.state = 2;
        }
        else
        {
            // 함께 역무원이 나온 쪽으로 걸어 나감
            int outFace = StaffSide > 0 ? CharacterArt.Right : CharacterArt.Left;
            s.pos.x += StaffSide * 150f * dt;
            p.x = s.pos.x - StaffSide * p.h * 0.55f;
            p.dir = StaffSide;
            p.state = 3;
            StepStaff(s, dt, 0.16f, outFace);
            if (p.body != null)
            {
                p.animT += dt;
                if (p.animT >= 0.16f) { p.animT = 0f; p.step = (p.step + 1) & 3; }
                CharacterArt.Pose(p.body, outFace, p.step);
            }
            else if (p.citizen) Animate(p, dt, 0.16f); // 시민 그림: 역무원과 함께 뒤뚱뒤뚱 걸어 나감
            if (p.rt != null) Place(p);
            if (Mathf.Abs(s.pos.x) > HalfW + 140f)
            {
                if (p.rt != null) Destroy(p.rt.gameObject);
                Destroy(s.rt.gameObject);
                return false;
            }
        }
        s.rt.anchoredPosition = new Vector2(s.pos.x, s.pos.y + h / 2f);
        return true;
    }

    /// <summary>역무원 그림의 걷기 모션</summary>
    void StepStaff(Staff s, float dt, float period, int face)
    {
        if (s.body == null) return;
        if (period > 0f)
        {
            s.animT += dt;
            if (s.animT >= period) { s.animT = 0f; s.step = (s.step + 1) & 3; }
        }
        else s.step = 0;
        CharacterArt.Pose(s.body, face, s.step);
    }
}
