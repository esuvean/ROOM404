// =============================================================
//  04:04  플레이 가이드 (읽지 않아도 알 수 있게, 게임 화면 위에서 직접 알려 줌)
//
//  1) ◆ 반짝이 : 누를 수 있는데 아직 안 눌러 본 물건마다 작은 반짝이가 깜빡임
//  2) 손가락 안내 : 노란 테두리 + ▼ 로 "여기를 누르세요"를 하나씩 짚어 줌
//       다른 벽 보기 → 물건 누르기 → 아이템 고르기 → 아이템 쓰기 → 단서 노트 → 힌트 전구
//       (실제로 해 봐야 다음 단계로 넘어감, 한 번 배운 건 다시 안 나옴)
//  3) 밀어야 하는 물건을 그냥 누르면 → "밀어서 움직이세요" + 방향 표시
//  4) 한동안 아무것도 안 누르면 → 반짝이가 커지고 한 줄 도움말
//
//  씬에 넣을 필요 없음 (게임이 켜질 때 자동으로 만들어짐). 화면 터치는 막지 않음.
// =============================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayGuide : MonoBehaviour
{
    public static PlayGuide I;

    static readonly Color Gold = new Color(1f, 0.85f, 0.42f);
    static readonly Color Cream = new Color(1f, 0.93f, 0.78f);

    // 배운 것 기록 (PlayerPrefs "0404_coach" 비트)
    const int LOOK = 1, TAP = 2, SELECT = 4, USE = 8, NOTE = 16, UV = 32, HINT = 64;
    static int Learned { get => PlayerPrefs.GetInt("0404_coach", 0); set { PlayerPrefs.SetInt("0404_coach", value); PlayerPrefs.Save(); } }
    static bool Done(int bit) => (Learned & bit) != 0;
    static void Mark(int bit) => Learned = Learned | bit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("PlayGuide");
        DontDestroyOnLoad(go);
        I = go.AddComponent<PlayGuide>();
        SceneManager.sceneLoaded += (s, m) => I.OnScene(s.name);
    }

    // ---------- 씬마다 찾아 두는 것 ----------
    readonly Dictionary<string, Transform> map = new Dictionary<string, Transform>();
    RoomSwipeController room;
    readonly List<Sparkle> sparkles = new List<Sparkle>();
    readonly HashSet<string> tappedIds = new HashSet<string>();
    readonly Dictionary<string, SwipeMover> movers = new Dictionary<string, SwipeMover>();
    CurtainController curtain;
    bool active;
    string scene;
    int tapCount;
    float idle, lastNudge = -999f;
    Coroutine guideCo;

    class Sparkle { public RectTransform owner; public RectTransform mark; public Image img; public string id; public Func<bool> finished; }

    // 설정의 '조작 안내 처음부터 다시 보기'
    public static void RestartTutorial()
    {
        Learned = 0;
        if (I == null || !I.active) return;
        if (I.guideCo != null) I.StopCoroutine(I.guideCo);
        I.overrideUntil = 0f; I.HideCoach();
        I.guideCo = I.StartCoroutine(I.Guide());
    }

    static bool IsChapter(string s) => s.StartsWith("Chapter0") && !s.EndsWith("_Clear");

    void OnScene(string s)
    {
        scene = s;
        overrideUntil = 0f;
        if (guideCo != null) { StopCoroutine(guideCo); guideCo = null; }
        sparkles.Clear(); tappedIds.Clear(); movers.Clear(); map.Clear();
        curtain = null; room = null; tapCount = 0; idle = 0f;
        if (ui == null) BuildUI();
        HideCoach();
        active = IsChapter(s);
        if (!active) return;

        var canvasGo = GameObject.Find("Canvas");   // 이 씬의 게임 화면
        var canvas = canvasGo != null ? canvasGo.GetComponent<Canvas>() : null;
        if (canvas != null) foreach (var t in canvas.GetComponentsInChildren<Transform>(true)) map[t.name] = t;
        room = FindFirstObjectByType<RoomSwipeController>();
        curtain = FindFirstObjectByType<CurtainController>(FindObjectsInactive.Include);
        foreach (var m in FindObjectsByType<SwipeMover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!string.IsNullOrEmpty(m.tapId)) movers[m.tapId] = m;

        // 탭 알림을 가로채서 기록만 하고 원래대로 전달
        var original = TapRouter.Handler;
        TapRouter.Handler = id => { OnTapped(id); original?.Invoke(id); };

        // 힌트 전구를 누르면 '힌트' 는 배운 것으로
        if (map.TryGetValue("HintButton", out var hb)) hb.GetComponent<Button>()?.onClick.AddListener(() => Mark(HINT));

        guideCo = StartCoroutine(Guide());
    }

    // =========================================================
    //  반짝이
    // =========================================================
    void RefreshSparkles()
    {
        // 새로 생긴(켜진) 물건에도 반짝이를 붙임
        foreach (var io in FindObjectsByType<InteractableObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (!tappedIds.Contains(io.id) && sparkles.Find(x => x.owner == io.transform) == null) AddSparkle((RectTransform)io.transform, io.id, null);
        if (curtain != null && !curtain.isOpen && curtain.gameObject.activeInHierarchy && sparkles.Find(x => x.owner == curtain.transform) == null)
            AddSparkle((RectTransform)curtain.transform, null, () => curtain.isOpen);
        foreach (var m in movers.Values)
            if (!m.done && m.gameObject.activeInHierarchy && sparkles.Find(x => x.owner == m.transform) == null)
                AddSparkle((RectTransform)m.transform, null, () => m.done);

        for (int i = sparkles.Count - 1; i >= 0; i--)
        {
            var s = sparkles[i];
            bool gone = s.owner == null || (s.id != null && tappedIds.Contains(s.id)) || (s.finished != null && s.finished());
            if (gone) { if (s.mark != null) Destroy(s.mark.gameObject); sparkles.RemoveAt(i); }
        }
    }

    void AddSparkle(RectTransform owner, string id, Func<bool> finished)
    {
        if (owner.rect.width < 4f || owner.rect.width > 420f) return;   // 화면 전체 같은 큰 영역은 제외
        var go = new GameObject("◆Sparkle", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(owner, false);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(-Mathf.Min(10f, owner.rect.width * 0.25f), -Mathf.Min(10f, owner.rect.height * 0.25f));
        rt.sizeDelta = new Vector2(9, 9);
        rt.localRotation = Quaternion.Euler(0, 0, 45f);
        var img = go.GetComponent<Image>(); img.color = Gold; img.raycastTarget = false;
        rt.SetAsLastSibling();
        sparkles.Add(new Sparkle { owner = owner, mark = rt, img = img, id = id, finished = finished });
    }

    void AnimateSparkles()
    {
        bool strong = idle > 20f;   // 오래 가만히 있으면 더 크게
        for (int i = 0; i < sparkles.Count; i++)
        {
            var s = sparkles[i];
            if (s.mark == null) continue;
            float t = Time.unscaledTime * 3f + i * 0.9f;
            float k = 0.5f + 0.5f * Mathf.Sin(t);
            s.img.color = new Color(Gold.r, Gold.g, Gold.b, 0.35f + 0.65f * k);
            float size = (strong ? 13f : 8f) + (strong ? 5f : 3f) * k;
            s.mark.sizeDelta = new Vector2(size, size);
        }
    }

    void OnTapped(string id)
    {
        tapCount++;
        idle = 0f;
        // [13강] ◆ 반짝이가 붙어 있던 물건을 처음 조사하면 코인 +1 (같은 물건은 한 번만)
        var sp = sparkles.Find(x => x.id == id && x.mark != null);
        if (sp != null && !tappedIds.Contains(id)) ShopManager.EarnCoin(sp.owner);
        tappedIds.Add(id);
        // 밀어야 하는 물건을 그냥 눌렀을 때
        if (id == "curtain" && curtain != null && !curtain.isOpen)
            Override("커튼은 누르지 말고  손가락으로 옆으로 쭉 밀어서  열어요  ◀ ▶", (RectTransform)curtain.transform, 5f);
        else if (movers.TryGetValue(id, out var m) && !m.done)
            Override("이건 누르는 게 아니라  손가락으로 " + Dir(m.direction) + " 쭉 밀어서  움직여요", (RectTransform)m.transform, 5f);
    }

    static string Dir(Vector2 d)
    {
        if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x < 0 ? "왼쪽(◀)으로" : "오른쪽(▶)으로";
        return d.y > 0 ? "위쪽(▲)으로" : "아래쪽(▼)으로";
    }

    // =========================================================
    //  단계별 안내
    // =========================================================
    static string Goal(string s)
    {
        switch (s)
        {
            case "Chapter01_Room404": return "목표 : 방을 조사해서 문 번호키(4자리)를 풀고 탈출하기";
            case "Chapter02_Corridor": return "목표 : 끝나지 않는 복도에서 빠져나가기";
            case "Chapter03_Observation": return "목표 : 관찰실 안으로 들어가기";
            case "Chapter04_WakeUp": return "목표 : 이 반복의 끝을 확인하기";
        }
        return null;
    }

    bool Busy()
    {
        if (HowToPlay.IsOpen || AdManager.PopupOpen || SettingsMenu.IsOpen) return true;
        if (DialogueManager.I != null && DialogueManager.I.IsBlocking) return true;
        foreach (var n in new[] { "ZoomPanel", "KeypadPanel", "CluePanel", "IntroPanel" })
            if (map.TryGetValue(n, out var t) && t.gameObject.activeInHierarchy) return true;
        return false;
    }

    IEnumerator WaitFree(float extra = 0f)
    {
        while (Busy()) yield return null;
        if (extra > 0f) { yield return new WaitForSeconds(extra); while (Busy()) yield return null; }
    }

    T Find<T>(string n) where T : Component => map.TryGetValue(n, out var t) ? t.GetComponent<T>() : null;

    IEnumerator Guide()
    {
        yield return new WaitForSeconds(1.5f);
        yield return WaitFree(1.0f);

        // 챕터 목표 한 줄
        var goal = Goal(scene);
        if (goal != null) yield return Flash(goal, null, 4.5f);

        // ① 다른 벽 보기
        if (!Done(LOOK) && room != null)
        {
            yield return WaitFree();
            int w = room.current;
            var arrow = Find<RectTransform>("ArrowRight");
            yield return Step("화면을 옆으로 밀거나  ▶ 를 눌러서  다른 벽을 둘러보세요", () => arrow, () => room.current != w);
            Mark(LOOK);
        }

        // ② 물건 누르기
        if (!Done(TAP))
        {
            yield return WaitFree(0.5f);
            int t0 = tapCount;
            yield return Step("◆ 반짝이는 물건을 눌러서  조사해 보세요", NearestSparkle, () => tapCount > t0);
            Mark(TAP);
        }

        // ③ 그 다음부터는 상황이 되면 알려 줌
        var inv = InventoryManager.I;
        var notes = ClueNotebook.I;
        while (true)
        {
            yield return new WaitForSeconds(0.3f);
            if (Busy()) continue;

            if (!Done(SELECT) && inv != null && HasItem(inv) && inv.Selected == null)
            {
                yield return Step("아이템을 얻었어요!  아래 칸을 눌러서  먼저 선택하세요", () => FirstItemSlot(inv), () => inv.Selected != null);
                Mark(SELECT);
                if (!Done(USE))
                {
                    int t0 = tapCount;
                    yield return Step("노란 테두리 = 선택됨.  이 상태로  쓰고 싶은 곳을 누르면  사용돼요", null, () => tapCount > t0 || inv.Selected == null, 12f);
                    Mark(USE);
                }
                continue;
            }
            if (!Done(UV) && inv != null && inv.Selected == "UV")
            {
                yield return Step("UV 손전등은  비추고 싶은 곳을 손을 떼지 말고  꾹 누르고 있어야 해요", null, () => inv.Selected != "UV", 9f);
                Mark(UV);
                continue;
            }
            if (!Done(NOTE) && notes != null && notes.newDot != null && notes.newDot.enabled)
            {
                var nb = Find<RectTransform>("NoteButton");
                yield return Step("새 단서!  오른쪽 위 노트를 눌러서  모아 둔 단서를 볼 수 있어요", () => nb, () => !notes.newDot.enabled);
                Mark(NOTE);
                continue;
            }
            var hint = Find<RectTransform>("HintButton");
            if (!Done(HINT) && hint != null && idle > 25f)
            {
                yield return Step("막혔나요?  아래 전구를 누르면  힌트를 볼 수 있어요", () => hint, () => Done(HINT) || idle < 0.5f, 15f);
                continue;
            }
            if (idle > 30f && Time.time - lastNudge > 45f)
            {
                lastNudge = Time.time;
                string tip = sparkles.Count > 0 ? "아직 안 눌러 본  ◆ 반짝이는 곳이 있어요.  벽을 넘기며 찾아보세요"
                                                : "아이템을 선택하고 여기저기 눌러 보거나,  오른쪽 위 단서 노트를 다시 읽어 보세요";
                yield return Flash(tip, null, 6f);
            }
        }
    }

    static bool HasItem(InventoryManager inv) => inv.icons != null && inv.icons.Length > 0 && inv.icons[0].gameObject.activeSelf;

    static RectTransform FirstItemSlot(InventoryManager inv)
    {
        for (int i = 0; i < inv.slots.Length; i++)
            if (inv.icons[i].gameObject.activeSelf) return (RectTransform)inv.slots[i].transform;
        return null;
    }

    RectTransform NearestSparkle()
    {
        RectTransform best = null; float bd = float.MaxValue;
        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        foreach (var s in sparkles)
        {
            if (s.owner == null || !s.owner.gameObject.activeInHierarchy) continue;
            Vector2 p = s.owner.TransformPoint(s.owner.rect.center);
            if (p.x < 0 || p.x > Screen.width || p.y < 0 || p.y > Screen.height) continue;
            float d = (p - center).sqrMagnitude;
            if (d < bd) { bd = d; best = s.owner; }
        }
        return best;
    }

    // 끝날 때까지 계속 보여 주는 안내 (maxTime 이 지나면 저절로 넘어감)
    IEnumerator Step(string msg, Func<RectTransform> target, Func<bool> done, float maxTime = 9999f)
    {
        float t = 0f;
        while (!done() && t < maxTime)
        {
            bool busy = Busy();
            ShowCoach(busy ? null : msg, busy ? null : target?.Invoke());
            t += Time.deltaTime;
            yield return null;
        }
        HideCoach();
        SoundManager.Play("blip", 0.35f);
        yield return new WaitForSeconds(0.4f);
    }

    // 잠깐 보여 주는 안내
    IEnumerator Flash(string msg, RectTransform target, float time)
    {
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            ShowCoach(msg, target != null && target.gameObject.activeInHierarchy ? target : null);
            yield return null;
        }
        HideCoach();
    }

    void Update()
    {
        if (!active) return;
        idle += Time.deltaTime;
        if (Pressed()) idle = 0f;
        if (Time.frameCount % 15 == 0) RefreshSparkles();
        AnimateSparkles();
        if (overrideUntil > 0f && Time.time >= overrideUntil) { overrideUntil = 0f; HideCoach(); }
        AnimateCoach();
    }

    static bool Pressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    // =========================================================
    //  안내 화면 (말풍선 + 노란 테두리 + ▼)
    // =========================================================
    RectTransform ui, bubble, frame, arrow;
    Text bubbleText, arrowText;
    RectTransform coachTarget;
    Font font;

    void BuildUI()
    {
        var t = FindFirstObjectByType<Text>(FindObjectsInactive.Include);
        font = t != null ? t.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var cgo = new GameObject("PlayGuideCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        // 씬이 바뀌면 같이 사라지고 새 씬에서 다시 만들어짐 (계속 남아 있으면 챕터가 게임 화면을 잘못 찾음)
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 550;                 // 화면 위에 그리기만 하고 터치는 막지 않음 (GraphicRaycaster 없음)
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(480, 854);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        ui = (RectTransform)cgo.transform;

        // 말풍선 (위쪽 바 바로 아래)
        bubble = NewRect("Bubble", ui);
        bubble.anchoredPosition = new Vector2(0, 427 - 46 - 34);
        bubble.sizeDelta = new Vector2(456, 56);
        var bg = bubble.gameObject.AddComponent<Image>(); bg.color = new Color(0.05f, 0.045f, 0.04f, 0.92f); bg.raycastTarget = false;
        var bar = NewRect("Bar", bubble); bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(0, 1);
        bar.pivot = new Vector2(0, 0.5f); bar.sizeDelta = new Vector2(5, 0); bar.anchoredPosition = Vector2.zero;
        var bi = bar.gameObject.AddComponent<Image>(); bi.color = Gold; bi.raycastTarget = false;
        var txtRt = NewRect("Text", bubble); txtRt.sizeDelta = new Vector2(430, 52); txtRt.anchoredPosition = new Vector2(4, 0);
        bubbleText = txtRt.gameObject.AddComponent<Text>();
        bubbleText.font = font; bubbleText.fontSize = 15; bubbleText.color = Cream; bubbleText.alignment = TextAnchor.MiddleCenter;
        bubbleText.horizontalOverflow = HorizontalWrapMode.Wrap; bubbleText.raycastTarget = false;

        // 노란 테두리 (네 변)
        frame = NewRect("Frame", ui);
        foreach (var side in new[] { "T", "B", "L", "R" })
        {
            var s = NewRect(side, frame);
            var img = s.gameObject.AddComponent<Image>(); img.color = Gold; img.raycastTarget = false;
            if (side == "T" || side == "B") { s.anchorMin = new Vector2(0, side == "T" ? 1 : 0); s.anchorMax = new Vector2(1, side == "T" ? 1 : 0); s.sizeDelta = new Vector2(0, 3); }
            else { s.anchorMin = new Vector2(side == "L" ? 0 : 1, 0); s.anchorMax = new Vector2(side == "L" ? 0 : 1, 1); s.sizeDelta = new Vector2(3, 0); }
            s.anchoredPosition = Vector2.zero;
        }

        // ▼ 화살표
        arrow = NewRect("Arrow", ui); arrow.sizeDelta = new Vector2(40, 40);
        arrowText = arrow.gameObject.AddComponent<Text>();
        arrowText.font = font; arrowText.fontSize = 30; arrowText.color = Gold; arrowText.alignment = TextAnchor.MiddleCenter;
        arrowText.raycastTarget = false; arrowText.text = "▼";

        HideCoach();
    }

    static RectTransform NewRect(string n, Transform parent)
    {
        var rt = (RectTransform)new GameObject(n, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        return rt;
    }

    // 물건을 잘못 다뤘을 때의 안내는 진행 중인 안내보다 먼저 보여 줌
    float overrideUntil;
    void Override(string msg, RectTransform target, float time)
    {
        overrideUntil = 0f;
        ShowCoach(msg, target);
        overrideUntil = Time.time + time;
    }

    void ShowCoach(string msg, RectTransform target)
    {
        if (ui == null || Time.time < overrideUntil) return;
        bubble.gameObject.SetActive(!string.IsNullOrEmpty(msg));
        if (!string.IsNullOrEmpty(msg)) bubbleText.text = msg;
        coachTarget = target != null && target.gameObject.activeInHierarchy ? target : null;
    }

    void HideCoach()
    {
        if (ui == null || Time.time < overrideUntil) return;
        bubble.gameObject.SetActive(false);
        coachTarget = null;
        frame.gameObject.SetActive(false);
        arrow.gameObject.SetActive(false);
    }

    void AnimateCoach()
    {
        if (ui == null) return;
        bool on = coachTarget != null && coachTarget.gameObject.activeInHierarchy;
        frame.gameObject.SetActive(on);
        arrow.gameObject.SetActive(on);
        if (!on) return;

        // 대상의 화면 위치 → 이 캔버스 좌표
        var c = new Vector3[4];
        coachTarget.GetWorldCorners(c);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(ui, c[0], null, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(ui, c[2], null, out var max);
        float pulse = 4f + 3f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));
        frame.anchoredPosition = (min + max) / 2f;
        frame.sizeDelta = (max - min) + Vector2.one * pulse * 2f;
        foreach (var img in frame.GetComponentsInChildren<Image>()) img.color = new Color(Gold.r, Gold.g, Gold.b, 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));

        // 위쪽에 공간이 없으면 아래에서 ▲
        float bob = 6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
        bool below = max.y > 427 - 46 - 70;
        arrowText.text = below ? "▲" : "▼";
        arrow.anchoredPosition = below
            ? new Vector2((min.x + max.x) / 2f, min.y - 26f - bob)
            : new Vector2((min.x + max.x) / 2f, max.y + 26f + bob);
    }
}
