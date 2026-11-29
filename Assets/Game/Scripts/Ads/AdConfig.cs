// =============================================================
//  04:04 광고 설정  ★ 여기 두 줄만 채우면 됩니다 ★
//  10강 실습 프로젝트에서 쓰던 값을 그대로 복사해서 따옴표 안에 붙여 넣기
// =============================================================
public static class AdConfig
{
    // Firebase 콘솔 > 프로젝트 설정(톱니바퀴) > 일반 > "웹 API 키"
    public const string FirebaseApiKey = "";

    // Firebase 콘솔 > Realtime Database > 데이터 탭 맨 위 주소 (끝에 / 없이)
    // 예: https://내프로젝트-default-rtdb.asia-southeast1.firebasedatabase.app
    public const string DbUrl = "";

    // ---- 전면 광고 빈도 제한 ----
    public const int FirstAdAfterClears = 2;        // 2 = 첫 번째 챕터 클리어 때는 광고 없음
    public const float InterstitialCooldown = 60f;  // 마지막 전면 광고 뒤 최소 몇 초가 지나야 다시 띄울지

    // ---- 보상형 광고 ----
    public const int FreeHints = 1;                 // 단계마다 무료 힌트 개수 (나머지는 광고를 보면 열림)
}
