// =============================================================
//  04:04 광고 설정  Firebase 프로젝트: room404-2024137020 (이미 채워 둠)
// =============================================================
public static class AdConfig
{
    // Firebase 콘솔 > 프로젝트 설정(톱니바퀴) > 일반 > "웹 API 키"
    public const string FirebaseApiKey = "AIzaSyAHP6WyABX64w3L9WMD9Mh-byY9Tx0WFi0";

    // Firebase 콘솔 > Realtime Database > 데이터 탭 맨 위 주소 (끝에 / 없이)
    // 예: https://내프로젝트-default-rtdb.asia-southeast1.firebasedatabase.app
    public const string DbUrl = "https://room404-2024137020-default-rtdb.asia-southeast1.firebasedatabase.app";

    // ---- 전면 광고 빈도 제한 ----
    public const int FirstAdAfterClears = 2;        // 2 = 첫 번째 챕터 클리어 때는 광고 없음
    public const float InterstitialCooldown = 60f;  // 마지막 전면 광고 뒤 최소 몇 초가 지나야 다시 띄울지

    // ---- 보상형 광고 ----
    public const int FreeHints = 1;                 // 단계마다 무료 힌트 개수 (나머지는 광고를 보면 열림)

    // ---- 결제 (13강) ----
    public const int HintCoinCost = 30;             // 광고 대신 코인으로 힌트를 볼 때 드는 코인
    public const int SparkleCoin = 1;               // ◆ 반짝이는 물건을 처음 조사할 때 받는 코인
}
