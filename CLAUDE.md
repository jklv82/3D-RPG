# 스쿼드 레전드 (Squad Legends, 가제)

Unity 6 (6000.0.70f1) URP 3D 모바일 파티 자동전투 RPG 축소판. 1인 개발, 계획 3주, 실제 약 1주 (2026-12-14 시작).
**목적: 기어세컨드 클라이언트 프로그래머 지원용 포트폴리오.**
공고 제출서류에 "본인의 역량을 표현할 수 있는 C# 코드"가 있으므로, 게임 결과물만큼
**`Assets/Scripts/Battle/`의 코드 설계 자체가 평가 대상**이라는 점을 항상 기준으로 삼는다.

## 문서 위치 (작업 전에 확인)

| 파일 | 내용 |
|---|---|
| `Docs/PRD.md` | 전체 기획서(로컬 사본). 원본: https://claude.ai/artifact/835cdT2c6xDSG4FASMBZ2g |
| `Docs/작업 목록.md` | 21일 일정의 단계별 체크리스트. **진행 상황의 정본** — 작업을 끝내면 여기서 체크한다 |
| `Docs/개선 로그.md` | 플레이테스트 2회의 문제 → 원인 → 개선 → 결과 기록 |
| `Docs/최적화 기록.md` | 벤치마크 씬 측정값(fps, GC, 드로우콜) 전후 비교 |
| `README.md` | 포트폴리오 제출용 README. 마지막 단계에서 채운다 |

이 파일은 PRD 요약 + 작업 규칙이다. PRD와 어긋나면 PRD를 최신으로 보고 이 파일을 고친다.
구조(영웅 수, 일정, 범위)를 바꾸면 PRD.md, 이 파일, 작업 목록.md 세 곳을 함께 고친다.

## 한 줄 요약

영웅 4명 중 3명으로 파티를 짜면 쿼터뷰 3D 전장에서 자동으로 싸운다.
플레이어는 궁극기 발동 타이밍, 편성(앞줄·뒷줄), 레벨·장비 성장을 결정한다.

## 코어 루프

1. **편성**: 영웅 4명 중 3명 선택, 앞줄·뒷줄 배치 (전사=앞줄, 궁수·힐러·마법사=뒷줄이 유리)
2. **자동 전투**: 스테이지 = 웨이브 3개 + 보스. 유닛은 각자의 타겟팅 규칙으로 이동·공격·스킬 사용
3. **궁극기**: 공격하거나 맞으면 게이지가 찬다. 가득 차면 하단 초상화가 빛나고 탭해서 발동 (유일한 실시간 조작)
4. **자동 궁극기 옵션**: 켜면 게이지가 차는 즉시 발동 (방치형 감각)
5. **결과**: 승리 시 골드·장비, 패배 시 골드 일부
6. **성장**: 골드로 영웅 레벨업, 장비 장착·강화 → 다음 스테이지
- **방치 보상**: 앱을 끈 동안 최고 클리어 스테이지 기준으로 골드 누적 (최대 8시간)

## 콘텐츠 범위 (고정 — 늘리지 말 것)

| 분류 | 이름 | 역할 | 일반 스킬 | 궁극기 |
|---|---|---|---|---|
| 영웅 | 전사 | 앞줄 탱커 | 도발: 주변 적의 타겟을 자신에게 고정 | 회전 베기: 주변 범위 피해 + 기절 |
| 영웅 | 궁수 | 뒷줄 단일 딜러 | 관통 화살: 일직선 피해 | 화살비: 넓은 범위 지속 피해 |
| 영웅 | 힐러 | 뒷줄 회복 | 치유: 체력이 가장 낮은 아군 회복 | 성역: 아군 전체 회복 + 방어 버프 |
| 영웅 | 마법사 | 뒷줄 범위 딜러 | 화염구: 착탄 지점 범위 피해 | 운석: 지연 후 큰 범위 피해 |
| 몬스터 | 근접병 | 가장 가까운 영웅 공격 | - | - |
| 몬스터 | 원거리병 | 뒷줄 영웅 우선 공격 | - | - |
| 몬스터 | 자폭병 | 영웅 무리로 돌진해 폭발 | - | - |
| 보스 | 해골 대장 | 패턴 3종 순환 | 내려찍기(범위 경고 후 피해), 돌 던지기 | 체력 50% 이하 분노(공속 증가) |

- 스테이지 20개: `StageTable`(ScriptableObject)의 공식으로 자동 생성. 스테이지 번호에 따라 체력·공격력 곱연산 증가, 5스테이지마다 보스.
- 맵: 3D 쿼터뷰 전장 1개를 조명·색만 바꿔 2가지로 사용.
- 장비: 무기·방어구 2슬롯, 등급 3단계(일반·희귀·영웅), 고정 수치 + 무작위 부가 옵션 1개, 골드로 +10까지 강화.
- 아트: 무료 로우폴리 에셋(Mixamo 애니메이션 포함)은 `Assets/ThirdParty/`에. 이펙트는 직접 만든 파티클 + Shader Graph.

**범위 밖 (하지 않음)**: 가챠, 인앱 결제, 실제 광고 수익화(광고는 테스트 모드만), 서버·PVP·길드,
영웅 5명 이상·보스 2종 이상·장비 슬롯 3개 이상, 스토리·컷신·대사, 사운드 직접 제작, 스토어 출시.
범위를 늘리자는 생각이 들면 구현하지 말고 사용자에게 먼저 묻는다.

## 전투 시스템 설계 (제출용 C# 코드의 핵심)

| 하위 시스템 | 위치 | 설계 |
|---|---|---|
| 전투 진행 | `Battle/BattleManager` | 한 곳에서 틱을 돌린다. 웨이브 생성, 승패 판정 |
| 유닛 상태 머신 | `Battle/States/` | 대기 → 이동 → 공격 → 사망 + 기절. 상태마다 `IUnitState`(Enter, Tick, Exit). 기절은 어느 상태에서든 끼어든다. 스킬은 별도 상태가 아니라 기절·사망이 아닐 때 매 틱 시전 조건을 검사한다(시전은 즉시, 지연·다단히트는 `BattleManager`의 대기 타격 목록) |
| 타겟팅 전략 | `Battle/Targeting/` | `ITargetSelector` 구현 교체: 가장 가까운 적, 체력이 가장 낮은 적, 뒷줄 우선. 도발은 모든 선택보다 우선. 이동 중 0.5초마다 재탐색 |
| 스킬 파이프라인 | `Battle/Skills/`, `Battle/Effects/` | `SkillData`(SO) = 대상 규칙 + 범위(단일·원형·직선·팀 전체) + 지연·다단히트 + 효과 목록(`[SerializeReference] IEffect`: 피해, 회복, 버프, 넉백, 시전자 희생). 효과는 `EffectContext`가 허용한 동작만 한다. 새 스킬은 코드 수정 없이 에셋 조합으로 |
| 스탯·버프 | `Battle/Stats/`, `Battle/Buffs/` | `Stat`에 `Modifier`(고정값, 퍼센트 합, 퍼센트 곱), 변경 시에만 재계산(dirty flag). 버프(`BuffDefinition`)는 지속 시간 + 중첩 규칙(갱신·중첩·무시), 기절·도발도 버프 플래그. 버프 객체가 Modifier의 출처라서 만료 시 한 번에 뗀다 |
| 유닛 겹침 | `Battle/BattleManager` | 몸통 반지름 기반으로 겹친 쌍을 반씩 밀어냄(O(n²), 50마리까지 측정 완료) |
| 데미지 계산 | `Battle/DamageCalculator` | 순수 함수. 공격력·방어력·치명타·난수 시드를 인자로 받는다 |
| 이벤트 | `Battle/BattleEvents` | 피해·사망·궁극기 준비 이벤트 발행. UI·이펙트·분석이 구독 |

스탯 계산 순서: `최종값 = (기본값 + Σ고정값) × (1 + Σ퍼센트 합) × Π(1 + 퍼센트 곱)`

```csharp
public interface IEffect
{
    void Apply(BattleUnit caster, BattleUnit target, SkillContext ctx);
}

[CreateAssetMenu(menuName = "Battle/Skill")]
public class SkillData : ScriptableObject
{
    public float cooldown;
    public TargetRule targetRule;   // Nearest, LowestHp, BackRow
    public AreaShape area;          // Single, Circle, Line
    [SerializeReference] public List<IEffect> effects;  // Damage, Heal, ApplyBuff, Knockback
}
```

- **밸런스 시뮬레이터** (`Assets/Editor/`): 전투 로직을 화면 없이 돌려 같은 편성으로 1,000판을 빠르게 실행, 승률·평균 클리어 시간을 표로 출력. 난이도 곡선은 이 숫자로 맞춘다.
- **단위 테스트** (`Assets/Tests/EditMode/`): 스탯 계산 순서, 버프 중첩·만료, 데미지 공식, 타겟팅 우선순위(도발 포함).

## 어셈블리 구성 (asmdef)

| asmdef | 위치 | 참조 |
|---|---|---|
| `SquadLegends.Battle` | `Assets/Scripts/Battle/` | 없음 (UnityEngine만) |
| `SquadLegends.Editor` | `Assets/Editor/` | Battle (에디터 전용) |
| `SquadLegends.Battle.Tests` | `Assets/Tests/EditMode/Battle/` | Battle + Test Runner (에디터 전용). 제출 묶음에 들어가므로 다른 게임 코드를 참조하지 않는다 |
| `SquadLegends.Game.Tests` | `Assets/Tests/EditMode/Game/` | Battle, Battle.Tests, Game + Test Runner (에디터 전용) |
| (Assembly-CSharp) | `Scripts/Presentation, Meta, Services, UI` | Battle 자동 참조 |

**Battle 어셈블리는 다른 게임 코드를 참조할 수 없다.** 이 구조가 "전투 로직은 연출을 모른다"는 원칙을
컴파일 단계에서 강제한다. Battle에 Presentation·UI 타입이 필요해지면 설계가 잘못된 것이니 이벤트로 바꾼다.
네임스페이스는 `SquadLegends.Battle`, `SquadLegends.Presentation`, `SquadLegends.Meta`, `SquadLegends.Services`, `SquadLegends.UI`.

## 지켜야 할 설계 원칙

- **전투 로직은 연출·UI를 참조하지 않는다.** 화면에 보이는 모든 것은 전투 이벤트를 구독해서 그린다. 이 원칙이 깨지면 시뮬레이터와 단위 테스트가 불가능해진다.
- **전투 로직은 MonoBehaviour에 의존하지 않는 순수 C# 클래스를 우선한다.** `BattleManager`가 한 곳에서 틱을 돌리고, 유닛마다 `Update()`를 두지 않는다. 시간은 `deltaTime`을 인자로 받아서 시뮬레이터가 빠르게 돌릴 수 있게 한다.
- **수치·스킬·스테이지·장비는 전부 ScriptableObject 데이터로 둔다** (`Assets/Data/`). 코드에 매직 넘버나 하드코딩 문자열을 넣지 않는다. 플레이어가 보는 텍스트도 데이터 쪽에 둔다.
- **SDK는 인터페이스 뒤에 숨긴다** (`IAnalyticsService`, `IAdService`, `Scripts/Services/`). 에디터에서는 가짜 구현으로 동작해야 한다.
- **`Battle/` 폴더에는 직접 작성한 코드만 둔다.** 에셋 스토어·외부 코드는 `Assets/ThirdParty/`에 둔다 (제출 패키지에서 빼기 쉽게).
- 제출 코드는 읽히는 코드여야 한다: 의미 있는 이름, 짧은 메서드, 필요한 곳에만 주석(왜 그렇게 했는지). 커밋도 의미 단위로 나눈다.

## 연출·UI 완성도 (공고가 가장 강조하는 부분)

- 궁극기 컷인: Cinemachine 영웅 클로즈업 0.6초 + 슬로모션, 이후 전장 카메라 복귀
- 피격: 흰색 번쩍임(Shader Graph), 짧은 히트스톱, 넉백, 데미지 숫자 팝업(치명타는 크게)
- 보스 범위 공격: 바닥 경고 장판이 차오른 뒤 피해
- 몬스터 사망: 디졸브 셰이더 + 골드 드롭이 HUD로 날아감
- 레벨업·장비 강화: 버튼 눌림, 수치 카운트업, 성공 이펙트
- UGUI 화면 5개: 로비(진행도, 방치 보상 팝업) / 편성(드래그 배치, 전투력 합계) / 영웅 성장(레벨업, 장비, 능력치 변화 미리보기) / 전투 HUD(웨이브, 체력·궁극기 게이지, 배속 1×·2×, 자동 궁극기 토글) / 결과(승패, 보상 카운트업, 광고 보고 2배)

**플레이테스트**: 10일차·17일차에 처음 보는 지인 3~5명이 설명 없이 플레이(화면 녹화 + 생각 말하기).
Firebase 이벤트로 스테이지별 클리어율, 재도전 횟수, 궁극기 수동 사용률, 첫 레벨업까지 시간을 모은다.
결과는 `Docs/개선 로그.md`에 남긴다.

## 기술 요구사항

목표: 중급 Android 기기에서 몬스터 50마리 + 스킬 이펙트 동시 출력 시 60fps.

| 영역 | 요구사항 | 확인 방법 |
|---|---|---|
| 렌더링 | URP 모바일 설정(`Settings/Mobile_RPAsset`: 그림자 거리, 렌더 스케일), 라이트맵, 머티리얼 공유로 SRP Batcher 활용 | Frame Debugger 드로우콜·SetPass |
| 데미지 숫자 | 월드 스페이스 숫자 풀링, TextMeshPro 폰트 아틀라스 1장 | 숫자 100개 동시 출력 시 드로우콜 |
| 오브젝트 풀링 | 몬스터, 투사체, 이펙트, 데미지 숫자 | 전투 중 프레임당 GC 할당 0 B |
| 전투 로직 비용 | `BattleManager` 단일 틱, 타겟 탐색은 0.2초 간격 | Profiler CPU 타임라인 |
| UGUI | 정적·동적 Canvas 분리, 불필요한 Raycast Target 끄기, 체력 바는 변할 때만 갱신 | Profiler (Canvas.BuildBatch) |
| 애니메이션 | 화면 밖 Animator 컬링, 몬스터 레이어 최소화 | Profiler Animation |

측정값은 `Docs/최적화 기록.md`에 남긴다.

- SDK: Firebase Analytics, AdMob 보상형 광고(테스트 모드, 결과 보상 2배). `google-services.json`은 커밋하지 않는다(.gitignore 처리됨).
- 빌드: Android(AAB/APK) 필수. iOS는 Mac·Xcode를 쓸 수 있을 때만 (미확정)
- 화면·입력: 세로 9:16 ~ 9:21, SafeArea 대응. PC는 전체 화면으로 시작하고(F11로 세로 창, `PcDisplay`) UI는 가운데 9:16 칸에 모은다. 입력은 New Input System(`Assets/InputSystem_Actions.inputactions`)으로 터치·마우스 동시 처리
- 저장: 영웅 레벨, 장비, 골드, 최고 스테이지, 마지막 접속 시각을 JSON으로 로컬 저장, 버전 번호 포함

## 폴더 구조

```
Assets/
  Scripts/
    Battle/        - 제출용 전투 코어 (SquadLegends.Battle.asmdef)
      States/  Targeting/  Skills/  Effects/  Stats/
    Presentation/  - 전투 이벤트 구독: BattleHUD, FxPresenter, 카메라 컷인, 데미지 숫자
    Meta/          - GameFlow(로비→편성→전투→결과), 성장, 장비, 방치 보상, SaveSystem
    Services/      - IAnalyticsService, IAdService와 Firebase·AdMob·가짜 구현
    UI/            - UGUI 화면 컨트롤러
  Data/
    Heroes/  Monsters/  Skills/  Stages/  Equipment/   - ScriptableObject 에셋
  Editor/          - 밸런스 시뮬레이터 (SquadLegends.Editor.asmdef)
  Tests/EditMode/  - Battle/ 전투 코어 테스트, Game/ 성장·저장·소리 등 나머지 테스트
  Art/  Audio/
  ThirdParty/      - 외부 에셋 전부 여기 (제출 코드와 분리)
  Scenes/  Settings/   - URP 템플릿 기본 (Settings의 Mobile_RPAsset을 기본 품질로 사용)
Docs/              - Unity 에셋 아님. PRD, 작업 목록, 개선 로그, 최적화 기록
```

`Assets/TutorialInfo/`와 `Assets/Readme.asset`은 URP 템플릿 안내용이라 필요 없으면 지워도 된다.

## 일정 (3주, 21일)

| 단계 | 일차 | 내용 | 완료 기준 |
|---|---|---|---|
| 1. 전투 프로토타입 | 1~3 | 유닛 상태 머신, 이동·기본 공격 | 영웅 1 vs 몬스터 자동 전투 |
| 2. 전투 시스템 | 4~7 | 스킬·스탯·버프·타겟팅, 단위 테스트 | 영웅 4명 스킬 동작, 테스트 통과 |
| 3. 게임 루프 | 8~10 | 웨이브·보스, 편성·결과 화면, 1차 플레이테스트 | 1~5 스테이지 플레이 가능 |
| 4. 성장·밸런스 | 11~14 | 레벨업·장비·방치 보상·저장, 밸런스 시뮬레이터 | 20 스테이지 난이도 곡선 확정 |
| 5. 연출·최적화 | 15~17 | 컷인·피격·데미지 숫자, 프로파일링, 2차 플레이테스트 | 기기에서 몬스터 50마리 60fps |
| 6. SDK·빌드 | 18~19 | Firebase·AdMob, Android 빌드 | 실제 기기에서 광고·이벤트 동작 |
| 7. 산출물 | 20~21 | 제출용 코드 정리, 90초 영상, README, 개선 로그 | itch.io 업로드, 저장소 공개 |

일정이 밀리면 스테이지 수 → 장비 부가 옵션 → 방치 보상 순으로 줄인다.
전투 시스템의 설계·테스트와 플레이테스트 2회는 줄이지 않는다.

## 현재 마일스톤

**6단계 Android 쪽 완료 (2026-12-17): Firebase·AdMob 실제 기기 확인, Z Flip7 60fps 측정 통과. 캐릭터 모델 적용 후에도 60fps 통과(2026-12-17). 1·2차 플레이테스트·AAB 빌드 대기, iOS는 Mac이 있을 때만**: `Scenes/Main.unity`(빌드 첫 씬)에서 로비 ⇄ 영웅 성장, 로비 → 편성 → 전투 → 결과가 돌고 진행이 저장된다.
- 데이터: 영웅 4·몬스터 3·보스 해골 대장(에셋 이름 `Golem`), `Data/Stages/StageTable.asset`, `Data/EquipmentTable.asset`, `Data/GameConfig.asset`(레벨 규칙·방치 보상 규칙 포함). 메뉴 `Squad Legends/초기 전투 데이터 만들기 (없는 것만)`.
- 씬: 메뉴 `Squad Legends/Main 씬 만들기 (덮어씀)`가 카메라·바닥·UGUI 화면 5개(로비·성장·편성·HUD·결과)를 만들고 참조를 연결한다.
- 성장: 최종 수치 = `HeroStatCalculator.Compute`(데이터 기본값 + 레벨 PercentMult + 장비 Flat·부가 옵션). 게임·시뮬레이터 공용. 규칙 적용(골드 차감 포함)은 `HeroGrowth`만 한다.
- 저장: `SaveSystem` + `SaveData`(JsonUtility, `version`) ← `PlayerProgress`가 감싼다. 형식을 바꾸면 `CurrentVersion`을 올리고 `Migrate`에 단계를 추가한다. 저장 위치 `Application.persistentDataPath/save.json`.
- 밸런스: 메뉴 `Squad Legends/밸런스 시뮬레이터`. 곡선과 수치 근거는 `Docs/밸런스/난이도 곡선.md`. 수치를 바꾸면 진행 시뮬레이션을 다시 돌려 확인한다.
- 어셈블리: `SquadLegends.Battle`(순수 C# 코어, 제출용) ← `SquadLegends.Game`(Presentation·Meta·Services·UI·Flow) ← `SquadLegends.Editor`.
- 스테이지: `StageTable.Build(n)` → `StageDefinition`(웨이브 + 보스) → `StageBattle`이 `BattleManager`(EndWhenMonstersDefeated=false)를 감싸 웨이브를 이어 붙인다. 영웅 체력은 웨이브 사이에 유지.
- 보스: `UnitData.isBoss` + `BossBehaviour`(패턴 순환·분노 버프·분노 시 간격 배율). 분노는 `BattleEvents.UnitEnraged`.
- 배속은 `Time.timeScale`이 아니라 `StageBattle.Tick(dt × 배속)`. `Time.timeScale`은 연출(히트스톱·궁극기 슬로모션)만 쓰며 `BattleView`가 관리하고 `Clear`에서 1로 되돌린다. 궁극기 수동/자동 구분은 `TryActivateUltimate` 호출 중 플래그로 센다.
- 연출: `BattleView`(유닛 뷰·범위 표시 풀링, 카메라 추적·줌·흔들림, 시간 연출) + `BattleEffects`(종류별 ParticleSystem 1개에 Emit) + `BattleOverlay`(데미지 숫자 링 버퍼·컷인 배너). 모델은 `UnitVisualCatalog`(이름 → 프리팹, 없으면 캡슐). 프리팹은 `UnitModelBuilder`(메뉴 `캐릭터 모델 조립`)가 KayKit 원본에서 만든다: 무기·크기·동작은 그 안의 `Recipes`에서 고치고 다시 실행한다(`Art/Units/`를 직접 고치면 덮어써진다).
- UI 그림: `UISkinBuilder`(메뉴 `UI 스킨 입히기`)가 Kenney 조각(`ThirdParty/KenneyUI`)을 Main 씬에 입힌다. 여러 번 실행해도 같다. `Skin_`으로 시작하는 오브젝트는 실행할 때 지우고 다시 만드니 직접 고치지 않는다. `Main 씬 만들기`도 마지막에 이걸 부른다.
- 전장·이펙트 그림: `WorldBuilder`(메뉴 `월드·이펙트 입히기`)가 KayKit Forest와 Kenney Particle 원본에서 `Art/World`(20m 구역 3종, 소품은 구역당 메시 하나)와 `Art/Vfx`(범위 원·입자 그림), `Data/BattleVfxSet.asset`을 만들고 전투 씬 3개에 넣는다. 만든 결과와 씬의 `World` 오브젝트는 실행할 때 덮어쓰니 배치·색은 `WorldBuilder`에서 고친다. 범위 원의 테두리는 판정 반지름과 일치해야 한다(`BattleViewMeshTests`).
- 소리: `BattleSounds`가 전투 이벤트를 듣고 `SoundPlayer`가 재생한다(전투 코어는 소리를 모른다). 어떤 파일을 얼마나 크게 낼지는 `Data/SoundSet.asset`에서만 고친다. 메뉴 `사운드 넣기 (Main 씬)`는 이 에셋이 없을 때만 만들고, 있으면 덮어쓰지 않는다. 소리 종류(`SoundId`)를 추가하면 에셋도 채운다(`SoundTests`가 확인). 원본은 `ThirdParty/Sounds`(전부 CC0). 벤치마크·프로토타입 씬에는 소리가 없다.
- 범위 경고는 전투 배속을 따라간다: 전투를 돌리는 쪽이 `BattleView.BattleSpeed`를 넣어 준다.
- 최적화: `Scenes/Benchmark.unity` + 메뉴 `벤치마크 빌드` → `Docs/최적화 기록.md`. 성능 비교는 에디터가 아니라 개발 빌드로 잰다.
- EditMode 테스트 105개 통과. `Scenes/BattlePrototype.unity`는 웨이브 없는 단발 전투 확인용(1·2·3/A/R).
다음은 플레이테스트 2회 → 7단계(제출용 코드·영상). SDK 패키지를 바꾸면 Force Resolve를 직접 실행한다(`Docs/SDK 설치.md`). 관찰 메모는 `Docs/작업 목록.md` 각 단계 끝.

정한 구현 규칙 (1~5단계):
- 전투 코어는 `UnitStats`(구조체)만 받는다. `UnitData`(SO)는 에디터 입력용이며 `ToStats()`로 변환한다.
- 상태 객체는 필드 없는 공유 인스턴스(`UnitStates.Idle` 등). 유닛별 값은 `BattleUnit`에 둔다.
- 상태 전환은 다음 틱부터 새 상태의 Tick이 돈다(한 틱 안에서 연쇄 전환 없음). 테스트는 프레임 수가 아니라 `RunFor(초)`로 검증한다.
- 내부 API(`ApplyDamage`, `ChangeState` 등)는 `internal`. 테스트·에디터 어셈블리에만 `InternalsVisibleTo`로 연다.
- 남은 시간 비교는 `<= BattleRules.TimeEpsilon`으로 한다(`<= 0f`이면 float 오차로 한 틱씩 늦어진다).
- 사거리·스킬 범위는 "상대 몸통 가장자리까지" 거리다(`IsWithinReach`, `SkillArea`).
- 난수는 `BattleManager(seed)`의 `System.Random` 하나만 쓴다. 같은 시드면 같은 전투(시뮬레이터·버그 재현용).
- 스킬은 맞을 대상이 없으면 시전하지 않는다(쿨다운·게이지 유지).
- 테스트에서 스킬을 정확히 한 번 쏘려면 궁극기 칸에 넣고 게이지를 채운 뒤 `TryActivateUltimate`를 쓴다(`SkillTests` 참고).
- `execute_code`는 internal에 접근하지 못한다. 헤드리스 확인은 공개 API(`Spawn(UnitData, ...)`, `Tick`, 이벤트)로 한다.
- 화면(UI)은 전투를 직접 조작하지 않는다. 버튼은 콜백으로 GameFlow 상태에 요청하고, 표시는 매 프레임 읽기만 한다.
- 에디터 스크립트에서 `EditorSceneManager.NewScene` 전에 불러 둔 에셋 참조는 null이 된다. 새 씬을 만든 뒤 로드한다.
- 꺼진 오브젝트의 `Animator.parameters`는 빌드에서 비어 있다(에디터에서는 채워져 보임). 켠 뒤에 읽는다. 연출을 바꾸면 에디터뿐 아니라 빌드에서도 움직임을 눈으로 확인한다.
- 플랫폼 전환과 빌드를 한 번에 하지 않는다(`BuildTargetGuard`가 막음). 조명 받는 물체가 사라진 빌드가 오류 없이 나온다.
- 데이터 생성기(`DefaultBattleDataBuilder`)는 없는 에셋만 만든다. 밸런스 조정은 에셋에서 하고, 확정값은 생성기 출발값에도 맞춰 둔다.
- 시각(방치 보상)은 `DateTime`을 인자로 받는다. 실제 시각은 `GameFlow`에서만 읽는다(테스트에서 시간 조작 가능).
- 장비 드롭 난수는 전투 난수와 분리한다(`GameFlow.DropRandom`). 전투 재현성을 깨지 않기 위해.
- 런타임에 `Shader.Find`로 머티리얼을 만들지 않는다: 빌드에서 참조 없는 셰이더는 빠져 null이 된다. 셰이더는 직렬화 필드로 들고 에디터에서 채운다(`BattleView.OnValidate`).
- 색 바꾸기(피격·분노)는 `MaterialPropertyBlock` 대신 공유 머티리얼 교체 (PropertyBlock은 SRP Batcher에서 빠진다). UI 숫자 페이드는 `Text.color` 대신 `CanvasRenderer.SetAlpha`.
- `BattleManager.Units`는 살아 있는 유닛만 담는다(죽은 유닛은 틱 끝에 빠짐). 죽은 유닛 참조를 계속 들고 있어도 안전하다.
자세한 진행 상황은 `Docs/작업 목록.md`를 본다. 단계가 끝날 때마다 이 섹션도 갱신한다.

## 작업 시 참고

- Unity MCP로 C# 스크립트를 고친 뒤에는 `read_console`로 컴파일 에러를 확인한다. 범용 Edit 도구로
  스크립트를 고쳤다면 Unity가 변경을 못 잡을 수 있으니 `refresh_unity`로 재컴파일을 요청한다
  (다른 프로젝트에서 겪은 문제).
- 전투 코어(`Battle/`)를 고치면 EditMode 테스트를 돌려서 통과를 확인한다.
- MCP로 Play 모드를 확인할 때 에디터가 포커스를 잃으면 프레임이 멈춘다(`Time.frameCount`가 안 늘어남).
  `execute_code`로 `Application.runInBackground = true;`를 실행하면 그 Play 세션 동안만 계속 돈다
  (프로젝트 설정은 바뀌지 않음). 전투 상태는 `BattlePrototypeRunner`의 private 필드 `battle`을 리플렉션으로 읽어 확인한다.
- 새 기능은 "코어 루프의 어느 단계인가", "제출용 코드의 설계를 해치지 않는가" 두 기준으로 판단한다.
