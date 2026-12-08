using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// Bgm — 배경음악. 게임 폴더에 넣은 음악 파일을 계속 반복해서 튼다 (효과음은 Sfx).
//
//   음악 파일: 게임 폴더(Assets/Claude Game/Game) 어디든 이름이 BGM_Main 인 mp3·wav·ogg 파일
//              (예: Game/Sound/BGM_Main.mp3). 넣기만 하면 그림처럼 자동으로 등록된다 (Editor/ArtImportWatcher).
//              파일이 없으면 조용히 아무것도 틀지 않는다.
//   켜기/끄기: 지도 왼쪽 아래 확성기 버튼 (MapScreen.Sound) → Bgm.Toggle(). 마지막 상태는 기억한다 (PlayerPrefs).
//   음량: Volume (효과음보다 작게 깔린다)
// ─────────────────────────────────────────────────────────────────────────────
public static class Bgm
{
    /// <summary>배경음악 파일 이름 (확장자 없이)</summary>
    public const string FileName = "BGM_Main";
    /// <summary>배경음악 음량 (0~1)</summary>
    const float Volume = 0.35f;
    const string PrefKey = "bgm_on";

    static AudioSource src;

    /// <summary>음악이 켜져 있는지 (확성기 버튼 모양도 이것을 따름)</summary>
    public static bool On { get; private set; } = true;
    /// <summary>음악 파일이 들어 있는지</summary>
    public static bool HasMusic => ArtLibrary.Clip(FileName) != null;

    /// <summary>재생기 준비 + 음악 시작 — GameManager 가 시작할 때 한 번</summary>
    public static void Init(GameObject host)
    {
        src = host.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.volume = Volume;
        On = PlayerPrefs.GetInt(PrefKey, 1) == 1;
        Refresh();
    }

    /// <summary>켜기 ↔ 끄기 (확성기 버튼)</summary>
    public static void Toggle() => SetOn(!On);

    public static void SetOn(bool on)
    {
        On = on;
        PlayerPrefs.SetInt(PrefKey, on ? 1 : 0);
        PlayerPrefs.Save();
        Refresh();
    }

    /// <summary>켜져 있고 음악 파일이 있으면 재생(이미 재생 중이면 그대로), 아니면 멈춤. 음악 파일을 새로 넣었을 때도 부르면 됨.</summary>
    public static void Refresh()
    {
        if (src == null) return;
        var clip = ArtLibrary.Clip(FileName);
        if (!On || clip == null) { if (src.isPlaying) src.Pause(); return; }
        if (src.clip != clip) { src.clip = clip; src.Play(); return; }
        if (!src.isPlaying) src.UnPause();
        if (!src.isPlaying) src.Play();
    }
}
