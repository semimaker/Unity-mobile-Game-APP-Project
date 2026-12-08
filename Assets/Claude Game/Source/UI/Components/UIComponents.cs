using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// UIComponents — UI 오브젝트에 붙여 쓰는 작은 컴포넌트 모음. obj.Add<이름>() 으로 붙인다.
//
//   [입력]   Clickable     누르면 onClick 호출 (버튼이 아닌 그림·카드도 누를 수 있게)
//            Swipe         좌우로 밀기 감지 (프롤로그 컷 넘기기)
//            DefaultAction Enter·스페이스 = 이 버튼 누르기 (GameManager.MarkDefault 가 붙임)
//            Press3D       입체 버튼을 누르면 쑥 들어갔다 나오는 느낌
//   [효과]   VGradientFx   위→아래 그라데이션 색
//            DepthShadow   입체 두께 그림자 (일반 그림자와 구분용)
//   [움직임] UIBlink 깜빡임 · UIBob 위아래 둥실 · UIPulse 커졌다 작아짐 · UISpin 회전
//            UIRipple 바깥으로 퍼지며 사라지는 고리 반복 (등장 충격파) · UIEyeBlink 눈 깜빡임
//            SpriteBlink 월드 그림(SpriteRenderer) 깜빡임 (지도 사이렌)
//            UIWalkAcross 화면을 가로질러 계속 걷기 (끝에 닿으면 반대편에서 다시)
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>클릭(터치) 콜백 + 클릭 위치 전달</summary>
public class Clickable : MonoBehaviour, IPointerClickHandler
{
    public Action<PointerEventData> onClick;
    public void OnPointerClick(PointerEventData e) => onClick?.Invoke(e);
}

/// <summary>좌우 스와이프 감지</summary>
public class Swipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Action<int> onSwipe; // -1: 왼쪽으로 밀기(다음), +1: 오른쪽으로 밀기(이전)
    Vector2 start;
    public void OnBeginDrag(PointerEventData e) => start = e.position;
    public void OnDrag(PointerEventData e) { }
    public void OnEndDrag(PointerEventData e)
    {
        float dx = e.position.x - start.x;
        if (Mathf.Abs(dx) > 80f) onSwipe?.Invoke(dx < 0 ? -1 : 1);
    }
}


/// <summary>팝업·화면의 기본 버튼: Enter 또는 스페이스를 누르면 이 버튼을 누른 것과 같다</summary>
public class DefaultAction : MonoBehaviour
{
    public Button button;

    public bool Fire()
    {
        if (button == null || !button.isActiveAndEnabled || !button.interactable) return false;
        button.onClick.Invoke();
        return true;
    }
}


/// <summary>입체 버튼을 누르면 실제로 눌리듯 내려가고, 떼면 올라온다</summary>
public class Press3D : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    Button button;
    Shadow side, drop;
    Vector2 sideDist, dropDist;
    float depth;
    bool down;

    public void Setup(Button b, Shadow s, Shadow d, float dep)
    {
        button = b;
        side = s;
        drop = d;
        sideDist = s.effectDistance;
        dropDist = d.effectDistance;
        depth = dep;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (down || (button != null && !button.interactable)) return;
        down = true;
        ((RectTransform)transform).anchoredPosition += new Vector2(0, -depth * 0.7f);
        if (side != null) side.effectDistance = sideDist * 0.3f;
        if (drop != null) drop.effectDistance = dropDist * 0.45f;
    }

    public void OnPointerUp(PointerEventData e) => Release();
    public void OnPointerExit(PointerEventData e) => Release();
    void OnDisable() => Release();

    void Release()
    {
        if (!down) return;
        down = false;
        ((RectTransform)transform).anchoredPosition += new Vector2(0, depth * 0.7f);
        if (side != null) side.effectDistance = sideDist;
        if (drop != null) drop.effectDistance = dropDist;
    }
}

/// <summary>
/// 세로 그라데이션 (정점 색). top/bottom 색을 원래 색에 곱한다.
/// 텍스처를 쓰지 않으므로 어떤 환경에서도 위아래가 뒤집히지 않는다.
/// </summary>
public class VGradientFx : BaseMeshEffect
{
    public Color top = Color.white;
    public Color bottom = new Color(0.8f, 0.8f, 0.8f, 1f);

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0) return;
        var v = new UIVertex();
        float min = float.MaxValue, max = float.MinValue;
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            min = Mathf.Min(min, v.position.y);
            max = Mathf.Max(max, v.position.y);
        }
        float h = max - min;
        if (h <= 0.001f) return;
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            Color m = Color.Lerp(bottom, top, (v.position.y - min) / h);
            Color c = v.color;
            v.color = new Color(c.r * m.r, c.g * m.g, c.b * m.b, c.a * m.a);
            vh.SetUIVertex(v, i);
        }
    }
}


/// <summary>도형의 입체 두께·바닥 그림자 (일반 그림자와 구분해 항상 마지막에 적용되도록 관리)</summary>
public class DepthShadow : Shadow { }

/// <summary>깜빡임 (빨간 느낌표, 힌트 반짝임 등)</summary>
public class UIBlink : MonoBehaviour
{
    public float speed = 5f, min = 0.15f, max = 1f;
    Graphic g;
    CanvasGroup cg;
    void Awake()
    {
        cg = GetComponent<CanvasGroup>();
        g = GetComponent<Graphic>();
    }
    void Update()
    {
        float a = Mathf.Lerp(min, max, (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f);
        if (cg != null) cg.alpha = a;
        else if (g != null) g.color = g.color.A(a);
    }
}

/// <summary>위아래로 살짝 흔들리는 루프 (GIF 루프 연출 대체)</summary>
public class UIBob : MonoBehaviour
{
    public float amp = 8f, speed = 3f, phase;
    Vector2 basePos;
    RectTransform rt;
    bool init;
    void Update()
    {
        if (rt == null) rt = (RectTransform)transform;
        if (!init) { basePos = rt.anchoredPosition; init = true; }
        rt.anchoredPosition = basePos + new Vector2(0, Mathf.Sin(Time.unscaledTime * speed + phase) * amp);
    }
}

/// <summary>크기가 커졌다 작아지는 루프</summary>
public class UIPulse : MonoBehaviour
{
    public float amount = 0.08f, speed = 4f, baseScale = 1f;
    void Update()
    {
        transform.localScale = Vector3.one * baseScale * (1f + Mathf.Sin(Time.unscaledTime * speed) * amount);
    }
}

/// <summary>월드 그림(SpriteRenderer) 깜빡임 — 지도 사이렌 불빛. 색은 그대로 두고 투명도만 바꾼다.</summary>
public class SpriteBlink : MonoBehaviour
{
    public float speed = 5f, min = 0.2f;
    SpriteRenderer sr;
    void Awake() => sr = GetComponent<SpriteRenderer>();
    void Update()
    {
        if (sr == null) return;
        var c = sr.color;
        c.a = Mathf.Lerp(min, 1f, (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f);
        sr.color = c;
    }
}

/// <summary>
/// 눈 깜빡임: 몇 초마다 잠깐 세로로 납작해졌다 돌아온다 (지도 오른쪽 아래 탐정의 눈 레이어).
/// </summary>
public class UIEyeBlink : MonoBehaviour
{
    public float interval = 3.2f;
    float t;
    void OnEnable() => t = UnityEngine.Random.Range(0f, interval);
    void Update()
    {
        t += Time.unscaledDeltaTime;
        float k = t % interval;                      // 0 ~ interval
        float y = k < 0.12f ? Mathf.Lerp(1f, 0.1f, k / 0.12f) : k < 0.24f ? Mathf.Lerp(0.1f, 1f, (k - 0.12f) / 0.12f) : 1f;
        transform.localScale = new Vector3(1f, y, 1f);
    }
}

/// <summary>바깥으로 퍼지며 사라지는 반복 효과 (등장 충격파 고리). offset 으로 여러 개의 시작 시점을 엇갈리게.</summary>
public class UIRipple : MonoBehaviour
{
    public float period = 1.6f, from = 0.35f, to = 1.25f, offset;
    Graphic g;
    Color baseColor;
    void Awake()
    {
        g = GetComponent<Graphic>();
        if (g != null) baseColor = g.color;
    }
    void Update()
    {
        float k = ((Time.unscaledTime + offset) % period) / period; // 0 → 1 반복
        transform.localScale = Vector3.one * Mathf.Lerp(from, to, k);
        if (g != null) { var c = baseColor; c.a = baseColor.a * (1f - k); g.color = c; }
    }
}

/// <summary>회전 루프 (반짝임)</summary>
public class UISpin : MonoBehaviour
{
    public float speed = 90f;
    void Update() => transform.Rotate(0, 0, speed * Time.unscaledDeltaTime);
}


/// <summary>
/// 화면을 가로질러 계속 걷기: speed(px/초, 음수면 왼쪽)로 움직이고, 화면 끝(±halfWidth)을 넘으면 반대편에서 다시 나온다.
/// (프롤로그의 출근하는 사람들)
/// </summary>
public class UIWalkAcross : MonoBehaviour
{
    public float speed = 120f, halfWidth = 1100f;
    RectTransform rt;
    void Update()
    {
        if (rt == null) rt = (RectTransform)transform;
        var p = rt.anchoredPosition;
        p.x += speed * Time.unscaledDeltaTime;
        if (p.x > halfWidth) p.x = -halfWidth;
        else if (p.x < -halfWidth) p.x = halfWidth;
        rt.anchoredPosition = p;
    }
}
