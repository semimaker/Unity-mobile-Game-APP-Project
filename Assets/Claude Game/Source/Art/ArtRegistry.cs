using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// ArtRegistry — 게임이 쓰는 그림·글꼴·레이어 목록 (에셋 파일 1개: <게임 폴더>/Resources/ArtRegistry.asset)
//
//   그림이 Unity 의 Resources 폴더 밖(Claude Game/UI Image, Claude Game/ArtLayers)에 있어도 게임이 찾을 수 있도록,
//   에디터(Editor/ArtImportWatcher)가 그림을 넣거나 옮길 때마다 이 목록을 자동으로 다시 만든다.
//   → 폴더 이름을 바꾸거나 그림을 옮겨도 코드는 고칠 필요가 없다. 직접 편집하지 말 것.
//
//   목록의 경로 이름 (확장자 없이):
//     Art/<UI Image 안의 경로>          예) Art/Characters/Detective0 · Art/Font/TitleFont
//     ArtLayers/<PSD 이름>/<레이어>      예) ArtLayers/03_CharacterSelect/btn_Go · ArtLayers/03_CharacterSelect/layout
//   PSD 원본은 목록에 넣지 않는다 (게임은 풀어 둔 레이어 PNG 만 쓰므로, 빌드 용량이 줄어든다).
// ─────────────────────────────────────────────────────────────────────────────
public class ArtRegistry : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string path;
        public UnityEngine.Object asset;
    }

    public List<Entry> entries = new List<Entry>();

    static ArtRegistry instance;
    static Dictionary<string, UnityEngine.Object> map;

    /// <summary>Resources 안에서 찾는 이름 (= <게임 폴더>/Resources/ArtRegistry.asset)</summary>
    public const string ResourceName = "ArtRegistry";

    /// <summary>경로 → 에셋 표. Play 를 다시 시작해 사라졌으면 다시 읽는다 (Domain Reload 꺼짐 대비).</summary>
    static Dictionary<string, UnityEngine.Object> Map
    {
        get
        {
            if (instance == null || map == null)
            {
                instance = Resources.Load<ArtRegistry>(ResourceName);
                map = new Dictionary<string, UnityEngine.Object>();
                if (instance != null)
                    foreach (var e in instance.entries)
                        if (e != null && !string.IsNullOrEmpty(e.path) && e.asset != null) map[e.path] = e.asset;
            }
            return map;
        }
    }

    /// <summary>경로(확장자 없이)의 에셋. 없으면 null.</summary>
    public static T Get<T>(string path) where T : UnityEngine.Object
        => Map.TryGetValue(path, out var a) ? a as T : null;

    /// <summary>목록의 모든 경로 (파일 이름으로 찾기용)</summary>
    public static IEnumerable<string> Paths => Map.Keys;

    /// <summary>목록을 다시 읽게 한다 (에디터가 목록을 새로 만든 뒤 ArtLibrary.NotifyChanged 가 부름)</summary>
    public static void Reload() { instance = null; map = null; }
}
