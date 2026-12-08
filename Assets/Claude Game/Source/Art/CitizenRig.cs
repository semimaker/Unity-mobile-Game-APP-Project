using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// CitizenRig — 부위별 레이어로 조립한 시민 캐릭터(CH_n)를 걷는 방향에 맞춰 움직이게 한다.
//
//   · 방향: 가는 쪽을 보도록 그림 전체를 좌우로 뒤집는다 (Face). natural = 그림이 원래 보는 쪽 (+1 오른쪽 · −1 왼쪽 · 0 뒤집지 않음)
//   · 걷기: 다리는 엉덩이, 팔은 어깨를 축으로 앞뒤로 흔든다 (같은 쪽 팔·다리는 반대로). 발 레이어는 그쪽 다리와 함께.
//   · 얼굴: 머리(얼굴·눈·입·앞머리 등)가 목을 축으로 걸음마다 끄덕이고, 걸을 땐 가는 쪽으로 살짝 숙인다. 서 있으면 천천히 갸웃.
//   · 눈 깜빡임: _Eye_Close 레이어가 있으면 가끔 눈을 감았다 뜬다.
//   · 한 그림에 두 사람(CH_2 엄마·아이)이면 사람마다 따로 축을 잡는다 (레이어 이름 CH_2 / CH_2-1).
//   · 무언가를 잡고 있는 팔(캐리어·가방끈·휴대폰·손잡은 엄마와 아이)은 조금만 흔든다.
//
//   쓰는 법
//     var rig = CitizenRig.Attach(fig, natural);   // fig = CharacterArt.BuildCitizen 처럼 "Art" 자식이 있는 그림
//     rig.Face(dir); rig.walking = true; rig.stepPeriod = 0.16f; rig.Step(dt);   // 게임이 매 프레임 직접 (멈춤 창이 열리면 같이 멈춤)
//     또는 rig.auto = true → 스스로 매 프레임 Step (walking 만 켜고 끄면 됨)
// ─────────────────────────────────────────────────────────────────────────────
public class CitizenRig : MonoBehaviour
{
    enum Part { Body, Arm, Leg, Head, Item }

    class Bone
    {
        public RectTransform rt;
        public Vector2 rest;           // 처음 자리 (Art 안 좌표)
        public Vector2 joint;          // 도는 축 (어깨 · 엉덩이 · 목)
        public Part part;
        public float amp;              // 흔드는 각도 (도)
        public float sign;             // 흔드는 방향 (+1/−1 — 왼쪽·오른쪽이 반대로)
        public string person;
        public int side;
        // 몸 그림에서 잘라 낸 팔 (SplitArm)
        public bool split;
        public float fold, foldNow;    // 접는 각도 (목표 · 지금)
        public Vector2 hand;           // 손 자리 (Art 안 좌표, 처음 자세)
        public Bone carry;             // 이 손이 든 물건 (손을 따라 움직임)
    }

    /// <summary>몸 그림에 붙어 그려진 팔 하나 (SplitArm 에 넘김). 좌표는 몸 레이어 그림의 px (왼쪽 위가 0).</summary>
    public struct BakedArm
    {
        public Vector2[] poly;   // 팔을 둘러싼 다각형
        public Vector2 joint;    // 어깨 (도는 축)
        public float fold;       // 몸 쪽으로 접는 각도 (도, +면 반시계)
        public float swing;      // 걸을 때 흔드는 각도 (도, 부호 = 방향)
        public Vector2 hand;     // 손 자리 (carry 가 이 점을 따라감)
        public bool behind;      // 몸 뒤에 그림 (뒤쪽 팔)
        public string carry;     // 이 손이 든 레이어 이름이 끝나는 말 (예: "_Bag") — 없으면 null
    }

    public bool auto;                  // true 면 스스로 매 프레임 Step
    public bool walking;               // 걷는 중인지
    public float stepPeriod = 0.17f;   // 한 걸음 시간 (짧을수록 빠르게)
    public int natural = 1;            // 그림이 원래 보는 쪽 (+1 오른쪽 · −1 왼쪽 · 0 뒤집지 않음)
    public float stride = 1f;          // 보폭 (1 = 기본, 작을수록 종종걸음)
    public float legGather;            // 다리를 몸 아래로 모으는 각도 (도) — 뛰는 자세로 그린 그림(CH_8)을 걷는 자세로
    public float lean;                 // 몸 전체를 뒤로 세우는 각도 (도, +면 가는 쪽 반대로 젖힘) — 앞으로 숙인 그림을 똑바로

    const float LegAmp = 18f, ArmAmp = 20f, HoldAmp = 5f;

    readonly List<Bone> bones = new List<Bone>();
    readonly List<GameObject> eyesOpen = new List<GameObject>(), eyesClosed = new List<GameObject>();
    float phase, walkBlend, idleT, blinkLeft, blinkClosed, gatherNow, leanNow;

    /// <summary>그림 안에서 얼굴이 향한 쪽 (+1 오른쪽 · −1 왼쪽, 정면이면 +1)</summary>
    float Forward => natural < 0 ? -1f : 1f;

    /// <summary>현재 걸음 위상 (0~2π 반복) — 몸 통통 튀기를 걸음에 맞출 때</summary>
    public float Phase => phase;

    /// <summary>그림(fig, 자식 "Art" 안에 부위 레이어)에 움직임을 붙인다. Art 가 없으면 null.</summary>
    public static CitizenRig Attach(RectTransform fig, int natural = 1, bool auto = false)
    {
        if (fig == null) return null;
        var art = fig.Find("Art") as RectTransform;
        if (art == null) return null;
        var rig = fig.gameObject.AddComponent<CitizenRig>();
        rig.natural = natural;
        rig.auto = auto;
        rig.Setup(art);
        return rig;
    }

    /// <summary>dir 쪽(+1 오른쪽 · −1 왼쪽)을 보게 그림 전체를 뒤집는다</summary>
    public void Face(int dir)
    {
        if (natural == 0 || dir == 0) return;
        var s = transform.localScale;
        s.x = Mathf.Abs(s.x) * (dir * natural > 0 ? 1f : -1f);
        transform.localScale = s;
    }

    static readonly Regex PersonKey = new Regex(@"^ch_\d+(-\d+)?", RegexOptions.IgnoreCase);

    static Part Classify(string n)
    {
        n = n.ToLowerInvariant();
        if (n.Contains("phone")) return Part.Item;
        if (n.Contains("arm") || n.Contains("hand")) return Part.Arm;
        if (n.Contains("leg") || n.Contains("foot")) return Part.Leg;
        if (n.Contains("head") || n.Contains("face") || n.Contains("eye") || n.Contains("brow") || n.Contains("mouth")
            || n.Contains("hair") || n.Contains("cheek") || n.Contains("nose")) return Part.Head;
        return Part.Body;              // 몸 · 가방 · 캐리어 (그대로)
    }

    void Setup(RectTransform art)
    {
        var all = new List<Bone>();
        foreach (RectTransform c in art)
        {
            if (c.GetComponent<Image>() == null) continue;
            string n = c.name;
            var m = PersonKey.Match(n);
            all.Add(new Bone { rt = c, rest = c.anchoredPosition, part = Classify(n), person = m.Success ? m.Value.ToLowerInvariant() : "" });
            string ln = n.ToLowerInvariant();
            if (ln.Contains("eye_close")) eyesClosed.Add(c.gameObject);
            else if (ln.Contains("eye") && !ln.Contains("brow")) eyesOpen.Add(c.gameObject);
        }
        // 캐리어를 밀거나 가방(끈)을 잡고 있는 그림 (CH_4 · CH_7 · CH_8) → 팔을 조금만 흔들어 손이 떨어져 보이지 않게
        bool holdsCase = all.Exists(b => { var n = b.rt.name.ToLowerInvariant(); return n.Contains("suitcase") || n.Contains("bag"); });
        bool twoPeople = all.Exists(b => b.person.Contains("-"));   // 손을 잡은 두 사람 (CH_2 엄마와 아이)

        // 사람마다 몸 · 머리 범위
        var bodyRect = new Dictionary<string, Rect>();
        var headRect = new Dictionary<string, Rect>();
        foreach (var b in all)
        {
            var r = RectOf(b);
            if (b.part == Part.Head) Grow(headRect, b.person, r);
            if (b.rt.name.ToLowerInvariant().Contains("body")) Grow(bodyRect, b.person, r);
        }
        foreach (var b in all) if (!bodyRect.ContainsKey(b.person)) Grow(bodyRect, b.person, RectOf(b)); // 몸 레이어가 없으면 전체

        // 축 잡기
        var legJoint = new Dictionary<(string, int), Vector2>();
        foreach (var b in all)
        {
            var r = RectOf(b);
            var body = bodyRect[b.person];
            b.side = Mathf.Abs(r.center.x - body.center.x) < r.width * 0.15f ? 0 : (r.center.x < body.center.x ? -1 : 1);
            switch (b.part)
            {
                case Part.Leg when !b.rt.name.ToLowerInvariant().Contains("foot"):
                    b.joint = new Vector2(r.center.x, r.yMax - Mathf.Min(r.width, r.height) * 0.15f);
                    b.amp = b.side == 0 ? 0f : LegAmp;
                    b.sign = b.side;
                    legJoint[(b.person, b.side)] = b.joint;
                    break;
                case Part.Arm:
                    bool across = r.width > r.height * 1.3f;   // 옆으로 뻗은 팔: 몸 쪽 끝이 어깨
                    float jx = Mathf.Clamp(body.center.x, r.xMin + 4f, r.xMax - 4f);
                    b.joint = across ? new Vector2(jx, r.center.y) : new Vector2(jx, r.yMax - Mathf.Min(r.width, r.height) * 0.25f);
                    b.amp = holdsCase || twoPeople ? HoldAmp : ArmAmp;
                    b.sign = b.side == 0 ? 1f : -b.side;      // 같은 쪽 다리와 반대로
                    break;
                case Part.Head:
                    var h = headRect.TryGetValue(b.person, out var hr) ? hr : r;
                    b.joint = new Vector2(h.center.x, h.yMin + h.height * 0.08f);
                    break;
            }
            bones.Add(b);
        }
        // 다리가 둘인 사람: 몸 가운데와 가까워 한쪽이 '가운데'로 잡혀도(CH_8 앞다리) 둘을 서로 견주어 왼쪽·오른쪽을 정한다
        var legsOf = new Dictionary<string, List<Bone>>();
        foreach (var b in bones)
            if (b.part == Part.Leg && !b.rt.name.ToLowerInvariant().Contains("foot"))
            {
                if (!legsOf.TryGetValue(b.person, out var l)) legsOf[b.person] = l = new List<Bone>();
                l.Add(b);
            }
        foreach (var l in legsOf.Values)
        {
            if (l.Count != 2) continue;
            if (l[0].rest.x > l[1].rest.x) { var t = l[0]; l[0] = l[1]; l[1] = t; }
            for (int i = 0; i < 2; i++)
            {
                var b = l[i];
                b.side = i == 0 ? -1 : 1;
                b.amp = LegAmp;
                b.sign = b.side;
                legJoint[(b.person, b.side)] = b.joint;
            }
        }
        // 발: 가장 가까운 다리와 같은 축 / 휴대폰: 가장 가까운 팔을 따라감 (그 팔은 조금만 흔듦)
        foreach (var b in bones)
        {
            if (b.part == Part.Leg && b.rt.name.ToLowerInvariant().Contains("foot"))
            {
                Bone leg = null;
                if (legsOf.TryGetValue(b.person, out var l))
                    foreach (var c in l)
                        if (leg == null || (c.rest - b.rest).sqrMagnitude < (leg.rest - b.rest).sqrMagnitude) leg = c;
                if (leg != null) { b.side = leg.side; b.joint = leg.joint; }
                else b.joint = legJoint.TryGetValue((b.person, b.side), out var j) ? j : new Vector2(b.rest.x, RectOf(b).yMax);
                b.amp = b.side == 0 ? 0f : LegAmp;
                b.sign = b.side;
            }
            if (b.part == Part.Item)
            {
                Bone arm = null;
                foreach (var a in bones)
                    if (a.part == Part.Arm && (arm == null || (a.rest - b.rest).sqrMagnitude < (arm.rest - b.rest).sqrMagnitude)) arm = a;
                if (arm == null) { b.part = Part.Body; continue; }
                arm.amp = HoldAmp;
                b.part = Part.Arm;
                b.joint = arm.joint;
                b.sign = arm.sign;
                b.amp = arm.amp;
                b.side = arm.side;
            }
        }
        blinkLeft = Random.Range(1.5f, 4f);
        SetEyes(false);
    }

    /// <summary>
    /// 팔이 몸 그림에 같이 그려진 캐릭터(CH_8 — 뛰는 자세로 팔을 크게 벌림)에서 팔을 잘라 내 따로 움직이게 한다.
    /// 팔은 fold 만큼 몸 쪽으로 천천히 접히고, 걸을 땐 swing 만큼 흔든다. 들고 있는 물건(carry)은 손을 따라간다.
    /// 텍스처가 읽기 불가여도 되도록 RenderTexture 로 복사해서 자른다. 한 번만 부르면 됨 (두 번째부터는 접는 각도만 바꿈).
    /// </summary>
    public bool SplitArm(string bodySuffix, params BakedArm[] arms)
    {
        var body = bones.Find(b => b.rt != null && b.rt.name.EndsWith(bodySuffix));
        if (body == null || arms == null || arms.Length == 0) return false;
        var img = body.rt.GetComponent<Image>();
        if (img == null || img.sprite == null) return false;
        if (bones.Exists(b => b.split)) // 이미 잘라 둠 → 각도만
        {
            int k = 0;
            foreach (var b in bones) if (b.split && k < arms.Length) { b.fold = arms[k].fold; b.amp = Mathf.Abs(arms[k].swing); b.sign = Mathf.Sign(arms[k].swing); k++; }
            return true;
        }
        try
        {
            var src = img.sprite;
            var tex = src.texture;
            var rect = src.textureRect;
            int tw = tex.width, th = tex.height;
            var rtex = RenderTexture.GetTemporary(tw, th, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rtex);
            var prev = RenderTexture.active;
            RenderTexture.active = rtex;
            int w = Mathf.RoundToInt(rect.width), h = Mathf.RoundToInt(rect.height);
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(rect.x, rect.y, w, h), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rtex);

            var size = body.rt.sizeDelta;
            float sx = w / Mathf.Max(1f, size.x), sy = h / Mathf.Max(1f, size.y);
            var px = copy.GetPixels32();
            var rest = (Color32[])px.Clone();
            Vector2 ToArt(Vector2 p) => body.rest + new Vector2(p.x - size.x / 2f, size.y / 2f - p.y);

            var parent = body.rt.parent;
            foreach (var a in arms)
            {
                // 다각형 안 픽셀만 남긴 팔 그림 (텍스처는 아래가 0)
                var armPx = new Color32[px.Length];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (!Inside(a.poly, new Vector2((x + 0.5f) / sx, (h - 1 - y + 0.5f) / sy))) continue;
                        int i = y * w + x;
                        armPx[i] = px[i];
                        rest[i] = new Color32(0, 0, 0, 0);
                    }
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(armPx);
                t.Apply();
                var spr = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
                spr.name = src.name + "_Arm";

                var arm = new GameObject(body.rt.name + (a.behind ? "_ArmBack" : "_ArmFront"), typeof(RectTransform), typeof(Image));
                var art = (RectTransform)arm.transform;
                art.SetParent(parent, false);
                art.anchorMin = body.rt.anchorMin; art.anchorMax = body.rt.anchorMax; art.pivot = body.rt.pivot;
                art.sizeDelta = size;
                art.anchoredPosition = body.rest;
                var ai = arm.GetComponent<Image>();
                ai.sprite = spr;
                ai.color = img.color;
                ai.raycastTarget = false;
                // 뒤쪽 팔은 몸 바로 뒤(가방·다리보다는 앞), 앞쪽 팔은 몸 바로 앞
                art.SetSiblingIndex(body.rt.GetSiblingIndex() + (a.behind ? 0 : 1));

                Bone carry = null;
                if (!string.IsNullOrEmpty(a.carry)) carry = bones.Find(b => b.rt != null && b.rt.name.EndsWith(a.carry));
                bones.Add(new Bone
                {
                    rt = art, rest = body.rest, part = Part.Arm, person = body.person, split = true,
                    joint = ToArt(a.joint), hand = ToArt(a.hand), fold = a.fold,
                    amp = Mathf.Abs(a.swing), sign = Mathf.Sign(a.swing), carry = carry,
                });
            }
            copy.SetPixels32(rest);
            copy.Apply();
            var bodySpr = Sprite.Create(copy, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            bodySpr.name = src.name + "_NoArms";
            img.sprite = bodySpr;
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[CitizenRig] 몸 그림에서 팔을 잘라 내지 못했어요: " + e.Message);
            return false;
        }
    }

    /// <summary>점이 다각형 안인지 (짝홀 규칙)</summary>
    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            var a = poly[i]; var b = poly[j];
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
        }
        return inside;
    }

    static Rect RectOf(Bone b)
    {
        var s = b.rt.sizeDelta;
        return new Rect(b.rest - s / 2f, s);
    }

    static void Grow(Dictionary<string, Rect> d, string key, Rect r)
    {
        if (!d.TryGetValue(key, out var o)) { d[key] = r; return; }
        d[key] = Rect.MinMaxRect(Mathf.Min(o.xMin, r.xMin), Mathf.Min(o.yMin, r.yMin), Mathf.Max(o.xMax, r.xMax), Mathf.Max(o.yMax, r.yMax));
    }

    void Update()
    {
        if (auto) Step(Time.unscaledDeltaTime);
    }

    /// <summary>한 프레임 움직임 (걷기 · 서 있기 · 눈 깜빡임)</summary>
    public void Step(float dt)
    {
        walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1f : 0f, dt * 6f);
        if (walking) phase = Mathf.Repeat(phase + dt * Mathf.PI / Mathf.Max(0.05f, stepPeriod), Mathf.PI * 2f);
        else if (walkBlend <= 0f) phase = 0f;
        idleT += dt;
        gatherNow = Mathf.MoveTowards(gatherNow, legGather, dt * 90f);
        float leanGoal = lean;
        if (!Mathf.Approximately(leanNow, leanGoal) || leanGoal != 0f)
        {
            leanNow = Mathf.MoveTowards(leanNow, leanGoal, dt * 30f);
            // 얼굴이 오른쪽을 보면 +각도(반시계) = 뒤로 젖힘. 좌우로 뒤집혀 있으면(왼쪽을 봄) 반대로 돌려야 뒤로 젖혀진다.
            transform.localRotation = Quaternion.Euler(0, 0, leanNow * Forward * Mathf.Sign(transform.localScale.x));
        }
        float s = Mathf.Sin(phase);

        foreach (var b in bones)
        {
            if (b.rt == null) continue;
            float angle;
            switch (b.part)
            {
                case Part.Leg:
                    angle = b.amp * b.sign * s * walkBlend * stride - b.side * gatherNow; // 모으기: 뒤쪽 다리는 앞으로, 앞쪽 다리는 뒤로
                    break;
                case Part.Arm when b.split:
                {
                    // 잘라 낸 팔: 몸 쪽으로 천천히 접고 걸음에 맞춰 조금 흔듦 · 든 물건은 손을 따라감
                    b.foldNow = Mathf.MoveTowards(b.foldNow, b.fold, dt * 80f);
                    angle = b.foldNow + b.amp * b.sign * s * walkBlend;
                    var qa = Quaternion.Euler(0, 0, angle);
                    if (b.carry != null && b.carry.rt != null)
                        b.carry.rt.anchoredPosition = b.carry.rest + (b.joint + (Vector2)(qa * (b.hand - b.joint)) - b.hand);
                    break;
                }
                case Part.Arm:
                    angle = b.amp * b.sign * s * walkBlend;
                    break;
                case Part.Head:
                    // 걸을 땐 얼굴이 향한 쪽(그림이 원래 보는 쪽)으로 살짝 숙이고 걸음마다 끄덕 · 서 있으면 천천히 갸웃
                    angle = walkBlend * (-3f * Forward + Mathf.Sin(phase * 2f) * 2f) + (1f - walkBlend) * Mathf.Sin(idleT * 1.3f) * 2.5f;
                    break;
                default:
                    continue;
            }
            var q = Quaternion.Euler(0, 0, angle);
            b.rt.anchoredPosition = b.joint + (Vector2)(q * (b.rest - b.joint));
            b.rt.localRotation = q;
        }

        // 눈 깜빡임
        if (eyesClosed.Count > 0)
        {
            if (blinkClosed > 0f)
            {
                blinkClosed -= dt;
                if (blinkClosed <= 0f) { SetEyes(false); blinkLeft = Random.Range(2.2f, 4.5f); }
            }
            else if ((blinkLeft -= dt) <= 0f) { SetEyes(true); blinkClosed = 0.13f; }
        }
    }

    void SetEyes(bool closed)
    {
        if (eyesClosed.Count == 0) return;
        foreach (var e in eyesOpen) if (e != null) e.SetActive(!closed);
        foreach (var e in eyesClosed) if (e != null) e.SetActive(closed);
    }
}
