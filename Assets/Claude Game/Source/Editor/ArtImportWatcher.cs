#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// ArtImportWatcher (에디터 전용) — 게임 폴더의 그림을 지켜보고 게임이 찾을 수 있게 정리한다.
//
//  게임 폴더 = 이 코드가 들어 있는 Source 폴더의 부모 (지금: Assets/Claude Game). 폴더 이름을 바꿔도 스스로 찾는다.
//    <게임 폴더>/…         그림 원본 (PNG·PSD·글꼴) — Characters · UI Image · Main Page 등 어느 하위 폴더든 (Source 제외)
//    <게임 폴더>/ArtLayers  PSD 를 레이어별 PNG 로 풀어 둔 것 (자동 생성, 직접 고치지 말 것)
//    <게임 폴더>/Resources/ArtRegistry.asset  게임이 쓰는 그림 목록 (자동 생성)
//
//  1) 그림을 처음 넣으면 가져오기 설정을 자동으로 맞춘다 (Sprite · 투명 · 압축 없음 · 밉맵 없음 · 최대 4096).
//     그 뒤 Inspector 에서 바꾼 설정(Sprite Mode: Multiple, 자르기 등)은 건드리지 않는다.
//  2) PSD 를 넣거나 고치면 레이어별 PNG 로 풀어 놓는다 (PsdLayerExport).
//  3) 그림 목록(ArtRegistry)을 다시 만든다 → 게임은 Resources 폴더가 아니어도 이 목록으로 그림을 찾는다.
//  4) Play 중에 그림을 넣거나 바꾸거나 지우면 ArtLibrary.NotifyChanged() 로 지금 화면을 바로 다시 그린다.
//  무거운 일은 Unity 가 한가할 때 한다 (EditorSafety.WhenIdle) — 가져오기 도중에 또 가져오면 튕길 수 있음.
//
// 이 파일은 Editor 폴더에 있어 실제 게임 빌드에는 포함되지 않는다.
// ─────────────────────────────────────────────────────────────────────────────
[InitializeOnLoad]
public class ArtImportWatcher : AssetPostprocessor
{
    static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".tga" };
    static readonly string[] FontExt = { ".ttf", ".otf" };
    static readonly string[] AudioExt = { ".mp3", ".wav", ".ogg", ".m4a" }; // 배경음악 등 소리 파일 (Audio/Bgm)

    static string gameRoot;
    /// <summary>게임 폴더 (예: "Assets/Claude Game") — 이 스크립트 위치에서 거꾸로 찾는다</summary>
    public static string GameRoot
    {
        get
        {
            if (gameRoot != null) return gameRoot;
            string script = AssetDatabase.FindAssets("ArtImportWatcher t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith("/ArtImportWatcher.cs"));
            // .../<게임 폴더>/Source/Editor/ArtImportWatcher.cs → <게임 폴더>
            gameRoot = script != null ? Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(script))).Replace('\\', '/') : "Assets";
            return gameRoot;
        }
    }
    /// <summary>그림 원본을 찾는 폴더 = 게임 폴더 전체 (Characters · UI Image · Main Page … 어느 하위 폴더든). 단, 아래 자동 생성·코드 폴더는 제외</summary>
    public static string ArtRoot => GameRoot;
    /// <summary>PSD 레이어를 풀어 두는 폴더 (자동 생성)</summary>
    public static string LayersRoot => GameRoot + "/ArtLayers";
    /// <summary>그림 목록 에셋 경로 (자동 생성)</summary>
    public static string RegistryPath => GameRoot + "/Resources/" + ArtRegistry.ResourceName + ".asset";

    static ArtImportWatcher() => EditorSafety.WhenIdle(() => { PsdLayerExport.ExportAll(); RebuildRegistry(); }); // 에디터를 켤 때 한 번

    /// <summary>그림 원본으로 보지 않는 폴더: 코드 · 풀어 둔 레이어 · 그림 목록 (목록을 저장할 때 다시 목록을 만드는 반복을 막음)</summary>
    public static bool IsExcluded(string p)
        => p.StartsWith(GameRoot + "/Source/") || p.StartsWith(LayersRoot + "/") || p.StartsWith(GameRoot + "/Resources/");

    /// <summary>그림 원본(게임 폴더 안, 제외 폴더 밖)인지</summary>
    static bool IsSource(string p) => p.StartsWith(GameRoot + "/") && !IsExcluded(p);

    /// <summary>그림 원본 또는 풀어 둔 레이어 (가져오기 설정 대상)</summary>
    static bool InArt(string p) => IsSource(p) || p.StartsWith(LayersRoot + "/");

    void OnPreprocessTexture()
    {
        if (!InArt(assetPath)) return;                     // 그림 원본 + 풀어 놓은 PSD 레이어만
        if (!assetImporter.importSettingsMissing) return;  // 처음 들어온 파일에만
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 4096;
        ti.npotScale = TextureImporterNPOTScale.None;
    }

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (!imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(InArt)) return;
        bool psd = imported.Any(p => IsSource(p) && p.EndsWith(".psd", StringComparison.OrdinalIgnoreCase));
        EditorSafety.WhenIdle(() =>
        {
            if (psd) PsdLayerExport.ExportAll(); // 바뀐 PSD 만 레이어 PNG 로 다시 푼다
            bool changed = RebuildRegistry();
            if (changed && Application.isPlaying)
            {
                Debug.Log("[Art] 그림이 바뀌어 화면을 다시 그립니다.");
                ArtLibrary.NotifyChanged();
            }
        });
    }

    /// <summary>
    /// UI Image(그림·글꼴)와 ArtLayers(레이어 PNG·layout.txt)를 모아 그림 목록(ArtRegistry)을 다시 만든다.
    /// 바뀐 게 있을 때만 저장하고 true. PSD 원본은 넣지 않는다 (게임은 풀어 둔 레이어만 씀 → 빌드 용량 절약).
    /// </summary>
    public static bool RebuildRegistry()
    {
        RemoveStrayRegistries();
        var list = new List<ArtRegistry.Entry>();
        Collect(list, ArtRoot, ArtLibrary.Folder);
        Collect(list, LayersRoot, DesignLayers.Root);
        list.Sort((a, b) => string.CompareOrdinal(a.path, b.path));

        var reg = AssetDatabase.LoadAssetAtPath<ArtRegistry>(RegistryPath);
        if (reg != null && Same(reg.entries, list)) return false;
        if (reg == null)
        {
            if (!AssetDatabase.IsValidFolder(GameRoot + "/Resources")) AssetDatabase.CreateFolder(GameRoot, "Resources");
            reg = ScriptableObject.CreateInstance<ArtRegistry>();
            reg.entries = list;
            AssetDatabase.CreateAsset(reg, RegistryPath);
        }
        else
        {
            reg.entries = list;
            EditorUtility.SetDirty(reg);
        }
        AssetDatabase.SaveAssetIfDirty(reg);
        ArtRegistry.Reload();
        return true;
    }

    /// <summary>
    /// 그림 목록은 RegistryPath 에 하나만 있어야 한다. 폴더를 옮기다 다른 Resources 폴더에 복사본이 남으면
    /// 게임이 오래된 목록을 읽어 새 그림이 반영되지 않으므로, 복사본은 지운다 (자동 생성 파일이라 안전).
    /// </summary>
    static void RemoveStrayRegistries()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:ArtRegistry"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p == RegistryPath) continue;
            Debug.LogWarning("[Art] 오래된 그림 목록 복사본을 지웁니다: " + p + " (진짜 목록: " + RegistryPath + ")");
            AssetDatabase.DeleteAsset(p);
        }
    }

    /// <summary>folder 안의 그림·글꼴·소리·layout.txt 를 "prefix/상대경로(확장자 없이)" 이름으로 목록에 추가</summary>
    static void Collect(List<ArtRegistry.Entry> list, string folder, string prefix)
    {
        if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories))
        {
            string f = file.Replace('\\', '/');
            if (prefix == ArtLibrary.Folder && IsExcluded(f)) continue; // 원본을 모을 때 코드·레이어·목록 폴더는 건너뜀
            string ext = Path.GetExtension(f).ToLowerInvariant();
            UnityEngine.Object asset = null;
            if (ImageExt.Contains(ext)) asset = AssetDatabase.LoadAssetAtPath<Texture2D>(f);
            else if (FontExt.Contains(ext)) asset = AssetDatabase.LoadAssetAtPath<Font>(f);
            else if (AudioExt.Contains(ext)) asset = AssetDatabase.LoadAssetAtPath<AudioClip>(f);
            else if (ext == ".txt" && Path.GetFileNameWithoutExtension(f) == "layout") asset = AssetDatabase.LoadAssetAtPath<TextAsset>(f);
            if (asset == null) continue; // PSD·meta·md 등은 넣지 않음
            string rel = f.Substring(folder.Length + 1);
            list.Add(new ArtRegistry.Entry { path = prefix + "/" + rel.Substring(0, rel.Length - ext.Length), asset = asset });
        }
    }

    static bool Same(List<ArtRegistry.Entry> a, List<ArtRegistry.Entry> b)
    {
        if (a == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i].path != b[i].path || a[i].asset != b[i].asset) return false;
        return true;
    }
}
#endif
