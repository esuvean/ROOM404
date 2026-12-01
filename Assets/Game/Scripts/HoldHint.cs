// =============================================================
//  04:04  "꾹 누르기" 안내
//
//  꾹 눌러야 하는 곳이 지금 쓸 수 있는 상태가 되면, 그 위에
//  손가락 그림 + 퍼지는 동그라미 + "꾹 누르고 있기 · 2초" 를 보여 줍니다.
//    - 레버(Ch2), 지문 스캐너(Ch3), 전원 끄기 버튼(Ch4) : 쓸 수 있게 되면 바로 표시
//    - UV 손전등으로 비추는 곳(거울, 벽, 보관함) : 정답 위치를 알려 주지 않도록,
//      UV를 들고 그곳을 눌렀다가 너무 빨리 뗐을 때만 표시
//  누르고 있는 동안에는 동그라미가 시계 방향으로 차오르며 얼마나 남았는지 보여 줍니다.
//
//  씬에 넣을 필요 없음 (게임이 켜질 때 자동으로 만들어짐). 화면 터치는 막지 않음.
// =============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HoldHint : MonoBehaviour
{
    static HoldHint I;
    static readonly Color Gold = new Color(1f, 0.85f, 0.42f);
    static readonly Color Cream = new Color(1f, 0.93f, 0.78f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("HoldHint");
        DontDestroyOnLoad(go);
        I = go.AddComponent<HoldHint>();
        SceneManager.sceneLoaded += (s, m) => I.OnScene();
    }

    // ---------- 꾹 누르기 대상 ----------
    class Target
    {
        public RectTransform rt;
        public HoldLever lever;
        public HoldReveal reveal;
        public float maxProgress;      // UV: 이번에 누른 동안 가장 많이 차오른 양
        public float showUntil;        // UV: 너무 빨리 뗐을 때 이 시간까지 표시
        public Marker marker;
    }

    class Marker
    {
        public RectTransform root, ripple, finger, label;
        public Image rippleImg, ringBg, ringFill, fingerImg;
        public Text text;
    }

    readonly List<Target> targets = new List<Target>();
    RectTransform ui;
    Font font;
    Sprite ringSprite, fingerSprite;

    readonly List<GameObject> panels = new List<GameObject>();

    // 확대/번호키/노트/컷신 창이 대상을 덮고 있는지 (대상이 그 창 안에 있으면 괜찮음)
    bool Covered(Transform target)
    {
        foreach (var p in panels)
            if (p != null && p.activeInHierarchy && !target.IsChildOf(p.transform)) return true;
        return false;
    }

    void OnScene()
    {
        panels.Clear();
        var cv = GameObject.Find("Canvas");
        if (cv != null)
            foreach (var t in cv.GetComponentsInChildren<Transform>(true))
                if (t.name == "ZoomPanel" || t.name == "KeypadPanel" || t.name == "CluePanel" || t.name == "IntroPanel" || t.name == "CutscenePanel")
                    panels.Add(t.gameObject);
        foreach (var t in targets) if (t.marker != null) Destroy(t.marker.root.gameObject);
        targets.Clear();
        if (ui == null) BuildUI();
        foreach (var l in FindObjectsByType<HoldLever>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            targets.Add(new Target { rt = (RectTransform)l.transform, lever = l });
        foreach (var r in FindObjectsByType<HoldReveal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            targets.Add(new Target { rt = (RectTransform)r.transform, reveal = r });
    }

    void Update()
    {
        if (ui == null) return;
        bool blocked = HowToPlay.IsOpen || SettingsMenu.IsOpen || AdManager.PopupOpen ||
                       (DialogueManager.I != null && DialogueManager.I.IsBlocking);
        foreach (var t in targets)
        {
            if (t.rt == null) continue;
            float k;                       // 0~1 지금 얼마나 눌렀는지
            float holdTime;
            bool show;
            if (t.lever != null)
            {
                holdTime = t.lever.holdTime;
                k = t.lever.fill != null ? t.lever.fill.fillAmount : 0f;
                show = !t.lever.done && t.rt.gameObject.activeInHierarchy &&
                       t.lever.canHold != null && t.lever.canHold();
            }
            else
            {
                holdTime = t.reveal.holdTime;
                k = Mathf.Clamp01(t.reveal.Progress / Mathf.Max(0.01f, holdTime));
                bool usable = !t.reveal.revealed && t.rt.gameObject.activeInHierarchy &&
                              t.reveal.canHold != null && t.reveal.canHold();
                // 눌렀다가 다 채우기 전에 떼면 → 잠깐 안내
                if (usable && k > 0.02f) t.maxProgress = Mathf.Max(t.maxProgress, k);
                if (usable && k <= 0.001f && t.maxProgress > 0f)
                {
                    t.maxProgress = 0f;
                    t.showUntil = Time.time + 7f;
                }
                show = usable && (Time.time < t.showUntil || k > 0.001f);
            }
            if (show && !blocked && !Covered(t.rt) && OnScreen(t.rt, out Vector2 local))
            {
                if (t.marker == null) t.marker = MakeMarker();
                if (t.rt.rect.width > 200f) local.x += t.rt.rect.width * 0.5f - 34f;
                Place(t.marker, local, t.rt, k, holdTime, t.reveal != null);
            }
            else if (t.marker != null) t.marker.root.gameObject.SetActive(false);
        }
    }

    // 대상의 가운데가 지금 화면 안에 보이는지 + 안내 캔버스 좌표
    bool OnScreen(RectTransform rt, out Vector2 local)
    {
        local = Vector2.zero;
        var c = rt.GetComponentInParent<Canvas>();
        if (c == null) return false;
        c = c.rootCanvas;
        Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        Vector3 world = rt.TransformPoint(rt.rect.center);
        Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, world);
        if (sp.x < 0 || sp.x > Screen.width || sp.y < 0 || sp.y > Screen.height) return false;
        // 가려진 화면(다른 벽)인지: 대상이 들어 있는 마스크 영역 밖이면 안 보이는 것
        var mask = rt.GetComponentInParent<RectMask2D>();
        if (mask != null && !RectTransformUtility.RectangleContainsScreenPoint(mask.rectTransform, sp, cam)) return false;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(ui, sp, null, out local);
    }

    void Place(Marker m, Vector2 local, RectTransform target, float k, float holdTime, bool isUV)
    {
        m.root.gameObject.SetActive(true);
        m.root.anchoredPosition = local;
        bool pressing = k > 0.001f;
        float t = Time.unscaledTime;

        // 진행 동그라미
        m.ringFill.fillAmount = k;
        m.ringBg.color = new Color(0, 0, 0, pressing ? 0.55f : 0.35f);

        // 퍼지는 동그라미 (누르기 전만)
        float p = (t * 0.9f) % 1f;
        m.ripple.gameObject.SetActive(!pressing);
        m.ripple.localScale = Vector3.one * (1f + p * 0.9f);
        m.rippleImg.color = new Color(Gold.r, Gold.g, Gold.b, (1f - p) * 0.8f);

        // 손가락: 위에서 내려와 꾹 누르는 동작 반복 (누르는 중엔 눌린 채로)
        float press = pressing ? 1f : Mathf.Clamp01(Mathf.Sin(t * 3.2f) * 1.4f);
        m.finger.anchoredPosition = new Vector2(10f, -6f + (1f - press) * 12f);
        m.fingerImg.color = new Color(1, 1, 1, pressing ? 0.55f : 1f);

        // 글자
        string sec = holdTime.ToString(holdTime % 1f == 0 ? "0" : "0.0");
        if (pressing)
            m.text.text = k >= 0.999f ? "완료!" : "손 떼지 마세요  " + Mathf.CeilToInt((1f - k) * holdTime * 10f) / 10f + "초";
        else
            m.text.text = isUV ? "UV로 비추고  손 떼지 말고 꾹! · " + sec + "초" : "여기를  꾹 누르고 있기 · " + sec + "초";
        m.label.sizeDelta = new Vector2(m.text.preferredWidth + 24f, 30f);
        // 화면 아래쪽 대상이면 글자를 위로
        bool low = local.y < -170f;
        m.label.anchoredPosition = new Vector2(0, low ? 58f : -58f);
    }

    // =========================================================
    //  그림 만들기 (도트 손가락 + 동그라미)
    // =========================================================
    void BuildUI()
    {
        var anyText = FindFirstObjectByType<Text>(FindObjectsInactive.Include);
        font = anyText != null ? anyText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var cgo = new GameObject("HoldHintCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(cgo);
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 560;                  // 그리기만 함, 터치는 막지 않음 (GraphicRaycaster 없음)
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(480, 854);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        ui = (RectTransform)cgo.transform;

        ringSprite = MakeRing(64, 7);
        fingerSprite = MakeFinger();
    }

    Marker MakeMarker()
    {
        var m = new Marker();
        m.root = NewRect("HoldMarker", ui, new Vector2(64, 64));

        m.ripple = NewRect("Ripple", m.root, new Vector2(64, 64));
        m.rippleImg = m.ripple.gameObject.AddComponent<Image>();
        m.rippleImg.sprite = ringSprite; m.rippleImg.raycastTarget = false;

        var bg = NewRect("RingBg", m.root, new Vector2(64, 64));
        m.ringBg = bg.gameObject.AddComponent<Image>();
        m.ringBg.sprite = ringSprite; m.ringBg.raycastTarget = false;

        var fill = NewRect("RingFill", m.root, new Vector2(64, 64));
        m.ringFill = fill.gameObject.AddComponent<Image>();
        m.ringFill.sprite = ringSprite; m.ringFill.color = Gold; m.ringFill.raycastTarget = false;
        m.ringFill.type = Image.Type.Filled; m.ringFill.fillMethod = Image.FillMethod.Radial360;
        m.ringFill.fillOrigin = (int)Image.Origin360.Top; m.ringFill.fillClockwise = true; m.ringFill.fillAmount = 0;

        m.finger = NewRect("Finger", m.root, new Vector2(13 * 3, 16 * 3));
        m.finger.pivot = new Vector2(0.35f, 1f);
        m.fingerImg = m.finger.gameObject.AddComponent<Image>();
        m.fingerImg.sprite = fingerSprite; m.fingerImg.raycastTarget = false;

        m.label = NewRect("Label", m.root, new Vector2(300, 30));
        var lbg = m.label.gameObject.AddComponent<Image>();
        lbg.color = new Color(0.05f, 0.045f, 0.04f, 0.9f); lbg.raycastTarget = false;
        var tr = NewRect("Text", m.label, new Vector2(296, 30));
        m.text = tr.gameObject.AddComponent<Text>();
        m.text.font = font; m.text.fontSize = 15; m.text.color = Cream;
        m.text.alignment = TextAnchor.MiddleCenter; m.text.raycastTarget = false;
        m.text.horizontalOverflow = HorizontalWrapMode.Overflow;
        return m;
    }

    static RectTransform NewRect(string n, Transform parent, Vector2 size)
    {
        var rt = (RectTransform)new GameObject(n, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = size;
        return rt;
    }

    // 도트 동그라미 (안티에일리어싱 없이)
    static Sprite MakeRing(int size, int thick)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        float c = (size - 1) / 2f, r1 = size / 2f - 1, r0 = r1 - thick;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                px[y * size + x] = d <= r1 && d >= r0 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // 도트 손가락 (검지로 누르는 손)  o=외곽선 w=흰색 s=그림자 n=손톱
    static readonly string[] Hand =
    {
        "....oo.......",
        "...onno......",
        "...owwo......",
        "...owwo......",
        "...owwoooo...",
        "...owwowwoo..",
        ".ooowwswwswo.",
        "owwowwswwswwo",
        "owwwwwwwwwwwo",
        "owwwwwwwwwwso",
        ".owwwwwwwwwso",
        ".owwwwwwwwso.",
        "..owwwwwwwso.",
        "..owwwwwwso..",
        "...osssssso..",
        "...oooooooo..",
    };

    static Sprite MakeFinger()
    {
        int h = Hand.Length, w = Hand[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char ch = Hand[h - 1 - y][x];
                Color32 c = new Color32(0, 0, 0, 0);
                if (ch == 'o') c = new Color32(40, 28, 22, 255);
                else if (ch == 'w') c = new Color32(255, 240, 214, 255);
                else if (ch == 's') c = new Color32(214, 180, 150, 255);
                else if (ch == 'n') c = new Color32(255, 214, 200, 255);
                px[y * w + x] = c;
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.35f, 1f), 100f);
    }
}
