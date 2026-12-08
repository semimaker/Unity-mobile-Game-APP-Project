#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// EditorSafety (에디터 전용) — Unity 가 갑자기 멈추거나 튕기는 일을 줄이는 안전장치.
//
//  1) Play 중에 코드(.cs)가 바뀌면 → Play 가 끝난 뒤에 컴파일한다.
//     이 프로젝트는 Play 때 Domain Reload 를 꺼 두어서, Play 도중에 다시 컴파일하면 특히 잘 튕긴다.
//     (Preferences ▸ General ▸ Script Changes While Playing = Recompile After Finished Playing 과 같음)
//  2) Play 를 누르기 직전에 열린 씬을 자동 저장한다 → 튕겨도 씬 작업이 사라지지 않는다 (_Recovery 씬이 덜 생김).
//     메뉴 Tools ▸ Safety Detective ▸ Play 전에 씬 자동 저장 으로 켜고 끈다 (기본: 켬).
//  3) WhenIdle(일) — 컴파일·가져오기·Play 전환이 모두 끝나 한가할 때 일을 실행한다 (ArtImportWatcher 가 사용).
//
// 이 파일은 Editor 폴더에 있어 실제 게임 빌드에는 포함되지 않는다.
// ─────────────────────────────────────────────────────────────────────────────
[InitializeOnLoad]
public static class EditorSafety
{
    const string AutoSaveKey = "SafetyDetective.AutoSaveBeforePlay";
    const string AutoSaveMenu = "Tools/Safety Detective/Play 전에 씬 자동 저장";

    static EditorSafety()
    {
        EditorPrefs.SetInt("ScriptCompilationDuringPlay", 1); // 1 = Recompile After Finished Playing
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    /// <summary>Play 버튼을 누른 직전(편집 모드를 떠날 때): 바뀐 씬이 있으면 저장</summary>
    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode || !EditorPrefs.GetBool(AutoSaveKey, true)) return;
        try { EditorSceneManager.SaveOpenScenes(); }
        catch (Exception e) { Debug.LogWarning("[EditorSafety] 씬 자동 저장 실패: " + e.Message); }
    }

    [MenuItem(AutoSaveMenu)]
    static void ToggleAutoSave() => EditorPrefs.SetBool(AutoSaveKey, !EditorPrefs.GetBool(AutoSaveKey, true));

    [MenuItem(AutoSaveMenu, true)]
    static bool ToggleAutoSaveCheck()
    {
        Menu.SetChecked(AutoSaveMenu, EditorPrefs.GetBool(AutoSaveKey, true));
        return true;
    }

    /// <summary>
    /// 컴파일·에셋 가져오기·Play 전환 중이 아닐 때 work 를 실행한다 (아직 바쁘면 다음 에디터 틱으로 미룸).
    /// 실패해도 에디터가 멈추지 않도록 오류는 경고로만 남긴다.
    /// </summary>
    public static void WhenIdle(Action work)
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
            {
                WhenIdle(work); // 아직 바쁨 → 다음에
                return;
            }
            try { work(); }
            catch (Exception e) { Debug.LogWarning("[EditorSafety] 작업 실패 (에디터는 계속 동작): " + e.Message); }
        };
    }
}
#endif
