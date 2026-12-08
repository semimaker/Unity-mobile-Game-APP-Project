using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// Sfx — 효과음. 소리 파일 없이 코드로 음(사인파)을 만들어 쓴다.
//
//   사용: Sfx.Play(Sfx.Correct)   /  반복음: Sfx.PlayLoop(Sfx.Train) · Sfx.StopLoop()
//   종류: Click 버튼 · Correct 정답 · Wrong 오답(부드럽게) · Bell 안내 · Sparkle 반짝 · Train 기차
//         Fanfare 축하 · Stamp 도장 · Alert 경보 · Talk 캐릭터 목소리 · Brake 열차 브레이크 "치이이익"
//   실제 소리 파일로 바꾸려면 Init 에서 해당 변수에 AudioClip 을 넣으면 된다.
//   (기획 정책: 오답은 부드러운 소리만, 사고 장면·강한 경고음은 쓰지 않는다)
// ─────────────────────────────────────────────────────────────────────────────
public static class Sfx
{
    static AudioSource src;
    static AudioSource loopSrc;
    public static AudioClip Click, Correct, Wrong, Bell, Sparkle, Train, Fanfare, Stamp, Alert, Talk, Brake;

    const int Rate = 44100;

    /// <summary>소리 재생기(AudioSource) 준비 — GameManager 가 시작할 때 한 번</summary>
    public static void Init(GameObject host)
    {
        src = host.AddComponent<AudioSource>();
        src.playOnAwake = false;
        loopSrc = host.AddComponent<AudioSource>();
        loopSrc.playOnAwake = false;
        loopSrc.loop = true;

        Click = Notes("click", new[] { 1200f }, 0.05f, 0.5f, 0);
        Correct = Notes("correct", new[] { 1046.5f, 1318.5f, 1568f }, 0.11f, 0.55f, 0);
        Wrong = Notes("wrong", new[] { 392f, 311f }, 0.16f, 0.35f, 1);
        Sparkle = Notes("sparkle", new[] { 2093f, 2637f, 3136f, 4186f }, 0.06f, 0.3f, 0);
        Fanfare = Notes("fanfare", new[] { 523f, 659f, 784f, 1046f, 784f, 1046f }, 0.14f, 0.5f, 1);
        Stamp = Notes("stamp", new[] { 140f }, 0.18f, 0.8f, 1);
        Bell = Notes("bell", new[] { 760f, 640f, 760f, 640f, 760f, 640f }, 0.28f, 0.35f, 0);
        Alert = Notes("alert", new[] { 880f, 660f }, 0.18f, 0.3f, 0);
        Train = Rumble("train", 2.6f);
        Talk = Babble("talk", 7);
        Brake = BrakeHiss("brake", 2.6f);
    }

    /// <summary>
    /// 열차가 역에 들어오며 브레이크를 거는 "치이이익" 소리:
    /// 공기 빠지는 쉬익(높은 잡음) + 바퀴 끼익(높은 음이 조금씩 내려감), 멈출 때 "칙" 하고 끝남.
    /// </summary>
    static AudioClip BrakeHiss(string name, float dur)
    {
        int total = (int)(dur * Rate);
        var data = new float[total];
        var rnd = new System.Random(11);
        float prev = 0, hp = 0;
        for (int i = 0; i < total; i++)
        {
            float t = i / (float)Rate;
            float k = t / dur;
            // 쉬익: 하이패스 잡음 (처음 0.08초 동안 커지고, 끝으로 갈수록 작아짐)
            float n = (float)(rnd.NextDouble() * 2 - 1);
            hp = 0.92f * (hp + n - prev);
            prev = n;
            float hissEnv = Mathf.Min(1f, t / 0.08f) * (1f - k * 0.75f);
            // 끼익: 2600Hz → 1700Hz 로 내려가며 살짝 떨림, 멈추기 직전에 사라짐
            float f = Mathf.Lerp(2600f, 1700f, k);
            float squeal = Mathf.Sin(2 * Mathf.PI * f * t + Mathf.Sin(t * 2 * Mathf.PI * 7f) * 3f);
            float squealEnv = Mathf.Min(1f, t / 0.3f) * Mathf.Clamp01((0.85f - k) / 0.2f);
            // 칙: 멈추는 순간 짧게 공기 빠지는 소리
            float chuk = k > 0.86f ? Mathf.Exp(-(t - dur * 0.86f) * 14f) : 0f;
            float s = hp * 0.32f * hissEnv + squeal * 0.07f * squealEnv + hp * 0.45f * chuk;
            float fade = Mathf.Clamp01((dur - t) / 0.12f);
            data[i] = s * fade;
        }
        var clip = AudioClip.Create(name, total, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>효과음 한 번 재생 (vol 0~1)</summary>
    public static void Play(AudioClip c, float vol = 0.7f)
    {
        if (src != null && c != null) src.PlayOneShot(c, vol);
    }

    /// <summary>반복 소리 시작 (경보음 등)</summary>
    public static void PlayLoop(AudioClip c, float vol = 0.4f)
    {
        if (loopSrc == null || c == null) return;
        loopSrc.clip = c;
        loopSrc.volume = vol;
        loopSrc.Play();
    }

    /// <summary>반복 소리 멈춤</summary>
    public static void StopLoop()
    {
        if (loopSrc != null) loopSrc.Stop();
    }

    /// <summary>음표 나열. wave 0 = 사인(맑은 소리), 1 = 삼각파(부드러운 소리)</summary>
    static AudioClip Notes(string name, float[] freqs, float noteDur, float vol, int wave)
    {
        int per = (int)(noteDur * Rate);
        int total = per * freqs.Length + (int)(0.15f * Rate);
        var data = new float[total];
        for (int n = 0; n < freqs.Length; n++)
        {
            float f = freqs[n];
            int start = n * per;
            int len = Mathf.Min(total - start, per + (int)(0.15f * Rate));
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.006f) * Mathf.Exp(-t * 9f);
                float ph = t * f;
                float s = wave == 0
                    ? Mathf.Sin(2 * Mathf.PI * ph) * 0.8f + Mathf.Sin(4 * Mathf.PI * ph) * 0.2f
                    : 1f - 4f * Mathf.Abs(Mathf.Repeat(ph + 0.25f, 1f) - 0.5f);
                data[start + i] += s * env * vol;
            }
        }
        var clip = AudioClip.Create(name, total, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>
    /// 캐릭터(NPC)가 말할 때의 귀여운 옹알이 소리 (녹음된 목소리 대신 사용).
    /// 음절마다 높낮이가 조금씩 다른 짧은 소리.
    /// </summary>
    static AudioClip Babble(string name, int syllables)
    {
        float syl = 0.075f, gap = 0.025f;
        int per = (int)((syl + gap) * Rate);
        int total = per * syllables;
        var data = new float[total];
        var rnd = new System.Random(3);
        for (int s = 0; s < syllables; s++)
        {
            float f = 420f + (float)rnd.NextDouble() * 260f;
            int start = s * per;
            int len = (int)(syl * Rate);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Sin(Mathf.PI * t / syl);
                float ph = 2 * Mathf.PI * f * t;
                // 부드러운 모음 느낌 (기본음 + 배음)
                data[start + i] = (Mathf.Sin(ph) * 0.7f + Mathf.Sin(ph * 2f) * 0.2f + Mathf.Sin(ph * 3f) * 0.1f) * env * 0.35f;
            }
        }
        var clip = AudioClip.Create(name, total, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>열차가 지나가는 낮은 덜컹 소리</summary>
    static AudioClip Rumble(string name, float dur)
    {
        int total = (int)(dur * Rate);
        var data = new float[total];
        var rnd = new System.Random(7);
        float lp = 0;
        for (int i = 0; i < total; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rnd.NextDouble() * 2 - 1);
            lp += (noise - lp) * 0.04f;
            float clack = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI * 3.2f)), 16f);
            float env = Mathf.Sin(Mathf.PI * t / dur);
            data[i] = (lp * 1.6f + clack * 0.3f * Mathf.Sin(t * 2 * Mathf.PI * 90f)) * env * 0.5f;
        }
        var clip = AudioClip.Create(name, total, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
