using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 E01] 엔딩 — 3개 사건을 모두 해결하면 (마지막 게임의 결과 창 [완료] 뒤) 보인다.
//
// - 왼쪽: 탐정 이수증 (고른 탐정 + 스티커 + 이름·지역·날짜)
// - 오른쪽: 보호자 휴대폰으로 찍는 QR (실제 연결 주소가 정해지기 전이라 임시 무늬)
// - 꽃가루 연출 + 팡파레. 60초 동안 아무도 만지지 않으면 메인 화면으로 (GameManager.UpdateIdle)
// - 화면에 들어올 때 GameState.SaveRecord 로 플레이 기록을 남긴다.
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    /// <summary>엔딩 화면을 연다 (마지막 사건의 결과 창 [완료] 뒤, MiniGameLauncher.CompleteGame)</summary>
    public void ShowEnding()
    {
        GameState.SaveRecord(true);
        var s = NewScreen(Scr.Ending, Pal.Bg);
        string nick = GameState.Nickname;

        UIKit.TitleStyle(UIKit.TxtAt(s, $"{nick}님, 임무 완료!", 80, Pal.Navy, new Vector2(0, 450), new Vector2(1700, 110)));

        // 탐정 이수증
        var cert = UIKit.Box(s, Color.white, new Vector2(-280, 0), new Vector2(1060, 700), 36, "Certificate");
        UIKit.AddOutline(cert, Pal.Orange, new Vector2(6, -6));
        UIKit.TxtAt(cert.transform, "탐정 이수증", 56, Pal.Text, new Vector2(0, 290), new Vector2(600, 80));
        var frame = UIKit.Box(cert.transform, Pal.Bg, new Vector2(-300, 20), new Vector2(340, 420), 24, "Photo");
        var ch = CharacterArt.BuildDetective(frame.transform, 320, GameState.Character);
        ch.anchoredPosition = new Vector2(-10, -10);
        var stk = CharacterArt.StickerIcon(frame.transform, 100);
        stk.anchoredPosition = new Vector2(115, 160);

        string date = DateTime.Now.ToString("yyyy년 M월 d일");
        var info = UIKit.Box(cert.transform, Pal.Bg, new Vector2(185, 70), new Vector2(560, 260), 24, "Info");
        UIKit.TxtAt(info.transform, $"이름 : {nick}\n활동 지역 : {GameState.RegionName}\n날짜 : {date}", 40, Pal.Text,
            new Vector2(0, 30), new Vector2(480, 170), TextAnchor.MiddleLeft);
        UIKit.TxtAt(info.transform, "역의 안전을 멋지게 지켰어요!", 30, Pal.Orange, new Vector2(0, -90), new Vector2(480, 50));
        for (int i = 0; i < GameState.GameCount; i++)
        {
            bool done = GameState.Completed[i];
            var st = UIKit.Dot(cert.transform, done ? Pal.Orange : Pal.LightGrey, new Vector2(185 + (i - (GameState.GameCount - 1) * 0.5f) * 135, -200), 112, "Stamp");
            UIKit.TxtAt(st.transform, "✓", 40, Color.white, new Vector2(0, 20), new Vector2(70, 46));
            UIKit.TxtAt(st.transform, GameState.Places[i], 24, Color.white, new Vector2(0, -20), new Vector2(84, 34));
        }

        // 셀카 프레임 QR (연결 주소가 정해지기 전이라 임시 무늬)
        var qrBox = UIKit.Box(s, Color.white, new Vector2(600, 60), new Vector2(480, 560), 30, "QR");
        UIKit.AddOutline(qrBox, Pal.Navy, new Vector2(4, -4));
        var qrArea = UIKit.Rect(qrBox.transform, "QRCode").Place(new Vector2(0, 55), new Vector2(360, 360));
        BuildQrPlaceholder(qrArea, nick + date);
        UIKit.TxtAt(qrBox.transform, "보호자 휴대폰으로\n찍어 보세요!", 36, Pal.Text, new Vector2(0, -205), new Vector2(400, 100));

        UIKit.Btn(s, "처음으로", new Vector2(600, -340), new Vector2(400, 120), Pal.Navy, Color.white, ShowS00, 46);
        MarkDefaultLabel("처음으로"); // Enter / 스페이스로도 누름

        // 축하 연출
        Sfx.Play(Sfx.Fanfare, 0.7f);
        StartCoroutine(Confetti(s));
        Say($"{nick}님, 임무 완료! 정말 멋졌어요!");
    }

    /// <summary>QR 처럼 보이는 임시 무늬 (모서리 3곳 위치 표시 + seed 로 정해지는 무작위 칸). 실제 QR 로 바꿀 자리.</summary>
    void BuildQrPlaceholder(RectTransform box, string seed)
    {
        const int n = 25;
        float cell = 360f / n;
        var rnd = new System.Random(seed.GetHashCode());
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool finder = (x < 7 && y < 7) || (x >= n - 7 && y < 7) || (x < 7 && y >= n - 7);
                bool dark;
                if (finder)
                {
                    int fx = x >= n - 7 ? x - (n - 7) : x;
                    int fy = y >= n - 7 ? y - (n - 7) : y;
                    dark = fx == 0 || fx == 6 || fy == 0 || fy == 6 || (fx >= 2 && fx <= 4 && fy >= 2 && fy <= 4);
                }
                else dark = rnd.NextDouble() < 0.45;
                if (!dark) continue;
                var im = UIKit.Img(box, Pal.Text, null, "M");
                im.rectTransform.Place(new Vector2(-180 + cell * (x + 0.5f), 180 - cell * (y + 0.5f)), new Vector2(cell + 0.5f, cell + 0.5f));
            }
    }

    /// <summary>색종이 70장을 위에서 떨어뜨린다 (4.5초)</summary>
    IEnumerator Confetti(RectTransform s)
    {
        var colors = new[] { Pal.Orange, Pal.Yellow, Pal.Blue, Pal.Green, Pal.Red };
        var bits = new List<(RectTransform rt, float vx, float vy, float spin)>();
        for (int i = 0; i < 70; i++)
        {
            var b = UIKit.Box(s, colors[i % colors.Length], new Vector2(UnityEngine.Random.Range(-950f, 950f), UnityEngine.Random.Range(560f, 900f)),
                new Vector2(18, 30), 4, "Confetti");
            bits.Add((b.rectTransform, UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(-420f, -260f), UnityEngine.Random.Range(-300f, 300f)));
        }
        for (float t = 0; t < 4.5f; t += Time.unscaledDeltaTime)
        {
            foreach (var b in bits)
            {
                if (b.rt == null) yield break;
                b.rt.anchoredPosition += new Vector2(b.vx, b.vy) * Time.unscaledDeltaTime;
                b.rt.Rotate(0, 0, b.spin * Time.unscaledDeltaTime);
            }
            yield return null;
        }
        foreach (var b in bits) if (b.rt != null) Destroy(b.rt.gameObject);
    }
}
