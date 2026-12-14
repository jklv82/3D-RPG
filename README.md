# Squad Legends (가제)

Unity 6 URP로 만든 3D 모바일 파티 자동전투 RPG 포트폴리오입니다. (1인 개발, 3주)

> 이 README는 7단계(산출물)에서 채웁니다. `( )` 안은 채울 내용입니다.

## 플레이

- 플레이 영상: (90초 영상 링크)
- 빌드: (itch.io 링크) · Android APK · PC
- 조작: 편성 화면에서 영웅 3명 배치 → 전투는 자동, 궁극기 게이지가 차면 초상화를 탭

## 핵심 기능

- 영웅 4명 중 3명 편성(앞줄·뒷줄), 자동 전투, 궁극기 타이밍 조작
- 데이터로 정의하는 스킬 시스템 (코드 수정 없이 새 스킬 추가)
- 레벨업·장비 강화·방치 보상 성장 루프
- 궁극기 컷인, 피격·사망 연출, 데미지 숫자

## 전투 시스템 설계

(아키텍처 다이어그램)

- 전투 로직(`Assets/Scripts/Battle/`)은 별도 어셈블리로 분리되어 연출·UI를 참조할 수 없습니다. 화면은 전투 이벤트를 구독해서 그립니다.
- 그래서 같은 전투 코어를 화면 없이 1,000판 돌리는 밸런스 시뮬레이터와 단위 테스트가 가능합니다.
- (상태 머신, 타겟팅 전략, 스킬 파이프라인, 스탯 계산 설명)

### 새 스킬을 추가하는 방법

(코드 수정 없이 SkillData 에셋을 만들어 효과를 조합하는 과정, 스크린샷)

## 최적화

(Docs/최적화 기록.md의 전후 비교 표 요약 + Profiler 캡처)

## 플레이테스트와 개선

(Docs/개선 로그.md에서 효과가 컸던 개선 2~3개)

## 기술 스택

Unity 6000.0.70f1 · URP · C# · UGUI · New Input System · Cinemachine · Shader Graph · Unity Test Framework · Firebase Analytics · AdMob

## 폴더 안내

| 경로 | 내용 |
|---|---|
| `Assets/Scripts/Battle/` | 전투 코어 (직접 작성) |
| `Assets/Tests/EditMode/` | 전투 코어 단위 테스트 |
| `Assets/Editor/` | 밸런스 시뮬레이터 |
| `Assets/Scripts/Presentation, Meta, Services, UI/` | 연출, 게임 흐름·성장, SDK, 화면 |
| `Assets/ThirdParty/` | 외부 에셋 (직접 작성하지 않음) |

## 다음에 해보고 싶은 것

(범위 밖으로 남긴 것 중 하고 싶은 것)
