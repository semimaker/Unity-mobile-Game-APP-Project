using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// G01 — 디자인 승강장 오른쪽의 에스컬레이터 (디자인 맵을 쓸 때만).
///   1) 가림: 에스컬레이터만 오려 낸 그림(Game1_EscalatorFront.png)을 사람들 사이 깊이에 끼운다.
///      → 뒤쪽 줄을 걷는 사람은 에스컬레이터 앞까지만 간다 (Scene.cs RightLimit).
///   2) 타기: 휴대폰 든 남자아이 CH_6 이 오른쪽에서 걸어와 에스컬레이터를 위험하게 타고 올라가 사라진다 → 잠시 뒤 다시 오른쪽에서 (반복).
///      위험하게: 휴대폰을 보며 손잡이를 잡지 않고, 계단을 깡충깡충 뛰어오르며 몸을 좌우로 흔들고 난간 쪽으로 기울어진다.
///      찾으면 더 나오지 않는다 (타는 중에 찾으면 그대로 올라가 사라짐).
/// 좌표는 승강장 장면 기준(가운데 0,0) — PSD 좌표 → 장면: x = PSD x − 960, y = 617.5 − PSD y.
/// </summary>
public partial class G01FindDanger
{
    const string EscalatorArt = "Game1_EscalatorFront";
    // 오려 낸 그림의 자리 (PSD 1158,456 크기 469×289 → 장면 가운데)
    static readonly Vector2 EscArtCenter = new Vector2(432.5f, 17f);
    static readonly Vector2 EscArtSize = new Vector2(469f, 289f);
    const float EscFrontY = -97.5f;                                     // 에스컬레이터 앞 끝 (PSD y 715) = 이보다 위에 발이 있으면 가려짐
    static readonly Vector2 RideFoot = new Vector2(385f, -100f);        // 타기 시작 (계단 아래, 앞쪽 걷는 줄)
    static readonly Vector2 RideTop = new Vector2(525f, 119.5f);        // 다 올라간 곳 (계단 위)
    const float StepsSeconds = 4.2f;    // 계단이 아래 → 위로 가는 시간 (움직이는 계단 속도)
    const float RideSeconds = 3.0f;     // 휴대폰 아이가 올라가는 시간 (계단을 뛰어올라 계단보다 빠름)
    const float RideWalkSpeed = 110f;   // 오른쪽에서 에스컬레이터까지 걷는 속도
    const float EscFadeStart = 140f;    // 뒤쪽 줄 사람이 갈 수 있는 오른쪽 끝 기준 (에스컬레이터 왼쪽 난간 앞)

    RectTransform escalator, escRiders; // 가림 그림 묶음 · 타는 사람 층(가림 그림보다 위)
    float rideSpawnT;
    bool designEscalator;               // 디자인 승강장(에스컬레이터 있음)인지
    bool riderCaught;                   // 휴대폰 아이를 찾았는지 (찾으면 다시 나오지 않음)

    /// <summary>이 줄이 에스컬레이터 뒤쪽 줄인지 (디자인 승강장에서만)</summary>
    bool BehindEscalator(float lane) => designEscalator && lane > EscFrontY;

    /// <summary>사람 전체 투명도 (CanvasGroup)</summary>
    static void SetAlpha(Person p, float a)
    {
        var cg = p.rt.GetComponent<CanvasGroup>();
        if (cg == null) { if (a >= 1f) return; cg = p.rt.gameObject.AddComponent<CanvasGroup>(); }
        cg.alpha = a;
    }

    /// <summary>에스컬레이터 가림 그림을 만든다 (그림이 없어도 타기는 동작)</summary>
    void BuildEscalator()
    {
        designEscalator = true;
        // 묶음 사각형의 아래 끝 = 앞 끝(EscFrontY) → SortActors 가 이 높이로 앞뒤를 정한다
        float top = EscArtCenter.y + EscArtSize.y / 2f;
        escalator = UIKit.Rect(actors, "Escalator").Place(
            new Vector2(EscArtCenter.x, (top + EscFrontY) / 2f), new Vector2(EscArtSize.x, top - EscFrontY));
        var art = ArtLibrary.ByName(EscalatorArt); // 원래 크기(469×289) 그대로, 승강장 그림의 에스컬레이터와 정확히 겹치게
        if (art != null)
        {
            var img = UIKit.Img(escalator, Color.white, art, "EscalatorFront");
            img.rectTransform.Place(EscArtCenter - escalator.anchoredPosition, EscArtSize);
            // 그림 속 멈춰 있는 계단 위에 실제로 올라가는 계단을 덮어 그린다 (타는 사람 층보다 아래)
            var steps = UIKit.Rect(escalator, "MovingSteps").Place(EscArtCenter - escalator.anchoredPosition, EscArtSize);
            steps.gameObject.AddComponent<EscalatorSteps>().Setup((RideTop.y - RideFoot.y) / StepsSeconds);
        }
        else Debug.LogWarning("[G01] 에스컬레이터 가림 그림(" + EscalatorArt + ".png)이 그림 목록에 없습니다 — Unity 창을 눌러 가져오기를 끝내 주세요.");
        escRiders = UIKit.Rect(escalator, "Riders").Stretch();
    }

    /// <summary>휴대폰 아이 CH_6 등장: 화면 오른쪽 밖에서 에스컬레이터 아래로 걸어온다</summary>
    void SpawnRider()
    {
        var r = NewPerson(Kind.Ride, "CH_6", RideFoot.y);
        r.dir = -1;
        r.x = HalfW + r.h * 0.5f + 20f;
        r.speed = RideWalkSpeed;
        r.state = 0;
        Place(r);
    }

    /// <summary>매 프레임: 휴대폰 아이가 없으면(다 올라가 사라짐) 잠시 뒤 다시 오른쪽에서 (찾았으면 그만)</summary>
    void UpdateEscalator(float dt)
    {
        if (escalator == null || riderCaught || guideMode) return;
        foreach (var p in people) if (p.kind == Kind.Ride) { rideSpawnT = Random.Range(1.2f, 2.2f); return; }
        if ((rideSpawnT -= dt) > 0f) return;
        SpawnRider();
    }

    /// <summary>휴대폰 아이 움직이기: 0 오른쪽에서 걸어옴 → 1 에스컬레이터를 위험하게 타고 올라감 → 끝나면 false (사라짐)</summary>
    bool MoveRider(Person p, float dt)
    {
        if (p.escorted) return true;                              // 역무원과 함께 나감 (Move.cs MoveStaff — state 가 3 으로 바뀜)
        if (p.state == 0)
        {
            if (p.found) { Animate(p, dt, 0f); return true; }     // 찾음: 제자리에서 역무원을 기다림
            p.x = Mathf.MoveTowards(p.x, RideFoot.x, p.speed * dt);
            Animate(p, dt, 0.16f);
            Place(p);
            if (Mathf.Abs(p.x - RideFoot.x) < 0.5f)
            {
                p.state = 1;
                p.rideT = 0f;
                p.rt.SetParent(escRiders, false); // 가림 그림 위 층으로 (계단 위에 서 있는 모습)
                p.rideFeet = RideFoot;
            }
            return true;
        }

        // 타는 중 (찾아도 그대로 올라가 사라진다)
        p.rideT += dt;
        float k = Mathf.Clamp01(p.rideT / RideSeconds);
        Vector2 feet = Vector2.Lerp(RideFoot, RideTop, k);
        float scale = Mathf.Lerp(1f, 0.82f, k);  // 멀어질수록 조금 작게
        p.rideFeet = feet;
        p.rideScale = scale;
        p.rt.localScale = new Vector3(scale, scale, 1f);

        if (!p.found)
        {
            // 위험해 보이게: 계단을 깡충깡충 뛰어오름 + 몸을 좌우로 크게 흔듦 + 난간 쪽으로 기울어짐 (휴대폰만 보며)
            float t = p.rideT + p.phase;
            float hop = Mathf.Abs(Mathf.Sin(t * 11f)) * p.h * 0.08f;
            float lean = Mathf.Sin(t * 2.6f) * p.h * 0.10f;
            p.fig.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 5.5f) * 12f + Mathf.Sin(t * 2.6f) * 6f);
            p.fig.anchoredPosition = new Vector2(lean, hop);
        }
        else
        {
            p.fig.localRotation = Quaternion.identity;
            p.fig.anchoredPosition = Vector2.zero;
        }
        if (p.body != null) CharacterArt.Pose(p.body, CharacterArt.Right, 0);
        if (p.rig != null)                       // 계단 위쪽(오른쪽)을 보고, 찾기 전엔 다리를 빠르게 놀리며 뛰어오름
        {
            p.rig.Face(1);
            p.rig.walking = !p.found;
            p.rig.stepPeriod = 0.09f;
            p.rig.Step(dt);
        }

        // 장면 좌표 → 타는 사람 층(묶음) 좌표
        p.rt.anchoredPosition = feet + new Vector2(0, p.h * scale / 2f) - escalator.anchoredPosition;
        var cg = p.rt.GetComponent<CanvasGroup>();
        if (cg == null) cg = p.rt.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = k < 0.85f ? 1f : Mathf.InverseLerp(1f, 0.85f, k); // 위에 다다르면 서서히 사라짐
        return k < 1f;
    }
}

/// <summary>
/// 대합실 에스컬레이터의 움직이는 계단 (Game1_EscalatorFront.png 469×289 위에 겹쳐 그림, 이 오브젝트 = 그림과 같은 자리·크기).
///   1) 그림 속 계단 통로(평행사변형)를 얇은 가로 띠로 계단 색(회색)으로 덮어 멈춰 있는 계단을 가린다.
///   2) 그 위에 계단(노란 테두리 + 회색 발판 + 홈)을 일정한 간격으로 그리고, 아래 → 위로 경사를 따라 계속 올려 보낸다.
///      아래 바닥판에서 나오고 위 바닥판으로 들어가며, 끝에서는 살짝 납작해지며 사라진다.
///   속도 = 타는 사람이 올라가는 세로 속도와 같게 (타는 사람이 계단에 서서 같이 올라가는 것처럼).
/// 좌표: 그림 픽셀 (왼쪽 위 0,0 · 아래로 +). 그림을 잰 값 — 맨 아래 계단 y224 x118~190, 맨 위 y44 x295~345, 간격 약 22.5.
/// </summary>
public class EscalatorSteps : MonoBehaviour
{
    const float W = 469f, H = 289f;
    const float Bottom = 232f, Top = 38f;          // 계단이 보이는 세로 범위 (아래 바닥판 ~ 위 바닥판)
    const float Pitch = 22.5f;                      // 계단 간격 (세로)
    const float FaceH = 17f, NoseH = 5f;            // 발판 높이 · 노란 테두리 높이
    static readonly Color Gray = Pal.Hex("6F6E70"), Face = Pal.Hex("7A797C"), Groove = Pal.Hex("5E5D60"), Nose = Pal.Hex("FFE055");

    float speed;                                    // 그림 px/초 (세로)
    RectTransform[] steps;
    UnityEngine.UI.Image[] noses, faces;
    RectTransform[][] grooves;

    // 통로의 왼쪽·오른쪽 끝 (그림 y 에서) — 그림의 계단 색 영역을 줄마다 재서 맞춘 값
    static float LeftX(float y) => 125f + (212f - y) * 0.98f;
    // 오른쪽: 계단 끝 직선, 단 아래쪽(y>166)은 오른쪽 손잡이가 계단 앞을 지나가므로 손잡이 안쪽까지만 (손잡이를 덮지 않게)
    static readonly Vector2[] RailEdge =
        { new Vector2(166, 252), new Vector2(172, 237), new Vector2(180, 214), new Vector2(188, 205), new Vector2(196, 200), new Vector2(204, 193), new Vector2(212, 189), new Vector2(240, 185) };
    static float RightX(float y)
    {
        float stepEdge = 361f - (y - 44f) * 0.867f;
        if (y <= RailEdge[0].x) return stepEdge;
        for (int i = 1; i < RailEdge.Length; i++)
            if (y <= RailEdge[i].x)
                return Mathf.Min(stepEdge, Mathf.Lerp(RailEdge[i - 1].y, RailEdge[i].y, (y - RailEdge[i - 1].x) / (RailEdge[i].x - RailEdge[i - 1].x)));
        return Mathf.Min(stepEdge, RailEdge[RailEdge.Length - 1].y);
    }
    static Vector2 P(float x, float y) => new Vector2(x - W / 2f, H / 2f - y);    // 그림 px → 이 오브젝트 안 좌표

    public void Setup(float riseSpeed)
    {
        speed = Mathf.Max(10f, riseSpeed);
        var rt = (RectTransform)transform;

        // 1) 그림 속 계단 가리기: 3px 가로 띠를 쌓아 평행사변형 통로를 회색으로
        for (float y = Top; y < Bottom + 3f; y += 3f)
        {
            float l = LeftX(y + 1.5f) - 2f, r = RightX(y + 1.5f) + 1f;
            var band = UIKit.Img(rt, Gray, null, "Channel");
            band.raycastTarget = false;
            band.rectTransform.Place(P((l + r) / 2f, y + 1.5f), new Vector2(r - l, 3.4f));
        }

        // 2) 움직이는 계단들
        int n = Mathf.CeilToInt((Bottom - Top) / Pitch) + 2;
        steps = new RectTransform[n];
        noses = new UnityEngine.UI.Image[n];
        faces = new UnityEngine.UI.Image[n];
        grooves = new RectTransform[n][];
        for (int i = 0; i < n; i++)
        {
            steps[i] = UIKit.Rect(rt, "Step").Place(Vector2.zero, new Vector2(80, FaceH + NoseH));
            faces[i] = UIKit.Img(steps[i], Face, null, "Face");
            noses[i] = UIKit.Img(steps[i], Nose, null, "Nose");
            grooves[i] = new RectTransform[4];
            for (int g = 0; g < grooves[i].Length; g++)
            {
                var gr = UIKit.Img(steps[i], Groove, null, "Groove");
                grooves[i][g] = gr.rectTransform;
            }
            foreach (var gfx in steps[i].GetComponentsInChildren<UnityEngine.UI.Graphic>()) gfx.raycastTarget = false;
        }
        Update();
    }

    void Update()
    {
        if (steps == null) return;
        float off = Mathf.Repeat(Time.unscaledTime * speed, Pitch);
        for (int i = 0; i < steps.Length; i++)
        {
            // 노란 테두리의 세로 위치 (아래에서 나와 위로)
            float y = Bottom - FaceH + 4f - (i * Pitch + off);
            // 끝에서 납작해지기: 아래는 바닥판 위로 올라오며, 위는 바닥판 밑으로 들어가며
            float faceH = Mathf.Min(FaceH, Bottom - (y + NoseH));
            float noseH = NoseH;
            if (y < Top + 6f) { float k = Mathf.Clamp01((y - Top) / 6f); noseH *= k; faceH *= k; }
            bool visible = y + NoseH > Top && faceH > 0.5f && y < Bottom;
            steps[i].gameObject.SetActive(visible);
            if (!visible) continue;

            float midY = y + (noseH + faceH) / 2f;
            float l = LeftX(midY), r = RightX(midY), w = r - l;
            steps[i].anchoredPosition = P((l + r) / 2f, midY);
            steps[i].sizeDelta = new Vector2(w, noseH + faceH);
            float top = (noseH + faceH) / 2f;
            noses[i].rectTransform.Place(new Vector2(0, top - noseH / 2f), new Vector2(w, noseH));
            faces[i].rectTransform.Place(new Vector2(0, top - noseH - faceH / 2f), new Vector2(w, faceH));
            for (int g = 0; g < grooves[i].Length; g++)   // 발판의 세로 홈 (경사 따라 살짝 기울어 보이게 간격만)
                grooves[i][g].Place(new Vector2(-w / 2f + w * (g + 1) / (grooves[i].Length + 1), top - noseH - faceH / 2f), new Vector2(1.6f, faceH * 0.7f));
        }
    }
}