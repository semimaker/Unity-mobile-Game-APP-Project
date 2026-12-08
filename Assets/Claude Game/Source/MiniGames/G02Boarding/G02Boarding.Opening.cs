using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// G02 — 게임 시작 전 이야기 애니메이션 ([출동!] 뒤, 게임 화면 전)
///   · 탐정 2명은 처음부터 왼쪽에 서 있다 (움직이지 않음, 살짝 숨쉬기만)
///   · 승강장 사람들(시민 CH_7 · CH_8 · CH_9, 한 명씩)은 화면 오른쪽에서 걸어다니거나 서 있음
///   1) 열차가 오른쪽에서 (앞머리부터) 들어오며 점점 느려지고 브레이크 "치이이익" (Sfx.Brake)
///      → 브레이크가 걸리는 순간 직장인들이 깜짝! (노란 느낌표 + 펄쩍 + 열차 쪽 돌아보기)
///   2) 열차가 멈추고 문이 열리면 → 몇 명은 열차 문 앞에 줄을 서고, 몇 명은 문 근처를 서성임
///   3) 왼쪽 탐정 2명이 차례로 말함 (말풍선은 승강장 장면 바로 아래)
///   4) 사람들이 사라지고 게임 화면(첫 손님)으로
///   이야기가 나오는 동안 1분 제한 시간은 줄지 않고, 일시정지 창이 열려 있으면 이야기도 멈춘다.
/// </summary>
public partial class G02Boarding
{
    static readonly string[] DetectiveLines =
    {
        "사람들이 기차를 탑승하는 데 있어서\n다소 혼란을 겪고 있는 것 같아.",
        "그러면 우리가 탐정의 눈으로 사람들이\n안전하게 탈 수 있도록 도와주자.",
    };

    const float FeetY = FeetLine;                 // 승강장 장면 안 사람 발 높이 (노란 선 뒤 바닥)
    static readonly float[] DetectiveX = { -760f, -640f };
    const float RightMinX = -420f, RightMaxX = 760f; // 승강장 사람들이 돌아다니는 오른쪽 구역
    const int QueueCount = 2;                     // 문 앞에 줄 서는 사람 수 (나머지는 서성임)
    // 승강장 사람들 = Mini game2 시민 캐릭터 (한 명씩만 — 같은 인물이 겹치지 않게)
    static readonly string[] CrowdLooks = { "CH_7", "CH_8", "CH_9" };
    class Walker
    {
        public RectTransform rt;
        public float h, depth, speed;
        public bool detective, walking;
        public float BaseY => FeetY + h / 2f + depth;
    }

    bool opening;
    int openingPhase;                             // 0 돌아다님 · 1 깜짝 · 2 줄 서기/서성임
    RectTransform crowdRoot;
    readonly List<Walker> crowd = new List<Walker>();

    /// <summary>이야기 동안 제한 시간 멈춤 (기본 Update 가 빼는 만큼 먼저 더해 둔다)</summary>
    protected override void Update()
    {
        if (opening && !finished) AddTime(Time.unscaledDeltaTime);
        base.Update();
    }

    /// <summary>[출동!] 뒤 이야기 애니메이션 → 게임 화면</summary>
    protected override void OnPlayStart() => StartCoroutine(Opening());

    /// <summary>일시정지 창 등 팝업이 열려 있으면 흐르지 않는 기다리기</summary>
    IEnumerator Wait(float sec)
    {
        for (float t = 0; t < sec; )
        {
            if (!gm.PopupOpen) t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    IEnumerator Opening()
    {
        opening = true;
        openingPhase = 0;
        busy = true;
        SetChoicesVisible(false);
        gm.ClearSubtitle();

        BuildCrowd();
        gm.Say("기차를 타려는 사람들로 승강장이 북적여요!");

        // 오른쪽 사람들: 걷는 사람은 오른쪽 구역을 돌아다니고, 서 있는 사람은 가끔 두리번
        foreach (var w in crowd) if (!w.detective) StartCoroutine(w.walking ? Wander(w) : IdleLook(w));

        // 1) 열차 도착 (브레이크 순간 깜짝 → 멈추면 문 열림)
        yield return Wait(0.8f);
        yield return TrainArrive();

        // 2) 줄 서기 / 서성이기
        openingPhase = 2;
        gm.Say("사람들이 열차 문 앞으로 몰려들어요!");
        LineUpAndLoiter();
        yield return Wait(2.2f);

        // 3) 왼쪽 탐정 2명의 대사
        for (int k = 0; k < 2; k++)
        {
            var bubble = DetectiveBubble(crowd[k], GameState.FaceNames[DetectiveLook(k)], DetectiveLines[k]);
            yield return Wait(3.8f);
            Destroy(bubble.gameObject);
        }

        // 4) 사람들이 사라지고 게임 화면으로
        opening = false;
        var cg = crowdRoot.gameObject.AddComponent<CanvasGroup>();
        yield return UIKit.Fade(cg, 0, 0.5f);
        Destroy(crowdRoot.gameObject);
        crowd.Clear();

        busy = false;
        gm.SetBaseline(Guide);
        ShowPassenger();
    }

    /// <summary>k번째 탐정의 그림 번호: 0 = 고른 탐정, 1 = 다른 탐정 한 명</summary>
    static int DetectiveLook(int k) => k == 0 ? GameState.Character : (GameState.Character + 1) % 3;

    // ------------------------------------------------------------ 사람들
    /// <summary>왼쪽에 탐정 2명(고정) + 오른쪽 구역에 승강장 사람 CH_7 · CH_8 · CH_9 (한 명씩, 걷거나 서 있음)</summary>
    void BuildCrowd()
    {
        crowdRoot = UIKit.Rect(scene, "Crowd").Stretch();
        crowd.Clear();
        var specs = new List<Walker>();
        for (int k = 0; k < 2; k++)
            specs.Add(new Walker { h = 205, depth = k == 0 ? -6f : 2f, detective = true });
        for (int k = 0; k < CrowdLooks.Length; k++)
            specs.Add(new Walker { h = Random.Range(195f, 215f), depth = Random.Range(-12f, 6f), speed = Random.Range(180f, 260f), walking = k % 2 == 0 });

        // 직장인 정장 색 (회색·남색·갈색 계열)
        Color[] suits = { new Color(0.55f, 0.6f, 0.75f), new Color(0.45f, 0.5f, 0.65f), new Color(0.7f, 0.65f, 0.6f), new Color(0.6f, 0.62f, 0.66f), new Color(0.5f, 0.55f, 0.7f) };
        var order = new List<Walker>(specs);
        order.Sort((a, b) => b.depth.CompareTo(a.depth)); // 뒤(깊이 큰) 사람부터 만들어 앞사람이 위에
        int worker = 0;
        foreach (var w in order)
        {
            int idx = specs.IndexOf(w);
            if (w.detective)
            {
                w.rt = CharacterArt.BuildDetective(crowdRoot, w.h, DetectiveLook(idx), "Detective");
                w.rt.anchoredPosition = new Vector2(DetectiveX[idx], w.BaseY);
                var breathe = w.rt.Add<UIBob>(); // 제자리에서 살짝 숨쉬기
                breathe.amp = 2.5f;
                breathe.speed = 2.2f;
                breathe.phase = idx;
            }
            else
            {
                // 시민 그림 (CH_7/8/9), 없으면 예전 직장인 그림
                var fig = CitizenFigure(crowdRoot, CrowdLooks[worker], w.h);
                if (fig != null) fig.name = "Citizen";
                w.rt = fig ?? CharacterArt.BuildNpc(crowdRoot, w.h, worker, CharacterArt.Right, suits[worker % suits.Length], "Worker");
                // 오른쪽 구역에 고르게 흩어 세움
                float slot = Mathf.Lerp(RightMinX, RightMaxX, (worker + Random.Range(0.1f, 0.9f)) / CrowdLooks.Length);
                w.rt.anchoredPosition = new Vector2(slot, w.BaseY);
                Face(w, Random.value < 0.5f ? -1f : 1f);
                worker++;
            }
        }
        crowd.AddRange(specs); // crowd[0], crowd[1] = 탐정 (말하는 순서)
    }

    /// <summary>오른쪽 구역 안에서 천천히 이리저리 걷다 멈췄다 (돌아다니는 동안만)</summary>
    IEnumerator Wander(Walker w)
    {
        while (openingPhase == 0 && w.rt != null)
        {
            yield return WalkTo(w, Random.Range(RightMinX, RightMaxX), w.speed, () => openingPhase != 0);
            yield return Wait(Random.Range(0.3f, 1.0f));
        }
    }

    /// <summary>서 있는 사람: 가끔 좌우를 돌아봄 (돌아다니는 동안만)</summary>
    IEnumerator IdleLook(Walker w)
    {
        while (openingPhase == 0 && w.rt != null)
        {
            yield return Wait(Random.Range(0.8f, 1.6f));
            if (openingPhase == 0) Face(w, w.rt.localScale.x > 0 ? -1f : 1f);
        }
    }

    /// <summary>
    /// x 까지 걸어감 (그쪽을 보고, 걸음마다 통통 튐). stop 이 참이 되면 그 자리에서 멈춤.
    /// 팝업(일시정지 창)이 열려 있으면 제자리에서 기다림.
    /// </summary>
    IEnumerator WalkTo(Walker w, float x, float speed, System.Func<bool> stop = null)
    {
        if (w.rt == null) yield break;
        Face(w, x - w.rt.anchoredPosition.x);
        var rig = w.rt.GetComponent<CitizenRig>();   // 시민 그림: 걷는 동안 팔·다리·머리 움직임
        float t = 0;
        while (w.rt != null && Mathf.Abs(w.rt.anchoredPosition.x - x) > 1f && (stop == null || !stop()))
        {
            if (rig != null) rig.walking = !gm.PopupOpen;
            if (!gm.PopupOpen)
            {
                t += Time.unscaledDeltaTime;
                float nx = Mathf.MoveTowards(w.rt.anchoredPosition.x, x, speed * Time.unscaledDeltaTime);
                w.rt.anchoredPosition = new Vector2(nx, w.BaseY + Mathf.Abs(Mathf.Sin(t * 12f)) * 5f);
            }
            yield return null;
        }
        if (rig != null) rig.walking = false;
        if (w.rt != null) w.rt.anchoredPosition = new Vector2(w.rt.anchoredPosition.x, w.BaseY);
    }

    /// <summary>dx 방향을 바라봄 (그림 좌우 뒤집기 — 머리 위 표시는 거울 글자가 되지 않게 다시 뒤집음)</summary>
    static void Face(Walker w, float dx)
    {
        if (w.rt == null || Mathf.Abs(dx) < 0.5f) return;
        var s = w.rt.localScale;
        s.x = dx < 0 ? -Mathf.Abs(s.x) : Mathf.Abs(s.x);
        w.rt.localScale = s;
        var mark = w.rt.Find("Mark");
        if (mark != null) mark.localScale = new Vector3(Mathf.Sign(s.x), 1f, 1f);
    }

    // ------------------------------------------------------------ 깜짝!
    /// <summary>열차 브레이크 순간: 직장인들 머리 위 노란 느낌표 + 펄쩍 뛰고 열차(오른쪽)를 돌아봄</summary>
    void StartleAll()
    {
        openingPhase = 1;
        int n = 0;
        foreach (var w in crowd)
            if (!w.detective && w.rt != null) StartCoroutine(Startle(w, n++ * 0.08f));
    }

    IEnumerator Startle(Walker w, float delay)
    {
        yield return Wait(delay);
        if (w.rt == null) yield break;
        w.rt.anchoredPosition = new Vector2(w.rt.anchoredPosition.x, w.BaseY);
        Face(w, 1f); // 열차가 들어오는 쪽 (오른쪽)
        var mark = DS.T(w.rt, "!", 54, Pal.Hex("FFC83D"), new Vector2(0, w.h / 2f + 24f), new Vector2(50, 64));
        mark.name = "Mark";
        mark.raycastTarget = false;
        UIKit.AddOutline(mark, Pal.Hex("9C6A2E"), new Vector2(2, -2));
        mark.rectTransform.localScale = new Vector3(Mathf.Sign(w.rt.localScale.x), 1f, 1f);
        StartCoroutine(UIKit.PopIn(mark.rectTransform, 0.2f));
        // 펄쩍: 0.3초 동안 위로 솟았다 내려옴
        float x = w.rt.anchoredPosition.x;
        for (float t = 0; t < 0.3f && w.rt != null; )
        {
            if (!gm.PopupOpen) t += Time.unscaledDeltaTime;
            w.rt.anchoredPosition = new Vector2(x, w.BaseY + Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f)) * 30f);
            yield return null;
        }
        if (w.rt != null) w.rt.anchoredPosition = new Vector2(x, w.BaseY);
        yield return Wait(1.6f);
        if (mark != null) Destroy(mark.gameObject);
    }

    // ------------------------------------------------------------ 줄 서기 · 서성이기
    /// <summary>문 앞에 몇 명은 한 줄로 서고(문 왼쪽으로 이어짐), 나머지는 문 근처를 왔다 갔다</summary>
    void LineUpAndLoiter()
    {
        var workers = crowd.FindAll(w => !w.detective);
        // 문에서 가까운 사람부터 줄 앞자리
        workers.Sort((a, b) => Mathf.Abs(a.rt.anchoredPosition.x - DoorPos.x).CompareTo(Mathf.Abs(b.rt.anchoredPosition.x - DoorPos.x)));
        for (int k = 0; k < workers.Count; k++)
        {
            if (k < QueueCount) StartCoroutine(JoinQueue(workers[k], DoorPos.x - 110f - k * 95f, k * 0.2f));
            else StartCoroutine(Loiter(workers[k], k % 2 == 0 ? DoorPos.x + 170f : DoorPos.x - 110f - QueueCount * 95f - 80f));
        }
    }

    IEnumerator JoinQueue(Walker w, float x, float delay)
    {
        yield return Wait(delay);
        yield return WalkTo(w, x, 200f);
        Face(w, 1f); // 열차 문 쪽
    }

    /// <summary>center 근처를 좌우로 왔다 갔다 (이야기가 끝날 때까지)</summary>
    IEnumerator Loiter(Walker w, float center)
    {
        yield return WalkTo(w, center, 200f);
        int dir = 1;
        while (opening && w.rt != null)
        {
            yield return WalkTo(w, center + dir * Random.Range(50f, 90f), 110f, () => !opening);
            yield return Wait(Random.Range(0.3f, 0.7f));
            dir = -dir;
        }
    }

    // ------------------------------------------------------------ 열차 도착
    /// <summary>열차가 오른쪽 밖에서 (앞머리부터) 들어와 점점 느려지며 문 자리에 멈춤 (브레이크 "치이이익" + 사람들 깜짝) → 문 열림</summary>
    IEnumerator TrainArrive()
    {
        Sfx.Play(Sfx.Train, 0.6f);
        Vector2 to = trainRt.anchoredPosition - new Vector2(1900f, 0), from = to + new Vector2(2100f, 0); // to = 멈출 자리 (BuildPlatform 이 +1900 밖에 둠)
        trainRt.anchoredPosition = from;
        const float dur = 4.6f;
        bool braked = false;
        for (float t = 0; t < dur; )
        {
            if (!gm.PopupOpen) t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            float e = 1f - Mathf.Pow(1f - k, 3f); // 처음엔 빠르게, 갈수록 천천히
            trainRt.anchoredPosition = Vector2.LerpUnclamped(from, to, e);
            if (!braked && t > dur - 2.6f)
            {
                braked = true;
                Sfx.Play(Sfx.Brake, 0.8f); // 멈추기 2.6초 전부터 치이이익
                StartleAll();
            }
            yield return null;
        }
        trainRt.anchoredPosition = to;
        yield return DoorColor(trainDoor, doorClosed, DoorOpen, 0.35f);
    }

    // ------------------------------------------------------------ 탐정 말풍선
    /// <summary>탐정 말풍선: 승강장 장면 바로 아래(게임 영역)에, 꼬리가 말하는 탐정 쪽 위를 가리킴</summary>
    RectTransform DetectiveBubble(Walker speaker, string name, string line)
    {
        float sx = (speaker.rt != null ? speaker.rt.anchoredPosition.x : -700f) * SceneScale; // 장면 x × 축소 = 게임 영역 x (장면이 가운데 정렬)
        var root = UIKit.Rect(area, "DetectiveBubble").Place(new Vector2(Mathf.Clamp(sx + 300f, -440f, 440f), -10f), new Vector2(860, 170));
        var tail = DS.Flat(root, Color.white, new Vector2(sx - root.anchoredPosition.x, 84), new Vector2(34, 34), 4, "Tail");
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.AddOutline(tail, Pal.Hex("E6D5C4"), new Vector2(3, -3));
        var body = DS.Flat(root, Color.white, Vector2.zero, new Vector2(860, 170), 34, "Bubble");
        UIKit.AddOutline(body, Pal.Hex("E6D5C4"), new Vector2(3, -3));
        DS.T(root, name, 26, Pal.Hex("E8964F"), new Vector2(0, 52), new Vector2(800, 36));
        DS.T(root, line, 34, DS.Brown, new Vector2(0, -16), new Vector2(820, 100)).lineSpacing = 1.15f;
        StartCoroutine(UIKit.PopIn(root, 0.25f));
        Sfx.Play(Sfx.Talk, 0.5f);
        return root;
    }
}
