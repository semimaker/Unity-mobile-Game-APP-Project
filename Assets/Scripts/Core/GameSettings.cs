using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// GameSettings — 메인 화면 [설정]에서 바꾸는 값. 기기에 저장되어(PlayerPrefs) 다음에 켜도 유지된다.
//   SoundOn  모든 소리 켜기/끄기 (AudioListener 볼륨)
//   VoiceOn  자막이 나올 때 나는 캐릭터 목소리 효과음 켜기/끄기
// ─────────────────────────────────────────────────────────────────────────────
public static class GameSettings
{
    public static bool SoundOn { get; private set; } = true;
    public static bool VoiceOn { get; private set; } = true;

    const string KSound = "sd_sound", KVoice = "sd_voice";
    const string OldKRes = "sd_res", OldKSize = "sd_size";

    /// <summary>저장된 설정 불러오기 (예전 화면 크기 설정 키는 지움)</summary>
    public static void Load()
    {
        if (PlayerPrefs.HasKey(OldKRes) || PlayerPrefs.HasKey(OldKSize))
        {
            PlayerPrefs.DeleteKey(OldKRes);
            PlayerPrefs.DeleteKey(OldKSize);
            PlayerPrefs.Save();
        }
        SoundOn = PlayerPrefs.GetInt(KSound, 1) == 1;
        VoiceOn = PlayerPrefs.GetInt(KVoice, 1) == 1;
        ApplyAudio();
    }

    /// <summary>효과음 켜기/끄기 (저장됨)</summary>
    public static void ToggleSound()
    {
        SoundOn = !SoundOn;
        PlayerPrefs.SetInt(KSound, SoundOn ? 1 : 0);
        PlayerPrefs.Save();
        ApplyAudio();
    }

    /// <summary>캐릭터 목소리 켜기/끄기 (저장됨)</summary>
    public static void ToggleVoice()
    {
        VoiceOn = !VoiceOn;
        PlayerPrefs.SetInt(KVoice, VoiceOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    static void ApplyAudio() => AudioListener.volume = SoundOn ? 1f : 0f;
}
