using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [화면 M01 디자인 UI] 디자인 지도(Game/Main Page/Map_*.psd)의 화면 위 부분 — 레이어를 하나씩 살려서 올린다.
///   - 뒤로가기(btn_Back) · 게임 방법(btn_HowToPlay) 버튼
///   - 오른쪽 아래 탐정: 고른 탐정의 부위별 레이어 (공용 기능 DetectiveDesign) → 한 묶음으로 숨쉬듯 둥실, 눈은 가끔 깜빡임
///   - 말풍선(dialog_Hint): 톡 튀어나온 뒤 살짝 둥실
/// 바탕·지도 그림·사이렌은 월드에 깔린다 (WorldMap.Design). 디자인 지도가 없으면 false → MapScreen 이 예전 화면을 그린다.
/// </summary>
public partial class GameManager
{
    static readonly string[] DetectivePrefixes = { "Smart_", "Sparkle_", "Careful_" };

    /// <summary>디자인 지도의 화면 위 UI(버튼·고른 탐정·말풍선)를 올린다. 디자인 지도가 없으면 false → MapScreen 이 예전 화면을 그림</summary>
    bool BuildDesignMapUi(RectTransform s, System.Action askQuit)
    {
        if (designMap == null) return false;
        var stage = UIKit.Rect(s, "MapUI").Place(Vector2.zero, new Vector2(1920, 1080));
        var skip = new List<string>();
        foreach (var it in designMap.Items) if (WorldMap.IsWorldLayer(it.Name)) skip.Add(it.Name); // 월드에 이미 깔린 것
        var layers = DetectiveDesign.Build(designMap, ArtLibrary.Design.MapDetective, stage, skip.ToArray());
        Debug.Log("[지도] 오른쪽 아래 탐정: " + DetectiveDesign.Describe(ArtLibrary.Design.MapDetective));

        layers.TryGetValue("btn_Back", out var back);
        layers.TryGetValue("btn_HowToPlay", out var howTo);
        DesignLayers.OnClick(back, askQuit);
        DesignLayers.OnClick(howTo, () => ShowHowTo());

        AnimateMapDetective(stage, layers);
        mapHint = null;
        if (layers.TryGetValue("dialog_Hint", out var hint) && hint.gameObject.activeSelf)
        {
            mapHint = hint;
            StartCoroutine(UIKit.PopIn(hint.transform, 0.35f));
            var bob = hint.Add<UIBob>(); bob.amp = 5f; bob.speed = 2.2f;
        }
        return true;
    }

    // ------------------------------------------------------------ 말풍선 문구 바꾸기
    Image mapHint;                 // 오른쪽 아래 탐정의 말풍선 (dialog_Hint — "빨간색 불이 켜진 곳을 가보자!" 가 그려진 그림)
    GameObject mapHintSay;         // 그 위에 덮어 쓴 새 문구 (없으면 원래 그림 문구)
    static readonly Color HintPaper = Pal.Hex("FCF8F5"), HintInk = Pal.Hex("B37648"); // 말풍선 바탕색 · 글자색 (그림에서 찍은 색)

    /// <summary>
    /// 말풍선 문구를 바꾼다: 그림의 원래 글자를 말풍선 바탕색으로 덮고 같은 갈색 둥근 글꼴로 새 문구를 쓴다.
    /// text = null 이면 원래 문구("빨간색 불이 켜진 곳을 가보자!")로 되돌린다.
    /// </summary>
    void SetMapHint(string text)
    {
        if (mapHintSay != null) { Destroy(mapHintSay); mapHintSay = null; }
        if (mapHint == null || text == null) return;
        var size = mapHint.rectTransform.rect.size;                    // 말풍선 그림 크기 (PSD 266×161)
        var cover = UIKit.Img(mapHint.transform, HintPaper, UIKit.Rounded, "HintSay");
        cover.rectTransform.Place(new Vector2(0, size.y * 0.01f), new Vector2(size.x * 0.84f, size.y * 0.52f));
        var t = DS.T(cover.transform, text, Mathf.RoundToInt(size.y * 0.2f), HintInk, Vector2.zero, new Vector2(size.x * 0.84f, size.y * 0.52f));
        var font = ArtLibrary.TitleFont();
        if (font != null) { t.font = font; t.fontStyle = FontStyle.Normal; }
        t.lineSpacing = 1.05f;
        t.resizeTextForBestFit = true; t.resizeTextMinSize = 12; t.resizeTextMaxSize = t.fontSize; // 긴 장소 이름도 말풍선 안에
        mapHintSay = cover.gameObject;
        StartCoroutine(UIKit.PopIn(mapHint.transform, 0.3f));
    }

    /// <summary>"안내센터로 GO! GO!" — 장소 이름 + 로/으로 (받침에 맞춰) + GO! GO!</summary>
    void SayGoTo(string place) => SetMapHint($"{place}{RoParticle(place)}\nGO! GO!");

    /// <summary>받침이 있으면 "은", 없으면 "는" (예: 2번 승강장은 · 안내센터는)</summary>
    static string TopicParticle(string word)
    {
        if (string.IsNullOrEmpty(word)) return "는";
        char c = word[word.Length - 1];
        if (c < 0xAC00 || c > 0xD7A3) return "는";
        return (c - 0xAC00) % 28 == 0 ? "는" : "은";
    }

    /// <summary>받침이 없거나 ㄹ 받침이면 "로", 그 밖의 받침이면 "으로"</summary>
    static string RoParticle(string word)
    {
        if (string.IsNullOrEmpty(word)) return "로";
        char c = word[word.Length - 1];
        if (c < 0xAC00 || c > 0xD7A3) return "로";
        int jong = (c - 0xAC00) % 28;
        return jong == 0 || jong == 8 ? "로" : "으로";
    }

    /// <summary>
    /// 오른쪽 아래 탐정(보이는 탐정 부위 레이어들)을 한 묶음으로 모아 둥실 움직이게 하고, 눈 레이어(…_Eye_L/R)는 깜빡이며 눈동자가 커서를 따라본다 (UIEyeFollow).
    /// 묶음은 첫 탐정 레이어 자리에 넣어 PSD 의 앞뒤 순서를 유지한다.
    /// </summary>
    static void AnimateMapDetective(RectTransform stage, Dictionary<string, Image> layers)
    {
        var parts = new List<Image>();
        foreach (var kv in layers)
        {
            if (!kv.Value.gameObject.activeSelf) continue;
            foreach (var pre in DetectivePrefixes)
                if (kv.Key.StartsWith(pre)) { parts.Add(kv.Value); break; }
        }
        if (parts.Count == 0) return;
        parts.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        int at = parts[0].transform.GetSiblingIndex();
        var body = UIKit.Rect(stage, "MapDetective").Stretch();
        body.SetSiblingIndex(at);
        foreach (var p in parts)
        {
            p.transform.SetParent(body, true);                       // 자리는 그대로, 묶음 안으로
            if (p.name.EndsWith("_Eye_L") || p.name.EndsWith("_Eye_R")) { p.Add<UIEyeBlink>(); p.Add<UIEyeFollow>(); } // 깜빡임 + 눈동자가 마우스 커서를 따라봄
        }
        var bob = body.gameObject.AddComponent<UIBob>(); bob.amp = 6f; bob.speed = 2.4f;
    }
}
