using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// [입력] Enter·스페이스 = 지금 화면(또는 맨 위 팝업)의 기본 버튼 · 아무도 만지지 않으면 메인 화면으로 돌아가기
// (매 프레임 Core/GameManager.cs 의 Update 가 HandleDefaultKeys · UpdateIdle 을 부른다)
// ─────────────────────────────────────────────────────────────────────────────
public partial class GameManager
{
    // ============================================================ Enter / 스페이스 = 기본 버튼
    // 화면이나 팝업마다 "기본 버튼" 하나를 정해 두면(MarkDefault), Enter·스페이스로 그 버튼이 눌린다.
    // 팝업이 떠 있으면 맨 위 팝업의 기본 버튼만 반응한다.

    /// <summary>이번 프레임의 Enter/스페이스를 이미 처리했는지 (한 번 누름으로 두 단계 넘어가지 않도록)</summary>
    public bool EnterConsumed { get; private set; }

    /// <summary>키 k 가 이번 프레임에 눌렸고 아직 처리되지 않았는지</summary>
    public bool Pressed(UnityEngine.InputSystem.Controls.KeyControl k)
        => k != null && k.wasPressedThisFrame && !EnterConsumed;

    /// <summary>매 프레임: Enter·Space = 맨 위 팝업(없으면 현재 화면)의 기본 버튼 누르기</summary>
    void HandleDefaultKeys()
    {
        EnterConsumed = false;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (!(Pressed(kb.enterKey) || Pressed(kb.spaceKey) || Pressed(kb.numpadEnterKey))) return;

        popups.RemoveAll(p => p == null);
        GameObject owner = popups.Count > 0 ? popups[popups.Count - 1] : screenGO;
        if (owner == null) return;
        var d = owner.GetComponent<DefaultAction>();
        if (d != null && d.Fire()) EnterConsumed = true;
        else if (popups.Count > 0) EnterConsumed = true; // 팝업이 떠 있으면 뒤 화면은 반응하지 않음
    }

    /// <summary>방금 만든 버튼을 글자로 찾아 기본 버튼으로 지정 (맨 위 팝업, 없으면 현재 화면에서 찾음)</summary>
    public void MarkDefaultLabel(string label)
    {
        popups.RemoveAll(p => p == null);
        Transform root = popups.Count > 0 ? popups[popups.Count - 1].transform : (screenGO != null ? screenGO.transform : null);
        var t = FindDeep(root, "Btn_" + label);
        if (t != null) MarkDefault(t.GetComponent<Button>());
    }

    /// <summary>버튼 b 를 그 버튼이 속한 화면(또는 팝업)의 기본 버튼으로 지정</summary>
    public void MarkDefault(Button b)
    {
        if (b == null) return;
        Transform t = b.transform;
        while (t != null && t.parent != popupLayer && t.parent != screenLayer) t = t.parent;
        if (t == null) return;
        var d = t.GetComponent<DefaultAction>();
        if (d == null) d = t.gameObject.AddComponent<DefaultAction>(); // (Unity 객체에는 ?? 를 쓰지 않는다)
        d.button = b;
    }

    /// <summary>이름으로 자식 찾기 (같은 이름이 여럿이면 가장 나중에 만든 것)</summary>
    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        Transform found = null;
        foreach (Transform c in root)
        {
            if (c.name == name) found = c;
            var deeper = FindDeep(c, name);
            if (deeper != null) found = deeper;
        }
        return found;
    }

    // ============================================================ 무입력 복귀
    // 체험 부스용: 아무도 만지지 않으면 "계속할까요?" → 그래도 없으면 메인 화면으로 돌아간다.

    /// <summary>키보드·마우스·터치 중 하나라도 입력이 있는지</summary>
    static bool AnyInput()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.anyKey.isPressed) return true;
        var m = Mouse.current;
        if (m != null && (m.leftButton.isPressed || m.rightButton.isPressed ||
                          m.delta.ReadValue().sqrMagnitude > 1f || Mathf.Abs(m.scroll.ReadValue().y) > 0.01f))
            return true;
        var ts = Touchscreen.current;
        return ts != null && ts.primaryTouch.press.isPressed;
    }

    /// <summary>매 프레임: 오래 입력이 없으면 안내 팝업 후 메인 화면으로 (엔딩은 일정 시간 뒤 바로)</summary>
    void UpdateIdle()
    {
        bool any = AnyInput();
        float dt = Time.unscaledDeltaTime;

        if (Current == Scr.Ending) // 엔딩은 따로: 일정 시간 지나면 바로 메인으로
        {
            endingIdle = any ? 0 : endingIdle + dt;
            if (endingIdle >= EndingAutoReturnSeconds) ShowS00();
            return;
        }
        if (Current == Scr.S00 || Current == Scr.None) { idleTimer = 0; return; }

        if (any)
        {
            idleTimer = 0;
            if (idlePopup != null) { ClosePopup(idlePopup); idlePopup = null; }
            return;
        }

        idleTimer += dt;
        if (idlePopup == null && idleTimer >= IdleWarnSeconds)
        {
            var paper = NotebookPopup("계속할까요?", "화면을 누르면 이어서 수사할 수 있어요.");
            idlePopup = paper.parent.parent.gameObject;
            DS.Btn(paper, "계속하기", new Vector2(0, -216), new Vector2(317, 119), DS.Kind.Orange,
                () => { ClosePopup(idlePopup); idlePopup = null; idleTimer = 0; }, 44);
            MarkDefaultLabel("계속하기");
            Say("계속할까요?");
        }
        else if (idlePopup != null && idleTimer >= IdleWarnSeconds + IdleResetSeconds)
        {
            ShowS00();
        }
    }
}
