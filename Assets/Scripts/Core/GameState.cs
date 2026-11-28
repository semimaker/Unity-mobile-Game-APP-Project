using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>미니게임 1개에 대한 익명 기록</summary>
[Serializable]
public class GameRecord
{
    public string game;
    public bool completed;
    public int problems;      // 푼 문제 수
    public int hintFree;      // 힌트 없이 성공한 문제 수
    public int firstTry;      // 첫 시도에 정답을 맞힌 문제 수
    public float seconds;     // 미니게임 플레이 시간
}

/// <summary>플레이 1회 기록 (이름/별명 등 개인 정보는 저장하지 않음)</summary>
[Serializable]
public class PlayRecord
{
    public string startedAt;
    public float totalSeconds;
    public bool finished;
    public GameRecord[] games;
}

[Serializable]
class RecordFile
{
    public List<PlayRecord> plays = new List<PlayRecord>();
}

// ─────────────────────────────────────────────────────────────────────────────
// GameState — 한 번의 플레이 동안 기억하는 값 + 게임에 나오는 문구 모음.
//
// ■ 플레이 정보 (메인 화면에 들어갈 때 Reset 으로 초기화)
//   Character   고른 탐정 0~2          Nickname  그 탐정 이름 (똑똑탐정 등)
//   Region      고른 활동 지역 0~4     RegionName / Station  지역 이름 / 대표역
//   Completed   사건 4개 해결 여부
//
// ■ 문구 표 (배열 번호 = 미니게임 번호 0~3: 2번 승강장 · 1번 승강장 · 안내센터 · 건널목)
//   Places / CaseNames            장소 이름 / 사건 이름
//   IntroBubble ~ IntroSteps      사건 안내 카드 (게임 시작 전)
//   SolvedLine / SolvedQuote      사건 해결 클립보드
//   RetryLine / RetryBody         "다시 해볼까요?" 클립보드
//   HintFallback                  힌트 기본 문구
//   → 기획 문구를 바꿀 때는 이 파일만 고치면 된다.
//
// ■ 기록: 개인 정보 없이 기기 안(persistentDataPath/safety_detective_records.json)에만 저장. 서버 전송 없음.
// ─────────────────────────────────────────────────────────────────────────────
public static class GameState
{
    /// <summary>고를 수 있는 탐정 이름 (S01). 고른 이름이 그대로 탐정 이름이 된다.</summary>
    public static readonly string[] FaceNames = { "똑똑탐정", "반짝탐정", "꼼꼼탐정" };

    /// <summary>활동 지역 (S01 → 지역 선택 수첩). 승강장 역명판 등에는 지역 대표역을 쓴다.</summary>
    public static readonly string[] Regions = { "수도권", "호남권", "충청권", "강원권", "영남권" };
    static readonly string[] RegionStations = { "서울", "광주송정", "대전", "강릉", "부산" };

    public static readonly string[] Places = { "2번 승강장", "1번 승강장", "안내센터", "건널목" };
    // ------------------------------------------------------------ 탐정 컨셉 문구 (사건 → 수사 → 사건 해결)
    /// <summary>지도에서 장소에 다가갔을 때 보여 줄 사건 이름</summary>
    public static readonly string[] CaseNames = { "2번 승강장 위험 행동 사건", "1번 승강장 탑승 사건", "안내센터 도움 요청 사건", "건널목 건너기 사건" };

    /// <summary>사건 안내 카드: 탐정 말풍선 / 강조 / 사건 목표 / 게임 방법 3단계</summary>
    public static readonly string[] IntroBubble =
    {
        "앗! 승강장에\n위험하게 행동하는 사람들이\n섞여 있어!",
        "앗! 기차를 타려는\n손님이\n어떻게 해야 할지",
        "앗! 기차역에서\n도움이 필요한 친구들이\n발을 동동 구르고 있어!",
        "앗! 친구가\n엄마와 떨어져서\n건널목 앞에 서 있어!",
    };
    public static readonly string[] IntroHighlight = { "찾아내자!", "고민하고 있어!", "도와줘야 해!", "위험해!" };
    public static readonly string[] IntroHeadline =
    {
        "지금, 누가 위험하게 행동하나요?",
        "손님이 안전하게 기차를 타도록 도와요!",
        "도움이 필요한 친구를 연결해요!",
        "엄마와 함께 안전하게 건너요!",
    };
    public static readonly string[][] IntroSteps =
    {
        new[] { "움직임과 서 있는\n위치를 살펴봐요.", "위험하게 행동하는\n사람을 눌러요.", "5명을 찾으면\n사건 해결!" },
        new[] { "손님의 상황을\n살펴봐요.", "알맞은 행동 카드를\n순서대로 눌러요.", "손님 3명 이상을\n도우면 사건 해결!" },
        new[] { "친구의 상황을\n살펴봐요.", "그림 조각을 끌어서\n알맞은 자리에 놓아요.", "그림 3개를 완성하면\n사건 해결!" },
        new[] { "엄마를 먼저\n찾아가요.", "경보가 울리면\n멈춰서 기다려요.", "엄마 손을 잡고 건너면\n사건 해결!" },
    };

    /// <summary>사건 해결 클립보드</summary>
    public static readonly string[] SolvedLine =
    {
        "위험하게 행동한 사람 5명을 모두 찾아냈어요!",
        "손님들이 안전하게 기차를 탈 수 있도록 도왔어요!",
        "도움이 필요한 친구들을 모두 도왔어요!",
        "엄마와 함께 건널목을 안전하게 건넜어요!",
    };
    public static readonly string[] SolvedQuote =
    {
        "승강장에서는 뛰지 않고, 안전선 뒤에서 기다리기",
        "기차를 탈 때는 차례를 지켜 조심조심 올라가기",
        "도움이 필요할 때는 역무원에게 꼭 말하기",
        "건널목은 보호자 손을 잡고 신호를 지켜 건너기",
    };

    /// <summary>다시 해볼까요? 클립보드: 한 줄 / 본문</summary>
    public static readonly string[] RetryLine =
    {
        "위험하게 행동하는 사람이 아직 승강장에 있어요.",
        "아직 도움이 필요한 손님들이 있어요.",
        "아직 도움이 필요한 친구가 있어요.",
        "친구가 아직 건널목을 건너지 못했어요.",
    };
    public static readonly string[] RetryBody =
    {
        "옷 색깔이 아니라 움직임과 서 있는 위치를\n다시 한번 꼼꼼히 살펴봐요!",
        "어떻게 하면 안전하게 기차를 탈 수 있을지\n다시 한번 생각해 봐요!",
        "누구에게 어떻게 도움을 청해야 할지\n다시 한번 생각해 봐요!",
        "어떻게 건너야 안전할지\n다시 한번 생각해 봐요!",
    };

    /// <summary>힌트 포스트잇 기본 문구 (게임에서 상황별 문구를 따로 정하지 않았을 때)</summary>
    public static readonly string[] HintFallback =
    {
        "친구들의 모습을\n자세히 살펴보세요!",
        "손님의 상황을\n다시 한 번\n생각해보아요!",
        "친구가 어떤 일을 겪고 있는지\n그림을 자세히 보고\n알맞은 조각을 찾아보세요!",
        "혼자 건너면 위험해요.\n엄마를 먼저 찾고,\n경보가 울리면 멈춰서 기다려요!",
    };

    public static int Character;
    /// <summary>탐정 이름 = 고른 얼굴 이름 (예: 똑똑탐정)</summary>
    public static string Nickname => FaceNames[Mathf.Clamp(Character, 0, FaceNames.Length - 1)];
    public static int Region;
    public static string RegionName => Regions[Mathf.Clamp(Region, 0, Regions.Length - 1)];
    /// <summary>활동 지역의 대표역 (예: 수도권 → 서울)</summary>
    public static string Station => RegionStations[Mathf.Clamp(Region, 0, RegionStations.Length - 1)];
    public static bool[] Completed = new bool[4];

    /// <summary>미니게임에서 한 번 결정하는 시간(초) — 기차 게이지가 이 시간 동안 줄어든다</summary>
    public const float DecisionSeconds = 10f;

    public static PlayRecord Record;
    static float startTime;

    public static int CompletedCount
    {
        get
        {
            int n = 0;
            foreach (var c in Completed) if (c) n++;
            return n;
        }
    }

    /// <summary>새 게임: 기록 저장 후 고른 탐정·지역·해결한 사건을 처음으로</summary>
    public static void Reset()
    {
        SaveRecord(false);
        Character = 0;
        Region = 0;
        Completed = new bool[4];
        Record = new PlayRecord
        {
            startedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            games = new GameRecord[4]
        };
        for (int i = 0; i < 4; i++) Record.games[i] = new GameRecord { game = "G0" + (i + 1) };
        startTime = Time.realtimeSinceStartup;
    }

    static string RecordPath => Path.Combine(Application.persistentDataPath, "safety_detective_records.json");

    /// <summary>
    /// 기록 저장. 미니게임을 하나라도 진행했을 때만 남기며, 한 플레이는 한 번만 저장한다.
    /// </summary>
    public static void SaveRecord(bool finished)
    {
        if (Record == null) return;
        bool touched = false;
        foreach (var g in Record.games) if (g.problems > 0 || g.completed) touched = true;
        if (!touched) { Record = null; return; }

        Record.finished = finished;
        Record.totalSeconds = Time.realtimeSinceStartup - startTime;
        try
        {
            RecordFile file = new RecordFile();
            if (File.Exists(RecordPath))
            {
                var loaded = JsonUtility.FromJson<RecordFile>(File.ReadAllText(RecordPath));
                if (loaded != null && loaded.plays != null) file = loaded;
            }
            file.plays.Add(Record);
            File.WriteAllText(RecordPath, JsonUtility.ToJson(file, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SafetyDetective] 기록 저장 실패: " + e.Message);
        }
        Record = null;
    }

}
