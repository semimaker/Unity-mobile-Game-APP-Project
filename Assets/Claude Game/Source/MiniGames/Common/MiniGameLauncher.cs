using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [미니게임 연결] 지도와 미니게임 사이를 잇는다 — 시작 · 중간에 나가기 · 해결 처리.
//
//   지도에서 출동 → StartGame(i) → (미니게임 진행, MiniGame.cs) → 성공하면 ShowCompletePopup(i)
//   → [완료] → CompleteGame(i): 해결 표시 저장 → 지도로 돌아가 칭찬 + 남은 사건 안내
//   → 4개를 모두 해결했으면 지도 대신 엔딩
//   결과 창: 게임1·2 는 디자인 PSD 13_Popup_Results_Game1·2 (성공 Solved_* / 게임2 실패 TryAgain_*), 나머지는 코드 클립보드
//
//   게임 번호 i:  0 G01 위험 행동 찾기 · 1 G02 안전 탑승 · 2 G03 도움 퍼즐 · 3 G04 건널목
//   새 미니게임을 추가하려면 MiniGame 을 상속한 클래스를 만들고 StartGame 의 switch 에 넣는다.
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    /// <summary>게임 화면을 만들고 i 번 미니게임 컴포넌트를 붙여 시작한다</summary>
    public void StartGame(int i)
    {
        var s = NewScreen(Scr.Game, Pal.Bg);
        MiniGame g;
        switch (i)
        {
            case 0: g = s.Add<G01FindDanger>(); break;
            case 1: g = s.Add<G02Boarding>(); break;
            case 2: g = s.Add<G03HelpPuzzle>(); break;
            default: g = s.Add<G04Crossing>(); break;
        }
        g.Begin(this, s, i);
    }

    /// <summary>미니게임 도중 나가기 → 그 미니게임 진행은 버리고 지도로</summary>
    public void ExitGame() => ShowMap();

    // ============================================================ 13 결과 창 (README_Unity.md 4장)
    // 13_Popup_Results_Game1·_Game2 는 성공(Solved_*)·실패(TryAgain_*, 게임2만) 묶음 중 하나만 켠다.
    // 결과 그림이 없는 게임(G03·G04)이나 실패 그림이 없는 게임(G01)은 코드로 그린 클립보드를 쓴다.

    /// <summary>게임 번호 → 13 결과 PSD 이름 (없으면 null)</summary>
    static string ResultsDesign(int i) =>
        i == 0 ? ArtLibrary.Design.Results1 : i == 1 ? ArtLibrary.Design.Results2 : null;

    /// <summary>결과 PSD 에서 prefix(Solved_ 또는 TryAgain_) 묶음만 켜고 다른 묶음은 끈다</summary>
    static void ShowResultGroup(DesignLayers d, System.Collections.Generic.Dictionary<string, Image> layers, string prefix)
    {
        foreach (var it in d.Items)
            if (it.Name.StartsWith("Solved_") || it.Name.StartsWith("TryAgain_"))
                DesignLayers.Show(layers, it.Name, it.Name.StartsWith(prefix));
    }

    /// <summary>사건 해결 창 (MiniGame 이 성공 시 호출) → [완료] → CompleteGame</summary>
    public void ShowCompletePopup(int i)
    {
        Sfx.Play(Sfx.Fanfare, 0.6f);
        var d = ResultsDesign(i) != null ? DesignLayers.Load(ResultsDesign(i)) : null;
        if (d != null && d.Has("Solved_popup"))
        {
            var layers = OpenDesignPopup(d, out var root);
            ShowResultGroup(d, layers, "Solved_");
            layers.TryGetValue("Solved_btn_Done", out var done);
            MarkDefault(DesignLayers.OnClick(done, () => { ClosePopup(root); CompleteGame(i); }));
            return;
        }
        var paper = ClipboardPopup("사건 해결!", GameState.SolvedLine[i],
            $"“{GameState.SolvedQuote[i]}”\n오늘 배운 안전 수칙을 꼭 기억해봐요!");
        DS.Btn(paper, "완료", new Vector2(0, -218), new Vector2(317, 119), DS.Kind.Orange, () =>
        {
            ClosePopupOf(paper);
            CompleteGame(i);
        }, 46);
        MarkDefaultLabel("완료");
    }

    /// <summary>
    /// "다시 해볼까요?" 창 (시간이 다 됐거나 G02 에서 3명을 못 도왔을 때).
    /// [다시하기](Enter) → retry / [그만두기] → 지도로. 게임2는 13 의 TryAgain_* 그림을 쓴다.
    /// </summary>
    public void ShowRetryPopup(int i, string line, string body, System.Action retry)
    {
        Sfx.Play(Sfx.Alert, 0.6f);
        var d = ResultsDesign(i) != null ? DesignLayers.Load(ResultsDesign(i)) : null;
        if (d != null && d.Has("TryAgain_popup"))
        {
            var layers = OpenDesignPopup(d, out var root);
            ShowResultGroup(d, layers, "TryAgain_");
            layers.TryGetValue("TryAgain_btn_Retry", out var again);
            layers.TryGetValue("TryAgain_btn_Quit", out var quit);
            DesignLayers.OnClick(quit, () => { ClosePopup(root); ExitGame(); });
            MarkDefault(DesignLayers.OnClick(again, () => { ClosePopup(root); retry?.Invoke(); }));
            return;
        }
        var paper = ClipboardPopup("다시 해볼까요?", line, body);
        DS.Btn(paper, "그만두기", new Vector2(-172, -218), new Vector2(317, 119), DS.Kind.White, () =>
        {
            ClosePopupOf(paper);
            ExitGame();
        }, 44);
        DS.Btn(paper, "다시하기", new Vector2(172, -218), new Vector2(317, 119), DS.Kind.Orange, () =>
        {
            ClosePopupOf(paper);
            retry?.Invoke();
        }, 44);
        MarkDefaultLabel("다시하기");
    }

    // ============================================================ 해결 처리
    /// <summary>
    /// 해결 기록 → 지도로 → 도장 소리 + 칭찬.
    /// 4개를 모두 해결했으면 지도에서 출발 게이트를 누르도록 안내 (게이트 문으로 들어가는 연출 뒤 엔딩, MapScreen.Gate).
    /// 지도 월드가 없으면 바로 엔딩.
    /// </summary>
    void CompleteGame(int i)
    {
        GameState.Completed[i] = true;
        if (GameState.CompletedCount >= 4 && !worldReady) { ShowEnding(); return; }

        ShowMap();
        Sfx.Play(Sfx.Stamp, 0.8f);
        if (spotUIs.Count > i) StartCoroutine(UIKit.PopIn(spotUIs[i], 0.4f));
        if (GameState.CompletedCount >= 4)
        {
            Toast("4곳의 사건을 모두 해결했어요!"); // 출발 게이트 버튼이 노랗게 커졌다 작아졌다 하며 안내 (가운데 안내 버튼은 없음)
            return;
        }
        Toast($"사건 해결! {GameState.Places[i]}이(가) 안전해졌어요!");
        int left = 4 - GameState.CompletedCount;
        Say($"남은 사건은 {left}개예요! {left}개를 더 해결하면 스티커를 받아요!");
        AnnounceUnlocked(i); // 이 게임을 해결해 열린 장소가 있으면 (건널목 → 2번 승강장) 자물쇠가 풀렸다고 안내
    }
}
