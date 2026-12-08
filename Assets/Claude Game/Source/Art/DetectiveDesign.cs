using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// DetectiveDesign — "고른 탐정에 맞는 그림이 나오는 디자인 화면" 공용 기능. (모든 화면이 이것 하나를 쓴다)
//
// ■ 디자이너 PSD 규칙 (앞으로 새 화면도 같은 규칙으로 만들면 코드 한 줄로 붙는다)
//     <이름>_Smart.psd    화면 본체(배경·버튼·말풍선 등) + 똑똑탐정 그림(레이어 이름 Smart_…)
//     <이름>_Sparkle.psd  같은 자리에 들어갈 다른 탐정 그림만 (Sparkle_…, 필요하면 말풍선 등 같은 이름 레이어)
//     <이름>_Careful.psd  〃 (Careful_…)
//   지금 쓰는 곳: 게임1 안내 메시지(Popup_StageSelect_Game1) · 역 지도(Map)
//
// ■ 쓰는 법
//     var main = DetectiveDesign.LoadMain("Map");                       // 없으면 null → 코드로 그린 화면
//     var layers = DetectiveDesign.Build(main, "Map", stage);          // 본체 + 고른 탐정 그림
//
// ■ 탐정 번호 → 파일 (FileSuffix 표 한 곳에서만 정한다)
//   게임 속 탐정 그림(Detective0~2)과 생김새가 같은 파일로 맞췄다. 디자이너 파일 이름과는 반짝·꼼꼼이 서로 바뀌어 있다:
//     0 똑똑탐정 = _Smart · 1 반짝탐정 = _Careful 파일 · 2 꼼꼼탐정 = _Sparkle 파일
//   디자이너가 파일 이름을 고치면 이 표의 순서만 { "Smart", "Sparkle", "Careful" } 로 바꾸면 모든 화면에 함께 반영된다.
// ─────────────────────────────────────────────────────────────────────────────
public static class DetectiveDesign
{
    /// <summary>탐정 번호(GameState.Character) → 디자인 파일 끝 이름</summary>
    public static readonly string[] FileSuffix = { "Smart", "Careful", "Sparkle" };

    /// <summary>본체 파일 끝 이름 (화면 전체 + 똑똑탐정)</summary>
    const string MainSuffix = "Smart";

    /// <summary>지금 고른 탐정의 파일 끝 이름</summary>
    public static string Suffix => FileSuffix[Mathf.Clamp(GameState.Character, 0, FileSuffix.Length - 1)];

    /// <summary>본체 디자인("<이름>_Smart"). 없으면 null.</summary>
    public static DesignLayers LoadMain(string baseName) => DesignLayers.Load(baseName + "_" + MainSuffix);

    /// <summary>
    /// 본체 레이어를 stage(1920×1080)에 배치하고, 탐정 그림을 고른 탐정 것으로 바꾼다. 레이어 이름 → Image.
    /// skip 에 넣은 본체 레이어는 만들지 않는다 (예: 지도처럼 다른 곳에 따로 그리는 레이어).
    /// </summary>
    public static Dictionary<string, Image> Build(DesignLayers main, string baseName, RectTransform stage, params string[] skip)
    {
        var layers = main.Build(stage, skip);
        Apply(main, baseName, layers, stage);
        return layers;
    }

    /// <summary>
    /// 이미 배치한 본체에 고른 탐정 적용: 본체의 똑똑탐정 그림(Smart_…)을 숨기고, 고른 탐정 파일의 레이어를 같은 자리에 올린다.
    /// 고른 탐정 파일에 본체와 같은 이름의 레이어(예: 말풍선 dialog_Hint)가 있으면 그 파일 것을 쓴다.
    /// 고른 탐정 파일이 없으면 본체의 똑똑탐정이 그대로 보인다.
    /// </summary>
    public static void Apply(DesignLayers main, string baseName, Dictionary<string, Image> layers, RectTransform stage)
    {
        string me = Suffix;
        var other = me == MainSuffix || stage == null ? null : DesignLayers.Load(baseName + "_" + me);
        if (other == null) return;
        foreach (var it in main.Items)
            if (it.Name.StartsWith(MainSuffix + "_")) DesignLayers.Show(layers, it.Name, false);
        foreach (var it in other.Items) DesignLayers.Show(layers, it.Name, false); // 같은 이름은 고른 탐정 파일 것으로
        foreach (var kv in other.Build(stage)) layers[kv.Key] = kv.Value;
    }

    /// <summary>Console 확인용: 어떤 탐정 파일이 쓰였는지</summary>
    public static string Describe(string baseName) => $"{GameState.Nickname} → {baseName}_{Suffix}";
}
