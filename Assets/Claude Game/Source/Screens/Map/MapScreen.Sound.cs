using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [화면 M01 음악 버튼] 지도 왼쪽 아래 확성기 버튼 — 배경음악 켜기/끄기 (Audio/Bgm).
//   모양: 왼쪽 위 뒤로가기 버튼(btn_Back)과 같은 흰 둥근 사각형 + 아래 두께 + 연한 갈색 아이콘
//   아이콘 그림: Game/Sound/Icon_SoundOn.png (확성기 + 소리 줄) · Icon_SoundOff.png (확성기만 — 오른쪽에 ✕ 를 그려 꺼짐 표시)
//               흰 그림이라 SoundIcon 색으로 칠해진다. 그림이 없으면 도형으로 그린 확성기를 쓴다.
//   누를 때마다 켜짐 ↔ 꺼짐 (상태는 기억됨)
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    static readonly Color SoundIcon = Pal.Hex("A0806E");     // 아이콘 색 (뒤로가기 화살표와 같은 연한 갈색)
    static readonly Color SoundSide = Pal.Hex("E9E3DD");     // 버튼 아래 두께
    /// <summary>버튼 가운데 위치 (화면 왼쪽 아래 기준, UI 픽셀) — 뒤로가기 버튼과 같은 여백</summary>
    static readonly Vector2 SoundButtonPos = new Vector2(168, 152);
    const float SoundIconSize = 52f;                          // 아이콘 크기 (UI 픽셀)

    Image soundIcon;                 // 확성기 그림 (켜짐/꺼짐 그림을 바꿔 끼움)
    GameObject soundOnMark, soundOffMark;
    Sprite soundOnSprite, soundOffSprite;

    /// <summary>지도 왼쪽 아래 확성기 버튼을 만든다 (ShowMap)</summary>
    void BuildSoundButton(RectTransform s)
    {
        var face = DS.Flat(s, Color.white, Vector2.zero, new Vector2(96, 90), 28, "SoundButton");
        face.rectTransform.Anchor(Vector2.zero, SoundButtonPos);
        UIKit.AddShadow(face, SoundSide, new Vector2(0, -8));
        face.raycastTarget = true;

        soundOnSprite = ArtLibrary.ByName("Icon_SoundOn");
        soundOffSprite = ArtLibrary.ByName("Icon_SoundOff");
        soundIcon = null; soundOnMark = null;
        if (soundOnSprite != null)
        {
            soundIcon = UIKit.Img(face.transform, SoundIcon, soundOnSprite, "Speaker");
            soundIcon.rectTransform.Place(new Vector2(0, 3), new Vector2(SoundIconSize, SoundIconSize));
            soundIcon.preserveAspect = true;
            soundIcon.raycastTarget = false;
        }
        else BuildShapeSpeaker(face.transform);

        // 꺼짐: 확성기 오른쪽(소리 줄 자리)에 ✕
        var off = UIKit.Rect(face.transform, "Mute").Place(new Vector2(SoundIconSize * 0.3f, 3), new Vector2(26, 26));
        foreach (float a in new[] { 45f, -45f })
            DS.Flat(off, SoundIcon, Vector2.zero, new Vector2(22, 5), 2.5f, "X").rectTransform.localRotation = Quaternion.Euler(0, 0, a);
        soundOffMark = off.gameObject;

        UIKit.MakeButton(face, () =>
        {
            Bgm.Toggle();
            Sfx.Play(Sfx.Click, 0.5f);
            RefreshSoundButton();
            if (Bgm.On && !Bgm.HasMusic) Debug.LogWarning($"[음악] 배경음악 파일이 없어요: Game/Sound 폴더에 '{Bgm.FileName}.mp3' 를 넣어 주세요.");
        });
        RefreshSoundButton();
    }

    /// <summary>아이콘 그림이 없을 때: 도형으로 그린 확성기 (몸통 + 나팔 + 소리 물결)</summary>
    void BuildShapeSpeaker(Transform face)
    {
        var icon = UIKit.Rect(face, "Speaker").Place(new Vector2(-10, 0), new Vector2(60, 60));
        DS.Flat(icon, SoundIcon, new Vector2(-14, 0), new Vector2(14, 20), 3, "Body");
        var cone = UIKit.Img(icon, SoundIcon, UIKit.TriangleDown, "Cone");
        cone.rectTransform.Place(new Vector2(2, 0), new Vector2(40, 30));
        cone.rectTransform.localRotation = Quaternion.Euler(0, 0, -90f); // 아래를 가리키는 삼각형 → 왼쪽이 뾰족한 나팔
        var waves = UIKit.Rect(face, "Waves").Place(new Vector2(22, 0), new Vector2(26, 56));
        waves.gameObject.AddComponent<RectMask2D>();                   // 둥근 띠의 오른쪽 절반만 = 소리 물결
        foreach (var (d, x) in new[] { (22f, -17f), (40f, -19f) })
            UIKit.Img(waves, SoundIcon, UIKit.Ring, "Wave").rectTransform.Place(new Vector2(x, 0), new Vector2(d, d));
        soundOnMark = waves.gameObject;
    }

    /// <summary>버튼 모양을 지금 음악 상태(켜짐/꺼짐)에 맞춘다</summary>
    void RefreshSoundButton()
    {
        if (soundIcon != null)
        {
            var spr = Bgm.On || soundOffSprite == null ? soundOnSprite : soundOffSprite;
            if (spr != null) soundIcon.sprite = spr;
            // 꺼짐 그림은 확성기만이라 왼쪽으로 조금 옮겨 ✕ 와 함께 가운데에 오게
            soundIcon.rectTransform.anchoredPosition = new Vector2(Bgm.On ? 0f : -8f, 3f);
        }
        if (soundOnMark != null) soundOnMark.SetActive(Bgm.On);
        if (soundOffMark != null) soundOffMark.SetActive(!Bgm.On);
    }
}
