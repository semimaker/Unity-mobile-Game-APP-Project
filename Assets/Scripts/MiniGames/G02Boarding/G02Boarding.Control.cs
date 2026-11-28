using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;
using UnityEngine;

/// <summary>G02 — 카드 끌어 놓기 + [안내하기] 판정·손님 안내</summary>
public partial class G02Boarding
{
    // ------------------------------------------------------------ 카드 조작
    void OnCardClick(DragItem d)
    {
        if (busy || finished || gm.PopupOpen) return;
        int c = d.id;
        if (cardSlot[c] >= 0) { ReturnCard(c); return; } // 놓은 카드를 다시 터치하면 아래로
        for (int s = 0; s < 3; s++)
            if (slotCard[s] < 0) { PlaceCard(c, s); return; }
    }

    /// <summary>카드를 놓았을 때: 빈칸 위면 그 칸에, 아니면 원래 자리로</summary>
    void OnCardDrop(DragItem d, Vector2 screenPos)
    {
        if (busy || finished) { MoveCardHome(d.id); return; }
        for (int s = 0; s < 3; s++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(slots[s], screenPos, null))
            {
                PlaceCard(d.id, s);
                return;
            }
        }
        // 빈칸 밖에 놓으면 원래 자리로
        if (cardSlot[d.id] >= 0) MoveTo(d.id, SlotPos[cardSlot[d.id]]);
        else MoveCardHome(d.id);
    }

    /// <summary>카드 c 를 빈칸 s 에 놓음 (그 칸의 카드는 자리를 바꾸거나 트레이로)</summary>
    void PlaceCard(int c, int s)
    {
        int prev = cardSlot[c];
        if (prev >= 0) slotCard[prev] = -1;
        int occupant = slotCard[s];
        if (occupant >= 0 && occupant != c)
        {
            // 자리에 있던 카드는 원래 칸(없으면 트레이)으로
            if (prev >= 0) { slotCard[prev] = occupant; cardSlot[occupant] = prev; MoveTo(occupant, SlotPos[prev]); }
            else ReturnCard(occupant);
        }
        slotCard[s] = c;
        cardSlot[c] = s;
        MoveTo(c, SlotPos[s]);
        Sfx.Play(Sfx.Click, 0.5f);
        RegisterProgress();
        UpdateGuideBtn();
    }

    /// <summary>카드 c 를 칸에서 빼서 트레이로 되돌림</summary>
    void ReturnCard(int c)
    {
        if (cardSlot[c] >= 0) slotCard[cardSlot[c]] = -1;
        cardSlot[c] = -1;
        MoveCardHome(c);
        UpdateGuideBtn();
    }

    void MoveCardHome(int c) => MoveTo(c, TrayPos[cardTray[c]]);

    /// <summary>카드 c 를 pos 로 부드럽게 이동</summary>
    void MoveTo(int c, Vector2 pos)
    {
        if (cards[c] == null) return;
        StartCoroutine(UIKit.MoveTo((RectTransform)cards[c].transform, pos, 0.18f));
    }

    /// <summary>[안내하기] 버튼은 3칸을 다 채웠을 때만 누를 수 있음</summary>
    void UpdateGuideBtn()
    {
        bool full = slotCard[0] >= 0 && slotCard[1] >= 0 && slotCard[2] >= 0;
        guideBtn.interactable = full && !busy; // 3칸을 모두 채우기 전에는 비활성화
    }

    /// <summary>위쪽 진행 글자(손님 n / 5 · 다시 n / m)와 별 갱신</summary>
    void UpdateProgress()
    {
        SetProgress(retryRound
            ? $"다시 {qPos + 1} / {queue.Count}"
            : $"손님 {Mathf.Min(served + 1, 5)} / 5");
        SetStars(success);
    }

    // ------------------------------------------------------------ 안내하기
    void OnGuide()
    {
        if (busy || finished || gm.PopupOpen) return;
        bool ok = slotCard[0] == 0 && slotCard[1] == 1 && slotCard[2] == 2;
        StartCoroutine(Result(ok, false));
    }

    /// <summary>[안내하기] 판정: 맞으면 탑승 장면, 틀리면 올바른 순서를 보여 줌 → 다음 손님</summary>
    IEnumerator Result(bool ok, bool assisted)
    {
        busy = true;
        UpdateGuideBtn();
        ClearHints();
        foreach (var c in cards) if (c != null) c.locked = true;
        var p = All[queue[qPos]];

        if (ok)
        {
            success++;
            ProblemSolved(assisted);
            wrongCount = 0;
            Praise("안전하게 탔어요!", p.rule);
            // 탑승 장면: 문이 열리고 → 내리는 사람이 먼저 내리고 → 앞사람이 먼저 타고 → 손님이 타고 → 문이 닫힘
            yield return BoardingScene();
        }
        else
        {
            // 손님은 제자리에서 안전하게 대기, 올바른 순서를 보여 줌
            RegisterWrong();
            ProblemMissed();
            failed.Add(queue[qPos]);
            yield return new WaitForSecondsRealtime(0.3f);
            for (int c = 0; c < 3; c++) { cardSlot[c] = c; slotCard[c] = c; MoveTo(c, SlotPos[c]); }
            gm.Toast("이 순서가 안전해요!", Pal.Blue);
            gm.Say(p.rule);
            for (int c = 0; c < 3; c++) Badge(cards[c].transform, c + 1);
            yield return new WaitForSecondsRealtime(1.6f);
        }

        UpdateProgress();
        yield return new WaitForSecondsRealtime(1.0f); // 1초 후 다음 손님
        if (!retryRound) served++;
        busy = false;
        Next();
    }

    /// <summary>다음 손님으로. 다 끝났으면 3명 이상 성공 = 완료, 아니면 "다시 해볼까요?"</summary>
    void Next()
    {
        qPos++;
        if (qPos < queue.Count) { ShowPassenger(); return; }

        if (success >= 3) { CompleteAfter(0.5f); return; }

        // G02-1 다시 해볼까요? 클립보드: 부족한 인원만큼 다시 등장, 이번엔 힌트와 함께
        int need = 3 - success;
        gm.ShowRetryPopup(index, GameState.RetryLine[index], GameState.RetryBody[index], () => // 13 TryAgain 그림
        {
            var again = new List<int>();
            foreach (var f in failed) if (again.Count < need && !again.Contains(f)) again.Add(f);
            while (again.Count < need) again.Add(Random.Range(0, All.Length));
            failed.Clear();
            queue = again;
            qPos = 0;
            retryRound = true;
            ShowPassenger();
        });
    }

    /// <summary>카드 왼쪽 위 주황 순서 번호</summary>
    void Badge(Transform card, int n)
    {
        var b = UIKit.Dot(card, Pal.Orange, new Vector2(-CardSize.x / 2 + 26, CardSize.y / 2 - 24), 46, "OrderBadge");
        UIKit.Label(b.transform, n.ToString(), 30, Color.white);
    }
}
