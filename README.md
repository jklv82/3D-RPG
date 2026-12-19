# 스쿼드 레전드 (Squad Legends)

Unity 6 URP로 만든 3D 모바일 파티 자동전투 RPG 포트폴리오입니다. 영웅 3명을 편성하면 전투는 자동으로 진행되고, 플레이어는 궁극기를 쓸 순간을 고릅니다.

| 편성 | 궁극기 | 보스 범위 공격 | 영웅 성장 |
|---|---|---|---|
| ![편성 화면](Docs/images/formation.jpg) | ![전사의 궁극기 컷인](Docs/images/battle_ultimate.jpg) | ![보스의 범위 공격 경고](Docs/images/battle_boss.jpg) | ![영웅 성장 화면](Docs/images/growth.jpg) |

**한눈에 보기**

- **전투 로직과 화면을 어셈블리로 분리**: 전투 코드가 화면 코드를 참조하면 컴파일 에러가 납니다. 같은 전투를 게임, 단위 테스트, 밸런스 시뮬레이터가 함께 씁니다.
- **스킬은 데이터로 조합**: 이미 있는 효과를 쓰는 스킬은 코드를 고치지 않고 추가합니다.
- **측정하고 고친 최적화**: Galaxy Z Flip7에서 몬스터 50마리와 이펙트를 동시에 띄우고 60fps를 유지합니다.
- **EditMode 테스트 105개**

## 플레이

- 플레이 영상: [YouTube (77초)](https://youtu.be/4EKx1PZXS9c)
- 빌드(Android APK, Windows): 준비 중
- 1인 개발, Android·Windows

**조작**: 로비에서 스테이지를 고르고 영웅 4명 중 3명을 앞줄·뒷줄에 편성합니다. 전투 중 궁극기 게이지가 차면 아래 초상화를 눌러 씁니다. 자동 궁극기와 2배속도 있습니다.

**게임 구성**: 영웅 4명, 몬스터 3종, 보스 1종, 스테이지 20개, 레벨업·장비 강화·방치 보상

## 전투 시스템 설계

```mermaid
flowchart LR
    Data["스킬·유닛·스테이지 데이터<br/>(ScriptableObject)"] --> Core
    Game["GameFlow<br/>편성 · 배속 · 궁극기 입력"] -->|"Tick(dt)"| Core
    Test["단위 테스트"] -->|"Tick(0.1초)"| Core
    Sim["밸런스 시뮬레이터"] -->|"Tick(0.1초)"| Core
    Core["전투 코어<br/>SquadLegends.Battle<br/>(순수 C#)"] -->|BattleEvents| View["BattleView<br/>모델 · 이펙트 · 숫자 · 카메라"]
    Core -->|BattleEvents| Sound["BattleSounds<br/>효과음"]
    Core -->|BattleEvents| Log["분석 이벤트"]
```

전투 코어는 누가 이벤트를 듣는지 모릅니다. 그래서 개발 후반에 효과음을 넣을 때도 **전투 코어는 한 줄도 바꾸지 않고**, 이벤트를 듣는 `BattleSounds`를 더해 붙였습니다.

| 부분 | 방식 | 코드 |
|---|---|---|
| 유닛 행동 | 상태 머신 (대기·이동·공격·기절·사망). 상태 객체는 필드가 없어 모든 유닛이 함께 씁니다 | [`States/`](Assets/Scripts/Battle/States) |
| 대상 선택 | 전략 패턴 (가까운 적, 체력이 낮은 적, 뒷줄 우선). 도발은 모든 규칙보다 앞섭니다 | [`Targeting/`](Assets/Scripts/Battle/Targeting) |
| 스킬 | 대상 규칙 + 범위 + 타이밍 + 효과 목록을 담은 데이터 | [`Skills/`](Assets/Scripts/Battle/Skills), [`Effects/`](Assets/Scripts/Battle/Effects) |
| 능력치 | `(기본 + Σ고정) × (1 + Σ%합) × Π(1 + %곱)`. 버프·장비·레벨이 같은 방식으로 붙습니다 | [`Stats/`](Assets/Scripts/Battle/Stats), [`Buffs/`](Assets/Scripts/Battle/Buffs) |
| 재현성 | 시간과 난수 시드를 밖에서 받아, 같은 입력이면 같은 전투가 됩니다 | [`BattleManager.cs`](Assets/Scripts/Battle/BattleManager.cs) |

설계 이유와 문제 해결 사례는 [설계 설명](Docs/설계%20설명.md)에 자세히 적었습니다.

### 새 스킬을 추가하는 방법

1. Project 창에서 `Create > Battle > Skill Data`로 에셋을 만듭니다.
2. Inspector에서 대상 규칙, 범위, 타이밍을 정합니다.
3. **효과 추가** 버튼으로 피해·회복·버프·넉백·시전자 희생 중 필요한 것을 조합합니다.
4. 유닛 데이터의 `Skill`이나 `Ultimate` 칸에 연결합니다.

실제 게임에 있는 스킬도 이렇게 만들었습니다.

| 스킬 | 대상 | 범위 | 타이밍 | 효과 |
|---|---|---|---|---|
| 마법사 · 운석 (궁극기) | 지금 공격 중인 적 | 반지름 3.5m 원 | 1.2초 뒤 | 피해: 공격력 × 4 |
| 전사 · 도발 | 자신 | 반지름 4m 원 | 즉시 | 디버프: 3초 동안 전사만 공격 |

새로운 **종류**의 효과가 필요할 때만 `IEffect`를 구현한 클래스를 하나 추가합니다. 추가한 클래스는 "효과 추가" 메뉴에 자동으로 나타납니다.

```csharp
[Serializable, EffectLabel("넉백")]
public sealed class KnockbackEffect : IEffect
{
    [SerializeField, Min(0f)] private float distance = 1f;

    public void Apply(in EffectContext context, BattleUnit target) => context.Knockback(target, distance);
}
```

## 밸런스 시뮬레이터

전투 코어를 화면 없이 돌려 난이도를 숫자로 확인합니다(메뉴 `Squad Legends/밸런스 시뮬레이터`). 1,000판씩 5개 스테이지를 도는 데 약 4초가 걸립니다.

- **승률표**: 파티의 레벨과 장비를 고정하고 스테이지별 승률과 전투 시간을 봅니다.
- **진행 시뮬레이션**: 가상 플레이어 100명이 지면 성장하고 다시 도전하면서 20스테이지까지 갑니다.

직접 해 보니 후반 전투가 길게 느껴져서, 시뮬레이터로 난이도를 확인하면서 시간을 줄였습니다.

| 전사 + 궁수 + 힐러 | 조정 전 | 조정 후 |
|---|---|---|
| 20스테이지 평균 전투 시간 | 117초 | **77초** |
| 스테이지당 최대 평균 도전 횟수 | 2.3회 | 2.5회 |
| 벽에 막힌 플레이어 | 0명 | 0명 |

조정 전은 가상 플레이어 16명, 조정 후는 100명의 결과입니다. 궁극기 자동 발동, 1배속 기준입니다.

그다음 플레이테스트에서 "갈수록 억까 같다"는 의견을 받았습니다. 패배를 웨이브별로 세어 보니 진 1,081판이 모두 보스전이라, 보스의 분노와 공격 성장만 낮췄습니다.

| 전사 + 궁수 + 힐러, 100명 | 조정 전 | 조정 후 |
|---|---|---|
| 스테이지당 최대 평균 도전 횟수 | 2.5회 | **1.6회** |
| 패배 합계 | 1,081판 | **412판** |

자세한 과정은 [난이도 곡선](Docs/밸런스/난이도%20곡선.md)에 있습니다.

## 최적화

<img src="Docs/images/benchmark_50.jpg" alt="Galaxy Z Flip7에서 몬스터 50마리 벤치마크를 실행한 화면" width="270">

**Galaxy Z Flip7, 1080×2520, 개발 빌드, 몬스터 50마리 유지, 20초씩 2회**

| 목표 | 놓친 프레임 | CPU 메인 스레드 | GPU |
|---|---|---|---|
| 60fps (16.7ms) | 0/1202, 1/1201 | 7.5ms, 7.4ms | 4.7ms, 4.6ms |
| 120fps (8.3ms) | 1/2403, 7/2399 | 4.6ms, 4.7ms | 4.5ms, 4.5ms |

상위 기기 한 대에서 짧게 잰 결과입니다. 원래 목표인 중급 기기와 장시간 발열은 아직 확인하지 못했습니다.

**측정해서 찾고 고친 것**

| 문제 | 원인 | 해결 | 결과 |
|---|---|---|---|
| 실제 게임이 폰에서 30fps | 모바일의 기본 목표 프레임이 30인데 정하지 않음 | 목표를 60으로 지정 | 30 → **60fps** |
| 유닛 목록이 173개까지 늘어남 (몬스터는 50마리) | 죽은 유닛을 빼지 않아 겹침 계산 O(n²)이 계속 커짐 | 틱 끝에 할당 없이 정리하고 회귀 테스트 추가 | 173 → **53개** |
| 데미지 숫자의 UI 비용 | 흐려질 때마다 글자 메시를 다시 만듦 | `CanvasRenderer.SetAlpha`로 투명도만 변경 | 1.06 → **0.14ms** (PC) |
| 캐릭터 모델 하나가 렌더러 8~10개 + 무기 | 몸·투구·무기가 따로 나뉨 | 에디터 도구로 스킨드 메시 하나로 합침 | 유닛당 렌더러 **1개** |

전투 틱은 메모리를 할당하지 않고, 유닛과 범위 표시는 풀에서 다시 씁니다. 측정 방법과 한계는 [최적화 기록](Docs/최적화%20기록.md)에 있습니다.

## 플레이테스트와 개선

처음 보는 사람을 대상으로 한 테스트를 준비하고 있습니다. 결과는 [개선 로그](Docs/개선%20로그.md)에 기록합니다.

## 프로젝트 열기

1. Unity **6000.0.70f1**로 폴더를 엽니다.
2. `Assets/Scenes/Main.unity`를 열고 실행합니다.

광고와 분석은 인터페이스 뒤에 있어서, Windows 플랫폼에서는 가짜 광고와 콘솔 로그로 동작합니다. Firebase 설정 파일(`google-services.json`)은 저장소에 없습니다. Android 빌드에 필요한 설정은 [SDK 설치](Docs/SDK%20설치.md)에 있습니다. 광고는 Google의 테스트 광고만 씁니다.

테스트는 `Window > General > Test Runner`의 EditMode 탭에서 실행합니다.

## 기술 스택

Unity 6 · URP · C# · UGUI · Input System · Unity Test Framework · Firebase Analytics · AdMob

- AI 도구: Claude Code + Unity MCP: 코드 작성, 에디터 자동화, 테스트, 성능 측정, 버그 재현·수정

## 폴더 안내

| 경로 | 내용 |
|---|---|
| `Assets/Scripts/Battle/` | 전투 코어 (순수 C#, 별도 어셈블리) |
| `Assets/Scripts/Presentation/` | 전투 이벤트를 듣고 그리거나 소리를 내는 코드 |
| `Assets/Scripts/Flow, Meta, UI, Services/` | 게임 흐름, 성장·저장, 화면, SDK 연결 |
| `Assets/Tests/EditMode/` | 단위 테스트 (`Battle/` 전투 코어 53개, `Game/` 성장·저장·소리 등 47개) |
| `Assets/Editor/` | 밸런스 시뮬레이터, 스킬 편집기, 씬·모델·빌드 도구 |
| `Assets/Data/` | 영웅·몬스터·스킬·스테이지·장비·소리 데이터 |
| `Assets/ThirdParty/` | 외부 에셋 |

코드를 읽는다면 `BattleManager.cs` → `BattleUnit.cs`와 `States/` → `SkillData.cs`와 `Effects.cs` → `Stat.cs` → `BattleView.cs` 순서를 추천합니다.

## 사용한 에셋

모두 CC0(출처 표시 의무 없음)이며, 라이선스 파일은 각 폴더에 있습니다.

- 캐릭터·애니메이션·숲: [KayKit](https://www.kaylousberg.com)
- UI·이펙트 그림·효과음: [Kenney](https://kenney.nl/)
- 전투·몬스터 효과음: [RPG Sound Pack](https://opengameart.org/content/rpg-sound-pack) (artisticdude)
- 배경음: [Battle Theme A](https://opengameart.org/content/battle-theme-a), [Town Theme RPG](https://opengameart.org/content/town-theme-rpg) (cynicmusic)

## 다음에 해보고 싶은 것

- 조명과 색을 바꾼 두 번째 전장
- 몬스터가 타서 사라지는 디졸브 셰이더
- 중급 Android 기기에서 성능과 발열 측정
