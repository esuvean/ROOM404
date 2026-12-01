// =============================================================
//  04:04  게임 방법 (HOW TO PLAY)
//  - 설명 카드는 [?] 버튼(타이틀: 왼쪽 위 / 게임 중: 톱니 옆)을 눌렀을 때만 열림
//  - 처음 하는 사람에게는 PlayGuide 가 게임 화면 위에서 직접 하나씩 짚어 줌
//  - 씬에 따로 넣을 필요 없음 (게임이 켜질 때 자동으로 만들어짐)
//  - 그림은 Assets/Game/Resources/HowTo 폴더에서 불러옴
// =============================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HowToPlay : MonoBehaviour
{
    public static HowToPlay I;
    public static bool Seen => PlayerPrefs.GetInt("0404_howto_seen", 0) == 1;
    public static bool IsOpen => I != null && I.root != null && I.root.activeSelf;

    static readonly Color Cream = new Color(1f, 0.93f, 0.78f);
    static readonly Color Dim = new Color(0.62f, 0.58f, 0.52f);
    static readonly Color Gold = new Color(1f, 0.85f, 0.45f);
    static readonly Color PanelBg = new Color(0.075f, 0.07f, 0.065f, 0.98f);

    // ---------- 페이지 내용 ----------
    class Page { public string title, body; public string[] pics; }

    static readonly Page[] Common =
    {
        new Page { title = "ROOM 404 에서 탈출하기", pics = new[] { "obj_door_closed" },
            body = "눈을 떠 보니 낯선 방, ROOM 404.\n\n" +
                   "방 안 곳곳에 숨겨진 <color=#ffd873>단서</color>를 모으고, <color=#ffd873>아이템</color>을 써서\n" +
                   "잠긴 문을 열고 다음 장소로 나아가는 게임이에요.\n\n" +
                   "시간 제한도, 게임 오버도 없어요.\n천천히 구석구석 살펴보세요." },

        new Page { title = "둘러보기", pics = new[] { "icon_arrow_l", "icon_arrow_r" },
            body = "화면을 <color=#ffd873>왼쪽·오른쪽으로 밀면(스와이프)</color>\n다른 벽으로 고개를 돌려요.\n" +
                   "양옆의 <color=#ffd873>◀ ▶ 화살표</color>를 눌러도 돼요.\n\n" +
                   "방에는 벽이 4개 있어요.\n맨 위의 <color=#ffd873>■ □ □ □</color> 가 지금 보고 있는 벽이에요.\n\n" +
                   "복도에서는 끝까지 가면 더 이상 가지 않아요." },

        new Page { title = "조사하기", pics = new[] { "obj_clock", "obj_phone" },
            body = "궁금한 물건은 <color=#ffd873>손가락으로 톡 눌러(탭)</color> 보세요.\n" +
                   "크게 보이거나, 주인공이 혼잣말을 해요.\n\n" +
                   "· 아래 대화창은 <color=#ffd873>탭하면 다음 줄</color>로 넘어가요.\n" +
                   "· 크게 보는 화면은 <color=#ffd873>아무 곳이나 탭</color>하면 닫혀요.\n\n" +
                   "한 번 본 물건도 상황이 바뀌면\n반응이 달라질 수 있어요!" },

        new Page { title = "아이템 쓰기", pics = new[] { "ui_slot_sel", "icon_key" },
            body = "주운 물건은 화면 아래 <color=#ffd873>ITEM 칸</color>에 들어가요.\n\n" +
                   "<color=#ffd873>① ITEM 칸을 탭</color> → 노란 테두리로 선택돼요\n" +
                   "    (위에 [ KEY - SELECTED ] 라고 떠요)\n" +
                   "<color=#ffd873>② 그 상태로 쓸 곳을 탭</color> → 아이템 사용!\n\n" +
                   "같은 칸을 한 번 더 누르면 선택이 풀려요.\n" +
                   "예) 열쇠를 고르고 → 잠긴 서랍을 탭" },

        new Page { title = "특별한 조작", pics = new[] { "icon_uv", "obj_curtain_r" },
            body = "<color=#ffd873>꾹 누르기</color>\n" +
                   " UV 손전등을 고른 뒤, 비추고 싶은 곳을 손을 떼지 말고\n 길게 누르고 있으면 숨은 글씨가 나타나요.\n 중간에 떼면 다시 흐려져요.\n\n" +
                   "<color=#ffd873>밀기</color>\n 커튼·카트·덮개처럼 움직일 것 같은 물건은\n 손가락으로 쭉 밀어 보세요.\n\n" +
                   "<color=#ffd873>끌기 · 번호 입력</color>\n 전선은 끌어서 같은 색 단자에 놓고,\n 번호키는 숫자를 누른 뒤 ENTER." },

        new Page { title = "위쪽 버튼", pics = new[] { "icon_gear", "icon_note" },
            body = "<color=#ffd873>오른쪽 위 노트</color>  단서 노트\n" +
                   " 지금까지 알아낸 단서가 정리돼 있어요.\n <color=#ff6b5a>빨간 점</color>이 뜨면 새 단서가 생긴 거예요.\n\n" +
                   "<color=#ffd873>왼쪽 위 톱니</color>  소리 켜기 / 끄기\n" +
                   " 소리가 단서가 되는 곳도 있어서\n 되도록 소리를 켜고 하는 걸 추천해요.\n\n" +
                   "<color=#ffd873>[ ? ]</color>  이 설명을 언제든 다시 보기" },

        new Page { title = "막혔을 때", pics = new[] { "icon_hint" },
            body = "Chapter 2 부터는 ITEM 칸 오른쪽에\n<color=#ffd873>힌트 전구</color>가 생겨요.\n" +
                   "30초 동안 진행이 없으면 전구가 깜빡여요.\n\n" +
                   "· 첫 번째 힌트는 무료\n" +
                   "· 더 자세한 힌트는 짧은 광고를 보면 열려요\n\n" +
                   "그 전에 이것도 해 보세요!\n" +
                   " - 벽 4개를 모두 다시 둘러보기\n - 단서 노트 다시 읽기\n - 아이템을 고르고 여기저기 눌러 보기" },
    };

    static Page ChapterTip(string scene)
    {
        switch (scene)
        {
            case "Chapter01_Room404":
                return new Page { title = "CHAPTER 1  ROOM 404", pics = new[] { "obj_door_closed" },
                    body = "<color=#ffd873>목표</color>  잠긴 방문을 열고 밖으로 나가기\n\n" +
                           "· 문에는 <color=#ffd873>4자리 번호키</color>가 달려 있어요.\n  방 안 어딘가에 숫자의 실마리가 있어요.\n" +
                           "· 침대 · 창문 · 출입문 · 거울/책상,\n  <color=#ffd873>벽 4개</color>를 모두 둘러보세요.\n" +
                           "· 가려진 곳은 밀어서 치워 볼 수 있어요.\n\n" +
                           "Chapter 1 에는 힌트 전구가 없어요.\n막히면 단서 노트를 펼쳐 보세요." };
            case "Chapter02_Corridor":
                return new Page { title = "CHAPTER 2  THE LOOP", pics = new[] { "icon_hint" },
                    body = "<color=#ffd873>목표</color>  끝나지 않는 복도에서 빠져나가기\n\n" +
                           "· 복도는 입구 ↔ 끝 방향으로만 이동해요.\n" +
                           "· 같은 곳으로 되돌아오는 것 같다면…\n  <color=#ffd873>무언가 표시를 남겨</color> 보세요.\n" +
                           "· 문은 <color=#ffd873>두드려 볼 수</color> 있어요. 소리를 잘 들어 보세요.\n" +
                           "· 레버는 <color=#ffd873>꾹 누르고 있기</color>, 전선은 <color=#ffd873>끌어서 연결</color>.\n\n" +
                           "이제부터 ITEM 칸 오른쪽 <color=#ffd873>힌트 전구</color>를 쓸 수 있어요." };
            case "Chapter03_Observation":
                return new Page { title = "CHAPTER 3  OBSERVATION", pics = new[] { "icon_note" },
                    body = "<color=#ffd873>목표</color>  관찰실 안으로 들어가기\n\n" +
                           "· 비밀번호는 <color=#ffd873>주변의 사진·메모</color>에 실마리가 있어요.\n  뻔한 숫자는 함정일 수도!\n" +
                           "· 카드 리더기는 카드를 <color=#ffd873>일정한 속도로 쭉</color> 긁어요.\n  너무 빠르거나 느리면 실패해요.\n" +
                           "· 지문 스캐너는 <color=#ffd873>꾹 누르고 있기</color>.\n\n" +
                           "앞 챕터에서 본 것들을 떠올려 보세요." };
            case "Chapter04_WakeUp":
                return new Page { title = "FINAL CHAPTER  WAKE UP", pics = new[] { "obj_clock" },
                    body = "<color=#ffd873>목표</color>  이 반복의 끝을 확인하기\n\n" +
                           "· 지금까지 모은 단서가 <color=#ffd873>다시 쓰여요.</color>\n" +
                           "· 번호는 여기서도 <color=#ffd873>함정</color>이 있을 수 있어요.\n" +
                           "· 마지막에는 <color=#ffd873>선택</color>을 하게 돼요.\n  어떤 버튼은 꾹 눌러야 해요.\n\n" +
                           "결말은 2개!\n하나를 보면 처음부터 다시 하지 않고\n<color=#ffd873>[다른 결말 보기]</color>로 바로 볼 수 있어요." };
        }
        return null;
    }

    static bool IsChapter(string s) => s.StartsWith("Chapter0") && !s.EndsWith("_Clear");

    // ---------- 자동 생성 ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("HowToPlay");
        DontDestroyOnLoad(go);
        I = go.AddComponent<HowToPlay>();
        SceneManager.sceneLoaded += (s, m) => I.OnScene(s.name);
    }

    Font font;
    GameObject root, helpButton;
    RectTransform picRow;
    Text pageNo, titleText, bodyText, nextLabel;
    GameObject prevBtn;
    readonly List<Image> dots = new List<Image>();
    List<Page> pages = new List<Page>();
    int index;
    Action onFinish;
    string finishLabel = "닫기";
    Coroutine autoCo;

    void OnScene(string scene)
    {
        FindFont();
        if (root == null) Build();
        Close(false);
        if (autoCo != null) { StopCoroutine(autoCo); autoCo = null; }

        // [?] 버튼 : 타이틀과 챕터 화면에서만 보임
        bool showHelp = scene == "Title";   // 게임 중에는 톱니(설정) 안의 '게임 방법 보기' 로
        helpButton.SetActive(showHelp);
        var hrt = (RectTransform)helpButton.transform;
        bool title = scene == "Title";
        hrt.sizeDelta = new Vector2(title ? 132 : 44, 44);
        // 화면 기준 480x854, 챕터: 톱니(왼쪽 위) 바로 옆 / 타이틀: 왼쪽 위
        hrt.anchoredPosition = new Vector2(-240 + (title ? 12 : 50) + hrt.sizeDelta.x / 2f, 427 - 1 - 22);
        helpButton.GetComponentInChildren<Text>().text = title ? "? 게임 방법" : "?";

        // (챕터 목표와 조작 안내는 PlayGuide 가 게임 화면 위에서 직접 보여 줌. 설명 카드는 [?] 를 눌렀을 때만)
    }

    IEnumerator AutoTip(string scene)
    {
        yield return new WaitForSeconds(scene == "Chapter01_Room404" ? 4.5f : 6f);
        if (IsOpen) yield break;
        var tip = ChapterTip(scene);
        if (tip == null) yield break;
        PlayerPrefs.SetInt("0404_tip_" + scene, 1); PlayerPrefs.Save();
        Open(new List<Page> { tip }, null, "확인");
    }

    // 타이틀에서 TAP TO START 를 처음 눌렀을 때: 전체 설명 + Chapter 1 팁 → 시작
    public static void ShowFirstTime(Action start)
    {
        // 긴 설명은 안 읽는 사람이 많아서, 바로 시작하고 조작은 게임 안에서 손가락 안내(PlayGuide)로 알려 줌
        PlayerPrefs.SetInt("0404_howto_seen", 1); PlayerPrefs.Save();
        start();
    }

    // 설정 창의 '게임 방법 보기'
    public static void ShowHelp() { if (I != null) I.OnHelp(); }

    // [?] 버튼
    void OnHelp()
    {
        SoundManager.Play("click", 0.6f);
        var list = new List<Page>(Common);
        var tip = ChapterTip(SceneManager.GetActiveScene().name);
        if (tip != null) list.Insert(0, tip);   // 챕터 안에서는 그 챕터 팁을 맨 앞에
        Open(list, null, "닫기");
    }

    void Open(List<Page> list, Action finish, string lastLabel)
    {
        if (autoCo != null) { StopCoroutine(autoCo); autoCo = null; }
        pages = list; onFinish = finish; finishLabel = lastLabel; index = 0;
        // 점(페이지 표시) 다시 만들기
        foreach (var d in dots) if (d != null) Destroy(d.gameObject);
        dots.Clear();
        float w = 16f;
        for (int i = 0; i < pages.Count; i++)
        {
            var d = Box("Dot", dotRow, new Vector2((i - (pages.Count - 1) / 2f) * w, 0), new Vector2(8, 8), Dim, false);
            dots.Add(d.GetComponent<Image>());
        }
        root.SetActive(true);
        Show();
    }

    void Show()
    {
        var p = pages[index];
        pageNo.text = pages.Count > 1 ? $"HOW TO PLAY   {index + 1} / {pages.Count}" : "TIP";
        titleText.text = p.title;
        bodyText.text = p.body;
        prevBtn.SetActive(index > 0);
        nextLabel.text = index == pages.Count - 1 ? finishLabel : "다음  ▶";
        for (int i = 0; i < dots.Count; i++) dots[i].color = i == index ? Gold : new Color(Dim.r, Dim.g, Dim.b, 0.5f);

        // 그림
        foreach (Transform c in picRow) Destroy(c.gameObject);
        int n = p.pics.Length;
        for (int i = 0; i < n; i++)
        {
            var s = Resources.Load<Sprite>("HowTo/" + p.pics[i]);
            if (s == null) continue;
            // HD 그림(2배 해상도, PPU 8)도 원래 도트 크기로 계산
            float dw = s.rect.width * 4f / s.pixelsPerUnit, dh = s.rect.height * 4f / s.pixelsPerUnit;
            float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(110f / dh, (n == 1 ? 200f : 120f) / dw)));
            var go = new GameObject(p.pics[i], typeof(RectTransform), typeof(Image));
            go.transform.SetParent(picRow, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(dw * scale, dh * scale);
            rt.anchoredPosition = new Vector2((i - (n - 1) / 2f) * 140f, 0);
            var img = go.GetComponent<Image>(); img.sprite = s; img.raycastTarget = false;
        }
    }

    void Next()
    {
        SoundManager.Play("click", 0.5f);
        if (index < pages.Count - 1) { index++; Show(); return; }
        Close(true);
    }

    void Prev()
    {
        SoundManager.Play("click", 0.5f);
        if (index > 0) { index--; Show(); }
    }

    void Close(bool runFinish)
    {
        if (root != null) root.SetActive(false);
        var f = onFinish; onFinish = null;
        if (runFinish) f?.Invoke();
    }

    // ---------- 화면 만들기 ----------
    RectTransform dotRow;

    void FindFont()
    {
        var t = FindFirstObjectByType<Text>(FindObjectsInactive.Include);
        if (t != null && t.font != null) font = t.font;
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    void Build()
    {
        dots.Clear();
        var cgo = new GameObject("HowToPlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        // 씬이 바뀌면 같이 사라지고 새 씬에서 다시 만들어짐 (계속 남아 있으면 챕터가 게임 화면을 잘못 찾음)
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(480, 854);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // [?] 버튼
        helpButton = Box("HelpButton", cgo.transform, Vector2.zero, new Vector2(44, 44), new Color(1, 1, 1, 0.001f), true);
        helpButton.AddComponent<Button>().onClick.AddListener(OnHelp);
        var ht = Label("Text", helpButton.transform, Vector2.zero, new Vector2(140, 44), "?", 24, Cream, TextAnchor.MiddleCenter);
        ht.fontStyle = FontStyle.Bold;

        // 설명 창
        root = Box("Dim", cgo.transform, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.82f), true);
        var rrt = (RectTransform)root.transform; rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;

        var panel = Box("Panel", root.transform, new Vector2(0, 0), new Vector2(448, 720), PanelBg, true).transform;
        Box("LineTop", panel, new Vector2(0, 358), new Vector2(448, 3), Gold, false);
        Box("LineBottom", panel, new Vector2(0, -358), new Vector2(448, 2), new Color(0.17f, 0.14f, 0.12f), false);

        pageNo = Label("PageNo", panel, new Vector2(-30, 330), new Vector2(360, 24), "", 13, Dim, TextAnchor.MiddleLeft);
        var skip = Box("Close", panel, new Vector2(190, 330), new Vector2(52, 36), new Color(1, 1, 1, 0.001f), true);
        skip.AddComponent<Button>().onClick.AddListener(() => { SoundManager.Play("click", 0.4f); Close(true); });
        Label("Text", skip.transform, Vector2.zero, new Vector2(52, 36), "×", 20, Dim, TextAnchor.MiddleCenter);

        titleText = Label("Title", panel, new Vector2(0, 285), new Vector2(410, 40), "", 26, Gold, TextAnchor.MiddleCenter);
        titleText.fontStyle = FontStyle.Bold;

        // 그림 자리
        Box("PicBg", panel, new Vector2(0, 185), new Vector2(400, 140), new Color(1, 1, 1, 0.035f), false);
        picRow = (RectTransform)new GameObject("Pics", typeof(RectTransform)).transform;
        picRow.SetParent(panel, false); picRow.anchoredPosition = new Vector2(0, 185); picRow.sizeDelta = new Vector2(400, 140);

        bodyText = Label("Body", panel, new Vector2(0, -60), new Vector2(414, 330), "", 15, Cream, TextAnchor.UpperLeft);
        bodyText.lineSpacing = 1.1f;
        bodyText.supportRichText = true;

        dotRow = (RectTransform)new GameObject("Dots", typeof(RectTransform)).transform;
        dotRow.SetParent(panel, false); dotRow.anchoredPosition = new Vector2(0, -250);

        prevBtn = Box("PrevButton", panel, new Vector2(-110, -305), new Vector2(170, 54), new Color(1, 1, 1, 0.08f), true);
        prevBtn.AddComponent<Button>().onClick.AddListener(Prev);
        Label("Text", prevBtn.transform, Vector2.zero, new Vector2(170, 54), "◀  이전", 19, Cream, TextAnchor.MiddleCenter);

        var next = Box("NextButton", panel, new Vector2(110, -305), new Vector2(170, 54), Gold, true);
        next.AddComponent<Button>().onClick.AddListener(Next);
        nextLabel = Label("Text", next.transform, Vector2.zero, new Vector2(170, 54), "다음", 19, new Color(0.1f, 0.08f, 0.06f), TextAnchor.MiddleCenter);
        nextLabel.fontStyle = FontStyle.Bold;

        root.SetActive(false);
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
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
