using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WorldMap — 출발 게이트 건물 (디자인 지도 전용): 유리 자동문 + 층별 불빛.
/// 아치 안 유리문 중 가장 왼쪽 한 칸만 자동문: 오른쪽으로 한 칸 미끄러져 열리고(옆 유리 앞으로 겹침), 탐정이 드나든 뒤 닫힌다.
/// 4곳을 모두 해결하고 출발 게이트를 누를 때(MapScreen.Gate), 안내센터로 갈 때(MapWalk — 불이 1층 → 2층 켜진 뒤 데크로 나옴) 쓴다.
/// 평소에는 숨겨 두어(불은 꺼 둠) 지도 그림 그대로 보인다.
///   문 자리 (PSD): 지도 그림의 아치 안 맨 왼쪽 유리 칸 x 448~472 · y 750~801, 아래쪽이 오른쪽으로 살짝 내려감(약 5°)
/// </summary>
public partial class WorldMap
{
    static readonly Vector2 GateDoorPx = new Vector2(460f, 776f); // 문(맨 왼쪽 유리 칸) 가운데 (PSD)
    const float GateDoorW = 24f, GateDoorH = 51f;                  // 문 한 칸 크기 (PSD 픽셀)
    const float GateDoorTilt = -5f;                                // 건물 벽 기울기에 맞춘 회전 (도)
    /// <summary>탐정이 문 안으로 들어갈 때 지나는 문턱 (PSD) — 문 아래 가운데</summary>
    static readonly Vector2 GateSillPx = new Vector2(460f, 812f);

    Transform gateDoor;                                    // 문 묶음 (평소 숨김)
    Transform doorLeaf;                                    // 미끄러지는 유리 문짝
    float doorOpen;

    /// <summary>자동문이 있는지 (디자인 지도일 때만)</summary>
    public bool HasGateDoor => gateDoor != null;
    /// <summary>문턱 월드 위치 (탐정이 여기까지 걸어온 뒤 문 안으로 들어간다)</summary>
    public Vector2 GateSill => Px(GateSillPx.x, GateSillPx.y);
    /// <summary>문 안쪽 월드 위치 (탐정이 사라지는 곳)</summary>
    public Vector2 GateInside => Px(GateDoorPx.x, GateDoorPx.y + 6f);

    /// <summary>자동문 만들기 (BuildDesign 이 부름): 문이 열리면 보이는 어두운 실내 + 미끄러지는 유리 문짝 한 칸</summary>
    void BuildGateDoor()
    {
        var p = Px(GateDoorPx.x, GateDoorPx.y);
        gateDoor = new GameObject("GateDoor").transform;
        gateDoor.SetParent(root, false);
        gateDoor.position = new Vector3(p.x, p.y, 0);
        gateDoor.rotation = Quaternion.Euler(0, 0, GateDoorTilt);
        int n = 0;
        // 실내 (어둡고, 아래쪽은 따뜻한 불빛)
        Piece(gateDoor, Vector2.zero, PxV(GateDoorW, GateDoorH), PxLen(2), Pal.Hex("3E4A60"), 2, n++);
        Piece(gateDoor, new Vector2(0, PxLen(-14)), PxV(GateDoorW - 6, 16), PxLen(3), new Color(1f, 0.86f, 0.55f, 0.4f), 2, n++);
        // 문짝: 지도 그림의 유리 칸과 같은 색 + 오른쪽 문틀 기둥 + 빛 반사 (통째로 오른쪽으로 미끄러짐)
        doorLeaf = new GameObject("DoorLeaf").transform;
        doorLeaf.SetParent(gateDoor, false);
        Piece(doorLeaf, Vector2.zero, PxV(GateDoorW, GateDoorH), PxLen(1), Pal.Hex("BFD0E5"), 2, n++);                            // 유리 (지도 그림 유리 색)
        Piece(doorLeaf, new Vector2(PxLen(GateDoorW / 2f - 2.5f), 0), PxV(5, GateDoorH), PxLen(1), Pal.Hex("9FB3CC"), 2, n++);      // 문틀 기둥
        Piece(doorLeaf, new Vector2(PxLen(-4), PxLen(3)), PxV(3, GateDoorH - 16), PxLen(1.5f), new Color(1f, 1f, 1f, 0.5f), 2, n++); // 빛 반사
        gateDoor.gameObject.SetActive(false);
        SetGateDoor(0f);
        BuildBuildingLights();
    }

    // ------------------------------------------------------------ 건물 불빛 (안내센터로 가는 길)
    // 1층 = 아치 양옆 유리벽, 2층 = 탑 건물 옆 창문 · 앞 작은 창 (MapDeco/Map_Light_1F·2F.png — 지도 그림의 유리 모양)
    static readonly Rect Light1FPx = new Rect(222, 735, 503, 83), Light2FPx = new Rect(266, 473, 194, 222);
    static readonly Color LightColor = new Color(1f, 0.86f, 0.45f, 0.8f);
    readonly SpriteRenderer[] floorLights = new SpriteRenderer[2];

    /// <summary>건물 1층·2층 불빛 그림을 올린다 (처음엔 꺼짐 — SetFloorLight 로 켬)</summary>
    void BuildBuildingLights()
    {
        for (int f = 0; f < 2; f++)
        {
            var spr = ArtLibrary.ByName(f == 0 ? "Map_Light_1F" : "Map_Light_2F");
            if (spr == null) { floorLights[f] = null; continue; }
            var sr = PlaceSprite(root, spr, f == 0 ? Light1FPx : Light2FPx, 1);
            sr.transform.position += new Vector3(0, 0, -0.0015f);   // 지도 그림 위 (유리 위에 따뜻한 빛)
            sr.color = LightColor;
            parts[parts.Count - 1] = (sr, LightColor);
            floorLights[f] = sr;
            SetFloorLight(f, 0f);
        }
    }

    /// <summary>건물 층 불빛 (floor 0 = 1층 · 1 = 2층) 밝기 0(꺼짐) ~ 1</summary>
    public void SetFloorLight(int floor, float level)
    {
        var sr = floorLights[floor];
        if (sr == null) return;
        sr.gameObject.SetActive(level > 0.01f);
        var c = sr.color; c.a = LightColor.a * Mathf.Clamp01(level); sr.color = c;
    }

    /// <summary>2층 탑 건물 옆 데크 (안내센터로 갈 때 탐정이 스르륵 나타나는 곳, 발끝) — 여기서 안내센터로 걸어감</summary>
    public Vector2 BuildingExit => Px(392f, 692f);

    /// <summary>자동문 보이기/숨기기 (보일 때는 닫힌 상태에서 시작)</summary>
    public void ShowGateDoor(bool show)
    {
        if (gateDoor == null) return;
        gateDoor.gameObject.SetActive(show);
        SetGateDoor(0f);
    }

    /// <summary>문 열린 정도 0(닫힘) ~ 1(열림): 문짝이 오른쪽으로 한 칸 미끄러진다 (크기는 그대로)</summary>
    public void SetGateDoor(float open)
    {
        doorOpen = Mathf.Clamp01(open);
        if (doorLeaf != null) doorLeaf.localPosition = new Vector3(PxLen(GateDoorW + 3f) * Mathf.SmoothStep(0f, 1f, doorOpen), 0, -0.002f);
    }
}
