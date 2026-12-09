// 게스트 로그인 (Firebase 익명 로그인, REST)
// 04:04 에는 로그인 화면이 없어서, 게임을 켜면 조용히 게스트로 로그인해 둠
// refreshToken 을 기기에 저장해 두고 다음에 켜면 같은 손님 번호(uid)로 다시 로그인 (10강과 같은 방식)
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class AuthManager : MonoBehaviour
{
    public static AuthManager Instance;
    public static string Uid = "";
    public static string IdToken = "";
    float tokenTime = -9999f;
    public static event System.Action OnLogin;   // [13·14강] 로그인(또는 토큰 갱신)이 끝나면 결제·추적 모듈을 초기화

    [System.Serializable] class SignUpRes { public string idToken, refreshToken, localId; }
    [System.Serializable] class RefreshRes { public string id_token, refresh_token, user_id; }

    void Awake() { Instance = this; }

    void Start()
    {
        if (string.IsNullOrEmpty(AdConfig.FirebaseApiKey))
        {
            Debug.LogWarning("[Auth] AdConfig 의 FirebaseApiKey 가 비어 있음 → 광고 횟수는 기기에만 저장");
            return;
        }
        StartCoroutine(Login());
    }

    // 토큰은 1시간짜리라 50분이 지났으면 새로 받음
    public bool TokenOld => Time.realtimeSinceStartup - tokenTime > 50f * 60f;

    public IEnumerator Login()
    {
        string saved = PlayerPrefs.GetString("0404_refreshToken", "");
        if (saved != "")
        {
            // 저장된 refreshToken 으로 같은 손님 유지
            WWWForm form = new WWWForm();
            form.AddField("grant_type", "refresh_token");
            form.AddField("refresh_token", saved);
            UnityWebRequest req = UnityWebRequest.Post("https://securetoken.googleapis.com/v1/token?key=" + AdConfig.FirebaseApiKey, form);
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                var r = JsonUtility.FromJson<RefreshRes>(req.downloadHandler.text);
                Set(r.user_id, r.id_token, r.refresh_token);
                Debug.Log("[Auth] 다시 로그인: 손님 " + Uid);
                yield break;
            }
            Debug.Log("[Auth] 저장된 토큰 사용 실패 → 새 게스트로 로그인 (" + req.error + ")");
        }

        // 처음이면 새 게스트 계정
        UnityWebRequest s = new UnityWebRequest("https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + AdConfig.FirebaseApiKey, "POST");
        s.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{\"returnSecureToken\":true}"));
        s.downloadHandler = new DownloadHandlerBuffer();
        s.SetRequestHeader("Content-Type", "application/json");
        yield return s.SendWebRequest();
        if (s.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning("[Auth] 게스트 로그인 실패: " + s.error + "\n" + s.downloadHandler.text);
            yield break;
        }
        var u = JsonUtility.FromJson<SignUpRes>(s.downloadHandler.text);
        Set(u.localId, u.idToken, u.refreshToken);
        Debug.Log("[Auth] 새 게스트 로그인: 손님 " + Uid);
    }

    void Set(string uid, string idToken, string refresh)
    {
        Uid = uid; IdToken = idToken; tokenTime = Time.realtimeSinceStartup;
        PlayerPrefs.SetString("0404_refreshToken", refresh); PlayerPrefs.Save();
        OnLogin?.Invoke();
    }
}
