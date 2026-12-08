using UnityEngine;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
// CameraFollow — 역 지도 카메라 (Main Camera 에 자동으로 붙음).
//
// ■ 화면 맞춤 (자동)
//   SetBounds(지도 영역) 를 부르면 지도 전체가 화면에 딱 맞게 보이는 크기(FitZoom)를 매 프레임 계산한다.
//   → Game 창 크기·비율을 바꿔도 지도가 화면에 맞춰진다. 지도 밖은 지도 바닥색으로 채운다.
// ■ 확대
//   지도 화면에서 팝업이 없을 때 마우스 휠 / 키보드 + - 로 확대할 수 있다 (AllowZoomInput).
//   확대하면 탐정(target)을 부드럽게 따라가고, 지도 밖이 보이지 않게 위치를 제한한다.
//   가장 많이 축소한 상태 = 지도 전체 (FitZoom). ResetZoom() 으로 다시 전체 보기.
//
//   zoom = 직교 카메라 크기(화면 높이의 절반, 월드 단위). 작을수록 크게 보인다.
// ─────────────────────────────────────────────────────────────────────────────
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Tooltip("따라갈 대상 (플레이어)")]
    public Transform target;

    /// <summary>대상 위치에서 이만큼 위를 비춘다 (월드 단위) — 탐정 위치는 발끝이라, 몸 가운데가 화면 가운데에 오게</summary>
    [HideInInspector] public float targetLift;

    [Tooltip("지금 확대 정도 = 직교 카메라 크기. 작을수록 크게 보인다. (지도 영역이 있으면 자동으로 정해짐)")]
    [Min(1f)] public float zoom = 22f;

    [Tooltip("최대로 확대했을 때 = 지도 전체 크기의 몇 배 (0.45 = 약 2.2배 확대)")]
    [Range(0.2f, 1f)] public float maxZoomInRatio = 0.45f;

    [Tooltip("따라가는 부드러움 (작을수록 빠르게 따라감)")]
    [Min(0f)] public float smoothTime = 0.12f;

    [Tooltip("휠 1칸당 확대 변화 (지도 전체 크기 대비 비율)")]
    public float zoomStepRatio = 0.12f;

    /// <summary>false 면 휠/키로 확대하지 않음 (팝업이 열렸을 때 등)</summary>
    public bool AllowZoomInput { get; set; } = true;

    /// <summary>지도 전체가 화면에 꼭 맞는 카메라 크기 (지도 영역이 없으면 지금 zoom)</summary>
    public float FitZoom => hasBounds ? Mathf.Max(bounds.height / 2f, bounds.width / 2f / Cam.aspect) : zoom;

    Camera cam;
    Camera Cam => cam != null ? cam : (cam = GetComponent<Camera>());
    Vector3 velocity;
    float zoomVelocity;
    bool hasBounds;
    Rect bounds;
    bool atFit = true; // 지금 "지도 전체 보기" 상태인지 (화면 비율이 바뀌어도 계속 맞춤)

    void Awake() => Cam.orthographic = true;

    /// <summary>지도 영역을 정하고 지도 전체 보기로 맞춘다. 지도 밖은 bgColor 로 칠한다.</summary>
    public void SetBounds(Rect worldRect, Color? bgColor = null)
    {
        bounds = worldRect;
        hasBounds = true;
        if (bgColor.HasValue)
        {
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = bgColor.Value;
        }
        ResetZoom();
    }

    /// <summary>지도 전체 보기로 되돌린다</summary>
    public void ResetZoom()
    {
        atFit = true;
        zoom = FitZoom;
    }

    /// <summary>
    /// 지도 전체 보기의 ratio 배 크기로 부드럽게 다가가 대상(탐정)을 따라간다 (예: 0.8 = 약 1.25배 확대).
    /// 탐정이 장소로 걸어가는 동안 쓰고, 지도를 다시 열 때 ResetZoom 으로 되돌린다.
    /// </summary>
    public void ZoomTo(float ratio)
    {
        float fit = FitZoom;
        zoom = Mathf.Clamp(fit * ratio, fit * maxZoomInRatio, fit);
        atFit = zoom >= fit - 0.001f;
    }

    /// <summary>보간 없이 즉시 대상 위치·크기로 맞춘다</summary>
    public void SnapToTarget()
    {
        if (atFit) zoom = FitZoom;
        Cam.orthographicSize = zoom;
        velocity = Vector3.zero;
        zoomVelocity = 0f;
        Vector3 p = target != null ? target.position + Vector3.up * targetLift : transform.position;
        transform.position = Clamp(new Vector3(p.x, p.y, transform.position.z));
    }

    void Update()
    {
        if (!AllowZoomInput) return;
        float steps = 0f;
        var mouse = Mouse.current;
        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f) steps -= Mathf.Sign(scroll);
        }
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) steps -= 1f;
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) steps += 1f;
        }
        if (steps == 0f) return;
        float fit = FitZoom;
        zoom = Mathf.Clamp(zoom + steps * fit * zoomStepRatio, fit * maxZoomInRatio, fit);
        atFit = zoom >= fit - 0.001f;
    }

    void LateUpdate()
    {
        if (atFit) zoom = FitZoom; // 화면 비율이 바뀌면 다시 맞춤
        Cam.orthographicSize = Mathf.SmoothDamp(Cam.orthographicSize, zoom, ref zoomVelocity, 0.12f);
        Vector3 p = target != null ? target.position + Vector3.up * targetLift : transform.position;
        Vector3 goal = Clamp(new Vector3(p.x, p.y, transform.position.z));
        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
        transform.position = Clamp(transform.position); // 확대·축소 중에도 지도 밖이 보이지 않게
    }

    /// <summary>카메라가 지도 밖을 비추지 않도록 위치 제한 (지도가 화면보다 작은 방향은 가운데 고정)</summary>
    Vector3 Clamp(Vector3 p)
    {
        if (!hasBounds) return p;
        float halfH = Cam.orthographicSize;
        float halfW = halfH * Cam.aspect;
        float x = bounds.width <= halfW * 2f ? bounds.center.x : Mathf.Clamp(p.x, bounds.xMin + halfW, bounds.xMax - halfW);
        float y = bounds.height <= halfH * 2f ? bounds.center.y : Mathf.Clamp(p.y, bounds.yMin + halfH, bounds.yMax - halfH);
        return new Vector3(x, y, p.z);
    }
}
