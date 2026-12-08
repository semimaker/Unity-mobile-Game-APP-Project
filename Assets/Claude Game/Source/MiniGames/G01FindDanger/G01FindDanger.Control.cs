using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine;

/// <summary>
/// G01 — 사람 누르기 + 정답 칭찬 카드 + 힌트 (Popup_Flow.md 미니게임 1)
///   위험한 사람을 누르면 → 11 정답 카드(Popup_Clear_Game1: 행동에 맞는 카드 · 헤더는 찾은 순서대로) → [다음] → 게임 계속
///   마지막 사람까지 찾으면 [다음] 뒤에 13 결과 "사건 해결!"
///   오답 개념 없음: 안전한 사람을 눌러도 시간이 줄지 않는다 (안내 말만). 실패는 제한 시간 초과뿐.
/// </summary>
public partial class G01FindDanger
{
    bool clearPending;                 // 찾은 뒤 칭찬 카드가 뜨기 전 (그 사이에는 누르지 않음)

    // ------------------------------------------------------------ 입력
    void OnPerson(Person p, PointerEventData e)
    {
        if (finished || guideMode || gm.PopupOpen || clearPending || p.found || p.escorted) return;
        if (p.unsafeAct)
        {
            Found(p);
            return;
        }
        // 안전한 사람을 누름: 벌점 없이 안내만 (힌트 단계는 올라감)
        RegisterWrong();
        gm.Say(p.kind == Kind.Family ? "엄마 손을 잡고 천천히 걷는 안전한 사람이에요!" : "천천히 걷는 안전한 사람이에요!");
    }

    /// <summary>위험한 사람을 맞게 눌렀을 때: 찾은 수 +1, 그 사람을 멈춰 세우고 초록 동그라미 → 잠깐 뒤 칭찬 카드</summary>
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

        var ring = UIKit.Img(p.rt, DS.ChipOn, UIKit.Ring, "FoundRing");
        ring.rectTransform.Place(Vector2.zero, new Vector2(p.h * 1.25f, p.h * 1.25f));
        StartCoroutine(UIKit.PopIn(ring.transform, 0.3f));
        var badge = UIKit.Img(p.rt, Color.white, UIKit.Circle, "Badge");
        badge.rectTransform.Place(new Vector2(0, p.h * 0.68f), new Vector2(52, 52));
        UIKit.Img(badge.transform, DS.ChipOn, UIKit.Circle, "Fill").rectTransform.Place(Vector2.zero, new Vector2(44, 44));
        DS.T(badge.transform, "✓", 30, Color.white, Vector2.zero, new Vector2(44, 44));

        SetStars(foundCount);
        UpdateHud();
        Sfx.Play(Sfx.Correct, 0.5f);
        if (p.kind == Kind.Ride) riderCaught = true;          // 휴대폰 아이는 다시 나오지 않음
        if (!(p.kind == Kind.Ride && p.state == 1)) SendStaff(p); // 에스컬레이터를 타는 중이면 그대로 올라가 사라짐 (카드를 닫은 뒤)
        NewProblem();

        // 동그라미가 보이도록 잠깐 뒤에 칭찬 카드 (그동안 게임은 그대로, 카드가 열려 있으면 모두 멈춤)
        int n = foundCount;
        string look = p.look;
        var kind = p.kind;
        clearPending = true;
        StartCoroutine(UIKit.Delay(0.6f, () =>
        {
            clearPending = false;
            if (finished) return;
            ShowClearPopup(ClearCardOf(kind), ClearHeader(n), null, Rules[(int)kind],
                (parent, h) => look != null && LookAvailable(look) ? BuildLook(parent, look, h) : null,
                () =>
                {
                    if (foundCount >= Goal && !completing)
                    {
                        completing = true;
                        Complete(); // 13 결과 "사건 해결!"
                    }
                });
        }));
    }

    /// <summary>찾은 행동 → 칭찬 카드 (Popup_Clear_Game1 레이어)</summary>
    static string ClearCardOf(Kind kind) => kind switch
    {
        Kind.Ride => "popup_Game1_Escalator",   // 에스컬레이터 밖으로 몸을 내미는 아이
        Kind.LineCross => "popup_Game1_YellowLine", // 노란선을 넘어 다니는 아이
        _ => "popup_Game1_Run",                 // 캐리어를 끌며 뛰어다니는 아이
    };

    /// <summary>위쪽 진행 글자(찾은 사람 수)를 갱신</summary>
    void UpdateHud()
    {
        SetProgress($"찾은 사람 {foundCount} / {Goal}");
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
            gm.Say("곧 위험한 사람이 나타나요! 에스컬레이터 쪽을 잘 지켜봐요.");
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
            gm.Say(target.kind == Kind.Luggage ? "동그라미 안의 아이는 캐리어를 끌고 이리저리 다녀요! 눌러 봐요."
                : target.kind == Kind.LineCross ? "동그라미 안의 아이는 노란 안전선 위에 있어요! 눌러 봐요."
                : "동그라미 안의 아이는 휴대폰을 보며 에스컬레이터를 타요! 눌러 봐요.");
        }
    }

    /// <summary>결정 시간 안에 못 찾으면: 위험한 사람 한 명을 동그라미로 알려 줌 (아이가 직접 눌러야 함)</summary>
    protected override void OnDecisionTimeout() => ApplyHint(2);
}
