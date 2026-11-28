using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [디자인 팝업] 디자이너 PSD 로 만든 창을 띄운다 (GameManager.Overlay 의 팝업 층 위).
//   OpenDesignPopup  PSD 레이어를 그대로 배치한 팝업 (버튼 연결·상태 레이어는 부른 쪽에서)
//   DesignNotice     버튼 하나짜리 PSD 안내 창 (02 보호자 안내사항 · 07 탐정 활동 방법)
//   QuitConfirm      05 "정말 그만두시겠어요?" 창 — 캐릭터 선택 [취소] · 지도 뒤로가기 · 미니게임 뒤로가기 공용
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    /// <summary>
    /// 디자이너 PSD(레이어로 풀어 둔 것) 를 팝업으로 연다. 레이어 이름 → Image 를 돌려주므로
    /// 부른 쪽에서 DesignLayers.OnClick 으로 버튼을 연결하고, 상태 레이어를 켜고 끈다. root = 닫을 때 ClosePopup(root).
    /// </summary>
    public Dictionary<string, Image> OpenDesignPopup(DesignLayers design, out GameObject root)
    {
        var layer = OpenLayer(DS.DimCream);
        root = layer.gameObject;
        var stage = UIKit.Rect(layer, "Design_" + design.Psd).Place(Vector2.zero, new Vector2(1920, 1080));
        var layers = design.Build(stage);
        StartCoroutine(UIKit.PopIn(stage));
        return layers;
    }

    /// <summary>
    /// 버튼 하나짜리 디자인 팝업 (보호자 안내사항 · 탐정 활동 방법): 그 버튼(또는 Enter)을 누르면 닫히고 onDone.
    /// </summary>
    public void DesignNotice(DesignLayers design, string buttonLayer, Action onDone)
    {
        var layers = OpenDesignPopup(design, out var root);
        layers.TryGetValue(buttonLayer, out var btnImg);
        MarkDefault(DesignLayers.OnClick(btnImg, () => { ClosePopup(root); onDone?.Invoke(); }));
    }

    /// <summary>
    /// 05_Popup_QuitConfirm "정말 그만두시겠어요?"
    ///   [그만두기] btn_Quit → 창을 닫고 onQuit (메인 화면 / 지도로 등)
    ///   [계속하기] btn_Continue(Enter) → 창만 닫기 (안전한 쪽이 기본)
    /// PSD 가 없을 때만 코드로 그린 수첩(Confirm)을 대신 띄운다.
    /// </summary>
    public void QuitConfirm(Action onQuit)
    {
        if (PopupOpen) return;
        var design = DesignLayers.Load(ArtLibrary.Design.QuitConfirm);
        if (design == null)
        {
            Confirm("정말 그만두시겠어요?",
                "게임을 그만두면 지금까지 진행한 내용이 사라져요.\n다시 시작할 때는 처음부터 해야 해요.",
                "그만두기", onQuit, "계속하기", null, true);
            return;
        }
        var layers = OpenDesignPopup(design, out var root);
        layers.TryGetValue("btn_Quit", out var quit);
        layers.TryGetValue("btn_Continue", out var cont);
        DesignLayers.OnClick(quit, () => { ClosePopup(root); onQuit?.Invoke(); });
        MarkDefault(DesignLayers.OnClick(cont, () => ClosePopup(root)));
    }
}
