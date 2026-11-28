using UnityEngine;
using UnityEngine.UI;

// MiniGameWidgets — 미니게임에서 쓰는 작은 컴포넌트
//   DragItem  끌어서 놓을 수 있는 카드·퍼즐 조각 (G02, G03)
//   FitArea   게임 영역(1920×880)을 화면 크기에 맞춰 줄임

/// <summary>드래그 가능한 UI 요소 (G02 카드, G03 퍼즐 조각)</summary>
public class DragItem : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler,
    UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
{
    public int id;
    public bool locked;
    public System.Action<DragItem> onClick;
    public System.Action<DragItem> onBegin;
    public System.Action<DragItem, Vector2> onEnd; // 스크린 좌표
    RectTransform rt;
    bool dragging;

    void Awake() => rt = (RectTransform)transform;

    public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
    {
        if (locked || dragging) return;
        onClick?.Invoke(this);
    }

    public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e)
    {
        if (locked) return;
        dragging = true;
        rt.SetAsLastSibling();
        onBegin?.Invoke(this);
    }

    public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
    {
        if (locked || !dragging) return;
        // 게임 영역이 화면에 맞춰 줄어들 수 있으므로, 부모의 실제 배율(캔버스 × 영역)로 나눈다
        float scale = rt.parent != null ? rt.parent.lossyScale.x
            : (GameManager.I != null ? GameManager.I.CanvasScale : 1f);
        rt.anchoredPosition += e.delta / Mathf.Max(0.0001f, scale);
    }

    public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e)
    {
        if (!dragging) return;
        dragging = false;
        if (locked) return;
        onEnd?.Invoke(this, e.position);
    }
}


/// <summary>
/// 미니게임 영역을 화면에 맞춰 줄인다. 화면 높이가 1080보다 낮으면(예: 에디터 Game 창, 넓은 모니터)
/// 영역 전체를 같은 비율로 줄여 위쪽 제목줄과 아래쪽 별·자막을 침범하지 않게 한다. (커지지는 않음)
/// </summary>
public class FitArea : MonoBehaviour
{
    Vector2 design = new Vector2(1920, 880);
    float top = 200f;
    const float BottomReserve = 0f; // 영역 디자인(880) 안에 이미 아래 별 자리까지 포함되어 있음
    RectTransform rt;

    /// <summary>게임 영역 크기(designSize)와 위쪽 여백을 정하고 바로 맞춤</summary>
    public void Setup(Vector2 designSize, float topOffset)
    {
        design = designSize;
        top = topOffset;
        Apply();
    }

    void LateUpdate() => Apply();

    /// <summary>부모 크기에 맞춰 게임 영역을 비율 유지한 채 줄임</summary>
    void Apply()
    {
        if (rt == null) rt = (RectTransform)transform;
        var parent = rt.parent as RectTransform;
        if (parent == null) return;
        var pr = parent.rect;
        if (pr.height <= 0 || pr.width <= 0) return;
        float s = Mathf.Min(1f, (pr.height - top - BottomReserve) / design.y, pr.width / design.x);
        s = Mathf.Max(0.3f, s);
        if (Mathf.Abs(rt.localScale.x - s) > 0.0005f) rt.localScale = new Vector3(s, s, 1f);
    }
}
