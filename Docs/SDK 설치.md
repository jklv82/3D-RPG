# SDK 설치 (6단계)

코드는 SDK가 **없어도** 돌아가게 되어 있다: 분석은 콘솔 로그, 광고는 가짜 광고(1초 뒤 보상). 아래 패키지를 설치하면 `SquadLegends.Game.asmdef`의 versionDefines가 `SL_FIREBASE`·`SL_ADMOB`을 자동으로 켜서 실제 SDK 구현(`FirebaseAnalyticsService`, `AdMobAdService`)으로 바뀐다. 게임 코드는 수정하지 않는다.

> **반드시 UPM 패키지(.tgz 또는 OpenUPM)로 설치한다.** `.unitypackage`로 설치하면 Assets 폴더에 들어가서 패키지 이름으로 켜지는 스위치가 동작하지 않는다.

앱 패키지 이름: **`com.jklv82.squadlegends`** (`AndroidBuildTools.PackageName`). Firebase에 등록할 때 이 이름을 그대로 쓴다.

---

## 1. AdMob (테스트 광고만, 계정 없어도 됨)

1. Unity: Edit > Project Settings > Package Manager > Scoped Registries에 추가
   - Name: `OpenUPM`
   - URL: `https://package.openupm.com`
   - Scope: `com.google`
2. Window > Package Manager > `+` > Add package by name: `com.google.ads.mobile`
3. 설치 후 Assets > Google Mobile Ads > Settings 에서 App ID 입력 (Google 공식 테스트 앱 ID)
   - Android: `ca-app-pub-3940256099942544~3347511713`
   - iOS: `ca-app-pub-3940256099942544~1458002511`
4. External Dependency Manager가 Android 라이브러리를 받는다 (Assets > External Dependency Manager > Android Resolver > Force Resolve)

광고 단위 ID는 코드에 Google 공식 **테스트** 단위가 들어 있다. 실제 광고 단위로 바꾸지 않는다 (포트폴리오 범위 밖, 실수로 실제 광고를 누르면 계정 정지 위험).

## 2. Firebase Analytics (Firebase 프로젝트 필요)

1. https://console.firebase.google.com → 프로젝트 만들기 (Google Analytics 사용 켬)
2. 프로젝트에 Android 앱 추가 → 패키지 이름 `com.jklv82.squadlegends` → **`google-services.json` 다운로드** → `Assets/` 바로 아래에 둔다
   - `.gitignore`에 들어 있어 커밋되지 않는다. 공개 저장소에 올리지 않는다
3. Firebase Unity SDK의 UPM 패키지(.tgz) 받기: https://developers.google.com/unity/archive 에서
   - `com.google.external-dependency-manager` (AdMob을 먼저 설치했으면 이미 있음)
   - `com.google.firebase.app`
   - `com.google.firebase.analytics`
4. Window > Package Manager > `+` > Add package from tarball... 로 위 순서대로 설치
5. Android Resolver > Force Resolve

### 실제로 설치한 방법 (2026-12-15, Firebase 14.2.0)

- AdMob 11.7.0이 **Unity판** 의존성 관리자 `com.unity.external-dependency-manager` 2.1.1을 쓰는데, Firebase App 14.2.0은 **Google판** `com.google.external-dependency-manager` 1.2.190을 요구한다. 둘은 같은 도구의 갈래라 같이 설치하면 DLL이 겹친다.
- 그래서 Firebase App tgz의 `package.json` 의존성 한 줄만 `com.unity.external-dependency-manager: 2.1.1`로 바꿔 다시 묶었다. Firebase 코드는 그대로다.
- tgz 두 개는 `Packages/Firebase/`에 두고 manifest에서 `file:Firebase/...tgz`로 참조한다.
- Firebase 버전을 올릴 때도 같은 수정을 해야 한다.
- 설정 파일에서 만들어지는 `Assets/StreamingAssets/google-services-desktop.json`, `Assets/Plugins/Android/FirebaseApp.androidlib/`에는 API 키가 들어 있어 `.gitignore`로 제외한다.

### 빌드가 멈출 때 (Resolving Android Gradle dependencies)

AdMob과 의존성 관리자는 빌드할 때마다 Android 라이브러리 목록을 다시 정리하는데, 여기서 빌드가 끝없이 멈춘 적이 두 번 있다. 결과는 `Assets/Plugins/Android/*.gradle`에 이미 저장돼 있으므로 빌드 중에는 건너뛴다.

- AdMob: `GoogleMobileAdsSettings`의 `enableGradleBuildPreProcessor` 끔
- 의존성 관리자: 설정 파일을 고쳐도 도구가 되돌려서, `AndroidBuildTools`가 빌드할 때마다 끈다
- **SDK 패키지를 추가하거나 버전을 바꾸면** Assets > External Dependency Manager > Android Resolver > Force Resolve를 직접 실행한 뒤 빌드한다
## 3. 확인

1. 설치 후 Claude에게 "SDK 설치했어"라고 말하면 컴파일·설정을 확인한다 (SDK 버전에 따라 API가 조금 다를 수 있어 그때 맞춘다)
2. `Squad Legends/Android/2. APK 빌드` → 기기에 설치
3. 결과 화면의 "광고 보고 보상 2배" → Google 테스트 광고가 뜨고, 끝까지 보면 골드가 2배
4. Firebase 콘솔 > Analytics > DebugView 에서 이벤트 확인
   - 기기를 디버그 모드로: `adb shell setprop debug.firebase.analytics.app com.jklv82.squadlegends`
   - stage_start, stage_end, ultimate_used, hero_level_up, first_level_up, ad_reward_start/end 등이 들어오면 완료

## 분석 이벤트로 보는 지표 (PRD)

| 지표 | 계산 |
|---|---|
| 스테이지 클리어율 | stage_end(result=clear) / stage_start, 스테이지별 |
| 재도전율 | stage_retry / stage_end(result=fail) |
| 궁극기 수동 사용률 | Σultimates_manual / Σ(ultimates_manual + ultimates_auto) |
| 첫 레벨업까지 시간 | first_level_up.sec_since_first_play 분포 |
| 광고 시청 완료율 | ad_reward_end(result=rewarded) / ad_reward_start |
