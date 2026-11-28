using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

// ─────────────────────────────────────────────────────────────────────────────
// PsdLayerReader (에디터 전용 도구) — PSD 파일에서 레이어를 하나씩 꺼낸다.
//
// Unity 는 PSD 를 "보이는 레이어를 합친 한 장"으로만 가져오기 때문에, 숨김 레이어(상태 변형: 선택됨/다른 이름 등)를
// 쓸 수 없다. 이 도구가 레이어마다 이름·위치(x,y,w,h)·보임 여부·RGBA 픽셀을 읽어 준다. (PsdLayerExport 가 PNG 로 저장)
//
// 지원: 8비트 RGB PSD(버전 1), 레이어 압축 Raw / RLE / ZIP(예측 없음). 폴더(그룹) 레이어는 건너뛴다.
// Unity 에 의존하지 않는 순수 C# 이라 에디터 밖에서도 시험할 수 있다.
// ─────────────────────────────────────────────────────────────────────────────
public static class PsdLayerReader
{
    public class Layer
    {
        public string Name;
        public int X, Y, W, H;      // PSD 기준 왼쪽 위 좌표와 크기 (px)
        public bool Visible;
        public byte[] Rgba;         // W*H*4, 위쪽 줄부터
    }

    /// <summary>PSD 의 레이어들 (파일 안 순서: 맨 뒤 레이어부터). 읽을 수 없는 형식이면 빈 목록과 이유.</summary>
    public static List<Layer> Read(string path, out int docW, out int docH, out string error)
    {
        var layers = new List<Layer>();
        docW = docH = 0;
        error = null;
        using (var r = new BinaryReader(File.OpenRead(path)))
        {
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "8BPS") { error = "PSD 아님"; return layers; }
            int version = U16(r);
            if (version != 1) { error = "PSB(큰 문서)는 지원하지 않음"; return layers; }
            r.ReadBytes(6);
            U16(r); // 합친 이미지 채널 수
            docH = I32(r); docW = I32(r);
            int depth = U16(r), mode = U16(r);
            if (depth != 8 || mode != 3) { error = "8비트 RGB 가 아님"; return layers; }
            Skip(r, I32(r)); // 색상 모드 데이터
            Skip(r, I32(r)); // 이미지 리소스
            long lmLen = (uint)I32(r);
            if (lmLen == 0) return layers;
            long layerInfoLen = (uint)I32(r);
            if (layerInfoLen == 0) return layers;
            int count = Math.Abs((short)U16(r));

            var recs = new List<Rec>();
            for (int i = 0; i < count; i++)
            {
                int top = I32(r), left = I32(r), bottom = I32(r), right = I32(r);
                int nch = U16(r);
                var ids = new int[nch];
                var lens = new int[nch];
                for (int c = 0; c < nch; c++) { ids[c] = (short)U16(r); lens[c] = I32(r); }
                r.ReadBytes(4); r.ReadBytes(4); // 블렌드 시그니처·모드
                r.ReadByte(); r.ReadByte();     // 불투명도·클리핑
                int flags = r.ReadByte();
                r.ReadByte();
                long extraLen = (uint)I32(r);
                long extraEnd = r.BaseStream.Position + extraLen;
                Skip(r, I32(r)); // 레이어 마스크
                Skip(r, I32(r)); // 블렌딩 범위
                int nameLen = r.ReadByte();
                string name = Encoding.ASCII.GetString(r.ReadBytes(nameLen));
                int pad = (4 - (1 + nameLen) % 4) % 4;
                r.ReadBytes(pad);
                bool group = false;
                while (r.BaseStream.Position + 12 <= extraEnd)
                {
                    string sig = Encoding.ASCII.GetString(r.ReadBytes(4));
                    if (sig != "8BIM" && sig != "8B64") break;
                    string key = Encoding.ASCII.GetString(r.ReadBytes(4));
                    long len = (uint)I32(r);
                    long next = r.BaseStream.Position + len + (len % 2);
                    if (key == "luni")
                    {
                        int n = I32(r);
                        var sb = new StringBuilder();
                        for (int k = 0; k < n; k++) { int ch = U16(r); if (ch != 0) sb.Append((char)ch); }
                        name = sb.ToString();
                    }
                    else if (key == "lsct" || key == "lsdk") group = true;
                    r.BaseStream.Position = Math.Min(next, extraEnd);
                }
                r.BaseStream.Position = extraEnd;
                var layer = new Layer
                {
                    Name = name, X = left, Y = top, W = right - left, H = bottom - top,
                    Visible = (flags & 0x02) == 0,
                };
                recs.Add(new Rec { L = layer, Ids = ids, Lens = lens, Group = group });
            }

            // 채널 이미지 데이터 (레코드와 같은 순서)
            foreach (var rec in recs)
            {
                Layer layer = rec.L; int[] ids = rec.Ids, lens = rec.Lens; bool group = rec.Group;
                int w = layer.W, h = layer.H;
                byte[] rgba = w > 0 && h > 0 ? new byte[w * h * 4] : null;
                if (rgba != null) for (int p = 0; p < w * h; p++) rgba[p * 4 + 3] = 255; // 알파 채널이 없으면 불투명
                for (int c = 0; c < ids.Length; c++)
                {
                    long start = r.BaseStream.Position;
                    int comp = U16(r);
                    int dataLen = lens[c] - 2;
                    int id = ids[c];
                    bool use = rgba != null && (id == 0 || id == 1 || id == 2 || id == -1);
                    if (use)
                    {
                        var plane = DecodeChannel(r, comp, w, h, dataLen);
                        int off = id == -1 ? 3 : id;
                        if (plane != null) for (int p = 0; p < w * h; p++) rgba[p * 4 + off] = plane[p];
                    }
                    r.BaseStream.Position = start + lens[c];
                }
                if (group || rgba == null) continue;
                layer.Rgba = rgba;
                layers.Add(layer);
            }
        }
        return layers;
    }

    class Rec { public Layer L; public int[] Ids, Lens; public bool Group; }

    static byte[] DecodeChannel(BinaryReader r, int comp, int w, int h, int dataLen)
    {
        var plane = new byte[w * h];
        switch (comp)
        {
            case 0: // Raw
                Array.Copy(r.ReadBytes(w * h), plane, w * h);
                return plane;
            case 1: // RLE (PackBits), 줄마다 길이 2바이트
            {
                var rowLen = new int[h];
                for (int y = 0; y < h; y++) rowLen[y] = U16(r);
                for (int y = 0; y < h; y++)
                {
                    var row = r.ReadBytes(rowLen[y]);
                    int o = y * w, end = o + w, p = 0;
                    while (p < row.Length && o < end)
                    {
                        int n = (sbyte)row[p++];
                        if (n >= 0) { for (int k = 0; k <= n && p < row.Length && o < end; k++) plane[o++] = row[p++]; }
                        else if (n != -128) { byte v = row[p++]; for (int k = 0; k < 1 - n && o < end; k++) plane[o++] = v; }
                    }
                }
                return plane;
            }
            case 2: // ZIP (예측 없음)
            {
                var data = r.ReadBytes(dataLen);
                using (var ms = new MemoryStream(data, 2, data.Length - 2)) // zlib 헤더 2바이트 건너뜀
                using (var z = new DeflateStream(ms, CompressionMode.Decompress))
                {
                    int read = 0;
                    while (read < plane.Length) { int n = z.Read(plane, read, plane.Length - read); if (n <= 0) break; read += n; }
                }
                return plane;
            }
            default:
                return null; // ZIP+예측(3) 등은 지원 안 함 → 그 채널은 비워 둠
        }
    }

    static int U16(BinaryReader r) { var b = r.ReadBytes(2); return (b[0] << 8) | b[1]; }
    static int I32(BinaryReader r) { var b = r.ReadBytes(4); return (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3]; }
    static void Skip(BinaryReader r, int n) { if (n > 0) r.BaseStream.Seek(n, SeekOrigin.Current); }
}
