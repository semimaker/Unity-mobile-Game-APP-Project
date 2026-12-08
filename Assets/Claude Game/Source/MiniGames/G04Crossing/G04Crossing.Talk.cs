using System.Collections;
using UnityEngine;

/// <summary>
/// G04 — 엄마 말풍선.
///   [출동!] 직후        : "나무와 부딪히면 안 돼! 길을 따라 와줘."
///   [엄마 손 잡기] 직후 : 기찻길을 건널 때 주변을 살피라는 한마디
///   말풍선은 엄마 옆에 떠서 엄마를 따라 움직이고, 잠시 뒤 사라진다 (조작은 막지 않음).
///   격자(grid)는 RectMask2D 로 잘리므로, 말풍선은 그 바깥 틀(grid 의 부모)에 그린다. 좌표는 grid 와 같다 (가운데 정렬).
/// </summary>
public partial class G04Crossing
{
    const string MomLineStart = "나무와 부딪히면 안 돼!\n길을 따라 와줘.";
    const string MomLineHold = "기찻길을 건널 때에는\n주변을 꼭 살펴봐야 돼!";

    RectTransform momBubble;
    Coroutine momTalkRoutine;

    /// <summary>[출동!] 직후: 엄마가 길을 따라 오라고 말함</summary>
    protected override void OnPlayStart()
    {
        MomSay(MomLineStart, 3.2f); // 두 줄이라 조금 더 길게
    }

    /// <summary>엄마 옆에 말풍선을 seconds 초 동안 띄운다 (이전 말풍선은 지움)</summary>
    void MomSay(string line, float seconds)
    {
        ClearMomTalk();
        if (momRt == null || grid == null) return;

        bool twoLines = line.Contains("\n");
        const int fontSize = 26;
        float w = 0f;
        foreach (var part in line.Split('\n')) w = Mathf.Max(w, part.Length * fontSize * 0.95f);
        w = Mathf.Clamp(w + 48f, 200f, 420f);
        float h = twoLines ? 96f : 60f;

        var root = UIKit.Rect(grid.parent, "MomTalk").Place(Vector2.zero, new Vector2(w, h));
        var tail = DS.Flat(root, Color.white, Vector2.zero, new Vector2(20, 20), 3, "Tail");
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.AddOutline(tail, Pal.Hex("E6D5C4"), new Vector2(2, -2));
        var body = DS.Flat(root, Color.white, Vector2.zero, new Vector2(w, h), 26, "Bubble");
        UIKit.AddOutline(body, Pal.Hex("E6D5C4"), new Vector2(2, -2));
        var text = DS.T(root, line, fontSize, DS.Brown, Vector2.zero, new Vector2(w - 20f, h - 8f));
        text.lineSpacing = 1.1f;
        foreach (var g in root.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;

        momBubble = root;
        PlaceMomTalk();
        StartCoroutine(UIKit.PopIn(root, 0.25f));
        Sfx.Play(Sfx.Talk, 0.5f);
        momTalkRoutine = StartCoroutine(MomTalkFollow(seconds));
    }

    /// <summary>말풍선이 엄마를 따라가다가 시간이 지나면 사라짐</summary>
    IEnumerator MomTalkFollow(float seconds)
    {
        float t = 0f;
        while (t < seconds && momBubble != null)
        {
            if (!gm.PopupOpen) t += Time.unscaledDeltaTime; // 일시정지 창이 열려 있으면 시간을 세지 않음
            PlaceMomTalk();
            yield return null;
        }
        momTalkRoutine = null;
        ClearMomTalk();
    }

    /// <summary>엄마 머리 옆: 엄마가 오른쪽 절반에 있으면 왼쪽 위에, 아니면 오른쪽 위에 (꼬리는 엄마 쪽)</summary>
    void PlaceMomTalk()
    {
        if (momBubble == null || momRt == null) return;
        Vector2 m = momRt.anchoredPosition;
        float w = momBubble.sizeDelta.x, h = momBubble.sizeDelta.y;
        float side = m.x > 0f ? -1f : 1f;
        float x = m.x + side * (Cell * 0.45f + w / 2f);
        float y = m.y + Cell * 0.35f;
        // 틀(격자 + 여백 20) 위쪽 밖으로 너무 나가지 않게
        float top = H * Cell / 2f + 20f;
        y = Mathf.Min(y, top - h / 2f);
        momBubble.anchoredPosition = new Vector2(x, y);
        var tail = momBubble.Find("Tail") as RectTransform;
        if (tail != null) tail.anchoredPosition = new Vector2(-side * (w / 2f - 2f), Mathf.Clamp(m.y - y, -h / 2f + 16f, h / 2f - 16f));
    }

    void ClearMomTalk()
    {
        if (momTalkRoutine != null) { StopCoroutine(momTalkRoutine); momTalkRoutine = null; }
        if (momBubble != null) { Destroy(momBubble.gameObject); momBubble = null; }
    }
}
