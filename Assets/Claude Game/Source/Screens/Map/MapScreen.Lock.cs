using System.Collections;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 M01 잠긴 장소] 처음에는 잠겨 있다가, 다른 사건을 해결해야 열리는 장소 (자물쇠).
//   - 2번 승강장은 건널목 사건을 해결해야 열린다 (UnlockAfter 표 한 곳에서 정함)
//   - 잠긴 장소: 회색 동그라미 + 흰 자물쇠 (BuildLockedSpot). 누르면 자물쇠가 흔들리고
//     가운데에 흰 안내 창 "건널목에서 사건이 일어났어요!"가 뜬 뒤 → 건널목 표시가 통통 튀어 눈길을 끈다 (OnLockedSpot)
//   - 건널목을 해결하고 돌아오면 "자물쇠가 풀렸어요!" (AnnounceUnlocked — MiniGameLauncher.CompleteGame 이 부름)
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    /// <summary>
    /// 장소(게임 번호) → 먼저 해결해야 하는 게임 번호 (-1 = 처음부터 열림).
    /// 2번 승강장(0)은 건널목(3)을 해결해야 열린다 — 건널목에서 안전하게 건너는 법을 배운 뒤 선로 건너편으로 가도록.
    /// </summary>
    static readonly int[] UnlockAfter = { 3, -1, -1, -1 };

    /// <summary>장소 i 가 아직 잠겨 있는지</summary>
    static bool SpotLocked(int i) => i < UnlockAfter.Length && UnlockAfter[i] >= 0 && !GameState.Completed[UnlockAfter[i]];

    /// <summary>잠긴 장소 표시: 회색 동그라미 + 흰 자물쇠 + 이름표. 누르면 흔들리며 무엇을 먼저 해야 하는지 안내.</summary>
    void BuildLockedSpot(RectTransform root, int i)
    {
        var tag = DS.Flat(root, Color.white, new Vector2(0, -36), new Vector2(210, 70), 35, "NameTag");
        UIKit.AddShadow(tag, DS.WhiteSide, new Vector2(0, -7));
        DS.T(tag.transform, GameState.Places[i], 34, DS.BrownSoft, new Vector2(0, 1), new Vector2(190, 56));
        var circle = UIKit.Img(root, Color.white, UIKit.Circle, "Badge");
        circle.rectTransform.Place(new Vector2(0, 52), new Vector2(104, 104));
        circle.raycastTarget = true;
        var fill = UIKit.Img(circle.transform, LockGray, UIKit.Circle, "Fill");
        fill.rectTransform.Place(Vector2.zero, new Vector2(88, 88));
        // 자물쇠: 고리(둥근 띠의 위쪽 절반이 몸통 위로 보임) + 몸통 + 열쇠 구멍
        var shackle = UIKit.Img(circle.transform, Color.white, UIKit.Ring, "Shackle");
        shackle.rectTransform.Place(new Vector2(0, 12), new Vector2(38, 42));
        DS.Flat(circle.transform, Color.white, new Vector2(0, -8), new Vector2(48, 36), 8, "LockBody");
        DS.Flat(circle.transform, LockGray, new Vector2(0, -6), new Vector2(8, 14), 4, "KeyHole");
        tag.raycastTarget = true;
        tag.Add<Clickable>().onClick = _ => OnSpotTapped(i);
        UIKit.MakeButton(circle, () => OnSpotTapped(i));
    }
    static readonly Color LockGray = Pal.Hex("B5ABA3");

    /// <summary>잠긴 장소를 눌렀을 때: 자물쇠가 흔들리고 안내</summary>
    void OnLockedSpot(int i)
    {
        Sfx.Play(Sfx.Wrong, 0.4f);
        int need = UnlockAfter[i];
        Say($"{GameState.Places[i]}{TopicParticle(GameState.Places[i])} 아직 잠겨 있어요!\n{GameState.Places[need]} 사건을 먼저 해결해 주세요.");
        if (spotUIs.Count > i)
        {
            var badge = spotUIs[i].Find("Badge") as RectTransform;
            if (badge != null) StartCoroutine(UIKit.Shake(badge, 0.4f, 10f));
        }
        ShowLockNotice($"{GameState.Places[need]}에서 사건이 일어났어요!", need);
    }

    /// <summary>잠긴 장소 안내 창이 저절로 닫히기까지 (초)</summary>
    const float LockNoticeTime = 2.2f;

    /// <summary>
    /// 자물쇠를 누르면 저절로 뜨는 안내 창: 흰 바탕에 검은 글씨 (예: "건널목에서 사건이 일어났어요!").
    /// 잠깐 보여 준 뒤(또는 화면을 누르면) 닫히고 → 먼저 해결할 장소(target)의 표시가 통통 튀며 눈길을 끈다.
    /// </summary>
    void ShowLockNotice(string text, int target)
    {
        bool closed = false;
        RectTransform root = null;
        void Close()
        {
            if (closed) return;
            closed = true;
            if (root != null) ClosePopup(root.gameObject);
            if (spotUIs.Count > target) StartCoroutine(AttentionHop(spotUIs[target]));
        }
        root = OpenLayer(new Color(0f, 0f, 0f, 0.12f), true, () => { closed = true; if (spotUIs.Count > target) StartCoroutine(AttentionHop(spotUIs[target])); });
        var card = DS.Flat(root, Color.white, Vector2.zero, new Vector2(820, 170), 40, "LockNotice");
        UIKit.AddShadow(card, DS.WhiteSide, new Vector2(0, -8));
        card.raycastTarget = true;
        card.Add<Clickable>().onClick = _ => Close();
        DS.T(card.transform, text, 48, new Color(0.13f, 0.12f, 0.12f), Vector2.zero, new Vector2(760, 130));
        StartCoroutine(UIKit.PopIn(card.transform, 0.3f));
        Sfx.Play(Sfx.Alert, 0.35f);
        StartCoroutine(UIKit.Delay(LockNoticeTime, Close));
    }

    /// <summary>장소 표시가 두 번 통통 튀어 "여기예요!" 하고 눈길을 끈다 (느낌표 배지만 — 위치는 UpdateMap 이 옮김)</summary>
    IEnumerator AttentionHop(RectTransform spot)
    {
        var badge = spot != null ? spot.Find("Badge") : null;
        if (badge == null) yield break;
        for (int n = 0; n < 2; n++)
        {
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                if (badge == null) yield break;
                float k = Mathf.Sin(t / 0.35f * Mathf.PI);
                badge.localScale = Vector3.one * (1f + 0.35f * k);
                yield return null;
            }
            if (badge != null) badge.localScale = Vector3.one;
        }
    }

    /// <summary>
    /// 방금 해결한 게임(solved) 덕분에 열린 장소가 있으면: 그 장소 표시가 톡 튀어나오며 "열렸어요!" 안내 (MiniGameLauncher.CompleteGame).
    /// </summary>
    void AnnounceUnlocked(int solved)
    {
        for (int i = 0; i < UnlockAfter.Length; i++)
        {
            if (UnlockAfter[i] != solved || GameState.Completed[i]) continue;
            if (spotUIs.Count > i) StartCoroutine(UIKit.PopIn(spotUIs[i], 0.5f));
            Sfx.Play(Sfx.Sparkle, 0.5f);
            Say($"자물쇠가 풀렸어요!\n이제 {GameState.Places[i]}에 갈 수 있어요!");
        }
    }
}
