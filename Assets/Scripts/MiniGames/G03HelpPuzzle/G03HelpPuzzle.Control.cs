using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;
using UnityEngine;

/// <summary>G03 — 퍼즐 조각 끌어 맞추기 + 힌트</summary>
public partial class G03HelpPuzzle
{
    // ------------------------------------------------------------ 조각 조작
    void OnPieceBegin(DragItem d)
    {
        var p = pieces[d.id];
        // 집어 들면 똑바로
        StartCoroutine(UIKit.RotateTo(p.rt, 0, 0.12f));
        RegisterProgress();
    }

    /// <summary>퍼즐 조각을 놓았을 때: 제자리 가까우면 끼우고, 아니면 원래 자리로</summary>
    void OnPieceDrop(DragItem d, Vector2 screenPos)
    {
        var p = pieces[d.id];
        if (busy || finished || puzzleDone) { ReturnHome(p); return; }

        // 가장 가까운 칸
        int best = -1;
        float bestD = float.MaxValue;
        for (int i = 0; i < 4; i++)
        {
            float dist = Vector2.Distance(p.rt.anchoredPosition, CellAreaPos(i));
            if (dist < bestD) { bestD = dist; best = i; }
        }

        if (bestD > 130f) { ReturnHome(p); return; } // 판 밖: 그냥 제자리로

        if (best == p.cell) Snap(p);
        else
        {
            // 맞지 않는 자리에 놓으면 제자리로 돌아감
            consecutiveFails++;
            RegisterWrong();
            ReturnHome(p);
            if (consecutiveFails >= 2)
            {
                // 2회 연속 실패 시 들어갈 자리 반짝임
                ClearHints();
                hintObjs.Add(Sparkle(puzzleRoot, CellAreaPos(p.cell), 300).gameObject);
                gm.Say("반짝이는 자리에 놓아 봐요!");
            }
        }
    }

    /// <summary>조각을 처음 자리·각도로 되돌림</summary>
    void ReturnHome(Piece p)
    {
        StartCoroutine(UIKit.MoveTo(p.rt, p.home, 0.25f));
        StartCoroutine(UIKit.RotateTo(p.rt, p.homeRot, 0.25f));
    }

    /// <summary>조각을 제자리에 끼움 (다 끼우면 PuzzleDone)</summary>
    void Snap(Piece p)
    {
        p.placed = true;
        p.item.locked = true;
        p.face.raycastTarget = false;
        // 판에 쏙 들어가 납작해짐 (그림자 사라지고 두께 얇아짐)
        if (p.shadow != null) p.shadow.gameObject.SetActive(false);
        if (p.side != null) StartCoroutine(UIKit.MoveTo(p.side, new Vector2(0, -3), 0.15f));
        StartCoroutine(UIKit.MoveTo(p.rt, CellAreaPos(p.cell), 0.15f));
        StartCoroutine(UIKit.RotateTo(p.rt, 0, 0.15f));
        Sfx.Play(Sfx.Sparkle, 0.5f);
        consecutiveFails = 0;
        ClearHints();
        ResetHintState();
        RegisterProgress();

        bool all = true;
        foreach (var q in pieces) if (!q.placed) all = false;
        if (all && !puzzleDone) StartCoroutine(PuzzleDone());
    }

    /// <summary>퍼즐 완성: 밑그림이 컬러로 바뀌는 연출 + 칭찬 후 도움 요청 방법 팝업</summary>
    IEnumerator PuzzleDone()
    {
        puzzleDone = true;
        busy = true;
        yield return new WaitForSecondsRealtime(0.3f);
        ProblemSolved();
        completedCount++;
        SetStars(completedCount);

        // 완성 연출: 밑그림이 컬러로 바뀌며 아이가 도와줄 사람에게 다가감
        foreach (var p in pieces) if (p.rt != null) Destroy(p.rt.gameObject);
        pieces.Clear();
        var clip = UIKit.Img(board, Color.white, null, "ColorClip");
        clip.rectTransform.Place(Vector2.zero, SceneSize);
        clip.Add<RectMask2D>();
        colorScene = BuildScene(clip.rectTransform, puzzle);
        var kid = colorScene.Find("Kid") as RectTransform;
        if (kid != null) StartCoroutine(UIKit.MoveTo(kid, kid.anchoredPosition + new Vector2(50, 0), 1.0f));
        Praise("잘 맞췄어요!", null);
        yield return new WaitForSecondsRealtime(1.6f);
        busy = false;
        ShowHelpPopup();
    }

    /// <summary>G03-1 도움 요청 완성 팝업 (바깥 터치로 닫히지 않음)</summary>
    void ShowHelpPopup()
    {
        int idx = puzzle;
        var size = new Vector2(1200, 940);
        var card = gm.OpenPopup("이렇게 도움을 요청해요!", null, size, false);
        var holder = UIKit.Rect(card, "Scene").Place(new Vector2(0, 50), SceneSize);
        holder.localScale = Vector3.one * 1.18f;
        holder.Add<RectMask2D>();
        BuildScene(holder, idx);

        var bubble = UIKit.Box(card, Pal.Bg, new Vector2(0, -245), new Vector2(1000, 80), 40, "Request");
        UIKit.Label(bubble.transform, $"{Targets[idx]} : \"{Requests[idx]}\"", 36, Pal.Text);

        bool last = idx >= 2;
        UIKit.Btn(card, last ? "완료하기" : "다음 친구 돕기", new Vector2(0, -size.y / 2 + 100), new Vector2(560, 120),
            DS.BrownBtn, Color.white, () =>
            {
                gm.ClosePopupOf(card);
                if (last) Complete();
                else
                {
                    puzzle++;
                    BuildPuzzle();
                }
            }, 44);
        gm.MarkDefaultLabel(last ? "완료하기" : "다음 친구 돕기"); // Enter / 스페이스로도 누름

        gm.Say(Rules[idx]);
    }

    // ------------------------------------------------------------ 힌트
    Piece FirstUnplaced()
    {
        foreach (var p in pieces) if (!p.placed) return p;
        return null;
    }

    /// <summary>힌트 1단계: 다음 조각 반짝임 / 2단계: 그 조각이 들어갈 자리 표시</summary>
    protected override void ApplyHint(int level)
    {
        var p = FirstUnplaced();
        if (p == null || puzzleDone) return;
        ClearHints();
        if (level == 1)
        {
            // 들어갈 자리 반짝임
            hintObjs.Add(Sparkle(puzzleRoot, CellAreaPos(p.cell), 300).gameObject);
            var pulse = p.rt.Add<UIPulse>();
            pulse.amount = 0.06f;
            gm.Say("반짝이는 자리에 맞는 조각을 찾아요!");
            StartCoroutine(StopPulse(pulse, 4f));
        }
        else
        {
            // 대신 맞춰 주지 않음: 조각과 들어갈 자리를 함께 반짝여 주고, 화살표로 연결 (아이가 직접 끌어야 함)
            hintObjs.Add(Sparkle(puzzleRoot, CellAreaPos(p.cell), 320).gameObject);
            var glow = UIKit.Img(puzzleRoot, Pal.Yellow.A(0.85f), UIKit.Glow, "PieceGlow");
            glow.rectTransform.Place(p.rt.anchoredPosition, CellSize * 1.5f);
            glow.transform.SetSiblingIndex(p.rt.GetSiblingIndex());
            glow.Add<UIPulse>().amount = 0.12f;
            hintObjs.Add(glow.gameObject);
            Vector2 from = p.rt.anchoredPosition, to = CellAreaPos(p.cell);
            Vector2 dir = (to - from).normalized;
            var arrow = UIKit.Arrow(puzzleRoot, Pal.Orange, Vector2.Lerp(from, to, 0.5f), 90, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f, Color.white);
            arrow.Add<UIPulse>().amount = 0.15f;
            hintObjs.Add(arrow.gameObject);
            gm.Say("반짝이는 조각을 화살표 쪽으로 직접 끌어 봐요!");
        }
    }

    /// <summary>t 초 뒤 반짝임 효과를 끔</summary>
    IEnumerator StopPulse(UIPulse pulse, float t)
    {
        yield return new WaitForSecondsRealtime(t);
        if (pulse != null)
        {
            pulse.transform.localScale = Vector3.one;
            Destroy(pulse);
        }
    }

    /// <summary>정답 안내 모드: 남은 퍼즐은 자동 완성 연출로 진행</summary>
    IEnumerator AutoComplete()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        problemHintUsed = true;
        foreach (var p in new List<Piece>(pieces))
        {
            if (p.placed || p.rt == null) continue;
            gm.Say("조각이 제자리를 찾아가요!");
            Snap(p);
            yield return new WaitForSecondsRealtime(0.45f);
        }
    }
}
