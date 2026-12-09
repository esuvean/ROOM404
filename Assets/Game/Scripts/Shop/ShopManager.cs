// =============================================================
//  04:04 상점 · 결제 · 데이터 추적 관리자   (네트워크 프로그래밍 13강 + 14강)
//
//  게임이 켜질 때 자동으로 만들어짐 (씬에 따로 넣을 필요 없음)
//   - DummyIAP (13강 결제 모듈)       : 결제 창, 코인 서버 저장, 구매 기록, 보유 상품 복원
//   - DummyAnalytics (14강 추적 모듈) : 이벤트를 Firebase events 에 쌓음
//   - 게스트 로그인이 끝나면 두 모듈을 초기화 (Init)
//
//  상품
//   coin_100       코인 100개     1,200원  소모성   → 광고 안 보고 힌트 보기 (힌트 1개 = 코인 30개)
//                  코인은 플레이로도 쌓임 : ◆ 반짝이는 물건을 처음 조사할 때마다 +1 (EarnCoin)
//   ending_replay  엔딩 다시보기  1,100원  한 번만  → 타이틀에서 관제실 선택 장면부터 다시 (최저가, 결제 유도 상품)
//   no_ads         광고 제거      3,300원  한 번만  → 챕터 사이 전면 광고만 끔 (보상형은 남김)
//
//  화면 (코드로 만듦)
//   - 상점 창 : 타이틀의 [상점], 설정 창의 [상점], 힌트 창의 [코인 상점]
//   - 엔딩 다시보기 창 : 타이틀의 [엔딩 다시보기] (엔딩을 하나라도 본 뒤에 나타남)
// =============================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    public static ShopManager I;

    public const string Coin = "coin_100", Replay = "ending_replay", NoAds = "no_ads";

    static readonly Color Gold = new Color(1f, 0.85f, 0.42f);
    static readonly Color Cream = new Color(1f, 0.93f, 0.78f);
    static readonly Color Dim = new Color(0.62f, 0.58f, 0.52f);
    static readonly Color Ink = new Color(0.1f, 0.08f, 0.06f);

    // 코인이나 보유 상품이 바뀌면 불림 (DummyIAP.OnChanged 는 하나만 연결되므로 여기서 나눠 줌)
    public static event Action Changed;

    public static bool AnyOpen => I != null && ((I.shopRoot != null && I.shopRoot.activeSelf) || (I.replayRoot != null && I.replayRoot.activeSelf));
    public static bool EndingSeen => PlayerPrefs.GetInt("0404_endingA", 0) == 1 || PlayerPrefs.GetInt("0404_endingB", 0) == 1;

    // ---------- 자동 생성 ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (I != null) return;

        // 13강 결제 모듈
        var iapGo = new GameObject("DummyIAP");
        DontDestroyOnLoad(iapGo);
        var iap = iapGo.AddComponent<DummyIAP>();
        iap.dbUrl = AdConfig.DbUrl;
        iap.products = new DummyProduct[]
        {
            new DummyProduct { id = Coin,   title = "코인 100개",    price = "1,200원", type = ProductType.Consumable,    coins = 100 },
            new DummyProduct { id = Replay, title = "엔딩 다시보기", price = "1,100원", type = ProductType.NonConsumable, coins = 0 },
            new DummyProduct { id = NoAds,  title = "광고 제거",     price = "3,300원", type = ProductType.NonConsumable, coins = 0 },
        };
        iap.testMode = TestMode.Normal;          // 테스트할 때 Inspector 에서 Always Fail / Pending 으로 바꿔 봄

        // 14강 추적 모듈
        var daGo = new GameObject("DummyAnalytics");
        DontDestroyOnLoad(daGo);
        daGo.AddComponent<DummyAnalytics>().dbUrl = AdConfig.DbUrl;

        var go = new GameObject("ShopManager");
        DontDestroyOnLoad(go);
        I = go.AddComponent<ShopManager>();

        DummyIAP.OnChanged = () => { Changed?.Invoke(); };
        AuthManager.OnLogin += OnLogin;
        SceneManager.sceneLoaded += (s, m) => I.OnScene(s);
    }

    // 게스트 로그인 (또는 1시간마다 토큰 갱신) 이 끝나면 두 모듈을 초기화
    static string iapUid = "";   // 지금 결제 모듈에 로그인된 손님
    static void OnLogin()
    {
        Track.Init();
        // 새 토큰을 모듈에 넘기려면 다시 Init (서버에서 코인과 보유 상품을 다시 읽어 옴 = 구매 복원)
        iapUid = AuthManager.Uid;
        DummyIAP.Init(AuthManager.Uid, AuthManager.IdToken, () => Changed?.Invoke());
    }

    // ---------- 씬마다 : 이벤트 기록 + 타이틀 버튼 ----------
    void OnScene(Scene s)
    {
        if (font == null) FindFont();
        string n = s.name;
        if (n.StartsWith("Chapter0") && n.Length > 9)
        {
            int ch = n[8] - '0';
            if (n.EndsWith("_Clear"))
                Track.Log("chapter_clear", "chapter", ch, "seconds", Mathf.RoundToInt(Mathf.Max(0, GameState.clearSeconds)));
            else if (!GameState.retryChoice)                           // 엔딩 다시보기로 들어온 Chapter 4 는 시작으로 세지 않음
                Track.Log("chapter_start", "chapter", ch);
        }
        if (n == "Ending") Track.Log("ending", "type", GameState.ending, "replay", GameState.fromRetry);
        if (n == "Title") BuildTitleButtons();
        else AddGearShopButton();
    }

    // 챕터 화면 : 왼쪽 위 톱니(설정) 바로 옆에 [상점] 버튼
    void AddGearShopButton()
    {
        var canvasGo = GameObject.Find("Canvas");   // 이 씬의 게임 화면
        if (canvasGo == null) return;
        Transform gear = null;
        foreach (var t in canvasGo.GetComponentsInChildren<Transform>(true)) if (t.name == "GearButton") { gear = t; break; }
        if (gear == null) return;
        var g = (RectTransform)gear;
        var b = Box("ShopButton", g.parent, Vector2.zero, g.sizeDelta, new Color(0, 0, 0, 0), true);
        var rt = (RectTransform)b.transform;
        rt.anchorMin = g.anchorMin; rt.anchorMax = g.anchorMax; rt.pivot = g.pivot;
        rt.sizeDelta = g.sizeDelta;
        rt.anchoredPosition = g.anchoredPosition + new Vector2(g.sizeDelta.x + 2, 0);   // 톱니 오른쪽에 붙임
        b.AddComponent<Button>().onClick.AddListener(() => { if (!AnyOpen) OpenShop(); });
        // 톱니와 같은 크기·같은 색의 도트 아이콘 (쇼핑백 + 금화) : Resources/icon_shop.png
        var icon = Box("ShopIcon", b.transform, Vector2.zero, new Vector2(24, 24), Color.white, false);
        var spr = Resources.Load<Sprite>("icon_shop");
        if (spr != null) icon.GetComponent<Image>().sprite = spr;
        else { Destroy(icon); Label("Text", b.transform, Vector2.zero, new Vector2(44, 30), "상점", 15, Gold); }
    }

    Font font;
    void FindFont()
    {
        var t = FindFirstObjectByType<Text>(FindObjectsInactive.Include);
        if (t != null && t.font != null) font = t.font;
        if (font != null) DummyIAP.font = font;
    }

    // =========================================================
    //  구매 (토큰이 오래됐으면 다시 로그인한 뒤에 결제 창을 띄움)
    // =========================================================
    public static void Buy(string id, Action<PurchaseResult> onResult)
    {
        if (I == null) return;
        I.StartCoroutine(I.BuyCo(id, onResult));
    }

    IEnumerator BuyCo(string id, Action<PurchaseResult> onResult)
    {
        if (AuthManager.Instance != null && AuthManager.Uid != "" && AuthManager.Instance.TokenOld)
        {
            yield return AuthManager.Instance.Login();
            for (float t = 0; t < 5f && !DummyIAP.IsReady; t += Time.unscaledDeltaTime) yield return null;
        }
        DummyIAP.Buy(id, r =>
        {
            // [14강] 성공만이 아니라 취소, 실패, 대기도 기록해야 결제 창에서 몇 명이 돌아서는지 알 수 있음
            Track.Log("purchase", "product", r.productId, "state", r.state.ToString());
            onResult?.Invoke(r);
        });
    }

    // =========================================================
    //  플레이로 얻는 코인 : ◆ 반짝이는 물건을 처음 조사할 때마다 +1  (PlayGuide 가 부름)
    //  빠르게 여러 개를 눌러도 하나씩 차례로 서버에 더함 (동시에 보내면 숫자가 덮어써짐)
    // =========================================================
    static int earnWaiting;
    static bool earning;

    public static void EarnCoin(RectTransform at)
    {
        if (I == null || !DummyIAP.IsReady) return;          // 서버에 연결되기 전에는 쌓지 않음
        earnWaiting += AdConfig.SparkleCoin;
        I.ShowPlus(at);
        if (!earning) I.StartCoroutine(I.EarnCo());
    }

    IEnumerator EarnCo()
    {
        earning = true;
        while (earnWaiting > 0)
        {
            int n = earnWaiting; earnWaiting = 0;
            bool? ok = null;
            DummyIAP.Earn(n, r => ok = r);
            while (ok == null) yield return null;
            if (ok.Value) Track.Log("coin_earn", "amount", n, "where", "sparkle");   // [14강] 무료 재화가 얼마나 쌓이는지
        }
        earning = false;
    }

    // 물건 위에 "+1 코인" 이 떠오름
    void ShowPlus(RectTransform at)
    {
        EnsureCanvas();
        if (at == null) return;
        var ownerCanvas = at.GetComponentInParent<Canvas>();
        Camera cam = ownerCanvas != null && ownerCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? ownerCanvas.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, at.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvasGo.transform, screen, null, out var local);
        var t = Label("PlusCoin", canvasGo.transform, local + new Vector2(0, 20), new Vector2(160, 30), "+" + AdConfig.SparkleCoin + " 코인", 18, Gold);
        t.fontStyle = FontStyle.Bold;
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
        StartCoroutine(FloatUp(t));
    }

    IEnumerator FloatUp(Text t)
    {
        var rt = (RectTransform)t.transform;
        Vector2 from = rt.anchoredPosition;
        for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 1.1f)
        {
            if (t == null) yield break;
            rt.anchoredPosition = from + new Vector2(0, 40f * k);
            t.color = new Color(Gold.r, Gold.g, Gold.b, 1f - k * k);
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    // 결과마다 다른 안내 (13강 2.4, 2.7)
    public static string Describe(PurchaseResult r)
    {
        switch (r.state)
        {
            case PurchaseState.Success: return "구매 완료";
            case PurchaseState.Pending: return "결제 대기 중. 완료되면 자동으로 들어옵니다";
            case PurchaseState.AlreadyOwned: return "이미 가지고 있는 상품입니다";
            default: return "구매 안 됨: " + r.message;   // 취소, 결제 실패, 초기화 전 ...
        }
    }

    // =========================================================
    //  상점 창
    // =========================================================
    GameObject canvasGo, shopRoot, replayRoot;
    Text coinText, statusText;
    readonly Dictionary<string, Text> rowText = new Dictionary<string, Text>();
    readonly Dictionary<string, Button> rowButton = new Dictionary<string, Button>();

    public static void OpenShop(string message = "")
    {
        if (I == null) return;
        I.EnsureCanvas();
        if (I.shopRoot == null) I.BuildShop();
        SoundManager.Play("click", 0.6f);
        I.statusText.text = message;
        I.shopRoot.SetActive(true);
        I.RefreshShop();
        Track.Log("shop_open");
    }

    void EnsureCanvas()
    {
        if (canvasGo != null) return;
        if (font == null) FindFont();
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        canvasGo = new GameObject("ShopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);   // 씬이 바뀌어도 남음 (이름이 "Canvas" 가 아니라 챕터가 헷갈리지 않음)
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 700;                         // 설정 창(620), 힌트 창(500) 보다 위
        var sc = canvasGo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(480, 854);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Changed += () => { RefreshShop(); RefreshReplay(); };
    }

    void BuildShop()
    {
        shopRoot = FullDim("ShopRoot", CloseShop);
        var panel = Box("Panel", shopRoot.transform, Vector2.zero, new Vector2(410, 600), new Color(0.075f, 0.07f, 0.065f, 0.98f), true).transform;
        Box("Line", panel, new Vector2(0, 298), new Vector2(410, 3), Gold, false);
        Label("Title", panel, new Vector2(0, 262), new Vector2(360, 40), "SHOP", 28, Gold).fontStyle = FontStyle.Bold;
        Label("Note", panel, new Vector2(0, 228), new Vector2(380, 26), "테스트 결제 (실제 결제 아님)", 15, Dim);
        coinText = Label("Coins", panel, new Vector2(0, 198), new Vector2(380, 34), "", 21, Cream);
        Label("Earn", panel, new Vector2(0, 168), new Vector2(380, 22), "◆ 반짝이는 물건을 처음 조사할 때마다 코인 +1", 14, Dim);

        Row(panel, new Vector2(0, 112), Coin, "광고 안 보고 힌트 보기 (힌트 1개 = 코인 " + AdConfig.HintCoinCost + "개)");
        Row(panel, new Vector2(0, 22), Replay, "처음부터 하지 않고 관제실 선택 장면부터");
        Row(panel, new Vector2(0, -68), NoAds, "챕터 사이 광고만 꺼짐 (힌트 광고는 그대로)");

        statusText = Label("Status", panel, new Vector2(0, -150), new Vector2(380, 50), "", 17, Gold);

        var close = Box("CloseButton", panel, new Vector2(0, -235), new Vector2(200, 52), new Color(1, 1, 1, 0.14f), true);
        close.AddComponent<Button>().onClick.AddListener(CloseShop);
        Label("Text", close.transform, Vector2.zero, new Vector2(200, 52), "닫기", 20, Cream);
        shopRoot.SetActive(false);
    }

    void Row(Transform panel, Vector2 pos, string id, string desc)
    {
        var b = Box("Buy_" + id, panel, pos, new Vector2(370, 78), new Color(1, 1, 1, 0.08f), true);
        var btn = b.AddComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            SoundManager.Play("click", 0.6f);
            statusText.text = "";
            Buy(id, r => { statusText.text = Describe(r); RefreshShop(); });
        });
        rowButton[id] = btn;
        rowText[id] = Label("Text", b.transform, new Vector2(0, 12), new Vector2(350, 34), "", 20, Cream);
        Label("Desc", b.transform, new Vector2(0, -18), new Vector2(350, 26), desc, 14, Dim);
    }

    void RefreshShop()
    {
        if (shopRoot == null || !shopRoot.activeSelf) return;
        bool ready = DummyIAP.IsReady;
        coinText.text = ready ? "보유 코인  " + DummyIAP.Coins : "서버에 연결하는 중…";
        foreach (var id in new[] { Coin, Replay, NoAds })
        {
            var p = DummyIAP.GetProduct(id);
            bool owned = DummyIAP.IsOwned(id);
            rowText[id].text = owned ? p.title + "  ·  보유 중" : p.title + "   " + p.price;   // 이름과 가격은 모듈에서 받음
            rowText[id].color = owned ? Dim : Cream;
            rowButton[id].interactable = ready;   // 초기화가 끝난 뒤에 열기
        }
    }

    void CloseShop()
    {
        SoundManager.Play("click", 0.4f);
        shopRoot.SetActive(false);
        RefreshTitle();
    }

    // =========================================================
    //  엔딩 다시보기
    // =========================================================
    Text replayBody, replayButtonText;
    bool replayWaiting;

    public static void AskReplay()
    {
        if (I == null) return;
        SoundManager.Play("click", 0.6f);
        if (DummyIAP.IsOwned(Replay)) { StartReplay(); return; }
        I.EnsureCanvas();
        if (I.replayRoot == null) I.BuildReplay();
        I.replayWaiting = false;
        I.replayBody.text = "처음부터 다시 하지 않고\n관제실의 마지막 선택 장면부터\n두 결말을 몇 번이든 다시 볼 수 있습니다.";
        I.replayRoot.SetActive(true);
        I.RefreshReplay();
        Track.Log("paywall_show", "product", Replay);
    }

    static void StartReplay()
    {
        Track.Log("ending_replay");
        if (I.replayRoot != null) I.replayRoot.SetActive(false);
        GameState.retryChoice = true;          // Chapter 4 가 관제실 선택 장면부터 시작함 (엔딩 화면의 '다른 결말 보기' 와 같은 길)
        SceneLoader.I.Load("Chapter04_WakeUp", 1.0f);
    }

    void BuildReplay()
    {
        replayRoot = FullDim("ReplayRoot", CloseReplay);
        var panel = Box("Panel", replayRoot.transform, Vector2.zero, new Vector2(400, 380), new Color(0.075f, 0.07f, 0.065f, 0.98f), true).transform;
        Box("Line", panel, new Vector2(0, 188), new Vector2(400, 3), Gold, false);
        Label("Title", panel, new Vector2(0, 150), new Vector2(360, 40), "엔딩 다시보기", 26, Gold).fontStyle = FontStyle.Bold;
        replayBody = Label("Body", panel, new Vector2(0, 60), new Vector2(360, 110), "", 18, Cream);

        var buy = Box("BuyButton", panel, new Vector2(0, -50), new Vector2(330, 60), Gold, true);
        buy.AddComponent<Button>().onClick.AddListener(OnReplayBuy);
        replayButtonText = Label("Text", buy.transform, Vector2.zero, new Vector2(330, 60), "", 20, Ink);

        var close = Box("CloseButton", panel, new Vector2(0, -130), new Vector2(170, 46), new Color(1, 1, 1, 0.1f), true);
        close.AddComponent<Button>().onClick.AddListener(CloseReplay);
        Label("Text", close.transform, Vector2.zero, new Vector2(170, 46), "닫기", 18, Dim);
        replayRoot.SetActive(false);
    }

    void RefreshReplay()
    {
        if (replayRoot == null || !replayRoot.activeSelf) return;
        var p = DummyIAP.GetProduct(Replay);
        if (DummyIAP.IsOwned(Replay))
        {
            replayButtonText.text = "지금 다시 보기";
            if (replayWaiting) replayBody.text = "기다리던 결제가 완료되었습니다.\n이제 언제든 결말을 다시 볼 수 있습니다.";
        }
        else replayButtonText.text = DummyIAP.IsReady ? "열기   " + p.price : "서버에 연결하는 중…";
    }

    void OnReplayBuy()
    {
        if (DummyIAP.IsOwned(Replay)) { StartReplay(); return; }
        if (!DummyIAP.IsReady) return;
        SoundManager.Play("click", 0.6f);
        Buy(Replay, r =>
        {
            if (r.state == PurchaseState.Success || r.state == PurchaseState.AlreadyOwned) { StartReplay(); return; }
            if (r.state == PurchaseState.Pending)
            {
                replayWaiting = true;
                replayBody.text = "결제 대기 중입니다.\n완료되면 이 창의 버튼이\n'지금 다시 보기' 로 바뀝니다.";
            }
            else replayBody.text = Describe(r) + "\n\n다시 시도할 수 있습니다.";
            RefreshReplay();
        });
    }

    void CloseReplay()
    {
        SoundManager.Play("click", 0.4f);
        replayRoot.SetActive(false);
    }

    // =========================================================
    //  타이틀 화면의 [엔딩 다시보기] [상점] 버튼 (타이틀 씬에서만, 씬과 함께 사라짐)
    // =========================================================
    GameObject titleReplay;

    void BuildTitleButtons()
    {
        if (font == null) FindFont();
        var cgo = new GameObject("TitleShopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(480, 854);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // '? 게임 방법' 버튼(왼쪽 위) 바로 옆에 [상점], 오른쪽 위에 [엔딩 다시보기]  (세로 화면 480x854 기준 위치)
        var shopBtn = TopButton(cgo.transform, new Vector2(-38, 404), 90, "   상점", () => OpenShop());
        var spr = Resources.Load<Sprite>("icon_shop");
        if (spr != null)
        {
            var icon = Box("ShopIcon", shopBtn.transform, new Vector2(-24, 0), new Vector2(24, 24), Color.white, false);
            icon.GetComponent<Image>().sprite = spr;
        }
        titleReplay = TopButton(cgo.transform, new Vector2(164, 404), 132, "엔딩 다시보기", AskReplay);
        RefreshTitle();
    }

    void RefreshTitle()
    {
        if (titleReplay != null) titleReplay.SetActive(EndingSeen);   // 엔딩을 하나라도 본 뒤에만 나타남
    }

    GameObject TopButton(Transform parent, Vector2 pos, float width, string text, Action onClick)
    {
        var b = Box("Button_" + text, parent, pos, new Vector2(width, 44), new Color(0, 0, 0, 0.45f), true);
        b.AddComponent<Button>().onClick.AddListener(() => { if (!AnyOpen && !HowToPlay.IsOpen) onClick(); });
        Box("Line", b.transform, new Vector2(0, -21), new Vector2(width, 2), new Color(Gold.r, Gold.g, Gold.b, 0.7f), false);
        Label("Text", b.transform, Vector2.zero, new Vector2(width, 44), text, 18, Cream);
        return b;
    }

    // ---------- 화면 만들기 도구 ----------
    GameObject FullDim(string name, UnityEngine.Events.UnityAction onOutside)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(canvasGo.transform, false);
        var rrt = (RectTransform)root.transform; rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.sizeDelta = Vector2.zero;
        var dim = Box("Dim", root.transform, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.78f), true);
        var drt = (RectTransform)dim.transform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.sizeDelta = Vector2.zero;
        dim.AddComponent<Button>().onClick.AddListener(onOutside);   // 창 바깥을 누르면 닫힘
        return root;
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

    Text Label(string name, Transform parent, Vector2 pos, Vector2 size, string s, int fontSize, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.GetComponent<Text>();
        t.font = font; t.text = s; t.fontSize = fontSize; t.color = c; t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}

// =============================================================
//  [14강] 이벤트 기록 창구
//  DummyAnalytics 는 Init 전에 부른 이벤트를 버리므로, 로그인이 끝나기 전에 생긴 이벤트는 모아 두었다가 Init 뒤에 보냄
//
//  04:04 에서 기록하는 이벤트 (이름은 소문자와 밑줄만, 차이는 매개변수로)
//   session_start  first            접속 (모듈이 자동으로)
//   game_start     -                타이틀에서 시작
//   chapter_start  chapter          챕터 시작 (1~4)
//   chapter_clear  chapter, seconds 챕터 클리어와 걸린 시간
//   ending         type, replay     결말 A/B, 다시보기로 본 것인지
//   hint_use       chapter, level   힌트를 본 챕터와 단계 (1~3)
//   ad_show        kind             interstitial / rewarded
//   ad_reward      reward           보상형 광고를 끝까지 봄 (hint)
//   shop_open      -                상점 창을 엶
//   paywall_show   product          엔딩 다시보기 결제 창을 봄
//   purchase       product, state   결제 결과 (Success / Cancelled / Failed / AlreadyOwned / Pending)
//   coin_spend     amount, where    코인 사용 (hint)
//   coin_earn      amount, where    플레이로 얻은 코인 (sparkle)
//   ending_replay  -                엔딩 다시보기 시작
// =============================================================
public static class Track
{
    static readonly List<Action> waiting = new List<Action>();

    public static void Init()
    {
        DummyAnalytics.Init(AuthManager.Uid, AuthManager.IdToken);   // 같은 사용자면 세션을 이어 감 (토큰만 새것으로)
        if (!DummyAnalytics.IsReady) return;
        foreach (var a in waiting) a();
        waiting.Clear();
    }

    public static void Log(string name) => Do(() => DummyAnalytics.Log(name));
    public static void Log(string name, string k, object v) => Do(() => DummyAnalytics.Log(name, k, v));
    public static void Log(string name, string k1, object v1, string k2, object v2) => Do(() => DummyAnalytics.Log(name, k1, v1, k2, v2));

    static void Do(Action a)
    {
        if (DummyAnalytics.IsReady) a();
        else if (waiting.Count < 50) waiting.Add(a);   // 로그인 전이면 모아 둠
    }
}
