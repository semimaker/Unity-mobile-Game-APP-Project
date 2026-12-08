using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine;

/// <summary>G01 — 사람 누르기(맞음·틀림 처리) + 힌트</summary>
public partial class G01FindDanger
{
    // ------------------------------------------------------------ 입력
    void OnPerson(Person p, PointerEventData e)
    {
        if (finished || guideMode || gm.PopupOpen || p.found || p.escorted) return;
        if (p.unsafeAct)
        {
            Found(p);
            return;
        }
        // 안전한 사람을 누름: 3초 차감 + X 표시
        wrongPress++;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(scene, e.position, e.pressEventCamera, out var local);
        var x = UIKit.CrossShape(scene, Pal.Red, local, 70).Add<CanvasGroup>();
        StartCoroutine(FadeAndKill(x, 0.5f));
        var minus = DS.T(scene, $"-{WrongPenalty:0}초", 40, Pal.Red, local + new Vector2(0, 60), new Vector2(160, 60));
        StartCoroutine(FloatAway(minus.rectTransform));
        AddTime(-WrongPenalty);
        RegisterWrong();
        gm.Say(p.kind == Kind.Wait ? "안전선 뒤에서 기다리는 안전한 사람이에요!" : "천천히 걷는 안전한 사람이에요!");
        UpdateHud();
    }

    /// <summary>위험한 사람을 맞게 눌렀을 때: 찾은 수 +1, 그 사람을 멈춰 세우고 초록 동그라미 표시</summary>
    void Found(Person p)
    {
        p.found = true;
        SetAlpha(p, 1f); // 에스컬레이터 앞에서 흐려지던 중이었어도 다시 또렷하게
        foundCount++;
        RegisterProgress();
        ProblemSolved();
        ClearHints();
        p.fig.localRotation = Quaternion.identity;
        p.fig.anchoredPosition = Vector2.zero;
        if (p.ball != null) p.ball.anchoredPosition = new Vector2(p.dir * p.h * 0.32f, -p.h * 0.36f);

        var ring = UIKit.Img(p.rt, DS.ChipOn, UIKit.Ring, "FoundRing");
        ring.rectTransform.Place(Vector2.zero, new Vector2(p.h * 1.25f, p.h * 1.25f));
        StartCoroutine(UIKit.PopIn(ring.transform, 0.3f));
        var badge = UIKit.Img(p.rt, Color.white, UIKit.Circle, "Badge");
        badge.rectTransform.Place(new Vector2(0, p.h * 0.68f), new Vector2(52, 52));
        UIKit.Img(badge.transform, DS.ChipOn, UIKit.Circle, "Fill").rectTransform.Place(Vector2.zero, new Vector2(44, 44));
        DS.T(badge.transform, "✓", 30, Color.white, Vector2.zero, new Vector2(44, 44));

        SetStars(foundCount);
        UpdateHud();
        Praise(foundCount >= Goal ? "위험한 사람을 모두 찾았어요!" : "단서 발견! 잘 찾았어요!", Rules[(int)p.kind]);
        SendStaff(p);
        NewProblem();

        if (foundCount >= Goal && !completing)
        {
            completing = true;
            CompleteAfter(2.2f);
        }
    }

    /// <summary>위쪽 진행 글자(찾은 사람 수 · 잘못 누른 수)와 별을 갱신</summary>
    void UpdateHud()
    {
        SetProgress(wrongPress > 0 ? $"찾은 사람 {foundCount}/{Goal} · 잘못 {wrongPress}" : $"찾은 사람 {foundCount} / {Goal}");
    }

    /// <summary>hold 초 보여 준 뒤 서서히 사라지고 삭제 (동그라미·X 표시 등)</summary>
    IEnumerator FadeAndKill(CanvasGroup g, float hold)
    {
        yield return new WaitForSecondsRealtime(hold);
        yield return UIKit.Fade(g, 0, 0.3f);
        if (g != null) Destroy(g.gameObject);
    }

    /// <summary>위로 떠오르며 사라지는 효과 (+1 같은 글자)</summary>
    IEnumerator FloatAway(RectTransform rt)
    {
        var cg = rt.gameObject.AddComponent<CanvasGroup>();
        Vector2 from = rt.anchoredPosition;
        for (float t = 0; t < 0.9f; t += Time.unscaledDeltaTime)
        {
            if (rt == null) yield break;
            rt.anchoredPosition = from + new Vector2(0, t * 60f);
            cg.alpha = 1f - t / 0.9f;
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
    }

    // ------------------------------------------------------------ 힌트
    /// <summary>화면 안에 보이는, 아직 못 찾은 위험한 사람 (가운데에 가까운 사람 우선)</summary>
    Person HintTarget()
    {
        Person best = null;
        foreach (var p in people)
        {
            if (!p.unsafeAct || p.found || p.escorted || p.rt == null) continue;
            if (Mathf.Abs(p.x) > HalfW - 60) continue;
            if (best == null || Mathf.Abs(p.x) < Mathf.Abs(best.x)) best = p;
        }
        return best;
    }

    /// <summary>힌트 1단계: 위험한 사람 주변 반짝임 / 2단계: 그 사람에게 화살표·동그라미</summary>
    protected override void ApplyHint(int level)
    {
        ClearHints();
        var target = HintTarget();
        if (target == null)
        {
            gm.Say("곧 위험한 사람이 나타나요! 움직임을 잘 지켜봐요.");
            unsafeSpawnT = Mathf.Min(unsafeSpawnT, 0.3f);
            return;
        }
        if (level == 1)
        {
            // 그 사람 근처 반짝임 (사람을 따라 움직임, 정확한 위치는 아님)
            var s = Sparkle(target.rt, new Vector2(Random.Range(-40f, 40f), Random.Range(-30f, 30f)), target.h * 1.9f);
            s.transform.SetAsFirstSibling();
            hintObjs.Add(s.gameObject);
            gm.Say("반짝이는 곳 근처 사람의 움직임을 잘 봐요!");
        }
        else
        {
            hintObjs.Add(HintRing(target.rt, Vector2.zero, target.h * 1.35f).gameObject);
            gm.Say(target.kind == Kind.Run ? "동그라미 안의 사람은 뛰고 있어요! 눌러 봐요."
                : target.kind == Kind.LineCross ? "동그라미 안의 사람은 안전선을 넘었어요! 눌러 봐요."
                : "동그라미 안의 아이는 공놀이를 해요! 눌러 봐요.");
        }
    }

    /// <summary>결정 시간 안에 못 찾으면: 위험한 사람 한 명을 동그라미로 알려 줌 (아이가 직접 눌러야 함)</summary>
    protected override void OnDecisionTimeout() => ApplyHint(2);
}
