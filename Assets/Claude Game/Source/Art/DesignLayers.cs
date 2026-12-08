using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// DesignLayers — 디자이너 PSD 의 레이어를 화면에 그대로 배치하고, 상태에 따라 켜고 끈다.
//
// ■ 어디서 오나
//   에디터가 UI Image 폴더의 PSD 를 레이어별 PNG 로 풀어 둔다 (Editor/PsdLayerExport):
//     Assets/Claude Game/ArtLayers/<PSD 이름>/<레이어 이름>.png  +  layout.txt (위치·크기·처음 보임 여부)
//   → PSD 를 고치면 자동으로 다시 풀리고, 게임은 다음 화면부터 새 그림을 쓴다. 게임은 그림 목록(ArtRegistry)으로 찾는다.
//
// ■ 사용
//   var d = DesignLayers.Load("03_CharacterSelect");      // 없으면 null → 코드로 그린 화면을 쓴다
//   var layers = d.Build(stage);                            // 모든 레이어를 PSD 순서·위치대로 (1920×1080 기준)
//   d.Show(layers, "Face_txt_Bright", true);                // 숨김 레이어 켜기 / 끄기
//   d.OnClick(layers["btn_Go"], 다음화면);                   // 그 레이어를 버튼으로 (눌리면 살짝 어두워짐)
//
// ■ 레이어 이름 규칙은 디자이너 문서(Claude Game/UI Image/All sources/README_Unity.md) 를 따른다:
//   btn_ 버튼 · popup_ 팝업 본체 · bg_ 배경(bg_Dim = 팝업 뒤 딤) · txt_ 상태별 글자 · _Default/_Selected 선택 상태
// ─────────────────────────────────────────────────────────────────────────────
public class DesignLayers
{
    public const string Root = "ArtLayers";

    /// <summary>레이어 하나의 정보 (PSD 기준 왼쪽 위 좌표)</summary>
    public class Item
    {
        public string Name;
        public int X, Y, W, H;
        public bool Visible;
        /// <summary>Unity 가운데 기준 위치 (1920×1080 캔버스의 anchoredPosition)</summary>
        public Vector2 Pos => new Vector2(X + W / 2f - 960f, 540f - (Y + H / 2f));
        public Vector2 Size => new Vector2(W, H);
    }

    public readonly string Psd;
    public readonly List<Item> Items = new List<Item>(); // 뒤 → 앞 순서

    DesignLayers(string psd) { Psd = psd; }

    /// <summary>풀어 둔 PSD 레이어 정보를 읽는다. 아직 없으면 null.</summary>
    public static DesignLayers Load(string psdName)
    {
        var t = ArtRegistry.Get<TextAsset>(Root + "/" + psdName + "/layout");
        if (t == null) return null;
        var d = new DesignLayers(psdName);
        foreach (var line in t.text.Split('\n'))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            var f = line.TrimEnd('\r').Split('\t');
            if (f.Length < 6) continue;
            d.Items.Add(new Item
            {
                Name = f[0], X = int.Parse(f[1]), Y = int.Parse(f[2]), W = int.Parse(f[3]), H = int.Parse(f[4]), Visible = f[5] == "1",
            });
        }
        return d.Items.Count > 0 ? d : null;
    }

    public bool Has(string layer) => Items.Exists(i => i.Name == layer);

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    /// <summary>레이어 그림 (Play 를 다시 시작해 파괴됐으면 다시 만든다)</summary>
    public Sprite Sprite(string layer)
    {
        string key = Psd + "/" + layer;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        var tex = ArtRegistry.Get<Texture2D>(Root + "/" + key);
        if (tex == null) return null;
        s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s.name = layer;
        cache[key] = s;
        return s;
    }

    /// <summary>
    /// 모든 레이어를 parent(1920×1080 무대) 안에 PSD 와 같은 순서·위치로 만든다. 처음 보임 여부도 PSD 그대로.
    /// skip 에 넣은 레이어는 만들지 않는다 (예: 자리표시 그림). 레이어 이름 → Image 를 돌려준다.
    /// </summary>
    public Dictionary<string, Image> Build(RectTransform parent, params string[] skip)
    {
        var map = new Dictionary<string, Image>();
        foreach (var it in Items)
        {
            if (Array.IndexOf(skip, it.Name) >= 0) continue;
            var img = UIKit.Img(parent, Color.white, Sprite(it.Name), it.Name);
            img.rectTransform.Place(it.Pos, it.Size);
            img.gameObject.SetActive(it.Visible);
            map[it.Name] = img;
        }
        return map;
    }

    /// <summary>레이어 켜기/끄기 (그 이름이 없으면 아무 일도 안 함)</summary>
    public static void Show(Dictionary<string, Image> layers, string name, bool on)
    {
        if (layers.TryGetValue(name, out var img)) img.gameObject.SetActive(on);
    }

    /// <summary>
    /// 레이어를 버튼으로 만든다. 누르면 살짝 어두워지고 클릭음 + onClick (UIKit.MakeButton). minHit 보다 작은 레이어(작은 화살표 등)는 누르기 쉽게 범위를 넓힌다.
    /// 버튼 이름은 "Btn_" + 레이어 이름 → GameManager.MarkDefault 로 Enter 기본 버튼 지정 가능.
    /// </summary>
    public static Button OnClick(Image layer, Action onClick, float minHit = 80f)
    {
        if (layer == null) return null;
        var b = UIKit.MakeButton(layer, onClick); // 클릭음 + onClick (코드 버튼과 같은 설정)
        var c = b.colors;
        c.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        c.highlightedColor = Color.white;
        b.colors = c;
        var size = layer.rectTransform.sizeDelta;
        if (size.x < minHit || size.y < minHit) // 보이지 않는 넓은 누름 영역
        {
            var hit = UIKit.Img(layer.transform, new Color(1, 1, 1, 0), null, "HitArea");
            hit.raycastTarget = true;
            hit.rectTransform.Place(Vector2.zero, new Vector2(Mathf.Max(size.x, minHit), Mathf.Max(size.y, minHit)));
        }
        return b;
    }
}
