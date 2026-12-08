using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// G01 — 디자인 승강장 오른쪽의 에스컬레이터 (디자인 맵을 쓸 때만).
///   1) 가림: 에스컬레이터만 오려 낸 그림(Game1_EscalatorFront.png)을 사람들 사이 깊이에 끼운다.
///      → 에스컬레이터보다 뒤(위쪽 줄)를 지나는 사람은 계단·옆판에 가려지고, 유리 너머로는 흐릿하게 보인다.
///      → 앞쪽 줄 사람은 그 위로 지나간다. (그림은 bg_Map 에서 오려 낸 것 — 승강장 그림이 바뀌면 다시 오려야 함)
///   2) 타기: 가끔 한 명씩 왼쪽에서 걸어와 에스컬레이터 앞에 서서, 계단을 따라 올라가 위에서 사라진다 (안전한 행동).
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
    const float RideSeconds = 4.2f;

    RectTransform escalator, escRiders; // 가림 그림 묶음 · 타는 사람 층(가림 그림보다 위)
    float rideSpawnT = 4f;
    bool designEscalator;               // 디자인 승강장(에스컬레이터 있음)인지

    // 뒤쪽 줄(발이 EscFrontY 보다 위)은 에스컬레이터 뒤를 지나게 되므로, 그 앞에서 서서히 사라진다.
    const float EscFadeStart = 140f;    // 여기서부터 투명해지기 시작 (장면 x)
    const float EscFadeEnd = 230f;      // 여기서 완전히 사라짐 (= 에스컬레이터 왼쪽 난간 앞)

    /// <summary>이 줄이 에스컬레이터 뒤쪽 줄인지 (디자인 승강장에서만)</summary>
    bool BehindEscalator(float lane) => designEscalator && lane > EscFrontY;

    /// <summary>뒤쪽 줄 사람의 보이는 정도: 에스컬레이터 쪽으로 갈수록 1 → 0</summary>
    float EscalatorFade(Person p) => BehindEscalator(p.lane) ? 1f - Mathf.InverseLerp(EscFadeStart, EscFadeEnd, p.x) : 1f;

    /// <summary>사람 전체 투명도 (CanvasGroup)</summary>
    static void SetAlpha(Person p, float a)
    {
        var cg = p.rt.GetComponent<CanvasGroup>();
        if (cg == null) { if (a >= 1f) return; cg = p.rt.gameObject.AddComponent<CanvasGroup>(); }
        cg.alpha = a;
    }

    /// <summary>
    /// 새로 나온 사람 자리 조정: 뒤쪽 줄에서 왼쪽으로 걷는 사람은 화면 오른쪽 끝이 아니라
    /// 에스컬레이터 앞(투명한 상태)에서 나와 서서히 나타난다. 멈출 자리는 에스컬레이터 앞을 피한다.
    /// </summary>
    void FitToEscalator(Person p)
    {
        if (!BehindEscalator(p.lane)) return;
        if (p.dir < 0) p.x = EscFadeEnd;
        if (p.stopX > EscFadeStart - 60f) p.stopX = Random.Range(-HalfW + 200f, EscFadeStart - 60f);
        SetAlpha(p, EscalatorFade(p));
    }

    /// <summary>
    /// 매 프레임(MovePerson 끝): 뒤쪽 줄 사람의 투명도를 맞추고, 오른쪽으로 걸어 에스컬레이터 앞에서 다 사라졌으면 false (삭제).
    /// </summary>
    bool FadeNearEscalator(Person p)
    {
        if (!BehindEscalator(p.lane) || p.found) return true;
        float a = EscalatorFade(p);
        SetAlpha(p, a);
        return !(a <= 0f && p.dir > 0);
    }

    /// <summary>에스컬레이터 가림 그림을 만든다 (그림이 없으면 아무것도 안 함 → 타는 사람도 나오지 않음)</summary>
    void BuildEscalator()
    {
        designEscalator = true; // 오려 낸 그림이 없어도 뒤쪽 줄 사라지기·타기는 동작
        // 묶음 사각형의 아래 끝 = 앞 끝(EscFrontY) → SortActors 가 이 높이로 앞뒤를 정한다
        float top = EscArtCenter.y + EscArtSize.y / 2f;
        escalator = UIKit.Rect(actors, "Escalator").Place(
            new Vector2(EscArtCenter.x, (top + EscFrontY) / 2f), new Vector2(EscArtSize.x, top - EscFrontY));
        var art = ArtLibrary.ByName(EscalatorArt); // 원래 크기(469×289) 그대로, 승강장 그림의 에스컬레이터와 정확히 겹치게
        if (art != null)
        {
            var img = UIKit.Img(escalator, Color.white, art, "EscalatorFront");
            img.rectTransform.Place(EscArtCenter - escalator.anchoredPosition, EscArtSize);
        }
        else Debug.LogWarning("[G01] 에스컬레이터 가림 그림(" + EscalatorArt + ".png)이 그림 목록에 없습니다 — Unity 창을 눌러 가져오기를 끝내 주세요.");
        escRiders = UIKit.Rect(escalator, "Riders").Stretch();
    }

    /// <summary>매 프레임: 타는 사람이 없으면 가끔 한 명 보낸다</summary>
    void UpdateEscalator(float dt)
    {
        if (escalator == null) return;
        foreach (var p in people) if (p.kind == Kind.Ride) return; // 한 번에 한 명
        if ((rideSpawnT -= dt) > 0f) return;
        rideSpawnT = Random.Range(6f, 10f);
        var r = NewPerson(Kind.Ride, RideFoot.y, Random.value < 0.25f);
        r.dir = 1;                               // 왼쪽에서 걸어와 오른쪽 에스컬레이터로
        r.x = -(HalfW + 90);
        r.speed = Random.Range(85f, 110f);
        r.stopX = RideFoot.x;
    }

    /// <summary>타는 사람 움직이기: 0 걸어감 → 1 에스컬레이터를 타고 올라감 → 끝나면 false (사라짐)</summary>
    bool MoveRider(Person p, float dt)
    {
        if (p.state == 0)
        {
            p.x = Mathf.MoveTowards(p.x, p.stopX, p.speed * dt);
            Animate(p, dt, 0.16f);
            Place(p);
            if (Mathf.Abs(p.x - p.stopX) < 0.5f)
            {
                p.state = 1;
                p.waitLeft = 0f;                 // 탄 시간
                p.rt.SetParent(escRiders, false); // 가림 그림 위 층으로 (계단 위에 서 있는 모습)
            }
            return true;
        }
        p.waitLeft += dt;
        float k = Mathf.Clamp01(p.waitLeft / RideSeconds);
        Vector2 feet = Vector2.Lerp(RideFoot, RideTop, Mathf.SmoothStep(0f, 1f, k));
        float scale = Mathf.Lerp(1f, 0.82f, k);  // 멀어질수록 조금 작게
        p.rt.localScale = new Vector3(scale, scale, 1f);
        if (p.body != null) CharacterArt.Pose(p.body, CharacterArt.Right, 0); // 계단 위에서는 오른쪽(위)을 보고 가만히 서 있음
        // 장면 좌표 → 타는 사람 층(묶음) 좌표
        p.rt.anchoredPosition = feet + new Vector2(0, p.h * scale / 2f) - escalator.anchoredPosition;
        var cg = p.rt.GetComponent<CanvasGroup>();
        if (cg == null) cg = p.rt.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = k < 0.85f ? 1f : Mathf.InverseLerp(1f, 0.85f, k); // 위에 다다르면 서서히 사라짐
        return k < 1f;
    }
}
