using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// G02 — 선택 판정 (Popup_Flow.md)
///   정답 → 손님이 안전하게 탐 → 칭찬 카드 11_Popup_Clear_Game2 (1번째 잘했어요 → 2번째 멋져요 → 3번째 대단해요) → [다음] → 다음 손님
///   오답 → 손님이 멈칫 → "다시 생각해볼까요?" 13_Popup_Retry_Game2 (손님별 문구) → [다시하기] → 같은 손님 다시
/// </summary>
public partial class G02Boarding
{
    void OnChoice(bool correct, Button picked)
    {
        if (busy || finished || gm.PopupOpen) return;
        if (correct) StartCoroutine(Right(picked));
        else StartCoroutine(Wrong(picked));
    }

    // ------------------------------------------------------------ 정답
    IEnumerator Right(Button picked)
    {
        busy = true;
        ClearHints();
        SetChoicesInteractable(false);
        if (picked != null) UIKit.AddOutline(picked.GetComponent<Image>(), Pal.Green, new Vector2(5, -5));
        success++;
        ProblemSolved();
        Sfx.Play(Sfx.Correct, 0.7f);
        yield return new WaitForSecondsRealtime(0.4f);

        yield return BoardSafely();
        if (finished) yield break;
        var p = All[qPos];
        int n = qPos + 1;
        // 같은 칭찬 카드 그림(게임1 카드)에 헤더는 순서대로, 본문은 이 손님 수칙으로 덮어 씀 · 그래픽 칸엔 이 손님
        ShowClearPopup(ClearCardFor(n), ClearHeader(n), p.clearBody, p.clearBody,
            (parent, h) => CitizenFigure(parent, p.citizen, h), Next);
    }

    // ------------------------------------------------------------ 오답
    /// <summary>손님이 문 쪽으로 가다 멈칫 → "다시 생각해볼까요?" → [다시하기] 로 같은 손님 다시</summary>
    IEnumerator Wrong(Button picked)
    {
        busy = true;
        ClearHints();
        SetChoicesInteractable(false);
        RegisterWrong(picked != null ? (RectTransform)picked.transform : null);

        // 멈칫: 문 쪽으로 몇 걸음 → 덜컥 멈춤(흔들림) → 제자리로
        var stop = PassengerHome + new Vector2(90, 0);
        Walk(figRt, true, 1, 0.12f);
        yield return UIKit.MoveTo(passengerRoot, stop, 0.25f);
        Walk(figRt, false);
        gm.Say("앗, 잠깐! 멈춰요!");
        yield return UIKit.Shake(passengerRoot);
        yield return new WaitForSecondsRealtime(0.3f);
        Walk(figRt, true, -1, 0.15f);              // 뒤돌아 제자리로
        yield return UIKit.MoveTo(passengerRoot, PassengerHome, 0.3f);
        Walk(figRt, false, 1);
        if (finished) yield break;

        var p = All[qPos];
        Sfx.Play(Sfx.Alert, 0.5f);
        var paper = gm.ClipboardPopup("다시 생각해볼까요?", p.retryLine, p.hint);
        DS.Btn(paper, "다시하기", new Vector2(0, -218), new Vector2(317, 119), DS.Kind.Orange, () =>
        {
            gm.ClosePopupOf(paper);
            RetrySame();
        }, 44);
        gm.MarkDefaultLabel("다시하기"); // Enter / 스페이스로도 누름
        gm.Say(p.retryLine);
    }

    /// <summary>같은 손님을 다시: 선택지를 새로 섞어 다시 고르게 함 (틀린 기록은 그대로)</summary>
    void RetrySame()
    {
        if (finished) return;
        ClearHints();
        BuildChoices(All[qPos]);
        SetChoicesInteractable(true);
        ShowBubble(true);
        busy = false;
        gm.Say(All[qPos].bubble.Replace("\n", " "));
    }

    /// <summary>선택지·말풍선을 치우고 손님이 안전하게 타는 장면 + 별 갱신</summary>
    IEnumerator BoardSafely()
    {
        SetChoicesVisible(false);
        ShowBubble(false);
        yield return BoardingScene(All[qPos]);
        UpdateProgress();
    }

    /// <summary>다음 손님으로. 3명을 모두 도왔으면 완료.</summary>
    void Next()
    {
        qPos++;
        busy = false;
        if (qPos >= All.Length) { CompleteAfter(0.3f); return; }
        ShowPassenger();
    }

    void SetChoicesInteractable(bool on)
    {
        if (choiceRoot == null) return;
        foreach (var b in choiceRoot.GetComponentsInChildren<Button>()) b.interactable = on;
    }
}
