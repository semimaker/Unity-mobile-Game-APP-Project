using System;
using System.Collections;
using UnityEngine;

// UIKit (움직임) — StartCoroutine(UIKit.PopIn(obj)) 처럼 쓰는 짧은 애니메이션. 모두 일시정지와 무관한 실제 시간 기준.
public static partial class UIKit
{
    // ---------------------------------------------------------------- 트윈 (코루틴)
    public static IEnumerator MoveTo(RectTransform rt, Vector2 to, float dur, bool ease = true)
    {
        if (rt == null) yield break;
        Vector2 from = rt.anchoredPosition;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            if (rt == null) yield break;
            float k = t / dur;
            if (ease) k = k * k * (3 - 2 * k);
            rt.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
            yield return null;
        }
        if (rt != null) rt.anchoredPosition = to;
    }

    /// <summary>dur 초 동안 각도를 부드럽게 바꿈</summary>
    public static IEnumerator RotateTo(Transform tr, float z, float dur)
    {
        if (tr == null) yield break;
        float from = tr.localEulerAngles.z;
        if (from > 180) from -= 360;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            if (tr == null) yield break;
            float k = t / dur;
            k = k * k * (3 - 2 * k);
            tr.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(from, z, k));
            yield return null;
        }
        if (tr != null) tr.localRotation = Quaternion.Euler(0, 0, z);
    }

    /// <summary>작게 시작해 통 튀어나오는 등장 효과</summary>
    public static IEnumerator PopIn(Transform tr, float dur = 0.25f)
    {
        if (tr == null) yield break;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            if (tr == null) yield break;
            float k = t / dur;
            // 살짝 튀어나오는 이징
            float e = 1f - (1f - k) * (1f - k);
            tr.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, e) + 0.12f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (tr != null) tr.localScale = Vector3.one;
    }

    /// <summary>CanvasGroup 투명도를 to 로 서서히 바꿈</summary>
    public static IEnumerator Fade(CanvasGroup cg, float to, float dur)
    {
        if (cg == null) yield break;
        float from = cg.alpha;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            if (cg == null) yield break;
            cg.alpha = Mathf.Lerp(from, to, t / dur);
            yield return null;
        }
        if (cg != null) cg.alpha = to;
    }

    /// <summary>오답 시 짧은 흔들림</summary>
    public static IEnumerator Shake(RectTransform rt, float dur = 0.35f, float mag = 14f)
    {
        if (rt == null) yield break;
        Vector2 basePos = rt.anchoredPosition;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            if (rt == null) yield break;
            float damp = 1f - t / dur;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 70f) * mag * damp, 0);
            yield return null;
        }
        if (rt != null) rt.anchoredPosition = basePos;
    }

    /// <summary>sec 초 기다린 뒤 a 실행</summary>
    public static IEnumerator Delay(float sec, Action a)
    {
        yield return new WaitForSecondsRealtime(sec);
        a?.Invoke();
    }
}
