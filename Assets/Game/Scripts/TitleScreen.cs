// 타이틀 화면 : TAP TO START
using UnityEngine;
using UnityEngine.UI;

public class TitleScreen : MonoBehaviour
{
    public Text tapText;
    public TapCatcher catcher;
    public Image bg;
    public Text logo;        // ENDING B 를 본 뒤에는 04:05 로 바뀜
    bool started;

    void Start()
    {
        SoundManager.Amb("amb_corridor", 0.45f);
        if (logo != null && PlayerPrefs.GetInt("0404_endingB", 0) == 1) logo.text = "04:05";
        catcher.onTap += OnTap;
    }

    void Update()
    {
        var c = tapText.color;
        c.a = started ? 0f : 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * 2.2f));
        tapText.color = c;
        // 복도 조명이 가끔 깜빡임
        if (bg != null) bg.color = Random.value < 0.015f ? new Color(0.55f, 0.55f, 0.55f) : Color.white;
    }

    void OnTap()
    {
        if (started || HowToPlay.IsOpen || ShopManager.AnyOpen) return;   // 상점·엔딩 다시보기 창이 떠 있으면 시작하지 않음
        // 처음 하는 사람에게는 게임 방법을 먼저 보여 주고, '시작하기'를 누르면 시작
        if (!HowToPlay.Seen) { HowToPlay.ShowFirstTime(StartGame); return; }
        StartGame();
    }

    void StartGame()
    {
        if (started) return;
        started = true;
        Track.Log("game_start");   // [14강]
        SoundManager.Play("click");
        SoundManager.Play("heartbeat", 0.6f);
        SceneLoader.I.Load("Chapter01_Room404", 1.2f);
    }
}
