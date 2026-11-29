// =============================================================
//  04:04 광고 관리자
//  - 게임이 켜질 때 자동으로 DummyAds / AdStats / AuthManager 를 만들어 둠 (씬에 따로 넣을 필요 없음)
//  - 전면 광고 : 챕터 클리어 → 복도를 지나 다음 챕터로 넘어갈 때  (빈도 제한)
//  - 보상형 광고 : 힌트 전구. 단계마다 첫 힌트는 무료, 다음 힌트는 "광고 보고 힌트 보기"
// =============================================================
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AdManager : MonoBehaviour
{
    public static AdManager I;

    // ---------- 자동 생성 ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("Ads (DummyAds + AdStats)");
        DontDestroyOnLoad(go);
        go.AddComponent<DummyAds>();
        go.AddComponent<AuthManager>();
        go.AddComponent<AdStats>();
        I = go.AddComponent<AdManager>();
    }

    void Awake()
    {
        SceneManager.sceneLoaded += (s, m) => FindFont();
    }

    void FindFont()
    {
        // 씬에 있는 게임 글꼴(Galmuri)을 광고 화면에도 씀
        var t = FindFirstObjectByType<Text>(FindObjectsInactive.Include);
        if (t != null && t.font != null) { font = t.font; DummyAds.font = font; }
    }

    // =========================================================
    //  전면 광고 (빈도 제한)
    // =========================================================
    static int clears;                   // 이번 실행에서 챕터를 넘어간 횟수 (static: 씬을 바꿔도 남음)
    static float lastAdTime = -999f;     // 마지막 전면 광고를 띄운 시각

    // ClearScreen 에서 다음 챕터로 넘어가기 직전에 부름. 광고가 뜨든 안 뜨든 next 는 반드시 불림
    public static void BetweenChapters(Action next)
    {
        clears++;
        bool enoughPlays = clears >= AdConfig.FirstAdAfterClears;                                        // 첫 클리어 뒤에는 띄우지 않음
        float since = Time.realtimeSinceStartup - lastAdTime;
        bool enoughTime = since > AdConfig.InterstitialCooldown;                                          // 마지막 광고 뒤 일정 시간
        bool ready = DummyAds.Instance != null && DummyAds.Instance.IsInterstitialReady();               // 광고가 준비됐는가

        if (enoughPlays && enoughTime && ready)
        {
            lastAdTime = Time.realtimeSinceStartup;
            AdStats.Instance.Count("interstitial");
            DummyAds.Instance.ShowInterstitial(next);
        }
        else
        {
            Debug.Log("[Ads] 전면 광고 건너뜀 → " + (!enoughPlays ? "첫 클리어" : !enoughTime ? $"쿨다운 중 (남은 {AdConfig.InterstitialCooldown - since:F0}초)" : "광고 없음 (No Fill)"));
            next();
        }
    }

    // =========================================================
    //  보상형 광고 : 힌트
    // =========================================================
    public static bool PopupOpen => I != null && I.popup != null && I.popup.activeSelf;

    Font font;
    GameObject popup, adButton;
    Text bodyText, adButtonText;
    Action<bool> hintCallback;
    bool rewardHandled;

    // 챕터의 OnHint 에서 부름. number = 몇 번째 힌트인지 (2 또는 3)
    public static void AskHintAd(int number, Action<bool> onDone)
    {
        if (I == null) { onDone(true); return; }   // 광고 시스템이 없으면 그냥 힌트를 줌
        I.Open(number, onDone);
    }

    void Open(int number, Action<bool> onDone)
    {
        if (popup == null) BuildPopup();
        hintCallback = onDone;
        adButtonText.text = $"광고 보고 힌트 {number}/3 보기";
        popup.SetActive(true);
        Refresh();
    }

    void Update()
    {
        if (PopupOpen) Refresh();   // 창이 떠 있는 동안 광고가 준비되면 버튼이 나타남
    }

    void Refresh()
    {
        bool ready = DummyAds.Instance != null && DummyAds.Instance.IsRewardedReady();
        adButton.SetActive(ready);   // 광고가 없으면 보상 버튼을 숨김
        bodyText.text = ready
            ? "더 자세한 힌트는\n짧은 광고를 끝까지 보면 열립니다."
            : "지금은 볼 수 있는 광고가 없습니다.\n잠시 후 다시 눌러 주세요.";
    }

    void OnWatch()
    {
        SoundManager.Play("click", 0.6f);
        popup.SetActive(false);
        rewardHandled = false;
        DummyAds.Instance.ShowRewarded(OnRewardClosed);
    }

    void OnRewardClosed(bool earned)
    {
        if (rewardHandled) return;   // 보상 콜백이 두 번 와도 한 번만 지급
        rewardHandled = true;
        if (earned) AdStats.Instance.Count("rewarded");
        var cb = hintCallback; hintCallback = null;
        cb?.Invoke(earned);          // earned=false 면 챕터 쪽에서 안내만 함 (보상 없음)
    }

    void OnClose()
    {
        SoundManager.Play("click", 0.4f);
        popup.SetActive(false);
        hintCallback = null;
    }

    // ---------- 힌트 광고 창 (코드로 만듦) ----------
    void BuildPopup()
    {
        if (font == null) FindFont();
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var cgo = new GameObject("AdPopupCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        // 씬이 바뀌면 같이 사라지고 새 씬에서 다시 만들어짐 (계속 남아 있으면 챕터가 게임 화면을 잘못 찾음)
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(480, 854);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // 어두운 배경 (뒤의 게임이 눌리지 않게)
        popup = Box("Dim", cgo.transform, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.7f), true);
        var dimRt = popup.GetComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero; dimRt.anchorMax = Vector2.one;

        // 창
        var panel = Box("Panel", popup.transform, Vector2.zero, new Vector2(400, 290), new Color(0.08f, 0.09f, 0.11f, 0.97f), true);
        Box("Line", panel.transform, new Vector2(0, 143), new Vector2(400, 3), new Color(1f, 0.86f, 0.45f, 0.9f), false);

        Label("Title", panel.transform, new Vector2(0, 100), new Vector2(360, 40), "HINT", 26, new Color(1f, 0.86f, 0.45f));
        bodyText = Label("Body", panel.transform, new Vector2(0, 35), new Vector2(360, 80), "", 19, new Color(0.9f, 0.9f, 0.9f));

        adButton = Box("WatchAdButton", panel.transform, new Vector2(0, -45), new Vector2(330, 58), new Color(1f, 0.86f, 0.45f), true);
        adButton.AddComponent<Button>().onClick.AddListener(OnWatch);
        adButtonText = Label("Text", adButton.transform, Vector2.zero, new Vector2(330, 58), "", 19, new Color(0.08f, 0.08f, 0.1f));

        var close = Box("CloseButton", panel.transform, new Vector2(0, -112), new Vector2(160, 44), new Color(1, 1, 1, 0.08f), true);
        close.AddComponent<Button>().onClick.AddListener(OnClose);
        Label("Text", close.transform, Vector2.zero, new Vector2(160, 44), "닫기", 18, new Color(0.75f, 0.75f, 0.75f));

        popup.SetActive(false);
    }

    GameObject Box(string name, Transform parent, Vector2 pos, Vector2 size, Color c, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = raycast;
        return go;
    }

    Text Label(string name, Transform parent, Vector2 pos, Vector2 size, string s, int fontSize, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.GetComponent<Text>();
        t.font = font; t.text = s; t.fontSize = fontSize; t.color = c;
        t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
