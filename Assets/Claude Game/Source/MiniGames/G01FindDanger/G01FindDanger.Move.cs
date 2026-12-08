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

        // 사람 보충: 안전한 사람 8명 정도, 위험한 사람은 화면에 1~2명
        int safeActive = 0, unsafeActive = 0;
        foreach (var p in people)
        {
            if (p.found || p.escorted) continue;
            if (p.unsafeAct) unsafeActive++; else safeActive++;
        }
        if (safeActive < 8 && (safeSpawnT -= dt) <= 0f)
        {
            SpawnSafe();
            safeSpawnT = Random.Range(0.6f, 1.4f);
        }
        if (unsafeActive < 2 && foundCount + unsafeActive < Goal + 1 && (unsafeSpawnT -= dt) <= 0f)
        {
            SpawnUnsafe();
            unsafeSpawnT = Random.Range(2.5f, 4.5f);
        }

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
        UpdateEscalator(dt); // 가끔 한 명이 에스컬레이터를 탐

        // 뒤쪽(위) 사람이 먼저 그려지도록 정렬
        SortActors();
    }

    /// <summary>한 사람 움직이기. 화면 밖으로 완전히 나가면 false.</summary>
    bool MovePerson(Person p, float dt)
    {
        if (p.found && !p.escorted)
        {
            Animate(p, dt, 0f); // 제자리에서 관리원을 기다림
            return true;
        }
        if (p.escorted) return true; // 관리원이 함께 움직임
        if (p.kind == Kind.Ride) return MoveRider(p, dt); // 에스컬레이터 타는 사람 (Escalator.cs)
        if (!p.fitted) { p.fitted = true; FitToEscalator(p); } // 뒤쪽 줄: 에스컬레이터 앞에서 나타나고, 그 앞에 멈추지 않음

        float t = Time.unscaledTime + p.phase;
        switch (p.kind)
        {
            case Kind.Walk:
            case Kind.Run:
                p.x += p.dir * p.speed * dt;
                Animate(p, dt, p.kind == Kind.Run ? 0.07f : 0.16f);
                if (p.kind == Kind.Run)
                {
                    p.fig.localRotation = Quaternion.Euler(0, 0, -p.dir * 9f);
                    p.fig.anchoredPosition = new Vector2(0, Mathf.Abs(Mathf.Sin(t * 14f)) * p.h * 0.06f);
                }
                break;
            case Kind.Wait:
            case Kind.LineCross:
            case Kind.Ball:
                if (p.state == 0)
                {
                    p.x = Mathf.MoveTowards(p.x, p.stopX, p.speed * dt);
                    Animate(p, dt, 0.16f);
                    if (Mathf.Abs(p.x - p.stopX) < 0.5f) p.state = 1;
                }
                else if (p.state == 1)
                {
                    Animate(p, dt, 0f);
                    p.waitLeft -= dt;
                    if (p.kind == Kind.LineCross)
                        p.fig.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3f) * 7f); // 선로 쪽으로 몸을 내밀며 흔들흔들
                    if (p.waitLeft <= 0f) { p.state = 2; p.fig.localRotation = Quaternion.identity; }
                }
                else
                {
                    p.x += p.dir * p.speed * dt;
                    Animate(p, dt, 0.16f);
                }
                if (p.ball != null)
                {
                    float bounce = Mathf.Abs(Mathf.Sin(t * 6f));
                    p.ball.anchoredPosition = new Vector2(p.dir * p.h * 0.32f, -p.h * 0.36f + bounce * p.h * 0.42f);
                }
                break;
        }
        Place(p);
        if (!FadeNearEscalator(p)) return false; // 뒤쪽 줄: 에스컬레이터 앞에서 스르륵 사라짐 (Escalator.cs)
        return Mathf.Abs(p.x) < HalfW + 140f; // 들어올 때는 HalfW + 90에서 시작하므로 바로 지워지지 않음
    }

    /// <summary>사람 그림의 걷기 모션 (방향·통통 튀기)</summary>
    void Animate(Person p, float dt, float period)
    {
        if (p.body == null) return;
        int face = p.found || p.state == 1 ? CharacterArt.Down : (p.dir > 0 ? CharacterArt.Right : CharacterArt.Left);
        if (period > 0f)
        {
            p.animT += dt;
            if (p.animT >= period) { p.animT = 0f; p.step = (p.step + 1) & 3; }
        }
        else p.step = 0;
        CharacterArt.Pose(p.body, face, p.step); // 새 탐정 그림: 방향 뒤집기 + 걸음 통통
    }

    /// <summary>아래쪽(앞)에 선 사람이 위에 그려지도록 그리기 순서 정렬</summary>
    void SortActors()
    {
        var list = new List<(float y, Transform t)>();
        foreach (Transform c in actors) list.Add((((RectTransform)c).anchoredPosition.y - ((RectTransform)c).sizeDelta.y / 2f, c));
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
