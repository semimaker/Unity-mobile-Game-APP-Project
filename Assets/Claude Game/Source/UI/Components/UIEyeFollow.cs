using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 눈동자가 마우스 커서(터치하면 그 손가락)를 따라 움직이게 한다 — 눈 레이어 Image 에 붙인다.
///
/// 디자인 PSD 의 눈 그림은 흰자 + 눈동자가 한 장에 그려져 있다. 그래서 처음 한 번:
///   1) 눈 그림을 GPU 로 복사해 픽셀을 읽고(가져오기 설정을 바꾸지 않아도 됨),
///   2) 흰자만 있는 그림(눈동자 자리도 흰색)과 눈동자만 있는 그림으로 나눈다 (밝기로 구분 — 탐정 셋 모두 같은 방법).
/// 그다음 원래 눈 Image 는 흰자 그림 + 마스크(눈 모양)가 되고, 그 안의 눈동자 그림만 커서 쪽으로 조금 움직인다.
/// 눈 깜빡임(UIEyeBlink)은 눈 전체 크기를 바꾸므로 그대로 함께 동작한다.
/// </summary>
[RequireComponent(typeof(Image))]
public class UIEyeFollow : MonoBehaviour
{
    [Tooltip("눈동자가 움직이는 최대 거리 (눈 너비·높이에 대한 비율)")]
    public Vector2 range = new Vector2(0.17f, 0.13f);
    [Tooltip("커서가 이만큼(화면 픽셀) 떨어지면 끝까지 바라봄")]
    public float reach = 350f;
    [Tooltip("따라가는 빠르기 (클수록 빠름)")]
    public float follow = 10f;

    RectTransform pupil;
    Vector2 offset;

    /// <summary>눈 그림 → (흰자 그림, 눈동자 그림). 같은 그림은 한 번만 나눈다.</summary>
    static readonly Dictionary<Sprite, (Sprite white, Sprite pupil)> cache = new Dictionary<Sprite, (Sprite, Sprite)>();

    void Start()
    {
        var img = GetComponent<Image>();
        if (img.sprite == null) { enabled = false; return; }
        var split = Split(img.sprite);
        if (split.pupil == null) { enabled = false; return; }
        img.sprite = split.white;                                   // 흰자만
        var mask = gameObject.AddComponent<Mask>();                  // 눈 모양 밖으로 눈동자가 나가지 않게
        mask.showMaskGraphic = true;
        var go = new GameObject("Pupil", typeof(RectTransform), typeof(Image));
        pupil = (RectTransform)go.transform;
        pupil.SetParent(transform, false);
        pupil.anchorMin = Vector2.zero; pupil.anchorMax = Vector2.one;
        pupil.offsetMin = pupil.offsetMax = Vector2.zero;
        var p = go.GetComponent<Image>();
        p.sprite = split.pupil;
        p.raycastTarget = false;
        p.preserveAspect = img.preserveAspect;
    }

    void Update()
    {
        if (pupil == null) return;
        var ptr = Pointer.current;
        if (ptr == null) return;
        var rt = (RectTransform)transform;
        var canvas = GetComponentInParent<Canvas>();
        var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 eye = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        Vector2 d = ptr.position.ReadValue() - eye;
        Vector2 dir = d.sqrMagnitude > 1f ? d.normalized * Mathf.Clamp01(d.magnitude / reach) : Vector2.zero;
        Vector2 target = new Vector2(dir.x * rt.rect.width * range.x, dir.y * rt.rect.height * range.y);
        offset = Vector2.Lerp(offset, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * follow));
        pupil.anchoredPosition = offset;
    }

    // ------------------------------------------------------------ 눈 그림 나누기
    static (Sprite white, Sprite pupil) Split(Sprite s)
    {
        if (cache.TryGetValue(s, out var hit) && hit.white != null) return hit;
        var px = ReadPixels(s, out int w, out int h);
        if (px == null) return (s, null);

        // 밝기 범위: 흰자(가장 밝음) ~ 눈동자(가장 어두움) — 거의 불투명한 픽셀만 본다
        float hi = 0f, lo = 1f;
        foreach (var c in px) if (c.a > 0.6f) { float l = Lum(c); hi = Mathf.Max(hi, l); lo = Mathf.Min(lo, l); }
        if (hi - lo < 0.2f) return (s, null);                        // 눈동자가 구분되지 않는 그림
        Color white = Avg(px, c => Lum(c) > hi - 0.06f), dark = Avg(px, c => Lum(c) < lo + 0.08f);

        var wp = new Color[px.Length];
        var pp = new Color[px.Length];
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i];
            float k = Mathf.Clamp01((hi - 0.04f - Lum(c)) / (hi - 0.04f - lo - 0.06f)); // 0 흰자 ~ 1 눈동자
            wp[i] = new Color(white.r, white.g, white.b, c.a);
            pp[i] = new Color(dark.r, dark.g, dark.b, c.a > 0.6f ? k : 0f);
        }
        var result = (Make(wp, w, h, s), Make(pp, w, h, s));
        cache[s] = result;
        return result;
    }

    /// <summary>읽기 금지 그림도 읽을 수 있게: GPU 로 임시 렌더 텍스처에 복사한 뒤 픽셀을 읽는다</summary>
    static Color[] ReadPixels(Sprite s, out int w, out int h)
    {
        var r = s.textureRect;
        w = Mathf.RoundToInt(r.width); h = Mathf.RoundToInt(r.height);
        var tex = s.texture;
        var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prev = RenderTexture.active;
        try
        {
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0);
            read.Apply();
            var px = read.GetPixels();
            Destroy(read);
            return px;
        }
        catch { return null; }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    static Sprite Make(Color[] px, int w, int h, Sprite like)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = like.texture.filterMode };
        t.SetPixels(px);
        t.Apply();
        var sp = like.pivot;
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(sp.x / like.rect.width, sp.y / like.rect.height), like.pixelsPerUnit);
    }

    static float Lum(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

    static Color Avg(Color[] px, System.Func<Color, bool> pick)
    {
        Color sum = Color.clear; int n = 0;
        foreach (var c in px) if (c.a > 0.6f && pick(c)) { sum += c; n++; }
        return n > 0 ? sum / n : Color.white;
    }
}
