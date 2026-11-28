using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>G02 — 정답일 때의 탑승 장면 (문 열림 → 내리는 사람 → 줄 선 사람 → 가방 들기 → 손님 탑승 → 문 닫힘)</summary>
public partial class G02Boarding
{
    /// <summary>
    /// 정답일 때의 탑승 장면: 열차 문이 열림 → 내리는 사람들이 먼저 내림 → 줄 선 앞사람이 먼저 탐 → (가방 손님은 가방을 듦)
    /// → 손님이 타고 → 문이 닫힘
    /// </summary>
    IEnumerator BoardingScene()
    {
        var door = trainRt != null ? trainRt.Find("Door")?.GetComponent<Image>() : null;
        Color closed = door != null ? door.color : Color.white;
        Color open = Pal.Hex("2B3245");

        // 문 열림
        Sfx.Play(Sfx.Sparkle, 0.4f);
        yield return DoorColor(door, closed, open, 0.35f);

        // 1) 내리는 사람 먼저
        var exiters = new List<RectTransform>();
        var boarders = new List<RectTransform>();
        foreach (Transform c in propRoot)
        {
            if (c.name == "Exiter") exiters.Add((RectTransform)c);
            else if (c.name == "Boarder") boarders.Add((RectTransform)c);
        }
        if (exiters.Count > 0)
        {
            gm.Say("먼저 내리는 사람을 기다려요.");
            for (int i = 0; i < exiters.Count; i++)
            {
                var e = exiters[i];
                StartCoroutine(UIKit.MoveTo(e, e.anchoredPosition + new Vector2(520 + i * 60, -8), 1.4f));
                StartCoroutine(UIKit.Fade(e.GetComponent<CanvasGroup>(), 0, 1.4f));
                yield return new WaitForSecondsRealtime(0.35f);
            }
            yield return new WaitForSecondsRealtime(1.2f);
        }

        // 2) 줄 선 사람이 열차(문)에서 가까운 순서대로 = 가장 오른쪽 사람부터
        boarders.Sort((a, b) => b.anchoredPosition.x.CompareTo(a.anchoredPosition.x));
        foreach (var b in boarders)
        {
            yield return UIKit.MoveTo(b, DoorPos, 0.6f);
            yield return UIKit.Fade(b.GetComponent<CanvasGroup>(), 0, 0.2f);
        }

        // 2-1) 가방 손님: 바닥의 가방을 손에 들고 (가방이 손님에게 붙어 함께 움직임)
        var bag = propRoot.Find("Bag") as RectTransform;
        if (bag != null)
        {
            gm.Say("가방을 꼭 챙겨 들고 타요!");
            bag.SetParent(passengerRoot, true);                       // 이제 손님과 함께 움직이고 함께 사라진다
            yield return UIKit.MoveTo(bag, new Vector2(58, -30), 0.45f); // 오른손 옆 (손님 키 170 기준)
            bag.localScale = Vector3.one * 0.85f;
            yield return new WaitForSecondsRealtime(0.25f);
        }

        // 3) 손님이 탑승
        if (exiters.Count > 0 || boarders.Count > 0) gm.Say("이제 차례대로 타요!");
        yield return UIKit.MoveTo(passengerRoot, DoorPos, 1.0f);
        yield return UIKit.Fade(passengerCg, 0, 0.3f);

        // 문 닫힘
        yield return DoorColor(door, open, closed, 0.35f);
    }

    /// <summary>열차 문 색을 dur 초 동안 바꿈 (열림·닫힘 표시)</summary>
    IEnumerator DoorColor(Image door, Color from, Color to, float dur)
    {
        if (door == null) yield break;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            if (door == null) yield break;
            door.color = Color.Lerp(from, to, t / dur);
            yield return null;
        }
        if (door != null) door.color = to;
    }
}
