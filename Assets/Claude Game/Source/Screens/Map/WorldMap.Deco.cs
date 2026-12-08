using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WorldMap — 지도를 살아 있게 만드는 장식 (디자인 지도 전용). 움직임은 MapDeco 가 맡는다.
///   - 나무·덤불·꽃: 지도 그림에서 하나씩 오려 낸 그림(Game/Main Page/MapDeco/Map_Deco_*.png)을 제자리에 올린다.
///     원래 자리는 메움판(Map_DecoPatch.png)으로 배경색을 칠해 두어, 흔들려도 그림이 두 겹으로 보이지 않는다.
///     → 평소 살랑살랑, 열차가 지나가면 바람에 흔들리고, 누르면 통통 튀며 잎·꽃잎이 날린다.
///   - 꽃 더 심기: 원래 데이지 그림을 풀밭 여러 곳에 색을 바꿔 더 심는다 (ExtraFlowerPx).
///   - 가로등: 가끔 불이 깜빡이며 켜졌다가 잠시 뒤 꺼진다.
///   - 응급벨(사이렌): 구급차 경광등처럼 붉은 빛줄기가 빙글빙글 돌며 번쩍인다 (해결한 장소는 사이렌과 함께 꺼짐).
/// 오려 낸 그림은 지도 그림(img_Map)에서 만든 것 — 지도 그림이 바뀌면 다시 오려야 한다 (README 참고).
/// </summary>
public partial class WorldMap
{
    // 오려 낸 식물: 이름, 그림 자리(PSD x, y, 너비, 높이), 흔들림 기준점(밑동, PSD)
    static readonly (string name, float x, float y, float w, float h, float bx, float by)[] PlantPx =
    {
        ("Tree1", 612, 160, 96, 120, 660, 275), ("Tree2", 936, 150, 140, 152, 1006, 298), ("Tree3", 1371, 418, 83, 94, 1413, 508),
        ("Tree4", 251, 704, 93, 106, 297, 809), ("Tree5", 793, 824, 99, 112, 842, 932), ("Tree6", 1343, 636, 93, 111, 1389, 742),
        ("Bush1", 360, 178, 118, 59, 419, 235), ("Bush2", 554, 182, 60, 55, 584, 235), ("Bush3", 468, 253, 124, 63, 530, 314),
        ("Bush4", 1224, 182, 140, 62, 1294, 242), ("Bush5", 1074, 650, 98, 51, 1123, 700), ("Bush6", 1011, 850, 93, 49, 1057, 897),
        ("Bush7", 1102, 870, 107, 56, 1155, 924),
        ("Flower1", 331, 236, 52, 52, 357, 284), ("Flower2", 1132, 671, 52, 52, 1158, 716), ("Flower3", 918, 851, 52, 52, 944, 898),
    };
    /// <summary>더 심는 꽃 자리 (PSD, 꽃 가운데) — 풀밭만 골라 둔 곳</summary>
    static readonly Vector2[] ExtraFlowerPx =
    {
        new(930, 690), new(900, 270), new(1050, 300), new(510, 180), new(750, 150), new(1350, 755), new(1290, 900),
        new(1230, 270), new(990, 120), new(270, 870), new(210, 690), new(210, 330), new(180, 480), new(630, 300),
    };
    /// <summary>더 심는 꽃 색 (흰 데이지에 곱함): 흰색 · 분홍 · 노랑 · 연보라</summary>
    static readonly Color[] FlowerTints = { Color.white, Pal.Hex("FFC2D6"), Pal.Hex("FFE48A"), Pal.Hex("D8C8FF") };
    /// <summary>가로등 머리(불 켜지는 곳) 가운데 (PSD)</summary>
    static readonly Vector2[] StreetLampPx = { new(370, 797), new(813, 671) };

    MapDeco deco;

    /// <summary>장식 만들기 (BuildDesign 이 부름). 오려 낸 그림이 없으면 식물은 건너뛰고 가로등·경광등만.</summary>
    void BuildDeco()
    {
        var holder = new GameObject("Deco").transform;
        holder.SetParent(root, false);
        deco = holder.gameObject.AddComponent<MapDeco>();
        deco.Setup(this);

        var patch = ArtLibrary.ByName("Map_DecoPatch");
        if (patch != null)
        {
            var sr = PlaceSprite(holder, patch, new Rect(0, 0, 1920, 1080), 1);
            sr.transform.position += new Vector3(0, 0, -0.001f); // 지도 그림(같은 층) 바로 위
            foreach (var p in PlantPx)
            {
                var spr = ArtLibrary.ByName("Map_Deco_" + p.name);
                if (spr == null) continue;
                var kind = p.name.StartsWith("Tree") ? MapDeco.Kind.Tree : p.name.StartsWith("Bush") ? MapDeco.Kind.Bush : MapDeco.Kind.Flower;
                AddPlant(holder, spr, new Rect(p.x, p.y, p.w, p.h), new Vector2(p.bx, p.by), kind, Color.white);
            }
            var daisy = ArtLibrary.ByName("Map_Deco_Flower1");
            if (daisy != null)
                for (int i = 0; i < ExtraFlowerPx.Length; i++)
                {
                    var c = ExtraFlowerPx[i];
                    float s = 0.7f + 0.1f * (i % 4);                         // 크기도 조금씩 다르게
                    float w = 52f * s;
                    AddPlant(holder, daisy, new Rect(c.x - w / 2f, c.y - w / 2f, w, w), new Vector2(c.x, c.y + w * 0.45f),
                        MapDeco.Kind.Flower, FlowerTints[i % FlowerTints.Length]);
                }
        }
        BuildStreetLamps(holder);
        BuildBeacons(holder);
        // 청소 로봇(Map_CleanerRobot)은 지도에서 뺐음 — 다시 넣으려면 BuildRobots(holder); 를 부르면 됨
    }

    // ------------------------------------------------------------ 화단 청소 로봇 (움직임·말하기 = MapDeco.cs 의 MapRobots)
    // 로봇마다 서성이는 바깥 뜰의 화단 자리 (PSD, 발 위치). 역 건물·승강장·길 밖 풀밭만 골랐다.
    static readonly Vector2[][] RobotYardsPx =
    {
        // 위쪽(2번) 승강장 바로 위 꽃밭: 승강장 가장자리를 따라 난 풀밭·덤불 사이를 오가며 청소 (승강장 바닥에는 올라가지 않음)
        new[] { new Vector2(430, 292), new Vector2(520, 294), new Vector2(610, 288), new Vector2(690, 300), new Vector2(780, 282), new Vector2(880, 262), new Vector2(975, 266), new Vector2(560, 262) },
        // 남쪽 뜰: 길 아래 풀밭 — 덤불 6·7, 꽃 3 둘레
        new[] { new Vector2(905, 932), new Vector2(1010, 926), new Vector2(1150, 948), new Vector2(1250, 914), new Vector2(1320, 862), new Vector2(1230, 830) },
    };
    const float RobotHeightPx = 104f;  // 로봇 키 (PSD 픽셀, 흰 테두리 포함) — 아이들이 잘 보이고 누르기 쉽게 크게

    /// <summary>바깥 뜰마다 로봇 한 대 (그림 Map_CleanerRobot.png 가 없으면 만들지 않음)</summary>
    void BuildRobots(Transform parent)
    {
        var spr = ArtLibrary.ByName("Map_CleanerRobot", true); // 피벗 = 발밑
        if (spr == null) { Debug.LogWarning("[지도] 로봇 그림(Map_CleanerRobot.png)이 그림 목록에 없습니다 — Unity 창을 눌러 가져오기를 끝내 주세요."); return; }

        var holder = new GameObject("Robots").transform;
        holder.SetParent(parent, false);
        var robots = holder.gameObject.AddComponent<MapRobots>();
        // 깊이: 식물(AddPlant)과 같은 규칙 — PSD y 가 클수록(아래쪽) 앞
        robots.Setup(y => -0.00002f * ((map.yMax - y) / map.height * 1080f), PxLen(RobotHeightPx), PxLen(1f));
        deco.robots = robots;

        float k = PxLen(RobotHeightPx) / (spr.rect.height / spr.pixelsPerUnit);
        for (int i = 0; i < RobotYardsPx.Length; i++)
        {
            var root = new GameObject("CleanerRobot" + i).transform;
            root.SetParent(holder, false);
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            var art = new GameObject("Art");
            art.transform.SetParent(body, false);
            art.transform.localScale = new Vector3(k, k, 1f);
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            Add(sr, Color.white, 2); // 식물과 같은 층 (깊이로 앞뒤가 정해짐)

            var yard = RobotYardsPx[i];
            var path = new Vector2[yard.Length];
            for (int j = 0; j < yard.Length; j++) path[j] = Px(yard[j].x, yard[j].y);
            robots.AddRobot(root, body, sr, path);
        }
    }

    /// <summary>식물 하나: 밑동(basePx)을 축으로 흔들리도록 축 오브젝트 아래에 그림을 둔다. 아래쪽에 있을수록 앞에 그려짐.</summary>
    void AddPlant(Transform parent, Sprite spr, Rect px, Vector2 basePx, MapDeco.Kind kind, Color tint)
    {
        var pivot = new GameObject("Plant_" + spr.name).transform;
        pivot.SetParent(parent, false);
        var b = Px(basePx.x, basePx.y);
        pivot.position = new Vector3(b.x, b.y, -0.00002f * basePx.y);
        var sr = PlaceSprite(pivot, spr, px, 2);
        sr.transform.position = new Vector3(sr.transform.position.x, sr.transform.position.y, pivot.position.z);
        if (tint != Color.white) { sr.color = tint; parts[parts.Count - 1] = (sr, tint); }
        deco.AddPlant(pivot, sr, kind, PxLen(px.height));
    }

    /// <summary>가로등 불빛: 노란 번짐 + 밝은 전구 (평소 꺼짐 — MapDeco 가 가끔 켬)</summary>
    void BuildStreetLamps(Transform parent)
    {
        foreach (var c in StreetLampPx)
        {
            var glow = Blob(parent, UIKit.Glow, c, 150f, new Color(1f, 0.9f, 0.55f, 0.75f), 6, "LampGlow");
            var bulb = Blob(parent, UIKit.Circle, c, 26f, new Color(1f, 0.97f, 0.75f, 0.95f), 6, "LampBulb");
            deco.AddLamp(glow, bulb);
        }
    }

    /// <summary>응급벨 경광등: 사이렌 불빛 레이어(SirenN_img_Light) 위쪽 가운데에 붉은 번짐 + 돌아가는 빛줄기 2개</summary>
    void BuildBeacons(Transform parent)
    {
        foreach (var kv in sirens)
        {
            SpriteRenderer light = null;
            foreach (var sr in kv.Value) if (sr != null && sr.name.EndsWith("_Light")) light = sr;
            if (light == null) continue;
            var bounds = light.bounds;
            var c = new Vector2(bounds.center.x, bounds.center.y + bounds.size.y * 0.12f); // 빨간 돔 가운데쯤
            var cPx = new Vector2((c.x - map.x) / map.width * 1920f, (map.yMax - c.y) / map.height * 1080f);
            var list = kv.Value;
            var halo = Blob(parent, UIKit.Glow, cPx, 230f, new Color(1f, 0.15f, 0.1f, 0.6f), 7, "BeaconHalo");
            list.Add(halo);
            // 빛줄기: 납작한 축(위에서 비스듬히 본 바닥 원) 안에서 돌아간다
            var spin = new GameObject("BeaconSpin").transform;
            spin.SetParent(parent, false);
            spin.position = new Vector3(c.x, c.y, 0);
            spin.localScale = new Vector3(1f, 0.42f, 1f);
            var rot = new GameObject("Rotor").transform;
            rot.SetParent(spin, false);
            var beams = new List<SpriteRenderer>();
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Beam" + i);
                go.transform.SetParent(rot, false);
                go.transform.localRotation = Quaternion.Euler(0, 0, i * 180f);
                float len = PxLen(190f) / (UIKit.Beam.rect.width / UIKit.Beam.pixelsPerUnit);
                go.transform.localScale = new Vector3(len, len * 0.9f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = UIKit.Beam;
                Add(sr, new Color(1f, 0.2f, 0.15f, 0.55f), 7);
                beams.Add(sr);
                list.Add(sr);
            }
            deco.AddBeacon(rot, halo, beams.ToArray(), kv.Key);
        }
    }

    /// <summary>열차가 만드는 바람 세기 (0~1) — 식물 위치(월드)에서. 열차가 가까울수록 세다 (MapDeco 가 부름).</summary>
    public float TrainWind(Vector2 at)
    {
        if (train == null || !train.Running) return 0f;
        float best = 0f, reach = PxLen(420f);
        foreach (var c in train.Cars)
        {
            float d = Vector2.Distance(at, c.position);
            best = Mathf.Max(best, 1f - d / reach);
        }
        return Mathf.Clamp01(best) * train.SpeedFactor;
    }
    /// <summary>열차가 달리는 방향 (+1 오른쪽 · -1 왼쪽) — 바람이 그쪽으로 분다</summary>
    public float TrainDir => train != null ? train.Dir : 1f;
}
