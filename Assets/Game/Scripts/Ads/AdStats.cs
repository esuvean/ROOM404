// 11강 실습 12 — 광고를 몇 번 보여 줬는지 세어 Firebase 의 adstats/내 uid/종류 에 올림
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class AdStats : MonoBehaviour
{
    public string dbUrl;                              // Realtime Database 주소. 끝에 / 없이 (AdConfig.DbUrl 이 자동으로 들어감)
    public static AdStats Instance;

    void Awake() { Instance = this; if (string.IsNullOrEmpty(dbUrl)) dbUrl = AdConfig.DbUrl; }

    public void Count(string kind)                    // "interstitial" 또는 "rewarded"
    {
        int n = PlayerPrefs.GetInt("ad_" + kind, 0) + 1;   // 기기에 누적
        PlayerPrefs.SetInt("ad_" + kind, n); PlayerPrefs.Save();
        Debug.Log("[AdStats] " + kind + " 누적 " + n + "회");
        if (AuthManager.Uid != "" && !string.IsNullOrEmpty(dbUrl)) StartCoroutine(Put(kind, n));
    }

    IEnumerator Put(string kind, int n)
    {
        if (AuthManager.Instance != null && AuthManager.Instance.TokenOld) yield return AuthManager.Instance.Login();
        string url = dbUrl.TrimEnd('/') + "/adstats/" + AuthManager.Uid + "/" + kind + ".json?auth=" + AuthManager.IdToken;
        UnityWebRequest req = UnityWebRequest.Put(url, n.ToString());   // 본문은 숫자 하나
        req.SetRequestHeader("Content-Type", "application/json");
        yield return req.SendWebRequest();
        Debug.Log(req.result == UnityWebRequest.Result.Success ? "adstats " + kind + " = " + n : "adstats failed " + req.error);
    }
}
