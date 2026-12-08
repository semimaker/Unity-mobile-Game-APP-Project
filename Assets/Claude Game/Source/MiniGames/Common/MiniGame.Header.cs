using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// MiniGame (게임 중 화면) — 위쪽 제목줄(뒤로가기·제목·힌트·제한 시간·결정 시간 게이지) · 아래 별 · [힌트] 창 ·
// 타이머·결정 시간·자동 힌트 시계(Update). 디자인 PSD(HudDesign/HintDesign)가 있으면 그 레이어를 쓴다.
public partial class MiniGame
{
    // 디자인 PSD 의 위쪽·별 레이어 (HudDesign 이 있는 게임만)
    Dictionary<string, Image> hudLayers;

    /// <summary>디자인 HUD(PSD)의 레이어 하나 (예: G01 의 승강장 그림 "bg_Map"). 없으면 null → 코드로 그린 화면을 쓴다.</summary>
    protected Image HudLayer(string name) => hudLayers != null && hudLayers.TryGetValue(name, out var img) ? img : null;
    readonly Dictionary<int, Image> starLayers = new Dictionary<int, Image>(); // 채운 별 수 → "starN_k" 레이어
    int starSlots, starTotal;  // 그림의 별 칸 수(3 또는 5) / 게임의 목표 수
    int hintShown;             // 이 게임에서 힌트를 연 횟수

    /// <summary>위쪽 제목줄: 디자인 HUD(PSD)가 있으면 그 레이어, 없으면 코드로 그림</summary>
    void BuildHeader()
    {
        var hud = HudDesign != null ? DesignLayers.Load(HudDesign) : null;
        if (hud != null)
        {
            // 디자인: 제목 그림 · 뒤로가기 · 힌트 버튼 · 별 (별은 BuildStars/SetStars 에서 켜고 끈다)
            var stage = UIKit.Rect(root, "HUD").Place(Vector2.zero, new Vector2(1920, 1080));
            hudLayers = hud.Build(stage);
            hudLayers.TryGetValue("btn_Back", out var back);
            hudLayers.TryGetValue("btn_Hint", out var hint);
            DesignLayers.OnClick(back, AskExit);     // btn_Back → 05 그만두기 확인 → 08_Map (문서 4장)
            DesignLayers.OnClick(hint, OnHintButton);
            foreach (var kv in hudLayers)
            {
                // 별 레이어 이름: star{칸 수}_{채운 수}  (예: star3_2, star5_4)
                var m = System.Text.RegularExpressions.Regex.Match(kv.Key, @"^star(\d+)_(\d+)$");
                if (!m.Success) continue;
                starSlots = int.Parse(m.Groups[1].Value);
                starLayers[int.Parse(m.Groups[2].Value)] = kv.Value;
            }
            ReplaceTitleArt(stage);
        }
        else
        {
            DS.Back(root, AskExit);
            // 제목: 게임 1·2 디자인 제목 그림과 같은 글꼴·색·위치 (위에서 152px). 폭은 왼쪽 타이머·오른쪽 힌트와 겹치지 않게
            var title = DS.GameTitle(root, Title, Vector2.zero, new Vector2(840, 80));
            title.rectTransform.Anchor(new Vector2(0.5f, 1), new Vector2(0, -152));
            DS.Pill(root, "힌트", DS.Icon.Bulb, true, new Vector2(-212, -149), new Vector2(183, 94), new Vector2(1, 1), OnHintButton);
        }

        // 제한 시간 1:00 (뒤로가기 옆) + 결정 시간 막대
        var tb = DS.Flat(root, Color.white, new Vector2(345, -145), new Vector2(210, 96), 30, "GameTimer");
        tb.rectTransform.Anchor(new Vector2(0, 1), new Vector2(345, -145));
        UIKit.AddShadow(tb, DS.WhiteSide, new Vector2(0, -8));
        var clock = UIKit.Img(tb.transform, DS.Taupe, UIKit.Circle, "Clock");
        clock.rectTransform.Place(new Vector2(-64, 10), new Vector2(40, 40));
        DS.Flat(clock.transform, Color.white, new Vector2(0, 5), new Vector2(5, 14), 2, "Hand");
        DS.Flat(clock.transform, Color.white, new Vector2(5, 0), new Vector2(13, 5), 2, "Hand");
        timerText = DS.T(tb.transform, GameManager.FormatTime(TimeLimit), 40, DS.Brown, new Vector2(22, 10), new Vector2(130, 56));
        timerBox = tb.rectTransform;
        var bar = DS.Flat(tb.transform, Pal.Hex("F1E8E0"), new Vector2(0, -28), new Vector2(DecisionBarWidth, 10), 5, "DecisionBar");
        decisionBar = DS.Flat(bar.transform, DS.StarOn, Vector2.zero, new Vector2(DecisionBarWidth, 10), 5, "Left");
        var drt = decisionBar.rectTransform;
        drt.anchorMin = new Vector2(0, 0);
        drt.anchorMax = new Vector2(0, 1);
        drt.pivot = new Vector2(0, 0.5f);
        drt.anchoredPosition = Vector2.zero;
        drt.sizeDelta = new Vector2(DecisionBarWidth, 0);

        // 글자 진행 표시 (필요한 게임만): 위쪽 제목줄을 비우기 위해 아래 별 왼쪽에 둔다
        var pr = DS.Flat(root, Color.white, new Vector2(-500, 165), new Vector2(320, 80), 30, "Progress");
        pr.rectTransform.Anchor(new Vector2(0.5f, 0), new Vector2(-500, 165));
        UIKit.AddShadow(pr, DS.WhiteSide, new Vector2(0, -6));
        progressRoot = pr.rectTransform;
        progressText = DS.T(pr.transform, "", 30, DS.Brown, Vector2.zero, new Vector2(290, 60));
        pr.gameObject.SetActive(false);
    }

    /// <summary>
    /// 위쪽 제목을 다른 디자인 그림으로 바꾼다 (TitleArt 가 있는 게임만 — 예: G02 = 안내 카드의 리본 제목 "안전하게 돕기").
    /// HUD 의 제목 레이어(title_…)는 숨기고, 같은 자리 가운데에 그 그림을 TitleArtHeight 높이로 올린다.
    /// </summary>
    void ReplaceTitleArt(RectTransform stage)
    {
        var spr = TitleArt != null ? ArtLibrary.ByName(TitleArt) : null;
        if (spr == null) return;
        Vector2 center = new Vector2(0, 1080f / 2f - 153f); // 기본: 화면 위에서 153px (디자인 제목 가운데)
        foreach (var kv in hudLayers)
        {
            if (!kv.Key.StartsWith("title_")) continue;
            center = kv.Value.rectTransform.anchoredPosition;
            kv.Value.gameObject.SetActive(false);
        }
        var img = UIKit.Img(stage, Color.white, spr, "TitleArt");
        float h = TitleArtHeight, w = h * spr.rect.width / spr.rect.height;
        img.rectTransform.Place(center, new Vector2(w, h));
        img.raycastTarget = false;
    }

    /// <summary>하단 별 진행 표시. n = 게임의 목표 수 (디자인 별 그림이 있으면 그 칸 수에 맞춰 비율로 보여 준다)</summary>
    protected void BuildStars(int n)
    {
        starTotal = n;
        if (starLayers.Count > 0) { SetStars(0); return; }
        stars = DS.Stars(root, n, new Vector2(0, 165), 80, new Vector2(0.5f, 0));
    }

    /// <summary>
    /// 채운 별 수 표시. 디자인 별(starN_k)이면 목표 수를 칸 수 N 에 맞춰 바꿔 k 하나만 켠다 (예: 5명 중 3명 → 별 3칸 중 2칸).
    /// 그 개수의 그림이 없으면(예: 게임2 빈 별 star5_0) 별을 모두 숨긴다.
    /// </summary>
    protected void SetStars(int filled)
    {
        if (starLayers.Count == 0) { DS.SetStars(stars, filled); return; }
        int k = starTotal > 0 ? Mathf.RoundToInt(filled * (float)starSlots / starTotal) : filled;
        foreach (var kv in starLayers) kv.Value.gameObject.SetActive(kv.Key == k);
    }

    /// <summary>제한 시간 더하기/빼기 (예: 안전한 사람을 잘못 누르면 -3초)</summary>
    protected void AddTime(float sec)
    {
        gameLeft = Mathf.Max(0f, gameLeft + sec);
        if (timerBox != null && sec < 0) StartCoroutine(UIKit.Shake(timerBox, 0.3f, 8f));
    }

    /// <summary>[힌트] 버튼: 포스트잇 힌트를 보여 주고, 닫으면 1단계 힌트(반짝임)도 함께</summary>
    void OnHintButton()
    {
        if (finished || busy || guideMode || !timerStarted || gm.PopupOpen) return;
        OpenHint();
    }

    /// <summary>
    /// 힌트 창 열기 ([힌트] 버튼 · 게임이 직접 부를 때 — 예: G02 오답 뒤 "멈칫 → 힌트 팝업").
    /// 닫으면 1단계 힌트(반짝임)를 켜고 onClosed 실행.
    /// </summary>
    protected void OpenHint(System.Action onClosed = null)
    {
        System.Action afterHint = () =>
        {
            onClosed?.Invoke();
            if (finished) return;
            problemHintUsed = true;
            idleTime = 0;
            if (hintLevel < 1)
            {
                hintLevel = 1;
                ApplyHint(1);
            }
        };

        // 디자인 힌트 창: HintLayer 가 고른 그림 하나만 켜고, Common_btn_OK 로 닫는다
        var design = HintDesign != null ? DesignLayers.Load(HintDesign) : null;
        string layer = HintLayer(hintShown);
        if (design != null && layer != null && design.Has(layer))
        {
            hintShown++;
            var layers = gm.OpenDesignPopup(design, out var popupRoot);
            foreach (var it in design.Items)
                if (it.Name.StartsWith("Hint")) DesignLayers.Show(layers, it.Name, it.Name == layer);
            layers.TryGetValue("Common_btn_OK", out var ok);
            gm.MarkDefault(DesignLayers.OnClick(ok, () => { gm.ClosePopup(popupRoot); afterHint(); }));
            Sfx.Play(Sfx.Sparkle, 0.4f);
            return;
        }
        hintShown++;
        gm.HintPopup(HintText, afterHint);
    }

    /// <summary>1분 제한 시간: 남은 시간 표시, 20초부터 점점 빨갛게, 10초부터 콩닥콩닥</summary>
    void UpdateGameTimer(bool popup)
    {
        if (!timerStarted || finished) return;
        if (!popup) gameLeft -= Time.unscaledDeltaTime;
        if (timerText != null)
        {
            timerText.text = GameManager.FormatTime(gameLeft);
            float red = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 5f, gameLeft));
            timerText.color = Color.Lerp(DS.Brown, Pal.Red, red);
            var bg = timerBox.GetComponent<Image>();
            if (bg != null) bg.color = Color.Lerp(Color.white, Pal.Hex("FFDCD6"), red);
            bool hurry = gameLeft <= 10f;
            timerBox.localScale = Vector3.one * (hurry ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) : 1f);
        }
        if (gameLeft <= 0f)
        {
            gameLeft = 0f;
            if (timerText != null) timerText.text = "00:00";
            TimeUp();
        }
    }

    /// <summary>1분 안에 못 깼을 때: 다시 해볼까요? 클립보드 (그만두기 / 다시하기)</summary>
    void TimeUp()
    {
        finished = true;
        if (GameState.Record != null)
            GameState.Record.games[index] = new GameRecord { game = GameState.GameIds[index] };
        gm.CloseAllPopups();
        int idx = index;
        var g = gm;
        // [다시하기] → 이 게임을 처음부터 / [그만두기] → 지도 (게임2는 13 TryAgain 그림)
        gm.ShowRetryPopup(idx, "시간이 다 됐어요! " + GameState.RetryLine[idx], GameState.RetryBody[idx], () => g.StartGame(idx));
    }

    /// <summary>결정 시간 게이지 길이·색 갱신</summary>
    void UpdateGauge()
    {
        if (decisionBar == null) return;
        float k = Mathf.Clamp01(decisionLeft / DecisionTime);
        decisionBar.rectTransform.sizeDelta = new Vector2(DecisionBarWidth * k, 0);
        // 남은 시간이 줄어들수록 주황 → 빨강
        decisionBar.color = Color.Lerp(Pal.Red, DS.StarOn, Mathf.SmoothStep(0f, 1f, k * 1.6f));
    }

    /// <summary>한 번 결정하는 데 주어지는 시간 (초). 시간이 지나면 가장 강한 힌트를 보여 준다 (대신 풀어 주지는 않음).</summary>
    protected virtual float DecisionTime => GameState.DecisionSeconds;
    protected float decisionLeft = 10f;

    protected virtual void Update()
    {
        if (finished || gm == null) return;
        bool popup = gm.PopupOpen;
        UpdateGameTimer(popup);
        if (finished) return;
        if (!popup && !busy && !guideMode && timerStarted)
        {
            idleTime += Time.unscaledDeltaTime;
            decisionLeft -= Time.unscaledDeltaTime;
            CheckHint();
            if (decisionLeft <= 0f)
            {
                // 시간 안에 못 골랐어도 실패 없이: 가장 강한 힌트를 보여 줌 (대신 풀어 주지는 않음)
                decisionLeft = DecisionTime;
                problemHintUsed = true;
                gm.Say("탐정님, 단서를 하나 더 알려 줄게요! 직접 해 봐요.");
                OnDecisionTimeout();
            }
        }
        UpdateGauge();
    }

    /// <summary>결정 시간이 끝났을 때 (기본: 2단계 힌트 = 정답 직접 안내)</summary>
    protected virtual void OnDecisionTimeout() => ApplyHint(2);

    /// <summary>게임 화면에 띄운 힌트 표시(반짝임·화살표·번호 등). ApplyHint 에서 만들면 여기에 넣어 둔다.</summary>
    protected readonly List<GameObject> hintObjs = new List<GameObject>();

    /// <summary>화면의 힌트 표시를 모두 지운다 (다음 문제로 넘어갈 때 · 새 힌트를 보여 주기 전에)</summary>
    protected void ClearHints()
    {
        foreach (var h in hintObjs) if (h != null) Destroy(h);
        hintObjs.Clear();
    }

    /// <summary>매 프레임: 오답 횟수·멈춘 시간을 보고 힌트 단계를 올린다</summary>
    void CheckHint()
    {
        // 1단계: 오답 2회 또는 결정 시간의 절반 동안 진행 없음 / 2단계: 오답 3회
        int lvl = wrongCount >= 3 ? 2 : (wrongCount >= 2 || idleTime >= DecisionTime * 0.5f) ? 1 : 0;
        if (lvl > hintLevel)
        {
            hintLevel = lvl;
            problemHintUsed = true;
            ApplyHint(lvl);
        }
    }
}
