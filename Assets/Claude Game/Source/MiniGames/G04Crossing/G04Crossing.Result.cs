using System.Collections.Generic;
using System.Collections;
using UnityEngine;

/// <summary>G04 — 도착·실패 판정 + 결과 그림 + 힌트</summary>
public partial class G04Crossing
{
    // ------------------------------------------------------------ 결과
    IEnumerator Fail(bool noMom)
    {
        busy = true;
        RegisterWrong(detRt);
        yield return new WaitForSecondsRealtime(0.5f);
        busy = false;

        // G04-1 실패 안내 팝업 (바깥 터치로 닫히지 않음)
        var size = new Vector2(1160, 820);
        var card = gm.OpenPopup(noMom ? "건널목은 엄마와 함께 건너야 해요!" : "기차가 지나갈 땐 멈춰서 기다려요!", null, size, false);
        var pic = UIKit.Box(card, Pal.Bg, new Vector2(0, 40), new Vector2(700, 380), 24, "Illustration");
        if (noMom)
        {
            CharacterArt.Build(pic.transform, 200, -1, CharacterArt.Down, CharacterArt.KidTint).anchoredPosition = new Vector2(-70, -40);
            CharacterArt.BuildMom(pic.transform, 260).anchoredPosition = new Vector2(80, -10);
            UIKit.Dot(pic.transform, Pal.Hex("FFD9B8"), new Vector2(0, -60), 34, "Hands");
            UIKit.TxtAt(pic.transform, "♥", 60, Pal.Red, new Vector2(0, 130), new Vector2(80, 80));
        }
        else
        {
            var bar = UIKit.Rect(pic.transform, "Bar").Place(new Vector2(60, 0), new Vector2(360, 24));
            for (int i = 0; i < 6; i++)
                UIKit.Img(bar, i % 2 == 0 ? Pal.Red : Color.white).rectTransform.Place(new Vector2(-150 + i * 60, 0), new Vector2(60, 24));
            UIKit.Box(pic.transform, Pal.Text, new Vector2(-130, -40), new Vector2(16, 200), 4, "Post");
            UIKit.Dot(pic.transform, Pal.Red, new Vector2(-130, 80), 40).Add<UIBlink>();
            CharacterArt.Build(pic.transform, 180, -1, CharacterArt.Up, CharacterArt.KidTint).anchoredPosition = new Vector2(80, -90);
            UIKit.TxtAt(pic.transform, "멈춰요!", 40, Pal.Red, new Vector2(230, 110), new Vector2(200, 60));
        }
        UIKit.Btn(card, "다시 하기", new Vector2(0, -size.y / 2 + 110), new Vector2(520, 130), DS.BrownBtn, Color.white, () =>
        {
            gm.ClosePopupOf(card);
            // 시작 지점에서 다시 시작, 엄마 동행 초기화
            ResetBoard();
            problemHadWrong = true;
            gm.Say("처음부터 다시 해 봐요!");
        }, 46);
        gm.MarkDefaultLabel("다시 하기"); // Enter / 스페이스로도 누름
        gm.Say(noMom ? "건널목은 보호자와 함께 건너요." : "경보가 울리고 차단봉이 내려오면\n멈춰서 기다려요.");
    }

    /// <summary>목적지 도착 성공: 칭찬 후 게임 완료</summary>
    IEnumerator Success()
    {
        busy = true;
        ClearHints();
        ClearPathDots();
        handBtn.gameObject.SetActive(false);
        ProblemSolved();
        Praise("잘 도착했어요!", "건널목은 보호자와 함께 건너요.");
        yield return new WaitForSecondsRealtime(2.0f);
        Complete();
    }

    // ------------------------------------------------------------ 힌트
    /// <summary>현재 목표(엄마 옆 → 목적지)까지의 최단 경로</summary>
    List<Vector2Int> PathToGoal()
    {
        var goals = new HashSet<Vector2Int>();
        if (momWith) goals.Add(Dest);
        else
            foreach (var d in Dirs)
            {
                var n = mom + d;
                if (Walkable(n)) goals.Add(n);
            }
        if (goals.Contains(det)) return new List<Vector2Int>();

        var prev = new Dictionary<Vector2Int, Vector2Int>();
        var q = new Queue<Vector2Int>();
        q.Enqueue(det);
        prev[det] = det;
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            if (goals.Contains(c))
            {
                var path = new List<Vector2Int>();
                while (c != det) { path.Add(c); c = prev[c]; }
                path.Reverse();
                return path;
            }
            foreach (var d in Dirs)
            {
                var n = c + d;
                if (!Walkable(n) || prev.ContainsKey(n)) continue;
                if (!momWith && n == mom) continue;
                prev[n] = c;
                q.Enqueue(n);
            }
        }
        return null;
    }

    // ------------------------------------------------------------ 길 안내 점 (게임 시작부터 늘 보임)
    /// <summary>
    /// 지금 위치에서 목표(엄마 옆 → 손잡은 뒤엔 도착)까지의 최단 길에 주황 점을 찍는다.
    /// 한 칸씩 이동하면 밟고 지나간(또는 더는 길이 아닌) 점은 작아지며 사라지고, 새로 길이 된 칸에만 점이 생긴다.
    /// </summary>
    void RefreshPathDots()
    {
        if (pathLayer == null) return;
        var path = finished ? null : PathToGoal();
        var keep = new HashSet<Vector2Int>(path ?? new List<Vector2Int>());

        // 길에서 빠진 점 → 사라지기
        var gone = new List<Vector2Int>();
        foreach (var kv in pathDots) if (!keep.Contains(kv.Key)) gone.Add(kv.Key);
        foreach (var c in gone)
        {
            if (pathDots[c] != null) StartCoroutine(VanishDot(pathDots[c].rectTransform));
            pathDots.Remove(c);
        }

        // 새로 길이 된 칸 → 점
        foreach (var c in keep)
        {
            if (pathDots.ContainsKey(c)) continue;
            pathDots[c] = UIKit.Dot(pathLayer, Pal.Hex("F2AC6B"), CellPos(c), 18, "PathDot"); // 시안의 주황 점
        }
    }

    /// <summary>길 안내 점을 모두 바로 지움 (처음부터 다시 · 도착)</summary>
    void ClearPathDots()
    {
        foreach (var d in pathDots.Values) if (d != null) Destroy(d.gameObject);
        pathDots.Clear();
    }

    /// <summary>점이 0.25초 동안 작아지며 사라짐</summary>
    IEnumerator VanishDot(RectTransform rt)
    {
        for (float t = 0; t < 0.25f && rt != null; t += Time.unscaledDeltaTime)
        {
            rt.localScale = Vector3.one * (1f - t / 0.25f);
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
    }

    protected override void ApplyHint(int level) => RefreshHints(level);

    void RefreshHints() => RefreshHints(guideMode ? 2 : hintLevel);

    /// <summary>힌트 표시를 다시 그림 (1단계: 다음 칸 / 2단계: 가야 할 길 전체)</summary>
    void RefreshHints(int level)
    {
        ClearHints();
        if (level <= 0 || finished) return;
        var path = PathToGoal();
        if (path == null) return;
        if (path.Count == 0)
        {
            if (!momWith) gm.Say("[엄마 손 잡기]를 눌러요!");
            return;
        }

        // (가야 할 길 전체는 늘 보이는 길 안내 점 — RefreshPathDots)
        // 다음 이동 방향 화살표 — 엄마를 만나기 전까지만 (손잡은 뒤에는 길 안내 점만으로 충분)
        var step = path[0] - det;
        if (!momWith)
        {
            float angle = step.x > 0 ? -90 : step.x < 0 ? 90 : step.y > 0 ? 180 : 0;
            var arrow = UIKit.Arrow(hintLayer, Pal.Orange, CellPos(path[0]), 56, angle);
            arrow.Add<UIBlink>().min = 0.4f;
            hintObjs.Add(arrow.gameObject);
        }
        if (padBtns.TryGetValue(step, out var b))
        {
            var g = Sparkle(b.transform, Vector2.zero, 200, false);
            g.transform.SetAsFirstSibling();
            hintObjs.Add(g.gameObject);
        }
        if (alarm && path[0] == Crossing) gm.Say("기차가 지나갈 때까지 기다려요!");
    }

    /// <summary>10초 안에 못 정하면: 가야 할 길을 계속 보여 준다 (G04는 이동 게임이라 대신 움직여 주지 않음)</summary>
    protected override void OnDecisionTimeout()
    {
        guideMode = true;
        RefreshHints(2);
    }
}
