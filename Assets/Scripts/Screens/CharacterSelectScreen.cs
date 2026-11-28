using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 S01] 탐정으로 변신! — 플레이할 탐정과 활동 지역을 고른다. (보호자 안내 · 탐정 활동 방법 다음 화면)
//
//   ┌──────────────────── 탐정으로 변신! ────────────────────┐
//   │ ┌────────┐  [탐정 얼굴 ◀ 똑똑탐정 ▶] [활동 지역 수도권 ⌄] │  ← ◀ ▶ 또는 ← → 키로 탐정 바꾸기
//   │ │ 고른   │                                              │     활동 지역 칸 → 04 지역 고르기 팝업
//   │ │ 탐정   │  [취소]  [          출발하기          ]      │  ← 취소 → 05 그만두기 확인 / Enter = 출발하기 → 프롤로그
//   │ └────────┘                                              │
//   └──────────────────────────────────────────────────────────┘
//
// ■ 두 가지 모양
//   디자인 PSD 가 있으면 (03_CharacterSelect · 04_Popup_RegionSelect · 05_Popup_QuitConfirm, 레이어로 풀어 둔 것):
//     PSD 레이어를 그대로 배치하고, 디자이너 문서(README_Unity.md) 규칙대로 상태 레이어를 켜고 끈다.
//       탐정 이름   Face_txt_Smart / Bright / Careful 중 하나만 켬
//       활동 지역   Region_txt_Capital / Honam / Chungcheong / Gangwon / Yeongnam 중 하나만 켬
//       지역 팝업   고른 지역만 <지역>_btn_Selected, 나머지는 <지역>_btn_Default
//     회색 자리표시(img_Character_Placeholder) 자리에는 고른 탐정 그림을 세운다.
//   PSD 가 없으면: 코드로 그린 화면 (탐정 카드 3장 · 지역 칩 수첩 · 확인 수첩).
//
// - 고른 값은 GameState.Character (0~2), GameState.Region (0~4) 에 저장된다.
// - 탐정 이름(GameState.Nickname)은 고른 탐정 이름(똑똑탐정 등)이 그대로 쓰인다.
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    RectTransform s01Portrait;
    Text s01FaceText, s01RegionText;                     // 코드 그림 모드의 이름·지역 글자
    Dictionary<string, Image> s01Layers;                 // 디자인 모드의 레이어들
    readonly List<(GameObject sel, RectTransform card, GameObject check)> s01Choices = new List<(GameObject, RectTransform, GameObject)>();
    static readonly Color S01TextColor = Pal.Hex("8C5A35");

    // 디자인 레이어 이름 (디자이너 문서 규칙). 순서 = GameState.FaceNames / GameState.Regions 순서
    static readonly string[] FaceTxtLayer = { "Face_txt_Smart", "Face_txt_Bright", "Face_txt_Careful" };
    static readonly string[] RegionKey = { "Capital", "Honam", "Chungcheong", "Gangwon", "Yeongnam" }; // 수도권·호남권·충청권·강원권·영남권

    /// <summary>← → 방향키로 탐정 바꾸기 (Update 에서 매 프레임 호출)</summary>
    void UpdateS01Keys()
    {
        var kb = Keyboard.current;
        if (kb == null || PopupOpen) return;
        if (kb.leftArrowKey.wasPressedThisFrame) ChangeFace(-1);
        else if (kb.rightArrowKey.wasPressedThisFrame) ChangeFace(1);
    }

    /// <summary>S01 탐정으로 변신 화면 (디자인 03 이 있으면 PSD, 없으면 코드)</summary>
    public void ShowS01()
    {
        var s = NewScreen(Scr.S01, DS.Cream);
        s01Choices.Clear();
        s01FaceText = s01RegionText = null;
        s01Layers = null;

        var design = DesignLayers.Load(ArtLibrary.Design.CharacterSelect);
        if (design != null) BuildS01FromDesign(s, design);
        else BuildS01Drawn(s);

        RefreshS01();
    }

    // ============================================================ 공통 동작
    void OnS01Start()
    {
        prologueCut = 0;
        ShowPrologue();
    }

    /// <summary>활동 지역 칸을 눌렀을 때 → 04 지역 고르기</summary>
    void OnS01Region()
    {
        if (PopupOpen) return;
        ShowRegionPicker();
    }

    /// <summary>탐정 번호를 d 만큼 돌려 바꾼다 (0→1→2→0)</summary>
    void ChangeFace(int d)
    {
        int n = GameState.FaceNames.Length;
        GameState.Character = (GameState.Character + d + n) % n;
        RefreshS01();
    }

    /// <summary>왼쪽 큰 카드 (고른 탐정이 서는 곳). 디자인의 회색 자리표시와 같은 자리·크기.</summary>
    void BuildS01Portrait(RectTransform parent, bool showName)
    {
        var port = DS.Card(parent, new Vector2(-579, -138), new Vector2(524, 569));
        port.name = "Portrait";
        DS.Flat(port.transform, Pal.Hex("FFF3E3"), new Vector2(0, -170), new Vector2(420, 120), 60, "Floor");
        s01Portrait = UIKit.Rect(port.transform, "Character").Stretch();
        if (showName) s01FaceText = DS.T(port.transform, GameState.Nickname, 44, S01TextColor, new Vector2(0, -238), new Vector2(400, 60));
    }

    /// <summary>고른 탐정·지역을 화면에 반영 (이름·지역 글자, 카드 표시, 왼쪽 큰 그림)</summary>
    void RefreshS01()
    {
        if (s01Layers != null)
        {
            for (int i = 0; i < FaceTxtLayer.Length; i++) DesignLayers.Show(s01Layers, FaceTxtLayer[i], i == GameState.Character);
            for (int i = 0; i < RegionKey.Length; i++) DesignLayers.Show(s01Layers, "Region_txt_" + RegionKey[i], i == GameState.Region);
        }
        if (s01FaceText != null) s01FaceText.text = GameState.Nickname;
        if (s01RegionText != null) s01RegionText.text = GameState.RegionName;
        for (int i = 0; i < s01Choices.Count; i++)
        {
            var (sel, card, check) = s01Choices[i];
            bool on = i == GameState.Character;
            if (sel != null) sel.SetActive(on);
            if (check != null) check.SetActive(on);
            if (card != null) card.localScale = Vector3.one * (on ? 1f : 0.94f);
        }
        if (s01Portrait == null) return;
        s01Portrait.ClearChildren();
        const float h = 430f; // 발이 바닥 타원 위에 오도록
        var ch = CharacterArt.BuildDetective(s01Portrait, h, GameState.Character);
        ch.anchoredPosition = new Vector2(0, -165 + h / 2);
        ch.Add<UIBob>().amp = 8;
        StartCoroutine(UIKit.PopIn(ch, 0.25f));
    }

    // ============================================================ 디자인 모드 (03_CharacterSelect 레이어)
    void BuildS01FromDesign(RectTransform s, DesignLayers d)
    {
        var stage = UIKit.Rect(s, "Stage").Place(Vector2.zero, new Vector2(1920, 1080));
        s01Layers = d.Build(stage, "img_Character_Placeholder"); // 회색 자리표시 대신 고른 탐정
        BuildS01Portrait(stage, false);

        s01Layers.TryGetValue("Face_btn_Prev", out var prev);
        s01Layers.TryGetValue("Face_btn_Next", out var next);
        s01Layers.TryGetValue("Region_card_bg", out var region);
        s01Layers.TryGetValue("btn_Cancel", out var cancel);
        s01Layers.TryGetValue("btn_Go", out var go);
        DesignLayers.OnClick(prev, () => ChangeFace(-1));
        DesignLayers.OnClick(next, () => ChangeFace(1));
        DesignLayers.OnClick(region, OnS01Region);        // 카드 위 글자·⌄ 는 누름을 막지 않아 카드 어디를 눌러도 됨
        DesignLayers.OnClick(cancel, () => QuitConfirm(ShowS00)); // 05 그만두기 확인 (GameManager.DesignPopups)
        MarkDefault(DesignLayers.OnClick(go, OnS01Start)); // Enter = 출발하기
    }

    // ============================================================ 코드 그림 모드 (디자인 PSD 가 없을 때)
    /// <summary>크림 배경 + 리본 제목 + 탐정 카드 3장 + 활동 지역 칸 + 취소·출발하기 버튼</summary>
    void BuildS01Drawn(RectTransform s)
    {
        var arc = UIKit.Img(s, DS.CreamLight, DS.BigCircle, "Arc"); // 아래쪽 크게 둥근 밝은 면
        arc.rectTransform.Place(new Vector2(0, 380 - 3564), new Vector2(7128, 7128));
        DS.RibbonTitle(s, "탐정으로 변신!", new Vector2(0, 379), new Vector2(620, 160));

        BuildS01Portrait(s, true);

        // 탐정 고르기: 세 명을 한꺼번에 보여 주고 누르면 선택
        DS.T(s, "탐정을 골라요", 32, DS.BrownSoft, new Vector2(255, 292), new Vector2(600, 46));
        for (int i = 0; i < GameState.FaceNames.Length; i++)
        {
            int idx = i;
            Vector2 pos = new Vector2(-110 + i * 365, 105);
            var sel = DS.Flat(s, DS.Ribbon, pos, new Vector2(346, 346), 46, "Selected" + i); // 고른 카드 주황 테두리
            var card = DS.Card(s, pos, new Vector2(330, 330));
            card.name = "Choice" + i;
            card.raycastTarget = true;
            DS.Flat(card.transform, Pal.Hex("FFF3E3"), new Vector2(0, -92), new Vector2(230, 56), 28, "Floor");
            var fig = CharacterArt.BuildDetective(card.transform, 230, i);
            fig.anchoredPosition = new Vector2(0, -100 + 115);
            DS.T(card.transform, GameState.FaceNames[i], 34, S01TextColor, new Vector2(0, -136), new Vector2(300, 48));
            var check = UIKit.Img(card.transform, DS.ChipOn, UIKit.Circle, "Check");
            check.rectTransform.Place(new Vector2(130, 130), new Vector2(58, 58));
            DS.T(check.transform, "✓", 34, Color.white, new Vector2(0, 2), new Vector2(58, 58));
            card.Add<Clickable>().onClick = _ =>
            {
                if (PopupOpen || GameState.Character == idx) return;
                Sfx.Play(Sfx.Click, 0.4f);
                GameState.Character = idx;
                RefreshS01();
            };
            s01Choices.Add((sel.gameObject, card.rectTransform, check.gameObject));
        }

        // 활동 지역 수도권 ⌄ (누르면 지역 선택)
        var reg = DS.Card(s, new Vector2(255, -158), new Vector2(1060, 136));
        reg.raycastTarget = true;
        DS.T(reg.transform, "활동 지역", 32, DS.BrownSoft, new Vector2(-330, 0), new Vector2(300, 50), TextAnchor.MiddleLeft);
        s01RegionText = DS.T(reg.transform, GameState.RegionName, 46, S01TextColor, new Vector2(60, 0), new Vector2(400, 64));
        DS.Chevron(reg.transform, new Vector2(440, 0), 30, S01TextColor);
        reg.Add<Clickable>().onClick = _ => { Sfx.Play(Sfx.Click, 0.4f); OnS01Region(); };

        DS.Btn(s, "취소", new Vector2(-154, -349), new Vector2(215, 146), DS.Kind.White, () => QuitConfirm(ShowS00), 48, null, 44);
        DS.Btn(s, "출발하기", new Vector2(410, -349), new Vector2(863, 146), DS.Kind.Brown, OnS01Start, 54, null, 44);
        MarkDefaultLabel("출발하기");
    }

    // ============================================================ 04 활동 지역 고르기
    /// <summary>지역 5개 중 하나를 고르고 [완료] → 03 화면의 지역 글자를 바꾼다. (디자인 PSD 가 없으면 코드 수첩)</summary>
    void ShowRegionPicker()
    {
        int sel = GameState.Region;
        var d = DesignLayers.Load(ArtLibrary.Design.RegionSelect);
        if (d != null)
        {
            var layers = OpenDesignPopup(d, out var root);
            void Mark()
            {
                for (int i = 0; i < RegionKey.Length; i++)
                {
                    DesignLayers.Show(layers, RegionKey[i] + "_btn_Selected", i == sel);
                    DesignLayers.Show(layers, RegionKey[i] + "_btn_Default", i != sel);
                }
            }
            for (int i = 0; i < RegionKey.Length; i++)
            {
                int idx = i;
                foreach (var state in new[] { "_btn_Default", "_btn_Selected" })
                    if (layers.TryGetValue(RegionKey[i] + state, out var img))
                        DesignLayers.OnClick(img, () => { sel = idx; Mark(); });
            }
            layers.TryGetValue("btn_Done", out var done);
            MarkDefault(DesignLayers.OnClick(done, () =>
            {
                GameState.Region = sel;
                ClosePopup(root);
                RefreshS01();
            }));
            Mark();
            return;
        }

        var paper = NotebookPopup("활동 지역을 선택해요", null, true, true);
        DS.T(paper, "현재 있는 역이 어디에 있는지 골라주세요!", 34, DS.BrownSoft, new Vector2(0, 153), new Vector2(1300, 56));
        var chips = UIKit.Rect(paper, "Chips").Place(new Vector2(0, -16), new Vector2(1400, 170));
        void Draw()
        {
            chips.ClearChildren();
            for (int i = 0; i < GameState.Regions.Length; i++)
            {
                int idx = i;
                DS.Chip(chips, GameState.Regions[i], new Vector2((i - 2) * 267, 0), new Vector2(242, 158), i == sel, () =>
                {
                    sel = idx;
                    Draw();
                });
            }
        }
        Draw();
        DS.Btn(paper, "완료", new Vector2(0, -216), new Vector2(317, 119), DS.Kind.Orange, () =>
        {
            GameState.Region = sel;
            ClosePopupOf(paper);
            RefreshS01();
        }, 46);
        MarkDefaultLabel("완료");
    }
}
