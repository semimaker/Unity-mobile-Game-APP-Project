using UnityEngine;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 P01~P04] 프롤로그 — 4컷 이야기로 "역에 위험 경보가 울려 탐정이 출동한다"를 보여 준다.
//
//   컷 0  출근길 기차역 (직장인들이 바쁘게 오감 — CommuterArt) · "오늘도 기차역에는 많은 사람이 오가고 있어요!"
//   컷 1  역 곳곳에 위험 경보! (역무원)
//   컷 2  "기차역이 멈춰버릴 거예요!" (역무원)
//   컷 3  고른 탐정 등장 "자, 출동하자!"
//
// - 화면·대사 상자를 누르거나 Enter/스페이스/→ 키 = 다음 컷, ← 키 또는 오른쪽 스와이프 = 이전 컷
// - 마지막 컷 다음 또는 [건너뛰기] → 역 지도(MapScreen)
// - 대사 상자: 디자인 PSD 06_Story_Dialogue 가 있으면 그 레이어(대사 글자가 그림에 들어 있음 → 글을 바꾸려면 PSD 를 고친다),
//   없으면 코드로 그린 상자 (BuildPrologueDialogDrawn 의 lines). 장면 그림은 BuildCut 의 case 를 고친다.
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    int prologueCut; // 지금 컷 번호 (0~3)

    /// <summary>지금 컷을 그린다: 장면 그림 + 아래 대사 상자 + 오른쪽 위 [건너뛰기]</summary>
    void ShowPrologue()
    {
        var s = NewScreen(Scr.Prologue, Pal.Bg);
        int cut = prologueCut;

        var content = UIKit.Rect(s, "Cut").Stretch();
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
        layers.TryGetValue("btn_Skip", out var skip);
        DesignLayers.OnClick(skip, EnterMapFromPrologue);

        if (cut == 3 && GameState.Character != 0)
        {
            // 이름표 글자 자리 (PSD 기준 x170~296, y751~783) 를 이름표 색으로 덮고 고른 탐정 이름을 쓴다
            DS.Flat(stage, Pal.Hex("FFD592"), new Vector2(-727, -227), new Vector2(160, 50), 8, "NameTagCover");
            DS.T(stage, GameState.Nickname, 32, Pal.Hex("8D593E"), new Vector2(-727, -227), new Vector2(200, 50));
        }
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
        var box = DS.Dialogue(s, speakers[cut], lines[cut], new Vector2(0, 195), new Vector2(1683, 164), new Vector2(0.5f, 0));
        box.raycastTarget = true;
        box.Add<Clickable>().onClick = _ => AdvanceCut();
        DS.Pill(s, "건너뛰기", DS.Icon.Skip, true, new Vector2(-245, -172), new Vector2(250, 94), new Vector2(1, 1), EnterMapFromPrologue);
    }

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
            case 0: // 출근길 기차역 대합실: 직장인들이 바쁘게 오가고, 곳곳에 빨간 느낌표
            {
                // 붐비는 대합실 (지도와 같은 크림 색감, 살짝 어둡게 = 위험 경보 전 분위기)
                var wall = UIKit.Img(c, Color.white, null, "Wall");
                wall.rectTransform.Stretch();
                UIKit.Gradient(wall, Pal.Hex("EDE3D6"), Pal.Hex("DCCFBF"));
                var floor = UIKit.Img(c, Pal.Hex("D9C6AC"), null, "Floor");
                floor.rectTransform.anchorMin = Vector2.zero;
                floor.rectTransform.anchorMax = new Vector2(1, 0.38f);
                floor.rectTransform.sizeDelta = Vector2.zero;
                DS.Flat(c, DS.Ribbon, new Vector2(0, 470), new Vector2(2400, 60), 10, "Ceiling");
                foreach (float x in new[] { -600f, 0f, 600f })
                {
                    DS.Flat(c, Color.white, new Vector2(x, 260), new Vector2(300, 190), 24, "WindowFrame");
                    DS.Flat(c, Pal.Hex("BFD9EA"), new Vector2(x, 260), new Vector2(276, 166), 20, "Window");
                }
                // 바쁘게 출근하는 직장인들: 뒷줄(작게, 천천히)과 앞줄(크게, 빠르게)이 서로 반대로 가로질러 걷는다
                var backRow = UIKit.Rect(c, "BackRow").Stretch();   // 먼저 만든 줄이 뒤에 그려진다
                var frontRow = UIKit.Rect(c, "FrontRow").Stretch();
                for (int i = 0; i < 9; i++)
                {
                    bool back = i % 2 == 1;
                    bool left = (i % 4) >= 2;
                    var p = CommuterArt.Build(back ? backRow : frontRow, back ? 200 : 250, i, left);
                    p.anchoredPosition = new Vector2(-880 + i * 215, back ? -95 : -170);
                    p.Add<UIWalkAcross>().speed = (left ? -1f : 1f) * (back ? 70f : 115f + i * 6f);
                }
                Vector2[] marks = { new(-480, 200), new(-150, 260), new(220, 180), new(480, 240), new(-330, 20), new(360, 10) };
                for (int i = 0; i < marks.Length; i++)
                {
                    var m = UIKit.Dot(c, Pal.Red, marks[i], 90, "Alert");
                    UIKit.Label(m.transform, "!", 64, Color.white);
                    var b = m.Add<CanvasGroup>();
                    var bl = m.Add<UIBlink>();
                    bl.speed = 5 + i * 0.7f;
                    bl.min = 0.2f;
                }
                break;
            }
            case 1: // 놀라 뒤돌아본 역무원, 뒤편 상황판에 빨간불
            {
                UIKit.Img(c, Pal.Wall).rectTransform.Stretch();
                var floor = UIKit.Img(c, Pal.Floor);
                floor.rectTransform.anchorMin = Vector2.zero;
                floor.rectTransform.anchorMax = new Vector2(1, 0.3f);
                floor.rectTransform.sizeDelta = Vector2.zero;
                var board = UIKit.Box(c, Pal.Navy, new Vector2(220, 110), new Vector2(780, 400), 24, "Board");
                UIKit.TxtAt(board.transform, "역 상황판", 34, Color.white, new Vector2(0, 160), new Vector2(400, 50));
                string[] places = { "대합실", "승강장", "안내센터", "건널목", "매표소", "출구" };
                for (int i = 0; i < places.Length; i++)
                {
                    int r = i / 3, col = i % 3;
                    var cell = UIKit.Box(board.transform, Pal.Hex("3E4A6B"), new Vector2(-240 + col * 240, 50 - r * 150), new Vector2(210, 120), 16);
                    UIKit.TxtAt(cell.transform, places[i], 30, Color.white, new Vector2(0, -25), new Vector2(200, 50));
                    var light = UIKit.Dot(cell.transform, Pal.Red, new Vector2(0, 25), 44, "Light");
                    var bl = light.Add<UIBlink>();
                    bl.speed = 6 + i;
                }
                var staff = CharacterArt.BuildStaff(c, 420, CharacterArt.Right);
                staff.anchoredPosition = new Vector2(-400, -20);
                var sweat = UIKit.Dot(c, Pal.Hex("8FD3FF"), new Vector2(-260, 170), 36, "Sweat");
                sweat.Add<UIBob>().amp = 12;
                var surprise = UIKit.Dot(c, Pal.Red, new Vector2(-330, 280), 110, "Surprise"); UIKit.Label(surprise.transform, "!", 80, Color.white); surprise.Add<CanvasGroup>(); surprise.Add<UIBlink>().min = 0.5f;
                break;
            }
            case 2: // 두 손 모아 부탁하는 역무원 정면 + 머리 뒤에서 퍼지는 후광
            {
                UIKit.Img(c, Pal.Hex("FFE2B8")).rectTransform.Stretch();
                UIKit.Halo(c, new Vector2(0, 170), 820, Pal.Hex("FFE58A")); // 역무원보다 먼저 = 뒤에 그려짐
                var staff = CharacterArt.BuildStaff(c, 540, CharacterArt.Down);
                staff.anchoredPosition = new Vector2(0, 20);
                staff.Add<UIBob>().amp = 10;
                break;
            }
            case 3: // 고른 탐정 등장 — 역무원의 따뜻한 후광과 달리 힘 있는 히어로 컷 (파란 하늘 + 집중선 + 역광 + 충격파)
            {
                var sky = UIKit.Img(c, Color.white, null, "Sky");
                sky.rectTransform.Stretch();
                UIKit.Gradient(sky, Pal.Hex("3F6FC2"), Pal.Hex("A9D4F5")); // 위는 깊은 파랑 → 아래는 밝은 하늘색
                UIKit.HeroBurst(c, new Vector2(-40, 30), 300, new Vector2(-40, -235), Pal.Hex("CFEFFF")); // 탐정보다 먼저 = 뒤에
                var det = CharacterArt.BuildDetective(c, 540, GameState.Character);
                det.anchoredPosition = new Vector2(-40, 30);
                det.Add<UIBob>().amp = 12;
                var star = UIKit.StarShape(det, Pal.Yellow, new Vector2(250, 170), 120); star.Add<CanvasGroup>();
                star.Add<UIBlink>().speed = 7;
                star.Add<UIPulse>().amount = 0.2f;
                break;
            }
        }
    }

    /// <summary>
    /// 프롤로그를 마치고(또는 [건너뛰기]) 역 지도로: 탐정을 출발 위치에, 카메라는 지도 전체 보기로,
    /// 그리고 지도 위에 07 탐정 활동 방법 창을 띄운다 (README_Unity.md 2장: 06 → 07 → 08).
    /// </summary>
    void EnterMapFromPrologue()
    {
        if (player != null) player.Teleport(playerStart);
        if (follow != null) { follow.ResetZoom(); follow.SnapToTarget(); }
        ShowMap();
        ShowHowTo(() => ShowMapPrompt(MapStartText)); // 탐정 활동 방법 → 가운데 시작 안내 버튼 (MapScreen.Popups)
    }
}
