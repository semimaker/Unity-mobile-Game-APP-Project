using System;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// PlayerController — 역 지도 위를 걸어 다니는 탐정 (월드 오브젝트).
//
// - 방향키 이동은 없다. 지도에서 느낌표를 누르면 GameManager(MapWorld) 가 WalkPath 로 길을 따라 걷게 한다.
// - 그림은 고른 탐정(Art/Characters/DetectiveN) — SetCharacterSprite 로 바꾼다.
// - 걷는 동안: 통통 튀기 · 좌우로 살짝 기울기 · 착지할 때 살짝 눌림 · 왼쪽으로 가면 좌우 뒤집기.
// - 씬에 없으면 MapWorld.CreateRuntimePlayer 가 만든다.
//
//   Player (이 컴포넌트, 위치만 담당)
//     └ Visual (SpriteRenderer, 그림 + 걷기 모션 — 위치와 따로 움직임)
// ─────────────────────────────────────────────────────────────────────────────
public class PlayerController : MonoBehaviour
{
    [Tooltip("기본 걷기 속도 (유닛/초). 지도에서는 MapWorld.WalkSpeed(지도 크기에 맞춘 일정한 속도)로 덮어쓴다.")]
    [SerializeField, Min(0f)] float moveSpeed = 50f;

    [Header("걷기 모션")]
    [Tooltip("1초에 내딛는 걸음 수")]
    [SerializeField, Min(0.5f)] float stepsPerSecond = 4.5f;
    [Tooltip("걸을 때 몸이 통통 튀는 높이 (기준 키 단위)")]
    [SerializeField, Min(0f)] float bounceHeight = 0.018f;
    [Tooltip("걸을 때 몸이 좌우로 기우는 각도")]
    [SerializeField, Min(0f)] float swayAngle = 5f;

    public float MoveSpeed { get => moveSpeed; set => moveSpeed = Mathf.Max(0f, value); }
    /// <summary>지금 걷고 있는지</summary>
    public bool IsMoving { get; private set; }
    /// <summary>바라보는 방향 (CharacterArt.Down/Left/Up/Right)</summary>
    public int Facing { get; private set; } = CharacterArt.Down;
    /// <summary>길을 따라 걸어가는 중인지</summary>
    public bool AutoWalking => path != null;

    Transform visual;
    SpriteRenderer body;

    // 그림 크기 맞춤
    float artScale = 1f;   // Visual 크기 배율
    float artYOffset;      // 그림의 발끝이 플레이어 위치(길 지점)에 닿도록 옮기는 값
    const float FootPad = 0.009f; // 그림 아래쪽 빈칸(키의 약 1%) — 발끝을 길에 딱 붙이기 위해 그만큼 내림
    float sizeFactor = 1f; // 기준 키(CharacterArt.BaseUnitHeight)의 몇 배인지

    // 자동 걷기
    Vector2[] path;
    int pathIndex;
    float walkSpeed;
    Action onArrive;

    // 걷기 모션
    float walkPhase;       // 걸음 주기 (π = 한 걸음)
    float walkBlend;       // 0 서 있음 ~ 1 걷는 중 (부드럽게 바뀜)

    void Awake()
    {
        // 그림은 자식(Visual)에 둔다. 원래 SpriteRenderer 가 있으면 그 그림을 옮기고 숨긴다.
        var sr = GetComponent<SpriteRenderer>();
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);
        body = visual.gameObject.AddComponent<SpriteRenderer>();
        if (sr == null) return;
        body.sprite = sr.sprite;
        body.color = sr.color;
        body.sharedMaterial = sr.sharedMaterial;
        body.sortingLayerID = sr.sortingLayerID;
        body.sortingOrder = sr.sortingOrder;
        sr.enabled = false;
    }

    // ============================================================ 외형
    /// <summary>
    /// 그림을 바꾼다. sizeFactor = 기준 키의 몇 배로 보일지 (기본 1.6).
    /// 플레이어 위치 = 발끝: 길 지점(아스팔트 길 가운데 등)을 다리 끝이 딛고 서서 걷는다. (몸 가운데가 아님)
    /// </summary>
    public void SetCharacterSprite(Sprite s, float sizeFactor = 1.6f)
    {
        if (s == null || body == null) return;
        this.sizeFactor = sizeFactor;
        float targetH = CharacterArt.BaseUnitHeight * sizeFactor;
        artScale = targetH / (s.rect.height / s.pixelsPerUnit);
        artYOffset = (s.pivot.y / s.rect.height - FootPad) * targetH; // 그림 기준점 → 발끝
        body.sprite = s;
        body.flipX = false;
    }

    /// <summary>그리는 순서 (지도 위에 보이도록 MapWorld 가 지도 기준값 + 20 으로 정함)</summary>
    public void SetSortingOrder(int order)
    {
        if (body != null) body.sortingOrder = order;
    }

    /// <summary>
    /// 문 안으로 들어가는 연출용: 투명도(0~1)와 크기 배율. 1·1 이면 원래대로.
    /// (출발 게이트 자동문으로 들어갈 때 MapWorld.EnterGate 가 쓴다)
    /// </summary>
    public void SetFade(float alpha, float scale = 1f)
    {
        if (body == null) return;
        var c = body.color; c.a = Mathf.Clamp01(alpha); body.color = c;
        fadeScale = Mathf.Max(0.01f, scale);
    }
    float fadeScale = 1f; // SetFade 크기 배율 (걷기 모션 크기에 곱함)

    /// <summary>보이는 키 (월드 단위) — 카메라가 몸 가운데를 비출 때 씀</summary>
    public float HeightWorld => CharacterArt.BaseUnitHeight * sizeFactor * transform.lossyScale.y;

    /// <summary>탐정 그림 (주변 효과가 크기·그리는 순서를 맞출 때 씀)</summary>
    public SpriteRenderer Body => body;
    /// <summary>지금 보이는 정도 0~1 (SetFade) — 주변 효과도 같이 사라지게</summary>
    public float Alpha => body != null ? body.color.a : 1f;

    /// <summary>즉시 그 위치로 옮긴다 (걷던 중이면 멈춤)</summary>
    public void Teleport(Vector2 pos)
    {
        StopAutoWalk();
        transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        Facing = CharacterArt.Down;
        IsMoving = false;
        walkBlend = walkPhase = 0f;
    }

    // ============================================================ 자동 걷기
    /// <summary>points 를 차례로 지나 speed 로 걸어간 뒤 arrive 를 부른다</summary>
    public void WalkPath(Vector2[] points, float speed, Action arrive)
    {
        path = points != null && points.Length > 0 ? points : null;
        pathIndex = 0;
        walkSpeed = Mathf.Max(0.01f, speed);
        onArrive = arrive;
        if (path == null) Arrive();
    }

    /// <summary>걷기를 멈춘다 (도착 콜백은 부르지 않음)</summary>
    public void StopAutoWalk()
    {
        path = null;
        onArrive = null;
    }

    void Update()
    {
        if (path == null) { IsMoving = false; return; }

        Vector2 p = transform.position;
        Vector2 next = p;
        float step = walkSpeed * Time.deltaTime;
        while (step > 1e-5f && pathIndex < path.Length) // 한 프레임에 꺾이는 점을 지나쳐도 이어서 간다
        {
            Vector2 target = path[pathIndex];
            float len = Vector2.Distance(next, target);
            if (len <= step) { next = target; step -= len; pathIndex++; }
            else { next = Vector2.MoveTowards(next, target, step); step = 0; }
        }
        SetFacingFrom(next - p);
        IsMoving = true;
        transform.position = new Vector3(next.x, next.y, transform.position.z);

        if (pathIndex >= path.Length)
        {
            path = null;
            IsMoving = false;
            Facing = CharacterArt.Down;
            Arrive();
        }
    }

    /// <summary>자동 걷기 목적지 도착: 멈추고 onArrive 실행</summary>
    void Arrive()
    {
        var done = onArrive;
        onArrive = null;
        done?.Invoke();
    }

    float waveT;
    /// <summary>seconds 동안 몸을 좌우로 흔들며 통통 (인사). lookRight = 인사하는 쪽(그림 좌우)</summary>
    public void Wave(float seconds, bool lookRight)
    {
        waveT = seconds;
        if (body != null) body.flipX = !lookRight;
    }

    /// <summary>움직인 방향으로 캐릭터 얼굴 방향을 정함</summary>
    void SetFacingFrom(Vector2 delta)
    {
        if (delta.sqrMagnitude < 1e-8f) return;
        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) Facing = delta.x > 0 ? CharacterArt.Right : CharacterArt.Left;
        else Facing = delta.y > 0 ? CharacterArt.Up : CharacterArt.Down;
    }

    // ============================================================ 걷기 모션
    void LateUpdate()
    {
        if (visual == null) return;

        walkBlend = Mathf.MoveTowards(walkBlend, IsMoving ? 1f : 0f, Time.deltaTime * 8f);
        if (IsMoving) walkPhase += Time.deltaTime * stepsPerSecond * Mathf.PI;
        else if (walkBlend <= 0f) walkPhase = 0f;

        float w = walkBlend;
        float s = Mathf.Sin(walkPhase);
        bool side = Facing == CharacterArt.Left || Facing == CharacterArt.Right;

        float bounce = Mathf.Abs(s) * bounceHeight * w * Mathf.Max(1f, sizeFactor); // 통통
        float squash = 1f - (1f - Mathf.Abs(s)) * 0.035f * w;                      // 착지 눌림
        visual.localPosition = new Vector3(0f, bounce + artYOffset, 0f);
        visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(walkPhase) * swayAngle * w * (side ? 0.5f : 1f)); // 기울기
        // 인사 (Wave): 좌우로 몸을 흔들며 통통 — 열차 승객과 손 흔들며 인사할 때
        if (waveT > 0f)
        {
            waveT -= Time.deltaTime;
            float wk = Mathf.Clamp01(waveT / 0.3f);
            float wt = Time.time * 9f;
            visual.localPosition += new Vector3(0f, Mathf.Abs(Mathf.Sin(wt * 0.5f)) * bounceHeight * 1.6f * Mathf.Max(1f, sizeFactor) * wk, 0f);
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wt) * 9f * wk);
        }
        float k = artScale * fadeScale;
        visual.localScale = new Vector3((2f - squash) * k, squash * k, 1f);

        if (body != null && IsMoving && side) body.flipX = Facing == CharacterArt.Left;
    }
}
