using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// [화면 P01~P04] 네 대사 (장면은 세 개: 컷 2·3 은 고르지 않은 두 탐정이 나란히 선 같은 장면, 대사 창만 넘어감).
// 화면·대사 상자 클릭, Enter/스페이스/→ = 다음 컷. ← / 오른쪽 스와이프 = 이전 컷.
// [건너뛰기] 없음 — 이야기를 끝까지 넘겨야 마지막 대사 뒤 메인맵에서 플레이한다.
public partial class GameManager
{
    int prologueCut; // 지금 컷 번호 (0~3)

    /// <summary>지금 컷을 그린다: 장면 그림 + 아래 대사 상자 + 오른쪽 위 [건너뛰기]</summary>
    void ShowPrologue()
    {
        var s = NewScreen(Scr.Prologue, Pal.Bg);
        int cut = prologueCut;

        var content = UIKit.Rect(s, "Cut").Stretch();
        prologueDialogSet = null;
        prologueDuoGo = null;
        BuildCut(content, cut);

        var tap = UIKit.Img(s, new Color(1, 1, 1, 0), null, "Tap");
        tap.rectTransform.Stretch();
        tap.raycastTarget = true;
        tap.Add<Clickable>().onClick = _ => AdvanceCut();
        tap.Add<Swipe>().onSwipe = d => { if (d < 0) AdvanceCut(); else PrevCut(); };

        var design = DesignLayers.Load(ArtLibrary.Design.StoryDialogue);
        if (design != null) BuildPrologueDialogFromDesign(s, design, cut);
        else BuildPrologueDialogDrawn(s, cut);

        Sfx.Play(cut == 0 ? Sfx.Alert : cut == 1 ? Sfx.Bell : cut == 3 ? Sfx.Sparkle : Sfx.Click, 0.5f);
    }

    // 06_Story_Dialogue 의 대사 레이어 (컷 순서). 디자이너 문서: 하나만 켜서 대사를 넘긴다.
    static readonly string[] DialogLayer =
        { "Dialog_Narration", "Dialog_StationStaff_WhatHappened", "Dialog_StationStaff_Emergency", "Dialog_Detective_LetsGo" };

    /// <summary>
    /// 디자인 PSD(06_Story_Dialogue) 의 대사 상자 + [건너뛰기]. 대사 글자는 그림에 들어 있다.
    /// 마지막 컷의 이름표는 그림에 "똑똑탐정" 으로 적혀 있으므로, 다른 탐정을 골랐으면 그 이름으로 덮어 쓴다.
    /// </summary>
    void BuildPrologueDialogFromDesign(RectTransform s, DesignLayers d, int cut)
    {
        var stage = UIKit.Rect(s, "Dialog").Place(Vector2.zero, new Vector2(1920, 1080));
        var layers = d.Build(stage);
        for (int i = 0; i < DialogLayer.Length; i++)
        {
            DesignLayers.Show(layers, DialogLayer[i], i == cut);
            if (layers.TryGetValue(DialogLayer[i], out var box))
            {
                box.raycastTarget = true;
                box.Add<Clickable>().onClick = _ => AdvanceCut(); // 대사 상자를 누르면 다음 대사
            }
        }
        // [건너뛰기] 없음: 대사 창을 눌러 이야기를 끝까지 봐야 게임 시작
        DesignLayers.Show(layers, "btn_Skip", false);

        // 마지막 컷의 이름표: 그림 속 "똑똑탐정" 을 고른 탐정 이름으로 덮음 (컷 2→3 대사만 바뀔 때도 켜지도록 미리 만들어 둠)
        GameObject nameCover = null, nameText = null;
        if (GameState.Character != 0)
        {
            // 이름표 글자 자리 (PSD 기준 x170~296, y751~783) 를 이름표 색으로 덮고 고른 탐정 이름을 쓴다
            nameCover = DS.Flat(stage, Pal.Hex("FFD592"), new Vector2(-727, -227), new Vector2(160, 50), 8, "NameTagCover").gameObject;
            nameText = DS.T(stage, GameState.Nickname, 32, Pal.Hex("8D593E"), new Vector2(-727, -227), new Vector2(200, 50)).gameObject;
        }
        prologueDialogSet = c =>
        {
            for (int i = 0; i < DialogLayer.Length; i++) DesignLayers.Show(layers, DialogLayer[i], i == c);
            if (nameCover != null) nameCover.SetActive(c == 3);
            if (nameText != null) nameText.SetActive(c == 3);
            if (layers.TryGetValue(DialogLayer[c], out var box)) StartCoroutine(UIKit.PopIn(box.rectTransform, 0.2f));
        };
        prologueDialogSet(cut);
    }

    /// <summary>코드로 그린 대사 상자 + [건너뛰기] (디자인 PSD 가 없을 때)</summary>
    void BuildPrologueDialogDrawn(RectTransform s, int cut)
    {
        string[] lines =
        {
            "오늘도 기차역에는 많은 사람이 오가고 있어요! 그런데 . . .",
            "이게 무슨 일이지? 역 곳곳에 위험 경보가 울리고 있어요!",
            "큰일 났어요! 이대로라면 기차역이 멈춰버릴 거예요! 도와주세요!",
            "그렇다면 내가 나서서 위험한 곳을 찾아봐야겠어. 자, 출동하자!",
        };
        string[] speakers = { null, "역무원", "역무원", GameState.Nickname };
        UnityEngine.UI.Image box = null;
        prologueDialogSet = c =>
        {
            if (box != null) Destroy(box.gameObject);
            box = DS.Dialogue(s, speakers[c], lines[c], new Vector2(0, 195), new Vector2(1683, 164), new Vector2(0.5f, 0));
            box.raycastTarget = true;
            box.Add<Clickable>().onClick = _ => AdvanceCut();
        };
        prologueDialogSet(cut);
        // [건너뛰기] 없음: 대사 창을 눌러 이야기를 끝까지 봐야 게임 시작
    }

    // 컷 2·3 은 같은 장면(남은 두 탐정)이라, 2 → 3 으로 갈 때는 장면을 다시 그리지 않고 대사 창만 바꾼다
    System.Action<int> prologueDialogSet;   // 대사 창을 c 번 대사로 바꾸기 (대사 상자 만들 때 설정)
    System.Action prologueDuoGo;            // 컷 3 으로 넘어갈 때 두 탐정이 "출동!" 동작

    /// <summary>다음으로: 마지막 컷이면 지도로, 아니면 다음 컷</summary>
    void AdvanceCut()
    {
        if (PopupOpen) return;
        if (prologueCut >= 3) EnterMapFromPrologue();
        else NextCut();
    }

    /// <summary>프롤로그 다음 장면</summary>
    void NextCut()
    {
        if (prologueCut >= 3) return;
        prologueCut++;
        if (prologueCut == 3 && prologueDialogSet != null)
        {
            // "큰일 났어요!" → "자, 출동하자!": 같은 장면에서 대사 창만 넘김
            prologueDialogSet(3);
            prologueDuoGo?.Invoke();
            Sfx.Play(Sfx.Sparkle, 0.5f);
            return;
        }
        ShowPrologue();
    }

    /// <summary>프롤로그 이전 장면</summary>
    void PrevCut()
    {
        if (prologueCut <= 0) return;
        prologueCut--;
        ShowPrologue();
    }

    /// <summary>키보드: Enter·스페이스·→ 다음, ← 이전 (Update 에서 호출)</summary>
    void UpdatePrologueKeys()
    {
        if (PopupOpen) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.rightArrowKey.wasPressedThisFrame) NextCut();
        else if (kb.leftArrowKey.wasPressedThisFrame) PrevCut();
        else if (Pressed(kb.enterKey) || Pressed(kb.spaceKey) || Pressed(kb.numpadEnterKey))
        {
            // Enter / 스페이스: 다음 컷, 마지막 컷이면 출동
            if (prologueCut == 3) EnterMapFromPrologue();
            else NextCut();
        }
    }

    /// <summary>컷 번호에 맞는 장면 그림을 c 안에 그린다</summary>
    void BuildCut(RectTransform c, int cut)
    {
        switch (cut)
        {
            case 0: // 달리는 지하철 안: 휴대폰만 무심히 보는 사람들 + 창밖 한강을 보며 신난 아이들 (BuildSubwayCut)
                BuildSubwayCut(c);
                break;
            case 1: // 철도 고객안전실: CCTV 모니터 벽 앞에서 지켜보던 역무원이 곳곳의 위험 경보에 깜짝 (BuildSafetyRoomCut)
                BuildSafetyRoomCut(c);
                break;
            case 2: // "큰일 났어요!" → (창 클릭) → "자, 출동하자!" : 한 장면. 고르지 않은 두 탐정이 나란히 선다
            case 3:
                BuildDuoCut(c, cut);
                break;
        }
    }

    /// <summary>
    /// 컷 2·3 공통 장면: 파란 하늘 + 집중선 + 역광 위에 내가 고르지 않은 두 탐정이 나란히 서 있다.
    /// 컷 3("자, 출동하자!")이 되면 둘이 동시에 폴짝 뛰고 별이 반짝 (prologueDuoGo).
    /// </summary>
    void BuildDuoCut(RectTransform c, int cut)
    {
        var sky = UIKit.Img(c, Color.white, null, "Sky");
        sky.rectTransform.Stretch();
        UIKit.Gradient(sky, Pal.Hex("3F6FC2"), Pal.Hex("A9D4F5")); // 위는 깊은 파랑 → 아래는 밝은 하늘색
        UIKit.HeroBurst(c, new Vector2(0, 30), 560, new Vector2(0, -235), Pal.Hex("CFEFFF")); // 탐정보다 먼저 = 뒤에

        // 고르지 않은 두 탐정 (번호 순서대로 왼쪽, 오른쪽)
        var others = new List<int>();
        for (int i = 0; i < GameState.FaceNames.Length && others.Count < 2; i++)
            if (i != GameState.Character) others.Add(i);

        float[] xs = { -300f, 300f };

        // "자, 출동하자!" 컷의 노란 후광: 두 탐정 머리 뒤에서 빛줄기가 도는 후광 (탐정보다 먼저 = 뒤에). 컷 2 에선 숨겨 두었다가 컷 3 에서 번쩍 펼쳐짐
        var halo = UIKit.Rect(c, "YellowHalo").Stretch();
        var haloGroup = halo.gameObject.AddComponent<CanvasGroup>();
        haloGroup.blocksRaycasts = false;
        UIKit.Halo(halo, new Vector2(0, 150), 640, Pal.Hex("FFE58A"));               // 두 탐정을 감싸는 큰 빛
        for (int k = 0; k < 2; k++) UIKit.Halo(halo, new Vector2(xs[k], 170), 300, Pal.Hex("FFD84D")); // 각자 머리 뒤 진한 후광
        foreach (var g in halo.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        haloGroup.alpha = cut == 3 ? 1f : 0f;
        var dets = new List<RectTransform>();
        for (int k = 0; k < others.Count; k++)
        {
            var det = CharacterArt.BuildDetective(c, 520, others[k], "Detective_" + others[k]);
            det.anchoredPosition = new Vector2(xs[k], 30);
            var bob = det.Add<UIBob>(); bob.amp = 10 + k * 3; bob.phase = k * 1.3f; // 둘이 살짝 엇갈려 들썩
            dets.Add(det);

            // 머리 위 이름표
            var tag = DS.Flat(c, Pal.Hex("FFD592"), new Vector2(xs[k], 335), new Vector2(190, 54), 27, "NameTag");
            UIKit.AddOutline(tag, Pal.Hex("8D593E"), new Vector2(3, -3));
            DS.T(tag.rectTransform, GameState.FaceNames[others[k]], 30, Pal.Hex("8D593E"), Vector2.zero, new Vector2(190, 54));
        }

        // 표정 (탐정 그림은 원래 웃는 얼굴 — 그 위에 눈썹·입을 덧그려 바꾼다)
        //   컷 2 "큰일 났어요!"  : 왼쪽 탐정이 말함 → 걱정스러운 눈썹 + 말하느라 뻐끔뻐끔 열리는 입 + 땀. 오른쪽은 웃는 얼굴 그대로.
        //   컷 3 "자, 출동하자!" : 오른쪽 탐정이 각오를 다짐 → 힘준 눈썹 + 이를 보이며 씩 웃는 입 + 눈빛 반짝 (손은 들지 않음). 왼쪽은 다시 웃는 얼굴.
        RectTransform leftFace = null;
        if (dets.Count > 0 && cut == 2) leftFace = DuoFace(dets[0], others[0], 520f, false);

        prologueDuoGo = () =>
        {
            if (haloGroup != null && haloGroup.alpha < 1f) StartCoroutine(HaloIn(halo, haloGroup));
            if (leftFace != null) { Destroy(leftFace.gameObject); leftFace = null; }   // 왼쪽: 웃는 얼굴로 돌아옴
            if (dets.Count < 2 || dets[1] == null) return;
            var right = dets[1];
            if (right.Find("Expression") == null) DuoFace(right, others[1], 520f, true);
            StartCoroutine(DuoHop(right, 0f));
            var star = UIKit.StarShape(c, Pal.Yellow, right.anchoredPosition + new Vector2(230, 170), 100);
            star.Add<CanvasGroup>();
            star.Add<UIBlink>().speed = 7;
            star.Add<UIPulse>().amount = 0.2f;
        };
        if (cut == 3) prologueDuoGo();
    }

    // 탐정 그림(Characters/Detective0~2, 674px 키) 속 얼굴 자리 — 눈썹 왼·오 가운데, 눈 왼·오 가운데, 입 가운데·크기 (그림 px, 위가 0)
    static readonly Vector2[,] DuoBrow = { { new(133, 223), new(246, 223) }, { new(139, 222), new(267, 222) }, { new(135, 220), new(271, 220) } };
    static readonly Vector2[,] DuoEye = { { new(140, 275), new(235, 275) }, { new(153, 272), new(250, 272) }, { new(155, 272), new(253, 272) } };
    static readonly Vector2[] DuoMouth = { new(188, 330), new(203, 331), new(203, 329) };
    static readonly Vector2[] DuoMouthSize = { new(72, 36), new(62, 34), new(64, 34) };
    static readonly Color[] DuoBrowCol = { Pal.Hex("614330"), Pal.Hex("4F3B2E"), Pal.Hex("6D503D") };
    static readonly Color DuoSkin = Pal.Hex("F9DCCB");

    /// <summary>
    /// 탐정 그림 위에 표정을 덧그린다 (자식 "Expression"). determined = 각오(컷 3), 아니면 걱정하며 말하기(컷 2).
    /// 원래 눈썹·입은 피부색으로 덮고 새 눈썹·입을 그린다.
    /// </summary>
    RectTransform DuoFace(RectTransform det, int look, float height, bool determined)
    {
        look = Mathf.Clamp(look, 0, 2);
        var spr = CharacterArt.Detective(look);
        float W = spr != null ? spr.rect.width : (look == 0 ? 377f : 407f), H = spr != null ? spr.rect.height : 674f;
        float k = height / H;
        Vector2 L(Vector2 px) => new Vector2((px.x - W / 2f) * k, (H / 2f - px.y) * k);
        var ex = UIKit.Rect(det, "Expression").Place(Vector2.zero, det.sizeDelta);
        Color brow = DuoBrowCol[look];

        // 원래 입 · 눈썹 덮기
        var m0 = DuoMouth[look]; var ms = DuoMouthSize[look];
        DS.Flat(ex, DuoSkin, L(m0), (ms + new Vector2(10, 10)) * k, 18 * k, "MouthCover");
        for (int s = 0; s < 2; s++)
            DS.Flat(ex, DuoSkin, L(DuoBrow[look, s]), new Vector2(60, 22) * k, 10 * k, "BrowCover");

        // 새 눈썹: 걱정 = 안쪽 끝이 올라감 / 각오 = 안쪽 끝이 내려감 (힘준 눈썹, 조금 굵게·조금 아래로)
        for (int s = 0; s < 2; s++)
        {
            float tilt = (determined ? -18f : 16f) * (s == 0 ? 1f : -1f);
            var b = DS.Flat(ex, brow, L(DuoBrow[look, s] + new Vector2(0, determined ? 4 : -4)), new Vector2(56, determined ? 17 : 14) * k, 8 * k, "Brow");
            b.rectTransform.localRotation = Quaternion.Euler(0, 0, tilt);
        }

        if (determined)
        {
            // 이를 보이며 씩 (빨간 입 + 위쪽 흰 이) — 굳은 각오의 미소
            var mouth = DS.Flat(ex, Pal.Hex("C9584A"), L(m0 + new Vector2(0, -2)), new Vector2(56, 24) * k, 12 * k, "Grin");
            DS.Flat(mouth.transform, Color.white, new Vector2(0, 5 * k), new Vector2(46, 9) * k, 4 * k, "Teeth");
            // 눈빛 반짝 (눈 오른쪽 위 작은 별)
            for (int s = 0; s < 2; s++)
            {
                var glint = UIKit.StarShape(ex, Color.white, L(DuoEye[look, s] + new Vector2(22, -22)), 26 * k * 2f);
                glint.Add<UIPulse>().amount = 0.3f;
            }
            // 결심의 김 (머리 위 작은 선 세 개)
            for (int f = 0; f < 3; f++)
            {
                var line = DS.Flat(ex, Pal.Hex("FF8A3D"), L(new Vector2(W * 0.5f + (f - 1) * 70, 120 - (f == 1 ? 18 : 0))), new Vector2(10, 34) * k * 2f, 5, "Spark");
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, (1 - f) * 25f);
                line.Add<CanvasGroup>(); line.Add<UIBlink>().speed = 6f + f;
            }
        }
        else
        {
            // 말하는 입: 동그랗게 벌어진 입(+혀)이 뻐끔뻐끔
            var mouth = DS.Flat(ex, Pal.Hex("B9483E"), L(m0 + new Vector2(0, 2)), new Vector2(40, 36) * k, 18 * k, "TalkMouth");
            DS.Flat(mouth.transform, Pal.Hex("EE9A8A"), new Vector2(0, -9 * k), new Vector2(26, 12) * k, 6 * k, "Tongue");
            mouth.gameObject.AddComponent<UITalkMouth>();
            // 쩔쩔매는 땀: 이마 오른쪽 위에 물방울 모양 땀 두 개가 번갈아 주르륵 흘러내림
            SweatDrop(ex, L(new Vector2(W * 0.86f, 215)), 30f, 0f);
            SweatDrop(ex, L(new Vector2(W * 0.95f, 255)), 22f, 0.55f);
        }
        foreach (var g in ex.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        return ex;
    }

    /// <summary>
    /// 물방울 모양 땀 하나 (위가 뾰족한 눈물방울: 아래 동그라미 + 45° 돌린 네모 꼭짓점이 위로 + 흰 반짝).
    /// UISweatDrip 이 아래로 주르륵 흘렀다가 사라지고 제자리에서 다시 맺히기를 반복한다.
    /// </summary>
    static void SweatDrop(RectTransform parent, Vector2 pos, float size, float delay)
    {
        var drop = UIKit.Rect(parent, "Sweat").Place(pos, new Vector2(size, size * 1.4f));
        Color blue = Pal.Hex("8FD3FF");
        var tip = UIKit.Img(drop, blue, null, "Tip");
        tip.rectTransform.Place(new Vector2(0, size * 0.17f), new Vector2(size * 0.55f, size * 0.55f)); // 옆 꼭짓점이 동그라미 안에 들어가는 크기
        tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.Img(drop, blue, UIKit.Circle, "Body").rectTransform.Place(new Vector2(0, -size * 0.12f), new Vector2(size, size));
        UIKit.Img(drop, new Color(1f, 1f, 1f, 0.8f), UIKit.Circle, "Shine").rectTransform.Place(new Vector2(-size * 0.2f, -size * 0.05f), new Vector2(size * 0.26f, size * 0.34f));
        foreach (var g in drop.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        drop.gameObject.AddComponent<CanvasGroup>();
        drop.gameObject.AddComponent<UISweatDrip>().delay = delay;
    }

    /// <summary>노란 후광이 번쩍 펼쳐짐 (작게 → 살짝 크게 → 제자리, 투명 → 보임)</summary>
    System.Collections.IEnumerator HaloIn(RectTransform halo, CanvasGroup g)
    {
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            if (halo == null) yield break;
            float u = t / 0.5f;
            g.alpha = Mathf.Clamp01(u * 1.6f);
            float s = u < 0.7f ? Mathf.Lerp(0.6f, 1.08f, u / 0.7f) : Mathf.Lerp(1.08f, 1f, (u - 0.7f) / 0.3f);
            halo.localScale = Vector3.one * s;
            yield return null;
        }
        if (halo == null) yield break;
        g.alpha = 1f;
        halo.localScale = Vector3.one;
    }

    /// <summary>두 번 폴짝 뛰기 (출동 신호) — UIBob 과 겹치지 않도록 잠시 끄고 원래 자리로 돌아온다</summary>
    System.Collections.IEnumerator DuoHop(RectTransform det, float delay)
    {
        var bob = det.GetComponent<UIBob>();
        if (bob != null) bob.enabled = false;
        var basePos = det.anchoredPosition;
        yield return new WaitForSecondsRealtime(delay);
        for (int hop = 0; hop < 2; hop++)
            for (float t = 0; t < 0.36f; t += Time.unscaledDeltaTime)
            {
                if (det == null) yield break;
                float u = t / 0.36f;
                det.anchoredPosition = basePos + new Vector2(0, Mathf.Sin(u * Mathf.PI) * 70f);
                yield return null;
            }
        if (det == null) yield break;
        det.anchoredPosition = basePos;
        if (bob != null) bob.enabled = true;
    }

    // ============================================================ 컷 0: 달리는 지하철 안 풍경
    // 시민 그림: Game/Citizen/scene1/CH_1~CH_6.psd → 에디터가 풀어 둔 레이어(ArtLayers/CH_n)를 조립한다 (팔·얼굴을 바꾸기 위해).
    // 창밖: Game/Citizen/scene1/Tutorial Scene.jpg (한강 풍경 사진) 을 창마다 오른쪽→왼쪽으로 흘려 달리는 느낌.
    // 좌표 = 1920×1080 무대 (가운데 0,0). 아래 대사 상자(약 y −180 아래)에 발끝이 살짝 가려진다.

    /// <summary>PSD 레이어로 조립한 시민 한 명 (부품 이름 → Image, PSD 좌표 → 이 사람 안 좌표 변환)</summary>
    class Citizen
    {
        public RectTransform root;
        public readonly Dictionary<string, UnityEngine.UI.Image> parts = new Dictionary<string, UnityEngine.UI.Image>();
        public float cx, cy;                                   // PSD 기준 가운데
        public Vector2 Local(float psdX, float psdY) => new Vector2(psdX - cx, cy - psdY);
    }

    void BuildSubwayCut(RectTransform c)
    {
        var bg = UIKit.Img(c, Pal.Hex("F1ECE4"), null, "Wall");
        bg.rectTransform.Stretch();
        var st = UIKit.Rect(c, "Subway").Place(Vector2.zero, new Vector2(1920, 1080));
        var rattle = st.Add<UIBob>(); // 덜컹덜컹 — 실내 전체가 아주 살짝 흔들림
        rattle.amp = 2.5f; rattle.speed = 9f;
        var view = ArtLibrary.ByName("Tutorial Scene");

        // 천장 · 조명 · 바닥
        DS.Flat(st, Pal.Hex("E3DDD3"), new Vector2(0, 490), new Vector2(2400, 140), 2, "Ceiling");
        DS.Flat(st, Color.white, new Vector2(0, 452), new Vector2(1560, 18), 9, "LightStrip");
        DS.Flat(st, Pal.Hex("D8D1C6"), new Vector2(0, -420), new Vector2(2400, 540), 2, "Floor");
        DS.Flat(st, Pal.Hex("CBC3B7"), new Vector2(0, -152), new Vector2(2400, 8), 2, "FloorLine");

        // 가운데 긴 의자 위 창 3개 + 광고판
        string[] ads = { "철도 안전 수칙을 지켜요", "다음 역은 한강역입니다", "노약자석을 양보해요" };
        Color[] adCol = { Pal.Hex("FFE1CC"), Pal.Hex("D6EAF8"), Pal.Hex("DDEFD9") };
        float[] winX = { -390f, 0f, 390f };
        for (int i = 0; i < winX.Length; i++)
        {
            SubwayWindow(st, view, new Vector2(winX[i], 228), new Vector2(330, 200), winX[i]);
            DS.Flat(st, adCol[i], new Vector2(winX[i], 384), new Vector2(300, 40), 12, "Ad");
            DS.T(st, ads[i], 20, DS.Brown, new Vector2(winX[i], 384), new Vector2(290, 38));
        }
        // 양쪽 출입문 (큰 유리창 — 아이들이 붙어서 한강을 구경)
        foreach (float x in new[] { -760f, 760f }) SubwayDoor(st, view, x);
        // 창 위 선반(짐 올려 두는 칸) + 그 위에 올려 둔 갈색 가방 하나
        LuggageRack(st);
        // 바닥이 지저분한 열차: 얼룩 · 찌그러진 빨간 음료 캔 (너무 눈에 띄지 않게 옅고 작게)
        FloorMess(st);

        // 긴 의자: 등받이 · 방석 · 아래판 · 팔걸이
        DS.Flat(st, Pal.Hex("9CC3B5"), new Vector2(0, -10), new Vector2(1160, 100), 22, "SeatBack");
        DS.Flat(st, Pal.Hex("86B3A4"), new Vector2(0, -84), new Vector2(1200, 50), 20, "SeatCushion");
        DS.Flat(st, Pal.Hex("C9CFD6"), new Vector2(0, -130), new Vector2(1160, 44), 8, "SeatBase");
        foreach (float x in new[] { -604f, 604f }) DS.Flat(st, Pal.Hex("B9C2CC"), new Vector2(x, -70), new Vector2(26, 150), 12, "Armrest");

        // 손잡이 봉 + 흔들리는 손잡이
        DS.Flat(st, Pal.Hex("B9C2CC"), new Vector2(0, 412), new Vector2(1240, 10), 5, "Rail");
        float[] strapX = { -520f, -390f, -260f, -130f, 0f, 130f, 260f, 390f };
        for (int i = 0; i < strapX.Length; i++) Strap(st, new Vector2(strapX[i], 412), i);

        // ---- 사람들 (뒤 → 앞 순서로 만든다)
        // 1) 앉아서 휴대폰만 보는 아저씨 (CH_1: 원래 앉은 자세) — 멍한 눈, 일자 입
        var man = BuildCitizen(st, "CH_1", null, 0.75f, new Vector2(-330, -131));
        if (man != null)
        {
            Hide(man, "CH_1_Mouth");
            FlatMouth(man, 107, 167, 20);
            foreach (var eye in new[] { "CH_1_Eye_L_1", "CH_1_Eye_R_1" }) Nudge(man, eye, new Vector2(0, -3)); // 눈동자는 아래(휴대폰)로
            var phone = Phone(man, 92, 318, -8f, 1.05f);
            foreach (var hand in new[] { "CH_1_Hand_L", "CH_1_Hand_R" }) Front(man, hand); // 두 손으로 휴대폰을 쥠
            TalkBubble(man, 110, LinesSeatedMan, 0.6f);
            if (phone != null) ScreenGlow(man, 92, 300);
        }

        // 2) 서서 휴대폰을 보는 아주머니 (CH_2 의 어른만) — 한 팔을 가슴 앞으로 올려 휴대폰
        var woman = BuildCitizen(st, "CH_2", n => !n.StartsWith("CH_2-1"), 0.78f, new Vector2(110, -236));
        if (woman != null)
        {
            Hide(woman, "CH_2_Mouth");
            FlatMouth(woman, 159, 143, 18);
            RotatePart(woman, "CH_2_Arm_R", 184, 182, -50f);
            AfterPart(woman, "CH_2_Arm_R", "CH_2_Body");
            Phone(woman, 104, 286, 14f, 0.95f);
            TalkBubble(woman, 130, LinesWoman, 2.2f);
            ScreenGlow(woman, 104, 270);
        }

        // 3) 기둥을 잡고 서서 휴대폰을 보는 아이 (CH_6) — 놀란 입·큰 눈 → 반쯤 감은 눈, 일자 입
        const float ch6Scale = 1.05f;
        var ch6Feet = new Vector2(420, -240);
        var ch6Pole = ch6Feet.x + (207f - 112f) * ch6Scale; // 번쩍 든 손(PSD 207,110) 자리에 기둥
        DS.Flat(st, Pal.Hex("F2C14E"), new Vector2(ch6Pole, 135), new Vector2(16, 630), 8, "Pole");
        DS.Flat(st, Pal.Hex("E0AC37"), new Vector2(ch6Pole + 4, 135), new Vector2(4, 630), 2, "PoleShade");
        var kidPhone = BuildCitizen(st, "CH_6", null, ch6Scale, ch6Feet);
        if (kidPhone != null)
        {
            BoredFace6(kidPhone);
            TalkBubble(kidPhone, 150, LinesPhoneKid, 3.6f);
            ScreenGlow(kidPhone, 20, 150);
        }

        // 4) 창밖 한강을 보며 신난 아이들 — 왼쪽 문: 여자아이(CH_3), 오른쪽 문: 두 아이(CH_5)
        var girl = BuildCitizen(st, "CH_3", null, 0.92f, new Vector2(-760, -232));
        var pair = BuildCitizen(st, "CH_5", null, 0.84f, new Vector2(760, -240));
        foreach (var happy in new[] { girl, pair })
        {
            if (happy == null) continue;
            var hop = happy.root.GetComponent<UIBob>(); // 숨쉬기 대신 신나게 통통
            hop.amp = 7f; hop.speed = 5.5f + Random.Range(0f, 1.5f); hop.phase = Random.Range(0f, 6f);
        }
        if (girl != null) TalkBubble(girl, 95, LinesWindowGirl, 1.4f);
        if (pair != null) TalkBubble(pair, 200, LinesWindowPair, 2.9f);

        // 5) 여행 가방을 타고 미끄러지듯 지나가는 소년 (CH_4) — "죄송합니다~ 지나갈게요!" (맨 앞에 그림)
        var traveler = BuildCitizen(st, "CH_4", null, 0.82f, new Vector2(-1200, -262));
        if (traveler != null)
        {
            Destroy(traveler.root.GetComponent<UIBob>()); // 위치는 UISlideAcross 가 움직임
            for (int i = 0; i < 3; i++) // 뒤로 날리는 속도선 (왼쪽 = 뒤)
            {
                var line = DS.Flat(traveler.root, new Color(1f, 1f, 1f, 0.85f), traveler.Local(-30 - i * 18, 150 + i * 55), new Vector2(70 - i * 14, 7), 3, "SpeedLine");
                line.raycastTarget = false;
                line.Add<UIBlink>().speed = 9 + i * 3;
            }
            var bubble = TalkBubble(traveler, 170, LinesTraveler, 0f);
            bubble.GetComponent<UITalkCycle>().always = true; // 지나가는 동안 계속 말함
            var slide = traveler.root.gameObject.AddComponent<UISlideAcross>();
            slide.fromX = -1250f; slide.toX = 1250f; slide.speed = 430f; slide.firstWait = 1.2f;
            traveler.root.SetAsLastSibling();
        }
    }

    /// <summary>
    /// 창 위 짐 선반: 벽에서 튀어나온 은색 받침대 2개 + 선반 앞 테두리 봉 + 촘촘한 철망 살 (긴 의자 폭).
    /// 선반 위에 갈색 가방(손잡이·덮개·금색 잠금쇠·아래 그늘)이 하나 얹혀 있고, 열차가 덜컹일 때 살짝 들썩인다.
    /// </summary>
    void LuggageRack(RectTransform st)
    {
        const float y = 344f, w = 1160f;                    // 선반 높이 (창 위 · 광고판 아래)
        Color metal = Pal.Hex("B9C2CC"), metalD = Pal.Hex("97A2AF"), metalL = Pal.Hex("E4E9EE");
        // 가방 (선반 뒤 철망보다 먼저 = 뒤에 그리면 선반에 '얹힌' 느낌이 안 나므로 선반 윗면 다음에 그림)
        foreach (float x in new[] { -w / 2f + 40f, w / 2f - 40f })                         // 벽 받침대
        {
            var arm = DS.Flat(st, metalD, new Vector2(x, y - 14), new Vector2(10, 46), 4, "RackBracket");
            arm.rectTransform.localRotation = Quaternion.Euler(0, 0, x < 0 ? -28f : 28f);
        }
        DS.Flat(st, metalD, new Vector2(0, y + 6), new Vector2(w, 6), 3, "RackBack");          // 벽쪽 봉
        DS.Flat(st, new Color(0.72f, 0.76f, 0.81f, 0.55f), new Vector2(0, y), new Vector2(w, 12), 2, "RackMesh"); // 철망 바닥 (반투명)
        for (float x = -w / 2f + 10f; x <= w / 2f - 10f; x += 16f)                          // 철망 살
            DS.Flat(st, new Color(0.6f, 0.65f, 0.71f, 0.7f), new Vector2(x, y), new Vector2(2, 12), 1, "RackWire");

        // 갈색 가방: 선반 윗면(y+6)에 바닥이 닿음
        var bag = UIKit.Rect(st, "BrownBag").Place(new Vector2(-196, y + 6 + 36), new Vector2(150, 72));
        var bob = bag.Add<UIBob>(); bob.amp = 1.5f; bob.speed = 9f; bob.phase = 1.3f;      // 덜컹일 때 살짝 들썩
        DS.Flat(bag, Pal.Hex("6E4A2E"), new Vector2(-18, 44), new Vector2(14, 30), 6, "HandleL");   // 손잡이 (양쪽 기둥 + 위 띠)
        DS.Flat(bag, Pal.Hex("6E4A2E"), new Vector2(18, 44), new Vector2(14, 30), 6, "HandleR");
        DS.Flat(bag, Pal.Hex("6E4A2E"), new Vector2(0, 56), new Vector2(50, 12), 6, "HandleTop");
        DS.Flat(bag, Pal.Hex("8B5E3C"), Vector2.zero, new Vector2(150, 72), 16, "Body");          // 몸통
        DS.Flat(bag, Pal.Hex("754E31"), new Vector2(0, -27), new Vector2(150, 18), 9, "BottomShade"); // 아래 그늘
        DS.Flat(bag, Pal.Hex("9F6E48"), new Vector2(0, 22), new Vector2(150, 26), 14, "Flap");      // 덮개
        DS.Flat(bag, Pal.Hex("6E4A2E"), new Vector2(0, 10), new Vector2(150, 4), 2, "FlapEdge");
        DS.Flat(bag, Pal.Hex("6E4A2E"), new Vector2(0, 6), new Vector2(12, 30), 4, "Strap");       // 가운데 끈
        DS.Flat(bag, Pal.Hex("E9C46A"), new Vector2(0, -6), new Vector2(20, 16), 4, "Buckle");     // 금색 잠금쇠
        DS.Flat(bag, new Color(1f, 1f, 1f, 0.18f), new Vector2(-40, 26), new Vector2(50, 6), 3, "Shine");

        // 선반 앞 테두리 봉 (가방 아래쪽 앞을 살짝 가림 = 선반 안에 놓인 느낌)
        DS.Flat(st, metal, new Vector2(0, y - 6), new Vector2(w, 9), 4, "RackFront");
        DS.Flat(st, metalL, new Vector2(0, y - 4), new Vector2(w - 20, 2), 1, "RackShine");
    }

    /// <summary>
    /// 바닥 얼룩·쓰레기 (대사 상자에 가리지 않는 바닥 윗줄 y −160~−255 와 화면 맨 아래에): 아이 눈에 '조금 지저분한' 정도로 옅게.
    /// </summary>
    void FloorMess(RectTransform st)
    {
        // 얼룩: 옅은 갈색·회색 타원을 2~3개 겹쳐 모양이 제멋대로인 자국
        void Stain(Vector2 p, float s, Color col)
        {
            var holder = UIKit.Rect(st, "Stain").Place(p, Vector2.zero);
            UIKit.Img(holder, col, UIKit.Circle, "S1").rectTransform.Place(Vector2.zero, new Vector2(90, 30) * s);
            UIKit.Img(holder, col, UIKit.Circle, "S2").rectTransform.Place(new Vector2(28, -6) * s, new Vector2(54, 22) * s);
            UIKit.Img(holder, col, UIKit.Circle, "S3").rectTransform.Place(new Vector2(-34, 4) * s, new Vector2(30, 14) * s);
        }
        var brownStain = new Color(0.55f, 0.42f, 0.30f, 0.13f);
        var grayStain = new Color(0.35f, 0.35f, 0.38f, 0.10f);
        Stain(new Vector2(-520, -196), 1.1f, brownStain);
        Stain(new Vector2(240, -178), 0.8f, grayStain);
        Stain(new Vector2(640, -232), 1.3f, brownStain);
        Stain(new Vector2(-120, -240), 0.7f, grayStain);
        Stain(new Vector2(-860, -470), 1.4f, grayStain);
        Stain(new Vector2(380, -500), 1.2f, brownStain);
        // 음료가 흘러 번진 자국 (캔 옆, 살짝 붉은 갈색)
        Stain(new Vector2(560, -214), 0.9f, new Color(0.55f, 0.25f, 0.18f, 0.12f));

        // 찌그러진 빨간 음료 캔 (옆으로 누움, 상표 없음): 몸통 두 토막이 가운데서 꺾임 + 은색 뚜껑·바닥
        var can = UIKit.Rect(st, "CrushedCan").Place(new Vector2(600, -200), new Vector2(76, 34));
        can.localRotation = Quaternion.Euler(0, 0, -12);
        UIKit.Img(can, new Color(0f, 0f, 0f, 0.1f), UIKit.Circle, "Shadow").rectTransform.Place(new Vector2(2, -16), new Vector2(76, 10));
        Color red = Pal.Hex("C9483F"), redD = Pal.Hex("A63A33");
        var left = DS.Flat(can, red, new Vector2(-17, 0), new Vector2(36, 28), 6, "BodyL");
        left.rectTransform.localRotation = Quaternion.Euler(0, 0, 8);
        var right = DS.Flat(can, red, new Vector2(17, 1), new Vector2(36, 26), 6, "BodyR");
        right.rectTransform.localRotation = Quaternion.Euler(0, 0, -10);
        var dent = DS.Flat(can, redD, new Vector2(1, 0), new Vector2(8, 22), 3, "Dent");           // 꺾여 찌그러진 곳
        dent.rectTransform.localRotation = Quaternion.Euler(0, 0, 6);
        DS.Flat(can, new Color(1f, 1f, 1f, 0.35f), new Vector2(-18, 7), new Vector2(26, 4), 2, "ShineL");
        DS.Flat(can, Pal.Hex("C3C8CE"), new Vector2(-36, -1), new Vector2(7, 26), 3, "Top");         // 은색 뚜껑 (왼쪽)
        DS.Flat(can, Pal.Hex("AEB4BB"), new Vector2(36, 2), new Vector2(6, 22), 3, "Bottom");       // 은색 바닥 (오른쪽)

        foreach (var g in st.GetComponentsInChildren<UnityEngine.UI.Graphic>()) if (g.name != "Tap") g.raycastTarget = false;
    }

    // ============================================================ 컷 1: 철도 고객안전실
    // 어두운 통제실 · 위 "철도 고객안전실" 팻말 · 오른쪽 CCTV 모니터 6대(역 곳곳, 시민들이 위험하게 행동 중 — 빨간 테두리 깜빡)
    // · 왼쪽 통제 책상에 앉은 역무원(놀람 !, 땀) · 책상 위 경광등 · 화면 전체에 붉은 경보 빛이 번쩍.

    void BuildSafetyRoomCut(RectTransform c)
    {
        var wall = UIKit.Img(c, Color.white, null, "Wall");
        wall.rectTransform.Stretch();
        UIKit.Gradient(wall, Pal.Hex("4E5B78"), Pal.Hex("3A4560"));
        var st = UIKit.Rect(c, "SafetyRoom").Place(Vector2.zero, new Vector2(1920, 1080));

        // 벽 · 바닥 · 천장 조명
        DS.Flat(st, Pal.Hex("323B52"), new Vector2(0, -420), new Vector2(2400, 560), 2, "Floor");
        DS.Flat(st, Pal.Hex("5C6986"), new Vector2(0, 520), new Vector2(2400, 60), 2, "Ceiling");
        foreach (float x in new[] { -520f, 0f, 520f })
            DS.Flat(st, new Color(1f, 1f, 1f, 0.55f), new Vector2(x, 496), new Vector2(300, 12), 6, "CeilingLight");

        // 팻말: 철도 고객안전실
        var sign = DS.Flat(st, Pal.Hex("2A3350"), new Vector2(-580, 420), new Vector2(470, 84), 20, "Sign");
        UIKit.AddOutline(sign, Pal.Hex("7F8DAE"), new Vector2(0, -4));
        UIKit.Dot(sign.transform, Pal.Hex("FFD166"), new Vector2(-190, 0), 30, "SignIcon");
        DS.T(sign.transform, "철도 고객안전실", 40, Color.white, new Vector2(20, 0), new Vector2(400, 70));

        // CCTV 모니터 벽 (2줄 × 3대)
        DS.Flat(st, Pal.Hex("262D40"), new Vector2(414, 222), new Vector2(1010, 470), 26, "MonitorWall");
        var banner = DS.Flat(st, Pal.Red, new Vector2(414, 486), new Vector2(560, 56), 28, "AlertBanner");
        DS.T(banner.transform, "위험 경보 발생! 6곳", 32, Color.white, Vector2.zero, new Vector2(540, 52));
        banner.Add<CanvasGroup>();
        var bb = banner.Add<UIBlink>(); bb.speed = 6f; bb.min = 0.45f;
        Vector2 scr = new Vector2(300, 190);
        float[] colX = { 90f, 414f, 738f }, rowY = { 330f, 116f };
        for (int i = 0; i < 6; i++)
            CctvScreen(st, new Vector2(colX[i % 3], rowY[i / 3]), scr, i);

        // 의자 → 역무원 → 책상 (책상이 다리를 가려 앉은 모습)
        DS.Flat(st, Pal.Hex("252B3C"), new Vector2(-660, -10), new Vector2(210, 270), 40, "ChairBack");
        var staff = CharacterArt.BuildStaff(st, 450, CharacterArt.Right);
        staff.anchoredPosition = new Vector2(-600, 30);
        var lean = staff.Add<UIBob>(); lean.amp = 6f; lean.speed = 10f; // 놀라서 들썩들썩
        var seatedShake = staff.gameObject.AddComponent<UISway>(); seatedShake.amp = 4f; seatedShake.speed = 9f; // 고개를 이리저리

        // 우왕좌왕: 책상 뒤를 바쁘게 오가는 역무원들 (책상보다 먼저 그려 다리는 책상에 가림)
        //   · 모니터 앞을 왔다 갔다 하며 화면을 가리키는 사람 · 전화기를 들고 뛰어다니는 사람 · 서류를 들고 허둥지둥하는 사람
        PanicStaff(st, -300f, 280f, 60f, 400f, 0.0f, true, false, LinesStaffA);   // 아랫몸은 책상(윗면 y −46)에 가림
        PanicStaff(st, 160f, 860f, 80f, 380f, 1.1f, false, true, LinesStaffB);
        PanicStaff(st, -380f, 40f, 40f, 390f, 2.0f, false, false, LinesStaffC);

        // 통제 책상 + 키보드 · 마우스 · 전화 · 커피 · 경광등
        DS.Flat(st, Pal.Hex("5D6884"), new Vector2(0, -132), new Vector2(2400, 180), 6, "DeskFront");
        DS.Flat(st, Pal.Hex("A3ADC2"), new Vector2(0, -46), new Vector2(2400, 26), 10, "DeskTop");
        DS.Flat(st, Pal.Hex("DCE2EC"), new Vector2(-380, -26), new Vector2(230, 26), 8, "Keyboard");
        for (int i = 0; i < 9; i++) DS.Flat(st, Pal.Hex("B9C1CF"), new Vector2(-470 + i * 22, -22), new Vector2(14, 8), 2, "Key");
        UIKit.Dot(st, Pal.Hex("DCE2EC"), new Vector2(-220, -26), 26, "Mouse");
        DS.Flat(st, Pal.Hex("3E465A"), new Vector2(-860, -18), new Vector2(110, 40), 10, "DeskPhone");
        DS.Flat(st, Pal.Hex("6E4E3E"), new Vector2(-860, 6), new Vector2(90, 16), 8, "Receiver");
        DS.Flat(st, Color.white, new Vector2(-760, -12), new Vector2(40, 46), 8, "Mug");
        UIKit.Img(st, Color.white, UIKit.Ring, "MugHandle").rectTransform.Place(new Vector2(-736, -10), new Vector2(26, 26));
        // 경광등 (빙글 돌며 번쩍)
        DS.Flat(st, Pal.Hex("2B2F3A"), new Vector2(-90, -24), new Vector2(84, 22), 6, "BeaconBase");
        var glow = UIKit.Img(st, new Color(1f, 0.2f, 0.15f, 0.7f), UIKit.Glow, "BeaconGlow");
        glow.rectTransform.Place(new Vector2(-90, 18), new Vector2(260, 260));
        glow.Add<CanvasGroup>();
        var gb = glow.Add<UIBlink>(); gb.speed = 9f; gb.min = 0.15f;
        var dome = UIKit.Img(st, Pal.Red, UIKit.Circle, "BeaconDome");
        dome.rectTransform.Place(new Vector2(-90, 8), new Vector2(64, 64));
        UIKit.Img(dome.transform, new Color(1f, 1f, 1f, 0.6f), UIKit.Circle, "Shine").rectTransform.Place(new Vector2(-12, 12), new Vector2(16, 12));

        // 놀란 표시: 머리 위 ! · 땀방울
        var surprise = UIKit.Dot(st, Pal.Red, new Vector2(-560, 300), 96, "Surprise");
        UIKit.Label(surprise.transform, "!", 70, Color.white);
        surprise.Add<CanvasGroup>(); surprise.Add<UIBlink>().min = 0.5f;
        var sweat = UIKit.Dot(st, Pal.Hex("8FD3FF"), new Vector2(-470, 210), 30, "Sweat");
        sweat.Add<UIBob>().amp = 10;

        // 화면 전체 붉은 경보 빛
        var wash = UIKit.Img(c, new Color(1f, 0.15f, 0.1f, 0.13f), null, "AlarmWash");
        wash.rectTransform.Stretch();
        wash.raycastTarget = false;
        wash.Add<CanvasGroup>();
        var wb = wash.Add<UIBlink>(); wb.speed = 5f; wb.min = 0f;
        foreach (var g in st.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
    }

    /// <summary>
    /// CCTV 화면 하나: 검은 테두리 + 깜빡이는 빨간 경보 테두리 + 역 한 곳의 작은 장면(시민이 위험한 행동 중)
    /// + 푸르스름한 CCTV 빛 · "CAM 0n 장소" · ● REC · 시각 · 빨간 "!" 표시.
    /// </summary>
    void CctvScreen(RectTransform st, Vector2 pos, Vector2 size, int i)
    {
        string[] names = { "대합실", "승강장", "에스컬레이터", "건널목", "열차 출입문", "계단" };
        DS.Flat(st, Pal.Hex("161B28"), pos, size + new Vector2(22, 22), 14, "Bezel");
        var alarm = DS.Flat(st, Pal.Red, pos, size + new Vector2(10, 10), 10, "AlarmFrame");
        alarm.Add<CanvasGroup>();
        var ab = alarm.Add<UIBlink>(); ab.speed = 5f + i * 0.6f; ab.min = 0.1f;

        var screen = UIKit.Rect(st, "Cam" + (i + 1)).Place(pos, size);
        screen.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        float w = size.x, h = size.y;
        void Box(Color col, Vector2 p, Vector2 s, float r = 2f) => DS.Flat(screen, col, p, s, r, "Part");
        Vector2 alertAt;
        switch (i)
        {
            case 0: // 대합실: 뛰어다니는 아이들
                Box(Pal.Hex("EDE4D6"), Vector2.zero, size);
                Box(Pal.Hex("D8C8B0"), new Vector2(0, -h * 0.3f), new Vector2(w, h * 0.4f));
                Box(Pal.Hex("9CC3B5"), new Vector2(-90, -18), new Vector2(90, 26), 6);
                Running(BuildCitizen(screen, "CH_5", null, 0.3f, new Vector2(30, -h / 2f + 6)));
                alertAt = new Vector2(100, 40);
                break;
            case 1: // 승강장: 노란 안전선 밖에 선 아이
                Box(Pal.Hex("DCE3EB"), Vector2.zero, size);
                Box(Pal.Hex("CFC6B8"), new Vector2(0, -36), new Vector2(w, 60));
                Box(Pal.Hex("F2C14E"), new Vector2(0, -20), new Vector2(w, 6));
                Box(Pal.Hex("7E6E62"), new Vector2(0, -80), new Vector2(w, 30));
                Box(Pal.Hex("B8B2AA"), new Vector2(0, -72), new Vector2(w, 3));
                BuildCitizen(screen, "CH_3", null, 0.3f, new Vector2(40, -64));
                alertAt = new Vector2(-90, 40);
                break;
            case 2: // 에스컬레이터: 계단 오르며 뛰는 아이
            {
                Box(Pal.Hex("E8E3DA"), Vector2.zero, size);
                var esc = DS.Flat(screen, Pal.Hex("9AA4B2"), new Vector2(0, -10), new Vector2(380, 54), 6, "Escalator");
                esc.rectTransform.localRotation = Quaternion.Euler(0, 0, 28);
                for (int k = 0; k < 7; k++)
                    DS.Flat(esc.transform, Pal.Hex("C3CAD4"), new Vector2(-150 + k * 50, 0), new Vector2(6, 44), 2, "Step");
                Running(BuildCitizen(screen, "CH_6", null, 0.32f, new Vector2(-10, -40)));
                alertAt = new Vector2(100, 50);
                break;
            }
            case 3: // 건널목: 경보 중 건너려는 아이
                Box(Pal.Hex("CFE3C4"), Vector2.zero, size);
                Box(Pal.Hex("B8AFA4"), Vector2.zero, new Vector2(90, h));
                Box(Pal.Hex("8C7A6A"), new Vector2(0, -6), new Vector2(w, 26));
                Box(Pal.Hex("C9B9A6"), new Vector2(0, -6), new Vector2(w, 3));
                for (int k = 0; k < 4; k++)
                    Box(k % 2 == 0 ? Pal.Red : Color.white, new Vector2(-110 + k * 24, 40), new Vector2(24, 8), 1);
                Running(BuildCitizen(screen, "CH_4", null, 0.28f, new Vector2(40, -h / 2f + 4)));
                alertAt = new Vector2(-100, -50);
                break;
            case 4: // 열차 출입문: 닫히는 문으로 뛰어드는 사람
                Box(Pal.Hex("DDE3EA"), Vector2.zero, size);
                Box(Pal.Hex("F8F8F8"), new Vector2(0, 10), new Vector2(w, 140), 6);
                Box(Pal.Hex("5B8FC7"), new Vector2(0, -40), new Vector2(w, 8));
                Box(Pal.Hex("C9D1DA"), new Vector2(-40, 10), new Vector2(60, 130), 4);
                Box(Pal.Hex("C9D1DA"), new Vector2(40, 10), new Vector2(60, 130), 4);
                Box(Pal.Hex("3F4A5E"), new Vector2(0, 10), new Vector2(12, 130));
                Running(BuildCitizen(screen, "CH_2", n => !n.StartsWith("CH_2-1"), 0.3f, new Vector2(-90, -h / 2f + 4)));
                alertAt = new Vector2(100, 50);
                break;
            default: // 계단: 계단 한가운데 앉아 길을 막은 사람
                Box(Pal.Hex("E6DFD4"), Vector2.zero, size);
                for (int k = 0; k < 6; k++)
                    Box(k % 2 == 0 ? Pal.Hex("CDBFAB") : Pal.Hex("D9CDBB"), new Vector2(0, -h / 2f + 16 + k * 30), new Vector2(w, 30), 0);
                BuildCitizen(screen, "CH_1", null, 0.3f, new Vector2(-20, -h / 2f + 22));
                alertAt = new Vector2(100, 40);
                break;
        }

        // CCTV 느낌: 푸른 빛 · 위쪽 어두운 띠 · 글자
        var tint = UIKit.Img(screen, new Color(0.55f, 0.75f, 1f, 0.16f), null, "CctvTint");
        tint.rectTransform.Stretch();
        DS.Flat(screen, new Color(0f, 0f, 0f, 0.35f), new Vector2(0, h / 2f - 14), new Vector2(w, 28), 0, "TopBar");
        DS.T(screen, $"CAM 0{i + 1}  {names[i]}", 18, Color.white, new Vector2(-w / 2f + 90, h / 2f - 14), new Vector2(170, 26)).alignment = TextAnchor.MiddleLeft;
        var rec = UIKit.Dot(screen, Pal.Red, new Vector2(w / 2f - 56, h / 2f - 14), 10, "Rec");
        rec.Add<UIBlink>().speed = 4f;
        DS.T(screen, "REC", 16, Color.white, new Vector2(w / 2f - 28, h / 2f - 14), new Vector2(44, 24));
        DS.T(screen, "08:4" + i, 16, new Color(1f, 1f, 1f, 0.8f), new Vector2(w / 2f - 34, -h / 2f + 14), new Vector2(60, 24));
        var mark = UIKit.Dot(screen, Pal.Red, alertAt, 46, "Alert");
        UIKit.Label(mark.transform, "!", 34, Color.white);
        mark.Add<CanvasGroup>();
        var mb = mark.Add<UIBlink>(); mb.speed = 6f + i; mb.min = 0.25f;
        mark.Add<UIPulse>().amount = 0.12f;
    }

    static readonly string[] LinesStaffA = { "3번 화면 보세요!", "저기도 위험해요!", "어디부터 가야 하지?!", "에스컬레이터 확인!" };
    static readonly string[] LinesStaffB = { "네! 바로 출동할게요!", "현장에 연락 중이에요!", "여보세요? 승강장이죠?", "건널목도 위험해요!" };
    static readonly string[] LinesStaffC = { "큰일 났어요!", "안내 방송 준비!", "서류가 어디 있지?!", "모두 비상!" };

    /// <summary>
    /// 허둥지둥 오가는 역무원 한 명: fromX ~ toX 를 빠르게 왔다 갔다(방향 바꿀 때 좌우 뒤집힘 · 잠깐 멈칫) + 통통 + 머리 위 "!" + 땀 + 말풍선.
    /// phone = 귀에 대고 있는 수화기, paper = 손에 든 서류 (손 자리는 대략적인 위치).
    /// </summary>
    void PanicStaff(RectTransform st, float fromX, float toX, float y, float height, float phase, bool pointing, bool phone, string[] lines)
    {
        var holder = UIKit.Rect(st, "PanicStaff").Place(new Vector2(fromX, y), new Vector2(height * 0.6f, height));
        var flip = UIKit.Rect(holder, "Flip").Place(Vector2.zero, new Vector2(height * 0.6f, height));
        var body = CharacterArt.BuildStaff(flip, height, CharacterArt.Right);
        body.anchoredPosition = Vector2.zero;
        if (phone)                                                     // 휴대폰을 귀에 대고 통화 (어깨 → 팔꿈치 → 손이 귀 옆으로)
        {
            // 인물 그림(키 674 기준) 비율: 오른쪽 귀 ≈ (가운데 +0.23H, +0.08H), 오른쪽 어깨 ≈ (+0.15H, −0.13H)
            Vector2 ear = new Vector2(height * 0.225f, height * 0.075f);
            Vector2 shoulder = new Vector2(height * 0.15f, -height * 0.13f);
            Vector2 elbow = new Vector2(height * 0.27f, -height * 0.07f);
            Vector2 hand = ear + new Vector2(height * 0.025f, -height * 0.045f);
            Color sleeve = Pal.Hex("2F4A7A"), skin = Pal.Hex("FFD9C2");
            float armW = height * 0.07f;
            RectTransform Segment(Vector2 a, Vector2 b, string name)          // a → b 로 이어지는 소매 한 토막
            {
                var seg = DS.Flat(flip, sleeve, (a + b) / 2f, new Vector2(Vector2.Distance(a, b) + armW, armW), armW / 2f, name).rectTransform;
                seg.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                return seg;
            }
            Segment(shoulder, elbow, "UpperArm");
            Segment(elbow, hand, "Forearm");
            // 휴대폰: 귀에 붙여 세로로 살짝 기울임 (화면 쪽이 얼굴을 향함) — 손이 아래쪽을 감쌈
            var ph = DS.Flat(flip, Pal.Hex("3E465A"), ear + new Vector2(height * 0.012f, -height * 0.005f), new Vector2(height * 0.055f, height * 0.11f), height * 0.014f, "Phone");
            ph.rectTransform.localRotation = Quaternion.Euler(0, 0, 12);
            DS.Flat(ph.transform, Pal.Hex("8FB6E0"), new Vector2(-height * 0.004f, 0), new Vector2(height * 0.035f, height * 0.08f), height * 0.008f, "Screen");
            UIKit.Dot(flip, skin, hand, height * 0.065f, "Hand");
            DS.Flat(flip, Pal.Hex("E8BBA5"), hand + new Vector2(-height * 0.012f, height * 0.012f), new Vector2(height * 0.012f, height * 0.035f), height * 0.006f, "Thumb");
        }
        else if (pointing)                                             // 앞으로 쭉 뻗어 가리키는 팔
        {
            var armR = DS.Flat(flip, Pal.Hex("2F4A7A"), new Vector2(height * 0.2f, height * 0.08f), new Vector2(110, 26), 13, "PointArm");
            armR.rectTransform.localRotation = Quaternion.Euler(0, 0, 25);
            UIKit.Dot(flip, Pal.Hex("FFD9C2"), new Vector2(height * 0.2f + 52, height * 0.08f + 24), 26, "Hand");
        }
        // (세 번째 역무원은 손에 아무것도 들지 않고 허둥지둥 — 종이·서류는 그리지 않음)
        // 머리 위 ! · 땀방울 (좌우 뒤집히지 않는 holder 에)
        var mark = UIKit.Dot(holder, Pal.Hex("FFD166"), new Vector2(0, height * 0.58f), 54, "Panic");
        UIKit.Label(mark.transform, "!", 40, Pal.Hex("8D593E"));
        mark.Add<UIPulse>().amount = 0.18f;
        var sweat = UIKit.Dot(holder, Pal.Hex("8FD3FF"), new Vector2(-height * 0.2f, height * 0.4f), 22, "Sweat");
        var sb = sweat.Add<UIBob>(); sb.amp = 8f; sb.speed = 8f; sb.phase = phase;
        // 말풍선 (대사가 번갈아 나옴)
        var talk = UIKit.Rect(holder, "Talk").Place(new Vector2(0, height * 0.58f + 70f), new Vector2(200, 56));
        var tail = DS.Flat(talk, Color.white, new Vector2(0, -24), new Vector2(18, 18), 4, "Tail");
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        var box = DS.Flat(talk, Color.white, Vector2.zero, new Vector2(200, 56), 26, "Bubble");
        UIKit.AddOutline(box, Pal.Hex("E6D5C4"), new Vector2(3, -4));
        var text = DS.T(talk, "", 24, DS.Brown, Vector2.zero, new Vector2(180, 50));
        talk.gameObject.AddComponent<UITalkCycle>().Setup(lines, box.rectTransform, text, 0.5f + phase);

        var pace = holder.gameObject.AddComponent<UIPanicPace>();
        pace.Setup(flip, fromX, toX, y, phase);
    }

    /// <summary>CCTV 속 사람: 숨쉬기 대신 바쁘게 통통 (뛰는 중)</summary>
    static void Running(Citizen c)
    {
        if (c == null) return;
        var bob = c.root.GetComponent<UIBob>();
        if (bob == null) return;
        bob.amp = 4f; bob.speed = 11f + Random.Range(0f, 3f);
    }

    // ---- 사람마다 일상 대사 (말풍선에 무작위로 돌아가며 나옴)
    static readonly string[] LinesSeatedMan =
        { "오늘 저녁 뭐 먹지…", "아~ 졸리다…", "몇 정거장 남았더라?", "회의가 몇 시였지?", "배터리 10%… 큰일이네", "퇴근하고 싶다…", "택배 언제 오려나…" };
    static readonly string[] LinesWoman =
        { "어머, 세일 하네!", "이따 장 봐야겠다~", "단톡방 알림이 왜 이렇게 많아…", "다음 역에서 내려야지", "약속 늦겠다…", "주말에 뭐 하지?" };
    static readonly string[] LinesPhoneKid =
        { "한 판만 더…!", "레벨 업했다!", "아, 또 졌어…", "다음 편 보고 싶다~", "숙제 다 했던가?", "와이파이 잡히나?" };
    static readonly string[] LinesWindowGirl =
        { "와~ 한강이다!", "저기 63빌딩이다!", "물이 반짝반짝해!", "다리가 엄청 길다~", "배가 지나가요!", "구름이 솜사탕 같아!" };
    static readonly string[] LinesWindowPair =
        { "우와~ 멋지다!", "엄마! 저기 봐!", "빌딩 진짜 높다!", "우리 어디까지 가?", "한강 다리 몇 개야?", "신난다~!" };
    static readonly string[] LinesTraveler = { "죄송합니다~ 지나갈게요!" };

    /// <summary>
    /// 사람 머리 위 말풍선 (그 사람과 함께 움직임). lines 중 하나를 무작위로 보여 주고, 잠시 쉬었다가 다른 말 (UITalkCycle).
    /// psdX = 말풍선을 놓을 머리 가운데 (PSD x), delay = 처음 말하기까지 (사람마다 달라서 한꺼번에 말하지 않음)
    /// </summary>
    RectTransform TalkBubble(Citizen c, float psdX, string[] lines, float delay)
    {
        float inv = 1f / Mathf.Max(0.01f, c.root.localScale.x);
        var root = UIKit.Rect(c.root, "Talk").Place(new Vector2(psdX - c.cx, c.root.sizeDelta.y / 2f + 52f * inv), new Vector2(200, 64));
        root.localScale = new Vector3(inv, inv, 1f); // 사람 크기와 상관없이 글자 크기 같게
        var tail = DS.Flat(root, Color.white, new Vector2(0, -28), new Vector2(22, 22), 4, "Tail");
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.AddOutline(tail, Pal.Hex("E6D5C4"), new Vector2(2, -3));
        var box = DS.Flat(root, Color.white, Vector2.zero, new Vector2(200, 64), 30, "Bubble");
        UIKit.AddOutline(box, Pal.Hex("E6D5C4"), new Vector2(3, -4));
        var text = DS.T(root, "", 28, DS.Brown, Vector2.zero, new Vector2(180, 58));
        foreach (var g in root.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        var cycle = root.gameObject.AddComponent<UITalkCycle>();
        cycle.Setup(lines, box.rectTransform, text, delay);
        return root;
    }

    /// <summary>
    /// PSD 레이어로 사람 한 명 조립. include 가 null 이면 보이는 레이어 전부.
    /// 발밑(그림 아래 가운데)이 feet 에 오도록 놓고 scale 배로 키운다. 그림이 아직 없으면 null.
    /// </summary>
    Citizen BuildCitizen(RectTransform parent, string psd, System.Func<string, bool> include, float scale, Vector2 feet)
    {
        var d = DesignLayers.Load(psd);
        if (d == null) { Debug.LogWarning($"[프롤로그] {psd} 레이어가 없습니다 (ArtLayers/{psd}) — Tools ▸ Safety Detective ▸ PSD 레이어 다시 풀기"); return null; }
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        var items = new List<DesignLayers.Item>();
        foreach (var it in d.Items)
        {
            if (!it.Visible || (include != null && !include(it.Name))) continue;
            items.Add(it);
            minX = Mathf.Min(minX, it.X); minY = Mathf.Min(minY, it.Y);
            maxX = Mathf.Max(maxX, it.X + it.W); maxY = Mathf.Max(maxY, it.Y + it.H);
        }
        if (items.Count == 0) return null;
        var cz = new Citizen { cx = (minX + maxX) / 2f, cy = (minY + maxY) / 2f };
        cz.root = UIKit.Rect(parent, psd).Place(feet, new Vector2(maxX - minX, maxY - minY));
        cz.root.pivot = new Vector2(0.5f, 0f);       // 발밑 기준
        cz.root.anchoredPosition = feet;
        cz.root.localScale = new Vector3(scale, scale, 1f);
        foreach (var it in items)
        {
            var img = UIKit.Img(cz.root, Color.white, d.Sprite(it.Name), it.Name);
            img.raycastTarget = false;
            img.rectTransform.Place(cz.Local(it.X + it.W / 2f, it.Y + it.H / 2f), new Vector2(it.W, it.H));
            cz.parts[it.Name] = img;
        }
        var breathe = cz.root.Add<UIBob>(); // 숨 쉬듯 아주 살짝
        breathe.amp = 1.5f; breathe.speed = 2f + Random.Range(0f, 1f); breathe.phase = Random.Range(0f, 6f);
        return cz;
    }

    static void Hide(Citizen c, string part) { if (c.parts.TryGetValue(part, out var img)) img.gameObject.SetActive(false); }
    static void Nudge(Citizen c, string part, Vector2 by) { if (c.parts.TryGetValue(part, out var img)) img.rectTransform.anchoredPosition += by; }
    static void Front(Citizen c, string part) { if (c.parts.TryGetValue(part, out var img)) img.transform.SetAsLastSibling(); }

    /// <summary>part 를 other 바로 앞(위)에 그리게 순서를 바꾼다</summary>
    static void AfterPart(Citizen c, string part, string other)
    {
        if (!c.parts.TryGetValue(part, out var a) || !c.parts.TryGetValue(other, out var b)) return;
        int ai = a.transform.GetSiblingIndex(), bi = b.transform.GetSiblingIndex();
        a.transform.SetSiblingIndex(ai < bi ? bi : bi + 1); // 뒤에서 앞으로 옮기면 b 가 한 칸 당겨지므로 bi 자리 = b 바로 뒤
    }

    /// <summary>부품을 PSD 의 한 점(어깨 등)을 축으로 돌린다 — 그림 자리는 그대로</summary>
    static void RotatePart(Citizen c, string part, float psdX, float psdY, float deg)
    {
        if (!c.parts.TryGetValue(part, out var img)) return;
        var rt = img.rectTransform;
        Vector2 size = rt.sizeDelta, center = rt.anchoredPosition, at = c.Local(psdX, psdY);
        rt.pivot = new Vector2((at.x - (center.x - size.x / 2f)) / size.x, (at.y - (center.y - size.y / 2f)) / size.y);
        rt.anchoredPosition = at;
        rt.localRotation = Quaternion.Euler(0, 0, deg);
    }

    /// <summary>무표정 일자 입 (원래 입 자리)</summary>
    static void FlatMouth(Citizen c, float psdX, float psdY, float w)
    {
        var m = DS.Flat(c.root, Pal.Hex("9A5E4C"), c.Local(psdX, psdY), new Vector2(w, 4), 2, "FlatMouth");
        m.raycastTarget = false;
    }

    /// <summary>손에 쥔 휴대폰 (CH_6 의 휴대폰 그림, 없으면 남색 네모)</summary>
    static UnityEngine.UI.Image Phone(Citizen c, float psdX, float psdY, float deg, float scale)
    {
        var d = DesignLayers.Load("CH_6");
        var spr = d != null ? d.Sprite("CH_6_Phone") : null;
        var img = UIKit.Img(c.root, spr != null ? Color.white : Pal.Hex("5E7896"), spr, "Phone");
        img.raycastTarget = false;
        img.rectTransform.Place(c.Local(psdX, psdY), new Vector2(38, 45) * scale);
        img.rectTransform.localRotation = Quaternion.Euler(0, 0, deg);
        return img;
    }

    /// <summary>휴대폰 화면 불빛 (얼굴 쪽으로 푸르스름하게)</summary>
    static void ScreenGlow(Citizen c, float psdX, float psdY)
    {
        var g = UIKit.Img(c.root, new Color(0.7f, 0.88f, 1f, 0.45f), UIKit.Glow, "ScreenGlow");
        g.raycastTarget = false;
        g.rectTransform.Place(c.Local(psdX, psdY), new Vector2(120, 120));
        g.Add<UIPulse>().amount = 0.06f;
    }

    /// <summary>CH_6 얼굴: 동그란 입 → 일자 입, 큰 눈 → 반쯤 감은 눈 (머리 그림 146×130, PSD 46,0 에 있음)</summary>
    static void BoredFace6(Citizen c)
    {
        if (!c.parts.TryGetValue("CH_6_Head", out var head)) return;
        var skin = Pal.Hex("F4CFBE");
        Vector2 H(float x, float y) => new Vector2(x - 73f, 65f - y); // 머리 그림 안 좌표
        UIKit.Img(head.transform, skin, UIKit.Circle, "MouthCover").rectTransform.Place(H(93, 108), new Vector2(20, 22));
        DS.Flat(head.transform, Pal.Hex("9A5E4C"), H(93, 108), new Vector2(13, 3.5f), 2, "FlatMouth");
        foreach (var e in new[] { new Vector2(70, 86), new Vector2(112, 81) })
        {
            DS.Flat(head.transform, skin, H(e.x, e.y - 8f), new Vector2(32, 17), 6, "Lid");      // 윗눈꺼풀 (눈 위 절반 덮기)
            DS.Flat(head.transform, Pal.Hex("6E4A3E"), H(e.x, e.y - 0.5f), new Vector2(28, 3), 2, "LidLine");
        }
        foreach (var g in head.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
    }

    /// <summary>창 하나: 회색 창틀 + 유리 안에서 한강 풍경이 흘러감 + 옅은 유리 반사</summary>
    static void SubwayWindow(RectTransform st, Sprite view, Vector2 pos, Vector2 size, float phase)
    {
        DS.Flat(st, Pal.Hex("C9D1DA"), pos, size + new Vector2(26, 26), 20, "WindowFrame");
        var glass = UIKit.Rect(st, "Glass").Place(pos, size);
        glass.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        UIKit.Img(glass, Pal.Hex("CFE6F5"), null, "Sky").rectTransform.Stretch();
        if (view != null) glass.gameObject.AddComponent<UIWindowView>().Setup(view, size, pos); // 모든 창이 하나로 이어진 바깥 풍경
        var soft = UIKit.Img(glass, new Color(1f, 1f, 1f, 0.16f), null, "Pastel"); // 사진을 파스텔 톤으로
        soft.rectTransform.Stretch();
        for (int i = 0; i < 2; i++)
        {
            var streak = UIKit.Img(glass, new Color(1f, 1f, 1f, 0.28f - i * 0.1f), null, "Shine");
            streak.rectTransform.Place(new Vector2(-size.x * 0.22f + i * 34f, 0), new Vector2(18 - i * 8, size.y * 1.6f));
            streak.rectTransform.localRotation = Quaternion.Euler(0, 0, -24f);
        }
        foreach (var g in glass.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
    }

    /// <summary>출입문: 문짝 둘 + 큰 유리창 둘 + 가운데 틈 + 발밑 노란 안전선</summary>
    static void SubwayDoor(RectTransform st, Sprite view, float x)
    {
        DS.Flat(st, Pal.Hex("D5DCE4"), new Vector2(x, 88), new Vector2(300, 520), 14, "Door");
        foreach (float s in new[] { -1f, 1f })
            SubwayWindow(st, view, new Vector2(x + s * 70f, 150), new Vector2(104, 300), x + s * 70f);
        DS.Flat(st, Pal.Hex("AEB8C4"), new Vector2(x, 88), new Vector2(5, 520), 2, "DoorSeam");
        DS.Flat(st, Pal.Hex("F2C14E"), new Vector2(x, -168), new Vector2(300, 12), 4, "DoorLine");
    }

    /// <summary>손잡이: 봉에서 내려온 끈 + 둥근 고리, 열차가 흔들리면 같이 살랑</summary>
    static void Strap(RectTransform st, Vector2 top, int i)
    {
        var pivot = UIKit.Rect(st, "Strap").Place(top, new Vector2(40, 100));
        pivot.pivot = new Vector2(0.5f, 1f);
        pivot.anchoredPosition = top;
        DS.Flat(pivot, Pal.Hex("A7B1BD"), new Vector2(0, 22), new Vector2(8, 56), 3, "Band"); // 봉(맨 위)에서 아래로 56
        var ring = UIKit.Img(pivot, Pal.Hex("8E99A6"), UIKit.Ring, "Ring");
        ring.rectTransform.Place(new Vector2(0, -24), new Vector2(36, 36));
        var sway = pivot.gameObject.AddComponent<UISway>();
        sway.amp = 5f; sway.speed = 2.4f; sway.phase = i * 0.5f;
    }

    /// <summary>
    /// 프롤로그 종료/건너뛰기: 출발 위치와 카메라를 맞추고 메인맵을 연 뒤,
    /// 그 위에 07 "탐정 활동 방법" 튜토리얼 창을 띄운다 (MapScreen.Popups). [확인했어요]를 누르면 바로 지도 조작.
    /// </summary>
    void EnterMapFromPrologue()
    {
        if (player != null) player.Teleport(playerStart);
        if (follow != null) { follow.ResetZoom(); follow.SnapToTarget(); }
        ShowMap();
        ShowHowTo();
    }
}

/// <summary>
/// 지하철 창 밖 풍경 (프롤로그 컷 0): 한강 사진을 모든 창에 걸쳐 하나로 이어진 긴 풍경으로 만들어 오른쪽 → 왼쪽으로 빠르게 흘린다.
///   · 창마다 따로 자르지 않고, 무대(1920×1080) 기준 같은 자리의 풍경을 보여 준다 → 창과 창 사이로 도시가 이어져 지나감.
///   · 사진을 한 장씩 번갈아 좌우로 뒤집어 이어 붙여, 이음매가 튀지 않고 끝없이 반복된다.
///   · 이 오브젝트(RectMask2D)는 창 크기만 보이고, 안에 사진 2장을 돌려 쓴다.
/// </summary>
public class UIWindowView : MonoBehaviour
{
    public const float Speed = 520f;      // 흐르는 속도 (px/초)
    const float PanoH = 560f;             // 풍경 높이 (무대 px) — 모든 창이 같은 크기
    const float PanoBottom = -70f;        // 풍경 아래 끝 (무대 y): 강물이 문 창 아래쪽에 걸리도록

    RectTransform[] tiles;
    float tileW;
    Vector2 size, center;                 // 창 크기 · 창 가운데 (무대 좌표)

    public void Setup(Sprite view, Vector2 windowSize, Vector2 windowCenter)
    {
        size = windowSize;
        center = windowCenter;
        tileW = PanoH * view.rect.width / view.rect.height;
        int n = Mathf.CeilToInt(size.x / tileW) + 1;
        tiles = new RectTransform[n];
        float y = PanoBottom + PanoH / 2f - center.y;   // 창 안 좌표
        for (int i = 0; i < n; i++)
        {
            var im = UIKit.Img(transform, Color.white, view, "View");
            im.raycastTarget = false;
            tiles[i] = im.rectTransform.Place(new Vector2(0, y), new Vector2(tileW, PanoH));
        }
        Update();
    }

    void Update()
    {
        if (tiles == null || tileW <= 0f) return;
        float scroll = Time.unscaledTime * Speed;
        // 무대 x 에서 k 번째 사진의 가운데 = k·tileW − scroll. 이 창의 왼쪽 끝에 걸리는 첫 사진부터 차례로.
        float left = center.x - size.x / 2f;
        int k0 = Mathf.FloorToInt((left + scroll) / tileW + 0.5f);
        for (int i = 0; i < tiles.Length; i++)
        {
            var t = tiles[i];
            if (t == null) continue;
            int k = k0 + i;
            t.anchoredPosition = new Vector2(k * tileW - scroll - center.x, t.anchoredPosition.y);
            t.localScale = new Vector3((k & 1) == 0 ? 1f : -1f, 1f, 1f); // 번갈아 뒤집어 이음매 없이
        }
    }
}

/// <summary>
/// 말풍선에 일상 대사를 무작위로 돌려 가며 보여 준다 (프롤로그 컷 0).
///   delay 뒤 첫 말 → 3.2초 보여 주고 → 1.2~3초 쉬었다가 → 방금과 다른 말. 말풍선 폭은 글자 수에 맞춘다.
///   always = true 면 첫 말을 계속 보여 준다 (지나가며 외치는 사람).
/// </summary>
public class UITalkCycle : MonoBehaviour
{
    public bool always;
    string[] lines;
    RectTransform box;
    UnityEngine.UI.Text text;
    CanvasGroup cg;
    float timer, showFor;
    bool showing;
    int last = -1;
    Vector3 baseScale = Vector3.one;

    public void Setup(string[] talkLines, RectTransform bubbleBox, UnityEngine.UI.Text label, float delay)
    {
        lines = talkLines; box = bubbleBox; text = label;
        baseScale = transform.localScale;
        cg = gameObject.GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        timer = delay;
    }

    void Update()
    {
        if (lines == null || lines.Length == 0) return;
        float dt = Time.unscaledDeltaTime;
        if (showing)
        {
            showFor += dt;
            cg.alpha = Mathf.Min(1f, showFor / 0.15f);
            if (always) return;
            if ((timer -= dt) <= 0f) { showing = false; timer = Random.Range(1.2f, 3f); }
            return;
        }
        cg.alpha = Mathf.Max(0f, cg.alpha - dt / 0.2f);
        if ((timer -= dt) > 0f) return;
        int k = Random.Range(0, lines.Length);
        if (lines.Length > 1 && k == last) k = (k + 1) % lines.Length;
        last = k;
        text.text = lines[k];
        float w = Mathf.Clamp(text.preferredWidth + 46f, 140f, 460f);
        box.sizeDelta = new Vector2(w, box.sizeDelta.y);
        text.rectTransform.sizeDelta = new Vector2(w - 20f, text.rectTransform.sizeDelta.y);
        showing = true;
        showFor = 0f;
        timer = 3.2f;
    }

    void LateUpdate()
    {
        // 통 튀어나오기 (UIKit.PopIn 은 크기를 1 로 되돌리므로 쓰지 않음 — 이 말풍선은 사람 크기를 상쇄한 크기를 유지해야 함)
        if (!showing) return;
        float k = Mathf.Clamp01(showFor / 0.22f);
        float e = 1f - (1f - k) * (1f - k);
        transform.localScale = baseScale * (Mathf.Lerp(0.6f, 1f, e) + 0.12f * Mathf.Sin(k * Mathf.PI));
    }
}

/// <summary>
/// 화면을 가로질러 미끄러지듯 지나간다 (프롤로그 컷 0 — 여행 가방을 탄 소년).
///   firstWait 뒤 fromX → toX 로 일정한 속도로 쓱 지나가고, 화면 밖에서 2.5~4초 쉬었다가 다시. 몸은 살짝 앞으로 기울고 덜컹.
/// </summary>
public class UISlideAcross : MonoBehaviour
{
    public float fromX = -1250f, toX = 1250f, speed = 430f, firstWait = 1f;
    RectTransform rt;
    float y, wait, x;

    void Start()
    {
        rt = (RectTransform)transform;
        y = rt.anchoredPosition.y;
        x = fromX;
        wait = firstWait;
        rt.anchoredPosition = new Vector2(x, y);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (wait > 0f) { wait -= dt; return; }
        float dir = Mathf.Sign(toX - fromX);
        x += dir * speed * dt;
        float t = Time.unscaledTime;
        rt.anchoredPosition = new Vector2(x, y + Mathf.Abs(Mathf.Sin(t * 14f)) * 3f);
        rt.localRotation = Quaternion.Euler(0, 0, -dir * 4f + Mathf.Sin(t * 14f) * 1.5f);
        if ((toX - x) * dir <= 0f) { x = fromX; wait = Random.Range(2.5f, 4f); rt.anchoredPosition = new Vector2(x, y); }
    }
}

/// <summary>위쪽을 축으로 좌우로 살랑 (지하철 손잡이)</summary>
public class UISway : MonoBehaviour
{
    public float amp = 5f, speed = 2f, phase;
    void Update() => transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * speed + phase) * amp);
}

/// <summary>
/// 허둥지둥 오가기 (프롤로그 컷 1 — 철도 고객안전실의 역무원들): fromX ↔ toX 를 빠르게 오가며 통통 뛰고,
/// 끝에 닿으면 잠깐 멈칫(제자리 동동)한 뒤 몸을 돌려(flip 좌우 뒤집기) 반대로 달린다. 가끔 중간에서도 갑자기 돌아선다.
/// </summary>
public class UIPanicPace : MonoBehaviour
{
    RectTransform rt, flip;
    float fromX, toX, y, x, dir = 1f, pause, t, speed;

    public void Setup(RectTransform flipPart, float from, float to, float baseY, float phase)
    {
        rt = (RectTransform)transform; flip = flipPart;
        fromX = Mathf.Min(from, to); toX = Mathf.Max(from, to); y = baseY;
        x = Mathf.Lerp(fromX, toX, Mathf.Repeat(phase * 0.37f, 1f));
        dir = phase % 2f < 1f ? 1f : -1f;
        t = phase;
        speed = Random.Range(330f, 430f);
        pause = Random.Range(0f, 0.4f);
    }

    void Update()
    {
        if (rt == null) return;
        float dt = Time.unscaledDeltaTime;
        t += dt;
        float hop;
        if (pause > 0f)
        {
            pause -= dt;
            hop = Mathf.Abs(Mathf.Sin(t * 18f)) * 6f;               // 멈칫: 제자리에서 동동
        }
        else
        {
            x += dir * speed * dt;
            hop = Mathf.Abs(Mathf.Sin(t * 13f)) * 16f;              // 달리기: 통통
            bool turn = x <= fromX || x >= toX || Random.value < dt * 0.25f;
            if (turn)
            {
                x = Mathf.Clamp(x, fromX, toX);
                dir = x >= toX ? -1f : x <= fromX ? 1f : -dir;
                pause = Random.Range(0.25f, 0.7f);
                speed = Random.Range(330f, 430f);
            }
        }
        rt.anchoredPosition = new Vector2(x, y + hop);
        if (flip != null)
        {
            flip.localScale = new Vector3(dir, 1f, 1f);
            flip.localRotation = Quaternion.Euler(0, 0, pause > 0f ? Mathf.Sin(t * 20f) * 3f : -dir * 6f); // 달릴 땐 앞으로 기울어짐
        }
    }
}

/// <summary>말하는 입: 세로로 벌어졌다 오므라들기를 불규칙하게 반복 (뻐끔뻐끔)</summary>
public class UITalkMouth : MonoBehaviour
{
    float t;
    void Update()
    {
        t += Time.unscaledDeltaTime;
        float open = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 9f) * Mathf.Sin(t * 3.1f + 0.7f));
        transform.localScale = new Vector3(1f, open, 1f);
    }
}

/// <summary>땀방울이 맺혔다(톡 커짐) → 주르륵 흘러내리며 사라짐 → 다시 맺히기를 반복 (쩔쩔매는 느낌)</summary>
public class UISweatDrip : MonoBehaviour
{
    public float delay;
    const float Period = 1.1f, Fall = 34f;
    RectTransform rt;
    CanvasGroup cg;
    Vector2 home;
    float t;

    void Start()
    {
        rt = (RectTransform)transform;
        cg = GetComponent<CanvasGroup>();
        home = rt.anchoredPosition;
        t = -delay;
    }

    void Update()
    {
        if (rt == null) return;
        t += Time.unscaledDeltaTime;
        if (t < 0f) { if (cg != null) cg.alpha = 0f; return; }
        float u = Mathf.Repeat(t, Period) / Period;
        float grow = Mathf.Clamp01(u / 0.2f);                        // 맺힘
        float slide = Mathf.Clamp01((u - 0.3f) / 0.7f);              // 주르륵
        rt.anchoredPosition = home + new Vector2(0f, -Fall * slide * slide);
        rt.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, grow);
        if (cg != null) cg.alpha = 1f - Mathf.Clamp01((slide - 0.6f) / 0.4f);
    }
}
