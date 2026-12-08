#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// PsdLayerExport (에디터 전용) — UI Image 폴더의 PSD 를 레이어별 PNG 로 풀어 놓는다.
//
//   결과: <게임 폴더>/ArtLayers/<PSD 파일 이름>/<레이어 이름>.png  +  layout.txt   (게임 폴더 = ArtImportWatcher.GameRoot)
//   layout.txt 한 줄 = 레이어이름 \t x \t y \t w \t h \t 보임(1/0)   (뒤 레이어 → 앞 레이어 순서, PSD 기준 좌표)
//   → 게임은 DesignLayers 로 이 결과를 읽어 레이어를 화면에 배치하고, 숨김 레이어(상태 변형)를 켜고 끈다.
//
// - PSD 를 넣거나 고치면 ArtImportWatcher 가 자동으로 부른다. 바뀐 PSD 만 다시 푼다 (layout.txt 첫 줄의 원본 정보로 판단).
// - 같은 이름의 PSD 가 여러 폴더에 있으면 "All sources" 폴더(디자이너 전달 원본, README_Unity.md 기준)의 것을 쓴다.
// - 메뉴: Tools ▸ Safety Detective ▸ PSD 레이어 다시 풀기 (모두 강제로 다시)
// ─────────────────────────────────────────────────────────────────────────────
public static class PsdLayerExport
{
    static string ArtRoot => ArtImportWatcher.ArtRoot;
    static string OutRoot => ArtImportWatcher.LayersRoot;

    [MenuItem("Tools/Safety Detective/PSD 레이어 다시 풀기")]
    static void ForceAll() => ExportAll(true);

    /// <summary>Art 안의 모든 PSD 를 확인해 바뀐 것만 (force 면 전부) 레이어로 푼다</summary>
    public static void ExportAll(bool force = false)
    {
        if (!Directory.Exists(ArtRoot)) return;
        bool any = false;
        foreach (var psd in PickSources())
            any |= Export(psd, force);
        if (any) AssetDatabase.Refresh();
    }

    /// <summary>PSD 파일 이름마다 원본 하나를 고른다 ("All sources" 폴더 것을 먼저)</summary>
    static IEnumerable<string> PickSources()
    {
        return Directory.GetFiles(ArtRoot, "*.psd", SearchOption.AllDirectories)
            .Select(p => p.Replace('\\', '/'))
            .Where(p => !ArtImportWatcher.IsExcluded(p)) // 코드·레이어·목록 폴더 제외
            .GroupBy(p => Path.GetFileNameWithoutExtension(p))
            .Select(g => g.OrderBy(p => p.Contains("/All sources/") ? 0 : 1).ThenBy(p => p, System.StringComparer.Ordinal).First());
    }

    /// <summary>PSD 하나를 레이어 PNG + layout.txt 로 저장. 이미 최신이면 건너뛴다. 저장했으면 true.</summary>
    public static bool Export(string psdPath, bool force)
    {
        string name = Path.GetFileNameWithoutExtension(psdPath);
        string dir = OutRoot + "/" + name;
        string layoutPath = dir + "/layout.txt";
        var info = new FileInfo(psdPath);
        string stamp = "#source\t" + psdPath + "\t" + info.Length + "\t" + info.LastWriteTimeUtc.Ticks;
        if (!force && File.Exists(layoutPath) && SameSource(File.ReadLines(layoutPath).FirstOrDefault(), info)) return false;

        var layers = PsdLayerReader.Read(psdPath, out _, out _, out string error);
        if (error != null) { Debug.LogWarning($"[Art] {psdPath} 레이어를 풀 수 없습니다: {error}"); return false; }

        Directory.CreateDirectory(dir);
        // 레이어 PNG 는 덮어쓰고 .meta 는 남긴다: .meta 를 지우면 GUID 가 새로 생겨
        // Inspector 에 연결해 둔 그림이 전부 Missing 으로 깨진다. PSD 에서 사라진 레이어만 지운다.
        var keep = new HashSet<string>(layers.Select(L => SafeName(L.Name) + ".png"));
        foreach (var old in Directory.GetFiles(dir, "*.png"))
            if (!keep.Contains(Path.GetFileName(old))) { File.Delete(old); File.Delete(old + ".meta"); }

        var sb = new StringBuilder(stamp + "\n");
        foreach (var L in layers)
        {
            var tex = new Texture2D(L.W, L.H, TextureFormat.RGBA32, false);
            var px = new Color32[L.W * L.H];
            for (int y = 0; y < L.H; y++)          // PSD 는 위쪽 줄부터, Unity 텍스처는 아래쪽 줄부터
                for (int x = 0; x < L.W; x++)
                {
                    int i = (y * L.W + x) * 4;
                    px[(L.H - 1 - y) * L.W + x] = new Color32(L.Rgba[i], L.Rgba[i + 1], L.Rgba[i + 2], L.Rgba[i + 3]);
                }
            tex.SetPixels32(px);
            File.WriteAllBytes(dir + "/" + SafeName(L.Name) + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            sb.Append(SafeName(L.Name)).Append('\t').Append(L.X).Append('\t').Append(L.Y).Append('\t')
              .Append(L.W).Append('\t').Append(L.H).Append('\t').Append(L.Visible ? 1 : 0).Append('\n');
        }
        File.WriteAllText(layoutPath, sb.ToString());
        Debug.Log($"[Art] {name}.psd 레이어 {layers.Count}개를 풀었습니다.");
        return true;
    }

    /// <summary>
    /// layout.txt 첫 줄(#source 경로 크기 시각)이 지금 PSD 와 같은 파일인지 — 크기·수정 시각만 비교한다.
    /// (경로는 비교하지 않음: 폴더를 옮기거나 이름을 바꿔도 다시 풀지 않도록)
    /// </summary>
    static bool SameSource(string stampLine, FileInfo info)
    {
        var f = stampLine?.Split('\t');
        return f != null && f.Length >= 4 && f[0] == "#source"
            && f[2] == info.Length.ToString() && f[3] == info.LastWriteTimeUtc.Ticks.ToString();
    }

    static string SafeName(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Trim();
    }
}
#endif
