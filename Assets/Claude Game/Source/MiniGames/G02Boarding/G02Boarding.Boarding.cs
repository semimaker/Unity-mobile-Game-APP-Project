using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>G02 — 정답일 때의 탑승 장면 (열린 문으로 손님이 안전하게 탐). 문은 도입 때 열려 계속 열려 있다.</summary>
public partial class G02Boarding
{
    // CH_8_Body(214×272) 에 그려진 두 팔 — 그림 px 를 재서 둘러싼 다각형 (왼쪽 위가 0)
    static readonly CitizenRig.BakedArm Ch8BackArm = new CitizenRig.BakedArm
    {
        poly = new[] { new Vector2(0, 100), new Vector2(72, 101), new Vector2(86, 105), new Vector2(102, 118),
                       new Vector2(98, 142), new Vector2(62, 152), new Vector2(0, 156) },
        joint = new Vector2(94, 126), fold = 45f, swing = 6f, hand = new Vector2(18, 130), behind = true, carry = "_Bag",
    };
    static readonly CitizenRig.BakedArm Ch8FrontArm = new CitizenRig.BakedArm
    {
        poly = new[] { new Vector2(156, 140), new Vector2(172, 132), new Vector2(180, 124), new Vector2(190, 116),
                       new Vector2(214, 112), new Vector2(214, 196), new Vector2(184, 196), new Vector2(156, 184), new Vector2(152, 158) },
        joint = new Vector2(158, 150), fold = -40f, swing = -6f, hand = new Vector2(196, 140),
    };

    IEnumerator BoardingScene(Passenger p)
    {
        // 안절부절 멈춤
        var fidget = figRt != null ? figRt.GetComponent<UIBob>() : null;
        if (fidget != null) Destroy(fidget);
        gm.Say(p.boardLine);
        float walk = 1.0f;

        switch (p.prop)
        {
            case Prop.Alighting: // 내리는 사람 먼저 → 다 내린 뒤 탐
                for (int i = 0; i < propRoot.childCount; i++)
                {
                    var e = (RectTransform)propRoot.GetChild(i);
                    if (e.name != "Exiter") continue;
                    Walk(e, true, -1, 0.17f);              // 왼쪽(승강장 쪽)을 보고 걸어 내림
                    StartCoroutine(UIKit.MoveTo(e, e.anchoredPosition + new Vector2(-520 - i * 60, -8), 1.4f));
                    StartCoroutine(UIKit.Fade(e.GetComponent<CanvasGroup>(), 0, 1.4f));
                    yield return new WaitForSecondsRealtime(0.35f);
                }
                yield return new WaitForSecondsRealtime(1.3f);
                walk = 1.4f;
                break;

            case Prop.Phone: // 휴대폰을 넣고 발밑을 보며 탐
            {
                var phone = propRoot.Find("Phone") as RectTransform;
                if (phone == null) phone = phoneInHand;                         // 시민 그림(CH_6) 속 휴대폰
                if (phone != null) yield return UIKit.Fade(phone.GetComponent<CanvasGroup>(), 0, 0.4f);
                yield return new WaitForSecondsRealtime(0.3f);
                walk = 1.4f;
                break;
            }

            case Prop.Bag: // 가방을 들고 천천히 걸어감
            {
                var bag = propRoot.Find("Bag") as RectTransform;
                if (bag != null)
                {
                    bag.SetParent(passengerRoot, true);                         // 이제 손님과 함께 움직이고 함께 사라진다
                    yield return UIKit.MoveTo(bag, new Vector2(58, -30), 0.45f); // 오른손 옆 (손님 키 170 기준)
                    bag.localScale = Vector3.one * 0.85f;
                }
                // 짐 든 아이(CH_8)는 팔을 크게 벌리고 뛰는 자세로 그려져 있다 → 팔을 몸 쪽으로 모으고(가방은 손을 따라),
                // 다리를 몸 아래로 모으고, 몸을 세우고, 보폭을 줄여 차분히 걷는 자세로 바꾼 뒤 앞·뒷다리를 번갈아 천천히 걸어서 탄다
                var rig = figRt != null ? figRt.GetComponent<CitizenRig>() : null;
                if (rig != null)
                {
                    rig.SplitArm("_Body", Ch8BackArm, Ch8FrontArm);
                    rig.legGather = 22f;
                    rig.lean = 4f;
                    rig.stride = 0.7f;
                    yield return new WaitForSecondsRealtime(0.7f); // 자세를 가다듬는 모습이 보이게
                }
                walk = 4.0f; // 천천히 (다른 손님의 약 3배 시간)
                break;
            }
        }

        Walk(figRt, true, 1, p.prop == Prop.Bag ? 0.36f : 0.2f); // 문 쪽(오른쪽)을 보고 걸어감 (짐 든 손님은 느린 걸음)
        yield return UIKit.MoveTo(passengerRoot, DoorPos, walk);
        Walk(figRt, false);
        yield return UIKit.Fade(passengerCg, 0, 0.3f);
        yield return new WaitForSecondsRealtime(0.2f);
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
