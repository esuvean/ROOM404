// 독백 / 전화 대사 출력
//  - Say("문장")           : 잠깐 보여주고 저절로 사라지는 혼잣말
//  - Sequence("나|문장"...) : 탭해서 넘기는 대사 (전화 이벤트 등)
//  - Auto("문장", 시간)     : 연출용, 탭 없이 자동으로 넘어가는 대사
//  "말하는사람|내용" 형식으로 쓰면 이름이 표시됩니다.
//  말하는 사람마다 글자 소리가 다릅니다.
//   나 / 설명        → blip (기본)
//   ???  (전화 속)   → voice_phone (낮고 두꺼운 소리, 조금 느리게)
//   방송             → voice_radio (금속성 스피커 소리)
//   404-09, 404-10  → voice_other (조금 낮고 흐릿한 '또 다른 나')
//
//  [누가 말하는지 구분] 말하는 사람마다 이름표 · 테두리 · 글자 색이 다릅니다.
//   나 (주인공)      → 금색 이름표 [나]
//   이름 없음        → 회색 이름표 [상황]  (보이는 것 / 일어난 일 설명)
//   ??? (전화 속)    → 보라색
//   방송             → 청록색
//   404-09, 404-10  → 빨간색
//   힌트 1/3 …       → 연두색
//  모든 대사 오른쪽 아래에 ▼ 가 뜨고, 대사창을 누르면 다음으로 넘어갑니다.
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager I;

    public CanvasGroup panel;
    public Text speakerText;
    public Text bodyText;
    public Text nextMark;
    public GameObject blocker;    // 대사를 넘길 때 화면 전체 탭을 받는 투명 판
    public float typeSpeed = 0.035f;

    public bool IsBlocking { get; private set; }

    Coroutine sayCo;
    bool tapped, sayTapped;

    string voice = "blip";
    int voiceVariants = 1, voiceEvery = 2;
    float voiceVolume = 0.6f, voiceSpeed = 1f;

    void SetVoice(string sp)
    {
        if (sp == "???") { voice = "voice_phone"; voiceVariants = 3; voiceEvery = 3; voiceVolume = 0.85f; voiceSpeed = 1.5f; }
        else if (sp == "방송") { voice = "voice_radio"; voiceVariants = 2; voiceEvery = 2; voiceVolume = 0.6f; voiceSpeed = 1.15f; }
        else if (sp != null && sp.StartsWith("404-")) { voice = "voice_other"; voiceVariants = 2; voiceEvery = 2; voiceVolume = 0.6f; voiceSpeed = 1.1f; }
        else { voice = "blip"; voiceVariants = 1; voiceEvery = 2; voiceVolume = 0.6f; voiceSpeed = 1f; }
    }

    void Awake()
    {
        I = this;
        SetVisible(false);
        blocker.SetActive(false);
        nextMark.enabled = false;
        var tc = blocker.GetComponent<TapCatcher>();
        if (tc == null) tc = blocker.AddComponent<TapCatcher>();
        tc.onTap += () => tapped = true;
    }

    void Update()
    {
        if (nextMark.enabled)
        {
            var c = markColor;
            c.a = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            nextMark.color = c;
        }
    }

    static void Parse(string raw, out string speaker, out string body)
    {
        int i = raw.IndexOf('|');
        if (i >= 0) { speaker = raw.Substring(0, i); body = raw.Substring(i + 1); }
        else { speaker = null; body = raw; }
    }

    // ---------- 말하는 사람별 모양 ----------
    Image border, tag;
    Color markColor = Color.white;

    static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

    void Style(string sp, out string label, out Color accent, out Color body)
    {
        if (string.IsNullOrEmpty(sp)) { label = "상황"; accent = C("8a8f99"); body = C("c9ccd2"); return; }     // 설명
        if (sp == "나") { label = "나"; accent = C("e3c27a"); body = C("fff1d6"); return; }                      // 주인공
        if (sp == "???") { label = "???"; accent = C("b48cff"); body = C("e6d9ff"); return; }                   // 전화 속 목소리
        if (sp == "방송") { label = "방송"; accent = C("5fd3c0"); body = C("d4f5ef"); return; }                  // 방송
        if (sp.StartsWith("404-")) { label = sp; accent = C("ff6b5a"); body = C("ffd9d3"); return; }            // 또 다른 나
        if (sp.StartsWith("힌트")) { label = sp; accent = C("a8e063"); body = C("e9f8d6"); return; }            // 힌트
        label = sp; accent = C("e3c27a"); body = C("fff1d6");
    }

    void BuildStyleParts()
    {
        border = panel.GetComponent<Image>();
        // 이름표 바탕 (이름 글자 뒤에 깔리는 색깔 띠)
        var srt = speakerText.rectTransform;
        var go = new GameObject("SpeakerTag", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(srt.parent, false);
        rt.SetSiblingIndex(srt.GetSiblingIndex());          // 이름 글자 바로 뒤에
        rt.anchorMin = srt.anchorMin; rt.anchorMax = srt.anchorMax; rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = srt.anchoredPosition + new Vector2(-8, 4);
        tag = go.GetComponent<Image>(); tag.raycastTarget = false;
        speakerText.fontSize = 14;
        speakerText.verticalOverflow = VerticalWrapMode.Overflow;
        speakerText.horizontalOverflow = HorizontalWrapMode.Overflow;
        speakerText.alignment = TextAnchor.MiddleLeft;

        // 대사창을 누르면 넘어가도록
        var bg = panel.GetComponent<Image>();
        if (bg != null) bg.raycastTarget = true;
        var tc = panel.gameObject.GetComponent<TapCatcher>();
        if (tc == null) tc = panel.gameObject.AddComponent<TapCatcher>();
        tc.onTap += () => { tapped = true; sayTapped = true; };
    }

    void SetSpeaker(string sp)
    {
        SetVoice(sp);
        if (tag == null) BuildStyleParts();
        Style(sp, out var label, out var accent, out var body);
        speakerText.text = label;
        speakerText.color = new Color(0.08f, 0.07f, 0.06f);   // 색깔 띠 위의 어두운 글자
        tag.color = accent;
        tag.rectTransform.sizeDelta = new Vector2(speakerText.preferredWidth + 16f, 22f);
        if (border != null) border.color = accent;
        bodyText.color = body;
        markColor = accent;
    }

    void ShowMark(bool on)
    {
        nextMark.enabled = on;
        if (on) { var c = markColor; nextMark.color = c; }
    }

    void SetVisible(bool on)
    {
        panel.alpha = on ? 1f : 0f;
        panel.blocksRaycasts = on;   // 보일 때만 대사창을 눌러 넘길 수 있음
    }

    IEnumerator Type(string body, bool skippable)
    {
        bodyText.text = "";
        for (int i = 0; i < body.Length; i++)
        {
            if (skippable && tapped) { tapped = false; break; }
            if (!skippable && sayTapped) { sayTapped = false; break; }   // 혼잣말도 대사창을 누르면 바로 다 보임
            bodyText.text = body.Substring(0, i + 1);
            if (i % voiceEvery == 0 && body[i] != ' ' && body[i] != '.' && body[i] != '…')
                SoundManager.Play(voiceVariants > 1 ? voice + Random.Range(1, voiceVariants + 1) : voice, voiceVolume);
            yield return new WaitForSeconds(typeSpeed * voiceSpeed);
        }
        bodyText.text = body;
    }

    // ---------- 잠깐 보였다 사라지는 혼잣말 ----------
    public void Say(string raw)
    {
        if (IsBlocking) return;
        if (sayCo != null) StopCoroutine(sayCo);
        sayCo = StartCoroutine(SayCo(raw));
    }

    IEnumerator SayCo(string raw)
    {
        Parse(raw, out var sp, out var body);
        SetSpeaker(sp);
        ShowMark(false);
        SetVisible(true);
        sayTapped = false;
        yield return Type(body, false);
        ShowMark(true);                                   // 다 나오면 ▼
        sayTapped = false;
        float wait = 1.8f + body.Length * 0.06f;
        for (float t = 0; t < wait && !sayTapped; t += Time.deltaTime) yield return null;   // 누르면 바로 닫힘
        sayTapped = false;
        ShowMark(false);
        panel.blocksRaycasts = false;
        yield return UIFx.Fade(panel, 0f, 0.3f);
        sayCo = null;
    }

    // ---------- 탭해서 넘기는 대사 ----------
    public IEnumerator Sequence(params string[] lines)
    {
        if (sayCo != null) { StopCoroutine(sayCo); sayCo = null; }
        IsBlocking = true;
        blocker.SetActive(true);
        SetVisible(true);
        foreach (var raw in lines)
        {
            Parse(raw, out var sp, out var body);
            SetSpeaker(sp);
            tapped = false;
            ShowMark(false);
            yield return Type(body, true);
            tapped = false;
            ShowMark(true);
            while (!tapped) yield return null;
            ShowMark(false);
            SoundManager.Play("click", 0.3f);
        }
        blocker.SetActive(false);
        IsBlocking = false;
        SetVisible(false);
    }

    // ---------- 연출용 자동 대사 ----------
    public IEnumerator Auto(string raw, float hold)
    {
        if (sayCo != null) { StopCoroutine(sayCo); sayCo = null; }
        Parse(raw, out var sp, out var body);
        SetSpeaker(sp);
        ShowMark(false);
        SetVisible(true);
        panel.blocksRaycasts = false;   // 연출용 대사는 눌러도 넘어가지 않음 (자동으로 넘어감)
        sayTapped = false;
        yield return Type(body, false);
        ShowMark(true);
        yield return new WaitForSeconds(hold);
        ShowMark(false);
    }

    public void Hide()
    {
        if (sayCo != null) { StopCoroutine(sayCo); sayCo = null; }
        ShowMark(false);
        SetVisible(false);
    }
}
