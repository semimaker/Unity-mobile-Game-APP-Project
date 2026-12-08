using System.Collections;
using UnityEngine;

/// <summary>
/// [화면 M01 마무리] 4곳을 모두 해결한 뒤 출발 게이트로 들어가는 연출.
///   1) 네 번째 사건을 해결하면 엔딩으로 바로 가지 않고 지도로 돌아온다 → 출발 게이트 표시가 노랗게 커졌다 작아졌다 (BuildDestSpot)
///   2) 출발 게이트를 누르면: 탐정 주변에 둥글게 빛이 뿜어져 나옴(PlayerAura) → 탐정이 게이트 앞으로 걸어감 → 건물 유리 자동문이 스르륵 열림
///      → 탐정이 문 안으로 걸어 들어가며 사라짐 (MapWalk.GoIntoGateDoor — 안내센터 길과 같은 문 연출) → 문이 닫힘
///   3) 문이 닫히는 순간 축하 창 + 팡파레 + 색종이 → [이수증 받기] → 엔딩 화면 (EndingScreen)
/// 지도 그림이 없는(코드 지도) 경우에는 문 없이 바로 축하 창.
/// </summary>
public partial class GameManager
{
    bool gateEntering;                      // 게이트로 들어가는 연출 중 (다른 장소를 누를 수 없음)
    static bool AllSolved => GameState.CompletedCount >= 4;

    /// <summary>출발 게이트를 눌렀을 때 (4곳을 모두 해결한 뒤)</summary>
    void EnterGate()
    {
        if (gateEntering || PopupOpen) return;
        if (!worldReady || player == null) { ShowGameClear(); return; }
        SayGoTo(DestName);
        gateEntering = true;
        StartCoroutine(EnterGateRoutine());
    }

    /// <summary>마무리 순서: 빛 → 게이트 앞까지 걷기 → 자동문 열림 → 들어가며 사라짐 → 문 닫힘 → 축하 창 (도중에 화면이 바뀌면 원래대로)</summary>
    IEnumerator EnterGateRoutine()
    {
        Say("모든 사건 해결! 출발 게이트로 들어가요!");
        PlayerAura.Show(player);                // 모든 사건 해결 표시: 탐정 주변에 둥글게 뿜어져 나오는 빛 (Player/PlayerAura)
        yield return new WaitForSecondsRealtime(0.9f); // 빛이 터지는 걸 잠깐 보여 준 뒤 출발
        if (follow != null) follow.ZoomTo(WalkZoom);
        walkTarget = ReturnTarget;              // 걷는 동안 다른 입력 막기 (MapWalk.StillWalking 기준)
        walkAborted = false;
        yield return WalkNodes(StartNode);      // 게이트 앞까지
        if (SceneRoute && !walkAborted)
        {
            yield return GoIntoGateDoor();      // 문 열림 → 들어가며 사라짐
            if (!walkAborted)
            {
                yield return new WaitForSecondsRealtime(0.15f);
                Sfx.Play(Sfx.Click, 0.4f);
                yield return Tween(DoorTime, t => worldMap.SetGateDoor(1f - t)); // 문 닫힘 → 닫히는 순간 축하 창
            }
        }
        else if (!walkAborted) player.SetFade(0f);
        if (walkAborted || !StillWalking()) { ResetGateEntering(); yield break; }
        walkTarget = -1;
        ShowGameClear();
    }

    /// <summary>게이트·걷기 연출 흔적 지우기: 탐정 다시 보이게 · 문 숨김 · 불 끔 · 차단기 내림 (지도를 다시 열 때·메인으로 갈 때)</summary>
    void ResetGateEntering()
    {
        gateEntering = false;
        PlayerAura.Hide();
        if (walkCo != null) { StopCoroutine(walkCo); walkCo = null; }
        ResetWalkScene();
    }

    /// <summary>축하 창: 팡파레 + 색종이 → [이수증 받기] 로 엔딩</summary>
    void ShowGameClear()
    {
        Sfx.Play(Sfx.Fanfare, 0.7f);
        var paper = NotebookPopup("축하해요! 임무 완료!",
            $"{GameState.Nickname} 탐정님,\n4곳의 사건을 모두 해결했어요!\n역이 다시 안전해졌어요!");
        var layer = paper.parent != null ? paper.parent.parent as RectTransform : null;
        StartCoroutine(Confetti(layer != null ? layer : paper));
        DS.Btn(paper, "이수증 받기", new Vector2(0, -216), new Vector2(360, 119), DS.Kind.Orange, () =>
        {
            ClosePopupOf(paper);
            ResetGateEntering();
            ShowEnding();
        }, 44);
        MarkDefaultLabel("이수증 받기");
    }
}
