using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine;

/// <summary>G04 — 이동 입력(키·버튼) + 건널목 신호(경보)</summary>
public partial class G04Crossing
{
    // ------------------------------------------------------------ 입력
    protected override void Update()
    {
        base.Update();
        UpdateFlash(Time.unscaledDeltaTime); // 경보등 번갈아 깜빡 (차단봉 내려가는 중 · 내려가 있는 동안 · 올라가는 중)
        if (finished || gm.PopupOpen) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.upArrowKey.wasPressedThisFrame) Move(new Vector2Int(0, -1));
        else if (kb.downArrowKey.wasPressedThisFrame) Move(new Vector2Int(0, 1));
        else if (kb.leftArrowKey.wasPressedThisFrame) Move(new Vector2Int(-1, 0));
        else if (kb.rightArrowKey.wasPressedThisFrame) Move(new Vector2Int(1, 0));
        else if (gm.Pressed(kb.spaceKey) || gm.Pressed(kb.enterKey) || gm.Pressed(kb.numpadEnterKey))
        {
            if (handBtn.gameObject.activeSelf) HoldHand();
            else { var chest = ChestNearDetective(); if (chest != null) TryOpenChest(chest); } // 보물상자 앞이면 열기 (Chest.cs)
        }
    }

    /// <summary>탐정을 한 칸 이동 (장애물·선로·엄마 칸이면 못 가고 버튼이 흔들리며 안내)</summary>
    void Move(Vector2Int d)
    {
        if (busy || finished || gm.PopupOpen) return;
        var next = det + d;
        if (d.x != 0) detFacing = d.x > 0 ? CharacterArt.Right : CharacterArt.Left;
        else detFacing = d.y > 0 ? CharacterArt.Down : CharacterArt.Up;
        SetFacing(detRt, detFacing, GameState.Character);

        // 장애물과 선로 칸, 엄마가 있는 칸(손잡기 전)으로는 이동 불가 → 버튼 흔들림
        if (!Walkable(next) || (!momWith && next == mom))
        {
            RegisterWrong(padBtns.TryGetValue(d, out var b) ? (RectTransform)b.transform : null);
            // 선로 쪽으로 가려 하면 안전 수칙 강조
            if (next.x >= 0 && next.y >= 0 && next.x < W && next.y < H && At(next) == '=')
                gm.Say("선로 안으로는 절대 들어가면 안 돼요!\n건널목으로만 건너요.");
            else if (!momWith && next == mom)
                gm.Say("엄마 옆에서 [엄마 손 잡기]를 눌러요!");
            return;
        }

        var oldDet = det;
        var oldKid = kid;
        det = next;
        kid = oldDet;
        if (momWith) mom = oldKid;
        PlaceActors(false);
        RegisterProgress();
        RefreshPathDots(); // 밟고 지나간 길 안내 점은 사라짐
        Sfx.Play(Sfx.Click, 0.25f);

        // 경보 중 건널목 진입 → 실패
        if (alarm && (det == Crossing || kid == Crossing || (momWith && mom == Crossing)))
        {
            StartCoroutine(Fail(false));
            return;
        }
        // 건널목 신호는 진행 중 1회 발생
        // 상황별 안전 수칙 안내 (한 번씩)
        if (det.y == Approach.y && !tipNearTrack)
        {
            tipNearTrack = true;
            gm.Say(momWith ? "건널목 앞이에요. 멈추고 신호를 확인해요!" : "혼자서는 건널목을 건너지 않아요!\n엄마를 먼저 찾아요.");
        }
        if (det.y > Crossing.y && momWith && !tipCrossed)
        {
            tipCrossed = true;
            gm.Say("잘 건넜어요! 건넌 뒤에도\n엄마 손을 놓지 않아요.");
        }
        if (!signalUsed && det == Approach) signalRoutine = StartCoroutine(Signal());

        if (det == Dest)
        {
            if (momWith) StartCoroutine(Success());
            else StartCoroutine(Fail(true));
            return;
        }
        UpdateUI();
        RefreshHints();
    }

    /// <summary>캐릭터 그림의 방향을 바꿈</summary>
    void SetFacing(RectTransform rt, int dir, int character)
    {
        if (rt == null) return;
        var body = rt.Find("Body");
        if (body == null) return;
        CharacterArt.Pose(body.GetComponent<Image>(), dir); // 새 탐정 그림: 왼쪽이면 좌우 뒤집기
    }

    /// <summary>[엄마 손 잡기]: 엄마 옆 칸이면 함께 다니게 됨</summary>
    void HoldHand()
    {
        if (busy || finished || momWith) return;
        if (!(Adjacent(det, mom) || Adjacent(kid, mom))) return;
        momWith = true;
        RegisterProgress();
        ResetHintState();
        ClearHints();
        Sfx.Play(Sfx.Sparkle, 0.6f);
        gm.Toast("엄마 손을 꼭 잡았어요!", Pal.Green);
        StartCoroutine(UIKit.Delay(0.9f, () => gm.Say("건널목은 보호자와 함께 건너요.")));
        MomSay(MomLineHold, 3.2f); // 엄마: 기찻길을 건널 때 주변을 살피라는 한마디 (Talk.cs)
        var heart = UIKit.TxtAt(momRt, "♥", 40, Pal.Red, new Vector2(30, 40), new Vector2(50, 50));
        heart.Add<UIPulse>().amount = 0.2f;
        PlaceActors(false);
        RefreshPathDots(); // 이제 엄마와 함께 도착까지 길 안내
        UpdateUI();
        RefreshHints();
    }

    // ------------------------------------------------------------ 건널목 신호
    IEnumerator Signal()
    {
        signalUsed = true;
        alarm = true;
        UpdateUI(); // 안내 카드 → "멈춰서 기다려요!"
        gm.Say("땡땡땡! 경보가 울려요.\n멈춰서 기다려요!");
        Sfx.PlayLoop(Sfx.Bell, 0.35f);
        SetLights(true);
        // 경보음과 경고등
        yield return new WaitForSecondsRealtime(1.5f);
        // 차단봉 하강
        StartCoroutine(UIKit.RotateTo(barrierTop, 0, 0.8f));
        yield return UIKit.RotateTo(barrierBottom, 0, 0.8f);
        // 기차 통과
        Sfx.Play(Sfx.Train, 0.7f);
        float y = CellPos(Crossing).y;
        train.anchoredPosition = new Vector2(-W * Cell * 0.5f - Cell * 3, y);
        yield return UIKit.MoveTo(train, new Vector2(W * Cell * 0.5f + Cell * 3, y), 2.6f, false);
        // 차단봉 상승
        StartCoroutine(UIKit.RotateTo(barrierTop, 80, 0.8f));
        yield return UIKit.RotateTo(barrierBottom, 80, 0.8f);
        Sfx.StopLoop();
        SetLights(false);
        alarm = false;
        signalRoutine = null;
        if (!finished) UpdateUI();
        gm.Say("기차가 지나갔어요.\n이제 엄마와 함께 건너요!");
    }

    // ------------------------------------------------------------ 경보등 (진짜 건널목처럼 좌우 번갈아)
    readonly List<Image> signalGlows = new List<Image>();   // 신호기 등 뒤 붉은 빛 (Map.cs SignalPost)
    readonly List<Image> barrierLamps = new List<Image>();  // 차단봉 위 작은 등 (Map.cs Barrier)
    bool lightsOn;
    float flashT;
    int flashSide;
    const float FlashPeriod = 0.42f;                        // 한쪽 등이 켜져 있는 시간 (땡-땡 박자)
    static readonly Color LampOff = Pal.Hex("5A2A2A"), LampOn = Pal.Hex("FF3B30");

    /// <summary>건널목 경보등 켜기/끄기 (켜면 왼쪽부터 번갈아 깜빡이기 시작, 끄면 모두 꺼짐)</summary>
    void SetLights(bool on)
    {
        lightsOn = on;
        flashT = 0f;
        flashSide = 0;
        ApplyFlash();
    }

    /// <summary>경보 중이면 FlashPeriod 마다 켜지는 쪽을 바꾼다</summary>
    void UpdateFlash(float dt)
    {
        if (!lightsOn) return;
        if ((flashT += dt) < FlashPeriod) return;
        flashT = 0f;
        flashSide = 1 - flashSide;
        ApplyFlash();
    }

    /// <summary>
    /// 지금 켜진 쪽만 밝은 빨강 + 붉은 빛 번짐. 신호기 등은 [왼, 오, 왼, 오] 순서라 i % 2 로 좌우,
    /// 차단봉 등은 봉마다 [안쪽, 바깥쪽] 이라 같은 규칙으로 번갈아.
    /// </summary>
    void ApplyFlash()
    {
        for (int i = 0; i < signalLights.Count; i++)
        {
            bool lit = lightsOn && i % 2 == flashSide;
            signalLights[i].color = lit ? LampOn : LampOff;
            var old = signalLights[i].GetComponent<UIBlink>();
            if (old != null) Destroy(old);
            if (i < signalGlows.Count && signalGlows[i] != null)
            {
                var c = signalGlows[i].color;
                c.a = lit ? 0.85f : 0f;
                signalGlows[i].color = c;
                signalGlows[i].rectTransform.localScale = Vector3.one * (lit ? 1.15f : 1f);
            }
        }
        for (int i = 0; i < barrierLamps.Count; i++)
            if (barrierLamps[i] != null) barrierLamps[i].color = lightsOn && i % 2 == flashSide ? LampOn : Pal.Hex("6A2A2A");
    }
}
