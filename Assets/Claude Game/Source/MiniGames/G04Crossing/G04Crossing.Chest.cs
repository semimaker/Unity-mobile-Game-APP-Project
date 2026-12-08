using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// G04 — 엄마를 찾으러 가는 길의 여유 칸(막다른 길)에 놓인 보물상자.
///   · 탐정이 상자 칸이나 바로 옆 칸에 서서 상자를 누르면(또는 Enter/Space) 뚜껑이 열리고,
///     가운데에 안전 수칙 수첩이 뜬다. [알겠어요!] 로 닫는다.
///   · 멀리서 누르면 상자가 흔들리고 "보물상자 앞까지 가서 눌러요!" 안내.
///   · 먼저 연 상자에서 ChestRules[0], 다음 상자에서 ChestRules[1] 이 나온다 (어느 상자를 먼저 열어도 순서대로).
///     이미 연 상자를 다시 누르면 그 상자의 수칙을 다시 보여 준다.
///   · 연 상자는 다시하기(ResetBoard) 해도 열린 채로 둔다 (이미 익힌 수칙).
///   상자 칸을 바꿀 때는 Layout 의 '.' 칸이면서 정답 길(출발 → 엄마 옆 → 건널목 → 도착) 밖인 칸을 고른다.
/// </summary>
public partial class G04Crossing
{
    // 여유 칸: (1,3) = 왼쪽 아래 막다른 길, (8,3) = 오른쪽 끝 막다른 길 (둘 다 엄마에게 가는 길에서 한 칸 비켜 있음)
    static readonly Vector2Int[] ChestCells = { new Vector2Int(1, 3), new Vector2Int(8, 3) };

    static readonly string[] ChestRules =
    {
        "건널목을 건널 때에는\n주변을 잘 살펴야 합니다.",
        "어린이는 보호자의 지도를 받는 것이\n안전에 있어서 중요합니다.",
    };

    static readonly Color ChestWood = Pal.Hex("B9875F");
    static readonly Color ChestWoodDark = Pal.Hex("8A6650");
    static readonly Color ChestGold = Pal.Hex("E8B95A");
    static readonly Color ChestGoldDark = Pal.Hex("C9973F");
    static readonly Color ChestInside = Pal.Hex("5E4334");

    class Chest
    {
        public Vector2Int cell;
        public RectTransform root, lid, inside, lockRt, sparkle;
        public bool open;
        public int rule = -1;          // 이 상자에서 나온 수칙 번호
    }

    RectTransform chestLayer, chestHits;
    readonly List<Chest> chests = new List<Chest>();
    int chestRulesShown;               // 지금까지 꺼낸 수칙 수

    /// <summary>BuildGrid 에서: 바닥 타일 위 · 길 안내 점/캐릭터 아래 층에 보물상자를 놓는다 (누르는 자리는 캐릭터 위 층 chestHits)</summary>
    void BuildChests()
    {
        chestLayer = UIKit.Rect(grid, "Chests").Stretch();
        chestHits = UIKit.Rect(grid, "ChestHits").Stretch(); // BuildGrid 끝에서 캐릭터 층보다 위로 올림 (RaiseChestHits)
        chests.Clear();
        chestRulesShown = 0;
        foreach (var c in ChestCells)
        {
            if (!Walkable(c) || At(c) != '.')
            {
                Debug.LogWarning($"[G04] 보물상자 칸 {c} 이 바닥 칸이 아니라 건너뜁니다. ChestCells 를 확인하세요.");
                continue;
            }
            var chest = DrawChest(c);
            chests.Add(chest);
            // 누르는 자리: 칸 전체 (탐정이 상자 칸 위에 서 있어도 상자를 누를 수 있게 캐릭터보다 위)
            var hit = UIKit.Img(chestHits, new Color(0, 0, 0, 0), null, "ChestHit");
            hit.rectTransform.Place(CellPos(c), new Vector2(Cell - 8, Cell - 8));
            UIKit.MakeButton(hit, () => TryOpenChest(chest));
        }
    }

    /// <summary>BuildGrid 끝(캐릭터 층을 만든 뒤): 상자 누르는 층을 맨 위로</summary>
    void RaiseChestHits()
    {
        if (chestHits != null) chestHits.SetAsLastSibling();
    }

    /// <summary>닫힌 보물상자 그림 하나 (나무 상자 + 금색 띠·자물쇠, 살짝 숨 쉬듯 커졌다 작아짐)</summary>
    Chest DrawChest(Vector2Int cell)
    {
        var k = new Chest { cell = cell };
        var root = UIKit.Rect(chestLayer, "Chest").Place(CellPos(cell) + new Vector2(0, -4), new Vector2(70, 64));
        k.root = root;

        // 그림자 · 몸통
        UIKit.Img(root, new Color(0.3f, 0.25f, 0.2f, 0.18f), UIKit.Circle, "Shadow").rectTransform.Place(new Vector2(0, -28), new Vector2(66, 12));
        DS.Flat(root, ChestWoodDark, new Vector2(0, -12), new Vector2(64, 36), 6, "BodyEdge");
        DS.Flat(root, ChestWood, new Vector2(0, -10), new Vector2(60, 32), 5, "Body");
        foreach (float x in new[] { -20f, 20f })
            DS.Flat(root, ChestGold, new Vector2(x, -10), new Vector2(8, 32), 3, "Band");

        // 열렸을 때 보이는 안쪽 (어두운 속 + 금빛) — 처음엔 숨김
        k.inside = UIKit.Rect(root, "Inside").Place(new Vector2(0, 6), new Vector2(60, 14));
        DS.Flat(k.inside, ChestInside, Vector2.zero, new Vector2(58, 14), 4, "Dark");
        DS.Flat(k.inside, ChestGold, new Vector2(0, 2), new Vector2(40, 7), 3, "Glow");
        UIKit.Dot(k.inside, Color.white, new Vector2(-10, 3), 4, "Shine");
        k.inside.gameObject.SetActive(false);

        // 뚜껑 (둥근 윗부분, 따로 움직임) — 피벗 = 뒤쪽 아래
        var lid = UIKit.Rect(root, "Lid");
        lid.anchorMin = lid.anchorMax = new Vector2(0.5f, 0.5f);
        lid.pivot = new Vector2(0.5f, 0f);
        lid.sizeDelta = new Vector2(66, 24);
        lid.anchoredPosition = new Vector2(0, 1);
        DS.Flat(lid, ChestWoodDark, new Vector2(0, 11), new Vector2(66, 22), 10, "LidEdge");
        DS.Flat(lid, ChestWood, new Vector2(0, 13), new Vector2(62, 18), 9, "LidTop");
        foreach (float x in new[] { -20f, 20f })
            DS.Flat(lid, ChestGold, new Vector2(x, 11), new Vector2(8, 22), 3, "Band");
        DS.Flat(lid, ChestGoldDark, new Vector2(0, 1), new Vector2(62, 4), 2, "Seam");
        k.lid = lid;

        // 자물쇠
        k.lockRt = UIKit.Rect(root, "Lock").Place(new Vector2(0, -2), new Vector2(16, 18));
        DS.Flat(k.lockRt, ChestGoldDark, Vector2.zero, new Vector2(16, 18), 4, "LockEdge");
        DS.Flat(k.lockRt, ChestGold, new Vector2(0, 1), new Vector2(12, 14), 3, "Lock");
        UIKit.Dot(k.lockRt, ChestWoodDark, Vector2.zero, 4, "Keyhole");

        // 반짝 (눈에 띄게)
        var shine = UIKit.Dot(root, Color.white, new Vector2(24, 26), 8, "Sparkle");
        shine.Add<UIBlink>().speed = 2;
        k.sparkle = shine.rectTransform;

        foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false; // 누르기는 chestHits 가 받음
        var pulse = root.Add<UIPulse>();
        pulse.amount = 0.04f;
        pulse.speed = 2.5f;
        return k;
    }

    /// <summary>탐정이 그 상자 칸이나 바로 옆(위·아래·왼·오른) 칸에 서 있는지</summary>
    bool NearChest(Chest k) => det == k.cell || Adjacent(det, k.cell);

    /// <summary>Enter/Space: 탐정 옆에 있는 상자 (없으면 null). 아직 안 연 상자를 먼저.</summary>
    Chest ChestNearDetective()
    {
        Chest found = null;
        foreach (var k in chests)
            if (NearChest(k) && (found == null || (found.open && !k.open))) found = k;
        return found;
    }

    /// <summary>상자를 눌렀을 때: 가까우면 열기(이미 열렸으면 수칙 다시 보기), 멀면 흔들고 안내</summary>
    void TryOpenChest(Chest k)
    {
        if (busy || finished || gm.PopupOpen || k == null) return;
        if (!NearChest(k))
        {
            StartCoroutine(UIKit.Shake(k.root));
            gm.Say("보물상자 앞까지 걸어가서 눌러요!");
            return;
        }
        if (k.open) { ShowChestRule(k); return; }
        StartCoroutine(OpenChest(k));
    }

    /// <summary>뚜껑이 열리는 연출 → 가운데 수칙 수첩</summary>
    IEnumerator OpenChest(Chest k)
    {
        k.open = true;
        k.rule = Mathf.Min(chestRulesShown, ChestRules.Length - 1);
        chestRulesShown++;
        busy = true;

        var pulse = k.root.GetComponent<UIPulse>();
        if (pulse != null) Destroy(pulse);
        k.root.localScale = Vector3.one;
        if (k.lockRt != null) k.lockRt.gameObject.SetActive(false);
        Sfx.Play(Sfx.Sparkle, 0.6f);

        // 뚜껑: 위로 들리며 뒤로 젖혀짐 + 안쪽 금빛
        k.inside.gameObject.SetActive(true);
        Vector2 from = k.lid.anchoredPosition, to = from + new Vector2(0, 16);
        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.unscaledDeltaTime;
            float e = Mathf.SmoothStep(0f, 1f, t / 0.3f);
            k.lid.anchoredPosition = Vector2.Lerp(from, to, e);
            k.lid.localRotation = Quaternion.Euler(0, 0, 14f * e);
            k.lid.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.7f, e), 1f); // 젖혀져서 납작해 보임
            yield return null;
        }

        // 반짝이 터짐
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            var dot = UIKit.Dot(k.root, i % 2 == 0 ? ChestGold : Color.white, new Vector2(0, 10), 8, "Burst");
            dot.raycastTarget = false;
            StartCoroutine(UIKit.MoveTo(dot.rectTransform, new Vector2(Mathf.Cos(a) * 40f, 14f + Mathf.Sin(a) * 34f), 0.35f));
            Destroy(dot.gameObject, 0.45f);
        }
        if (k.sparkle != null) k.sparkle.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(0.4f);

        busy = false;
        ShowChestRule(k);
    }

    /// <summary>가운데 수첩: 보물상자에서 나온 안전 수칙 + [알겠어요!]</summary>
    void ShowChestRule(Chest k)
    {
        if (k.rule < 0) return;
        string title = $"보물상자 속 안전 수칙 ({k.rule + 1}/{ChestRules.Length})";
        var paper = gm.NotebookPopup(title, ChestRules[k.rule]);
        DS.Btn(paper, "알겠어요!", new Vector2(0, -216), new Vector2(317, 119), DS.Kind.Orange,
            () => gm.ClosePopupOf(paper), 44);
        gm.MarkDefaultLabel("알겠어요!");
    }
}
