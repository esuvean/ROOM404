// =============================================================
//  04:04  설정 창 (왼쪽 위 톱니 버튼)
//  예전에는 톱니를 누르면 소리만 꺼지고 아이콘이 살짝 흐려질 뿐이라 알아보기 어려웠음
//  → 누르면 설정 창이 열리게 바꿈
//    · 소리 켜기 / 끄기
//    · 대사 속도 (보통 / 빠르게)
//    · 게임 방법 보기
//    · 조작 안내 처음부터 다시 보기
//    · 타이틀로 나가기 (한 번 더 눌러야 나감)
//    · [13강] 상점
//  씬에 넣을 필요 없음 (게임이 켜질 때 자동으로 만들어짐)
// =============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    public static SettingsMenu I;
    public static bool IsOpen => I != null && I.root != null && I.root.activeSelf;

    static readonly Color Gold = new Color(1f, 0.85f, 0.42f);
    static readonly Color Cream = new Color(1f, 0.93f, 0.78f);
    static readonly Color Dim = new Color(0.62f, 0.58f, 0.52f);

    static bool FastText { get => PlayerPrefs.GetInt("0404_fastText", 0) == 1; set { PlayerPrefs.SetInt("0404_fastText", value ? 1 : 0); PlayerPrefs.Save(); } }
    static bool MutedPref { get => PlayerPrefs.GetInt("0404_muted", 0) == 1; set { PlayerPrefs.SetInt("0404_muted", value ? 1 : 0); PlayerPrefs.Save(); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("SettingsMenu");
        DontDestroyOnLoad(go);
        I = go.AddComponent<SettingsMenu>();
        SceneManager.sceneLoaded += (s, m) => I.OnScene();
    }

    GameObject root;
    Text soundValue, speedValue, quitLabel;
    Image soundBox, speedBox;
    bool quitArmed;
    Font font;

    void OnScene()
    {
        SoundManager.SetMuted(MutedPref);
        if (DialogueManager.I != null) DialogueManager.I.typeSpeed = FastText ? 0.01f : 0.035f;
        if (root == null) Build();
        root.SetActive(false);

        // 톱니 버튼을 '설정 열기' 로 바꿈 (원래 붙어 있던 '소리 끄기' 는 뺌)
        var canvasGo = GameObject.Find("Canvas");   // 이 씬의 게임 화면
        var canvas = canvasGo != null ? canvasGo.GetComponent<Canvas>() : null;
        if (canvas == null) return;
        foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "GearButton" && t.TryGetComponent<Button>(out var b))
            {
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(Open);
            }
            if (t.name == "GearIcon" && t.TryGetComponent<Image>(out var icon)) icon.color = Color.white;
        }
    }

    public void Open()
    {
        SoundManager.Play("click", 0.6f);
        quitArmed = false;
        Refresh();
        root.SetActive(true);
    }

    void Close()
    {
        SoundManager.Play("click", 0.4f);
        root.SetActive(false);
    }

    void Refresh()
    {
        soundValue.text = SoundManager.Muted ? "꺼짐" : "켜짐";
        soundBox.color = SoundManager.Muted ? new Color(1, 1, 1, 0.08f) : Gold;
        soundValue.color = SoundManager.Muted ? Dim : new Color(0.1f, 0.08f, 0.06f);
        speedValue.text = FastText ? "빠르게" : "보통";
        speedBox.color = FastText ? Gold : new Color(1, 1, 1, 0.08f);
        speedValue.color = FastText ? new Color(0.1f, 0.08f, 0.06f) : Cream;
        quitLabel.text = quitArmed ? "정말 나갈까요?  한 번 더 누르면 나가요" : "타이틀로 나가기";
        quitLabel.color = quitArmed ? new Color(1f, 0.45f, 0.4f) : Cream;
    }

    void ToggleSound()
    {
        MutedPref = !SoundManager.Muted;
        SoundManager.SetMuted(MutedPref);
        SoundManager.Play("click", 0.6f);   // 켤 때 소리가 나서 바로 알 수 있음
        Refresh();
    }

    void ToggleSpeed()
    {
        FastText = !FastText;
        if (DialogueManager.I != null) DialogueManager.I.typeSpeed = FastText ? 0.01f : 0.035f;
        SoundManager.Play("click", 0.6f);
        Refresh();
    }

    void ShowHowTo()
    {
        root.SetActive(false);
        HowToPlay.ShowHelp();
    }

    void OpenShop()
    {
        root.SetActive(false);
        ShopManager.OpenShop();
    }

    void ResetGuide()
    {
        root.SetActive(false);
        SoundManager.Play("click", 0.6f);
        PlayGuide.RestartTutorial();
    }

    void Quit()
    {
        if (!quitArmed) { quitArmed = true; SoundManager.Play("error", 0.4f); Refresh(); return; }
        root.SetActive(false);
        SoundManager.Play("click", 0.6f);
        if (SceneLoader.I != null) SceneLoader.I.Load("Title", 1.0f); else SceneManager.LoadScene("Title");
    }

    // ---------- 화면 만들기 ----------
    void Build()
    {
        var ft = FindFirstObjectByType<Text>(FindObjectsInactive.Include);
        font = ft != null ? ft.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var cgo = new GameObject("SettingsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        // 씬이 바뀌면 같이 사라지고 새 씬에서 다시 만들어짐 (계속 남아 있으면 챕터가 게임 화면을 잘못 찾음)
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 620;
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(480, 854);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        root = new GameObject("Root", typeof(RectTransform));
        root.transform.SetParent(cgo.transform, false);
        var rrt = (RectTransform)root.transform; rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.sizeDelta = Vector2.zero;
        var dim = Box("Dim", root.transform, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.78f), true);
        var drt = (RectTransform)dim.transform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.sizeDelta = Vector2.zero;
        dim.AddComponent<Button>().onClick.AddListener(Close);   // 창 바깥을 누르면 닫힘

        var panel = Box("Panel", root.transform, Vector2.zero, new Vector2(400, 585), new Color(0.075f, 0.07f, 0.065f, 0.98f), true).transform;
        Box("Line", panel, new Vector2(0, 290), new Vector2(400, 3), Gold, false);
        var title = Label("Title", panel, new Vector2(0, 254), new Vector2(360, 40), "설정", 26, Gold, TextAnchor.MiddleCenter);
        title.fontStyle = FontStyle.Bold;

        // 소리
        Label("SoundLabel", panel, new Vector2(-70, 182), new Vector2(200, 50), "소리", 20, Cream, TextAnchor.MiddleLeft);
        var sb = Box("SoundButton", panel, new Vector2(110, 182), new Vector2(120, 50), Gold, true);
        sb.AddComponent<Button>().onClick.AddListener(ToggleSound);
        soundBox = sb.GetComponent<Image>();
        soundValue = Label("Text", sb.transform, Vector2.zero, new Vector2(120, 50), "켜짐", 19, Cream, TextAnchor.MiddleCenter);

        // 대사 속도
        Label("SpeedLabel", panel, new Vector2(-70, 117), new Vector2(200, 50), "대사 속도", 20, Cream, TextAnchor.MiddleLeft);
        var spb = Box("SpeedButton", panel, new Vector2(110, 117), new Vector2(120, 50), Gold, true);
        spb.AddComponent<Button>().onClick.AddListener(ToggleSpeed);
        speedBox = spb.GetComponent<Image>();
        speedValue = Label("Text", spb.transform, Vector2.zero, new Vector2(120, 50), "보통", 19, Cream, TextAnchor.MiddleCenter);

        Box("Sep", panel, new Vector2(0, 72), new Vector2(340, 2), new Color(1, 1, 1, 0.08f), false);

        WideButton(panel, new Vector2(0, 27), "상점 (코인 · 광고 제거)", OpenShop);   // [13강]
        WideButton(panel, new Vector2(0, -38), "게임 방법 보기", ShowHowTo);
        WideButton(panel, new Vector2(0, -103), "조작 안내 처음부터 다시 보기", ResetGuide);
        quitLabel = WideButton(panel, new Vector2(0, -168), "타이틀로 나가기", Quit);

        var close = Box("CloseButton", panel, new Vector2(0, -243), new Vector2(200, 50), new Color(1, 1, 1, 0.14f), true);
        close.AddComponent<Button>().onClick.AddListener(Close);
        Label("Text", close.transform, Vector2.zero, new Vector2(200, 50), "닫기", 20, Cream, TextAnchor.MiddleCenter);

        root.SetActive(false);
    }

    Text WideButton(Transform panel, Vector2 pos, string text, UnityEngine.Events.UnityAction onClick)
    {
        var b = Box("Button", panel, pos, new Vector2(340, 52), new Color(1, 1, 1, 0.07f), true);
        b.AddComponent<Button>().onClick.AddListener(onClick);
        return Label("Text", b.transform, Vector2.zero, new Vector2(340, 52), text, 18, Cream, TextAnchor.MiddleCenter);
    }

    GameObject Box(string name, Transform parent, Vector2 pos, Vector2 size, Color c, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = raycast;
        return go;
    }

    Text Label(string name, Transform parent, Vector2 pos, Vector2 size, string s, int fontSize, Color c, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.GetComponent<Text>();
        t.font = font; t.text = s; t.fontSize = fontSize; t.color = c; t.alignment = align;
        t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
