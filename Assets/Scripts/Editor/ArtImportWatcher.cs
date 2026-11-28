#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// ArtImportWatcher (에디터 전용) — Assets/Resources/Art 폴더를 지켜본다.
//
//  1) 그림을 처음 넣으면 가져오기 설정을 자동으로 맞춘다 (Sprite · 투명 · 압축 없음 · 밉맵 없음 · 최대 4096).
//     그 뒤 Inspector 에서 바꾼 설정(Sprite Mode: Multiple, 자르기 등)은 건드리지 않는다.
//  2) 그림 목록(Assets/Resources/ArtIndex.txt)을 자동으로 다시 만든다.
//     → 런타임이 파일 이름만으로 그림을 찾을 수 있어, 폴더 이름을 바꾸거나 그림을 옮겨도 동작한다 (ArtLibrary.ByName).
//  3) PSD 를 넣거나 고치면 레이어별 PNG 로 풀어 놓는다 (Assets/Resources/ArtLayers, PsdLayerExport).
//     → 숨김 레이어(선택됨 상태·다른 이름 글자 등)를 게임에서 켜고 끌 수 있다 (DesignLayers).
//  4) Play 중에 그림을 넣거나 바꾸거나 지우면 ArtLibrary.NotifyChanged() 로 지금 화면을 바로 다시 그린다.
//
// 이 파일은 Editor 폴더에 있어 실제 게임 빌드에는 포함되지 않는다.
// ─────────────────────────────────────────────────────────────────────────────
[InitializeOnLoad]
public class ArtImportWatcher : AssetPostprocessor
{
    const string ArtPath = "Assets/Resources/" + ArtLibrary.Folder + "/";
    const string IndexPath = "Assets/Resources/ArtIndex.txt";
    static readonly string[] ImageExt = { ".png", ".psd", ".jpg", ".jpeg", ".tga" };

    static ArtImportWatcher() => EditorApplication.delayCall += () => { RebuildIndex(); PsdLayerExport.ExportAll(); }; // 에디터를 켤 때 한 번

    const string LayersPath = PsdLayerExport.OutRoot + "/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtPath) && !assetPath.StartsWith(LayersPath)) return; // Art 그림 + 풀어 놓은 PSD 레이어
        if (!assetImporter.importSettingsMissing) return; // 처음 들어온 파일에만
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
        bool art = imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => p.StartsWith(ArtPath));
        if (!art) return;
        RebuildIndex();
        // 바뀐 PSD 는 레이어 PNG 로 다시 푼다 (PsdLayerExport)
        if (imported.Any(p => p.StartsWith(ArtPath) && p.EndsWith(".psd", StringComparison.OrdinalIgnoreCase)))
            EditorApplication.delayCall += () => PsdLayerExport.ExportAll(); // 가져오기가 끝난 뒤에 (바뀐 것만)
        if (!Application.isPlaying) return; // Play 전에는 다음 Play 때 자동으로 새 그림을 읽는다
        Debug.Log("[Art] 그림이 바뀌어 화면을 다시 그립니다.");
        ArtLibrary.NotifyChanged();
    }

    /// <summary>Art 폴더의 모든 그림 경로("Art/폴더/파일이름", 확장자 없이)를 ArtIndex.txt 에 적는다. 바뀐 게 있을 때만 저장.</summary>
    static void RebuildIndex()
    {
        if (!Directory.Exists(ArtPath)) return;
        var lines = Directory.GetFiles(ArtPath, "*.*", SearchOption.AllDirectories)
            .Where(f => ImageExt.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Select(f => f.Replace('\\', '/'))
            .Select(f => f.Substring("Assets/Resources/".Length))
            .Select(f => f.Substring(0, f.Length - Path.GetExtension(f).Length))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToArray();
        string text = string.Join("\n", lines) + "\n";
        if (File.Exists(IndexPath) && File.ReadAllText(IndexPath) == text) return;
        File.WriteAllText(IndexPath, text);
        AssetDatabase.ImportAsset(IndexPath);
    }
}
#endif
