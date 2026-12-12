# 몬스터 효과 분해 · 모듈 가이드

몬스터 155장의 효과를 **슬롯 → 트리거 → 조건 → 대상 → 동작(수치)** 단위로 나누고, 공통 모듈을 조립해 배치한 기록입니다.

- 카드별 분해표: [`MonsterEffectBreakdown.csv`](MonsterEffectBreakdown.csv). 효과 하나가 한 줄이고, 효과가 여러 개인 카드는 여러 줄입니다. 원래 이름과 한국어 텍스트를 씁니다.
- 자동 테스트: `Assets/Scripts/Testing/EffectModuleScenarios.cs` (MOD-xx, CARD-xx). 실행 방법은 [`../TestTracker.md`](../TestTracker.md)에 있습니다.

## 현황

| 상태 | 카드 수 |
| --- | --- |
| 모듈 조립 | 84 |
| 고유 모듈 사용 | 31 |
| 바닐라(키워드만) | 36 |
| 전용 코드 | 4 |

- **모듈 조립**: 범용 모듈만으로 만든 카드입니다.
- **고유 모듈 사용**: 그 카드 전용 클래스가 하나 이상 남아 있습니다(아래 목록 참고).
- **바닐라**: 키워드만 있는 카드입니다.
- **전용 코드**: 효과가 카드 에셋이 아닌 게임 코드에 있습니다(스패럿, 쥬비 덱 매수, M.E.O.W. 등).
- **확인 필요**: 1장은 카드 텍스트와 구현이 다릅니다. 효과를 바꾸지 않고 표시만 했습니다.
- **이번에 수정**: 텍스트에 맞춰 효과를 고치거나 새로 구현한 카드입니다(아래 목록).

## CSV 열

| 열 | 뜻 |
| --- | --- |
| 슬롯 | MonsterData에서 효과가 들어 있는 칸(등장, 퇴장, 상시, 공명, 턴 시작/종료, 피해를 받을 때, 공격 시, 사용 규칙) |
| 이벤트 트리거 | 상시 슬롯의 TriggeredEffect가 반응하는 게임 이벤트(능력치를 얻을 때, 유닛이 소환될 때 …) |
| 조건 | 효과가 실행되기 위한 조건. 여러 개면 `/`로 구분하며 모두 만족해야 함 |
| 대상 | Targeting 설정. `[ ]` 안은 필터(종족, 카드 종류, 특정 카드)와 `다른`(자신 제외) |
| 동작 / 수치 | 실제로 일어나는 일 |
| 모듈(클래스) · 모듈 종류 | 사용한 C# 클래스와 범용/고유 여부 |
| 자동 테스트 | 이 카드를 실제 에셋으로 검사하는 시나리오 ID |

## 모듈 카탈로그

효과 에셋은 Project 창에서 **Create › Card Effects › …**로 만듭니다. 이번에 추가한 모듈은 **Card Effects › Modules** 아래에 있습니다(★ 표시).

### 1. 대상 (모든 효과 공통)

| 설정 | 내용 |
| --- | --- |
| Target Type | 자신, 적/아군/모든 유닛, 무작위 유닛, 영웅, 대상 선택, 발동 카드 |
| Target Filter | 없음 / 카드 종류 / 종족 / 특정 카드 |
| ★ Exclude Source (다른) | 켜면 효과 주체(자신)가 대상에서 빠집니다. 선택형 대상, 전체 대상, 무작위 대상, 오라에 모두 적용됩니다. |

### 2. 조립 (효과를 묶거나 언제 실행할지 정함)

| 모듈 | 용도 |
| --- | --- |
| `TriggeredEffect` | 상시 슬롯에 넣어 게임 이벤트(능력치 획득, 유닛 소환·사망·처치, 피해, 공격, 마법 사용)에 반응. N회마다 실행 가능 |
| `ConditionalEffect` | 조건(아래 3번)을 만족할 때만 하위 효과 실행 |
| ★ `CounterEffect` | 실행될 때마다 1씩 세고, N번째마다(EveryN) 또는 N번째에 한 번만(OnceAtN) 하위 효과 실행. 어느 슬롯에나 사용 |
| ★ `TargetBranchEffect` | 고른 대상마다 필터로 나눠 서로 다른 효과 적용(예: 티그면 +2/+2, 아니면 +1/+1) |
| `SharedTargetSequenceEffect` | 한 번 고른 대상에 여러 효과를 차례로 적용 |
| `CombinedEffect` | 여러 효과를 각자의 대상 설정대로 차례로 실행 |
| `RandomOutcomeEffect` | 여러 효과 중 하나를 무작위로 실행 |

### 3. 조건

| 모듈 | 검사 |
| --- | --- |
| `EventCardTriggerCondition` | 이벤트를 일으킨 카드가 아군/적/자신/다른 아군인지, 카드 종류, 특정 카드 |
| `RaceTriggerCondition` | 이벤트를 일으킨 카드의 종족 |
| `AlliedCardsOnFieldCondition` | 내 필드에 특정 카드가 있는지(하나 또는 모두) |
| `DidNotAttackCondition` | 이번 턴 공격하지 않음 |
| ★ `SourceStateCondition` | 자신의 상태를 여러 개 동시에 검사: 피해 상태/피해 없음, 이번 턴 공격함/안 함, 내 턴/상대 턴, 필드에 있음 |

### 4. 동작

| 분류 | 모듈 |
| --- | --- |
| 능력치 | `BuffEffect`, `TimedModifierEffect`(N턴), `SetBaseStatsEffect`, `StatOperationEffect`(교환·2배·절반·복사), `ConditionalStatEffect`(피해 상태면 공격 +N 등 상시 계산), ★ `AuraEffect` |
| 피해·회복 | `DamageEffect`, ★ `DynamicDamageEffect`(피해량 = 대상 공격력, 자신이 받은 피해 등), `HealEffect`, `FullHealEffect` |
| 상태 | `GrantKeywordEffect`, `SilenceEffect`, `FreezeEffect`, `DestroyEffect`, `BounceEffect`, `TransformEffect`(★ Keep Self Buffs: 스스로 얻은 능력치를 새 형태로 넘김) |
| 카드 | `DrawCardEffect`(맨 위/조건/특정 카드), `CreateCardsEffect`, `CreateRandomCardEffect`, `AddCardToDeckEffect`, `CopyCardEffect`, ★ `CopyLastSpellEffect` |
| 소환·장비 | `SummonEffect`, `SummonFromDeckEffect`, `EquipArtifactEffect` |
| 자원 | `IncreaseMaxManaEffect`, `RestoreManaEffect`, `CostModifierEffect`, `PermanentSpellDiscountEffect` |
| 턴 | ★ `SkipTurnEffect`(상대 또는 내 다음 턴 건너뛰기) |

`SummonEffect`로 소환된 유닛은 "낸" 것이 아니므로 자기 등장 효과를 실행하지 않습니다.

★ `AuraEffect`는 상시 슬롯 전용입니다. 필드가 바뀔 때마다 다시 계산되므로 중첩되지 않습니다. `Side`로 아군 필드, 적 필드, 양쪽 중 하나를 고릅니다.

## 조립 예시

**루포**: "등장: 다른 아군 수인 하나에게 +1/+1. 티그라면 대신 +2/+2."

```
battlecry = TargetBranchEffect
  대상: 아군 유닛 1(선택), Filter = 종족 수인, Exclude Source = ON
  분기: Filter = 특정 카드(티그)
    ifMatch   = BuffEffect +2/+2
    otherwise = BuffEffect +1/+1
```

**코미**: "내 턴 종료: 공격하지 않았다면 +1/+1."

```
turnEnd = ConditionalEffect
  condition = SourceStateCondition [이번 턴 공격하지 않음, 내 턴]
  effects   = BuffEffect(자신) +1/+1
```

**이드**: "내 턴 종료 시 꿈 카운터. 3개가 되면 '안녕, 나타' 생성. 각 개체당 한 번."

```
turnEnd = CounterEffect (threshold 3, OnceAtN)
  effects = CreateCardsEffect(안녕, 나타 ×1)
```

**디아나**: "다른 아군 수인 강화 시 공격 +1."

```
passive = TriggeredEffect (능력치를 얻을 때)
  conditions = EventCardTriggerCondition(다른 아군), RaceTriggerCondition(수인)
  effects    = BuffEffect(자신) +1/+0
```

새 에셋은 `Assets/Cards/Effects/Modular/<카드 이름>/`에 있습니다.

## 모듈로 바꾼 카드 (17장)

전용 클래스 대신 위 모듈 조합으로 다시 연결했습니다. 기존 클래스 파일은 지우지 않고 남겨 두었습니다(아래 "주의" 참고).

| 이름 | ID | 조립 결과 | 테스트 |
| --- | --- | --- | --- |
| 아멜리아 | `A_AMELIA` | 등장: 내 필드에 엘레나 있음 · 모든 아군 유닛 [엘레나] → 능력치 +2/+2<br>등장: 내 필드에 엘레나 있음 · 모든 아군 유닛 [엘레나] → 도발 부여 | CARD-05 |
| 아야 | `A_AYA` | 공명: 3번째마다 · 없음 → 카드 1장 뽑기 | - |
| 아일라 | `A_AYLA` | 퇴장: 모든 유닛 → 피해 = 자신이 받은 피해 | CARD-07 |
| 베니 | `A_BENI` | 등장: 아군 유닛 1(선택) [다른] → 능력치 +0/+2 | - |
| 블랑셰 | `A_BLANCHE` | 등장: 유닛 1(선택) → 피해 = 대상의 공격력 | CARD-09 |
| 디아나 | `A_DIANA` | 상시: 능력치를 얻을 때 · 발동 카드가 다른 아군 / 발동 카드 종족 = 수인 · 자신 → 능력치 +1/+0 | CARD-03 |
| 이드 | `A_ED` | 턴 종료: 3번째에 1회 · 없음 → 패에 안녕, 나타 1장 생성 | CARD-08 |
| 하이디 | `A_HEIDI` | 등장: 유닛 1(선택) [다른] → 능력치 +2/+0 | CARD-09 |
| 코미 | `A_KOMI` | 턴 종료: 이번 턴 공격하지 않음 그리고 내 턴 · 자신 → 능력치 +1/+1 | CARD-04 |
| 루포 | `A_LUPO` | 등장: 대상이 티그이면 · 아군 유닛 1(선택) [다른, 수인] → 능력치 +2/+2<br>등장: 대상이 티그이 아니면 · 아군 유닛 1(선택) [다른, 수인] → 능력치 +1/+1 | CARD-10 |
| 마고 | `A_MARGO` | 상시: 없음 [다른, 수인] → 오라 +1/+0 (아군 필드) | CARD-01 |
| 우로스 | `A_OUROS` | 상시: 없음 [몬스터] → 오라 -1/-1 (적 필드)<br>상시(추가): 없음 [수인] → 오라 +1/+1 (아군 필드) | CARD-02 |
| 폴랑 | `A_POLANG` | 등장: 없음 → 요정 병사 3개 소환<br>상시: 없음 [다른, 요정] → 오라 +1/+1 (아군 필드) | - |
| 란 | `A_RAN` | 공격 시: 무작위 아군 유닛 [다른, 수인] → 능력치 +1/+1 | - |
| 아멜리아 (R41) | `A_RMELIA` | 등장: 내 필드에 엘레나 있음 · 자신 → 능력치 +2/+2 | - |
| 셰럼 | `A_SHERUM` | 공명: 3번째마다 · 없음 → 마지막으로 쓴 마법 복사 1장 | - |
| 수인 광전사 | `M_BEASTFOLK_BERSERKER` | 상시: 없음 → 피해 상태일 때 공격력 +1 | CARD-06 |

동작이 달라진 카드:

- **디아나**: 기존 `DianaStatGainEffect`를 호출하는 코드가 없어서 효과가 발동하지 않았습니다. 이제 발동합니다.
- **수인 광전사**: 효과 에셋이 없었습니다. 텍스트대로 "피해 상태면 공격 +1"을 붙였습니다.
- **우로스**: 기존에는 "적 -1/-1"만 있었습니다. 텍스트의 "아군 수인 +1/+1"을 추가했습니다. 우로스 자신도 수인이면 함께 받습니다.
- **베니, 란**: 텍스트의 "다른"대로 자신을 대상에서 뺐습니다.
- **아일라**: 이 피해도 일반 피해처럼 맞은 유닛의 "피해를 받을 때" 효과를 발동시킵니다.

## 텍스트에 맞춰 수정한 카드

| 이름 | ID | 수정 내용 | 테스트 |
| --- | --- | --- | --- |
| 시저 | `A_CAESAR` | 텍스트를 구현에 맞춤 (적 유닛만). | - |
| 델리아 | `A_DEHLIA` | 텍스트를 구현에 맞춤 (그윈·코미·버터 중 하나). | - |
| 가비아 | `A_GAVIA` | 텍스트대로 모든 적 유닛에게 피해 1. | CARD-12 |
| 레비 | `A_LEVI` | 졸업 보상에 「레비의 졸업식」(5코스트 마법, 상대의 다음 턴 건너뛰기) 생성 추가. 마법 비용 -1은 유지. | CARD-17 |
| 밍스 | `A_MINX` | 텍스트를 구현에 맞춤 (아군 유닛). | - |
| 모모 | `A_MOMO` | 원본 모모 1개 소환. 소환된 유닛이 자기 등장 효과를 다시 실행해 모모가 계속 늘어나던 문제를 고침(모든 소환 효과에 적용). | CARD-15 |
| 나이아 | `A_NAIA` | 대상을 모든 유닛으로 (아군·적 모두). | CARD-16 |
| 니콜 | `A_NICOLE` | 텍스트대로 모든 적 유닛에게 피해 1. | CARD-12 |
| 리코타 | `A_RICOTA` | 턴 종료 시 빵 생성 (적 유닛 사망 트리거 제거). | CARD-16 |
| 슈로 | `A_SHURO` | 처치 시 +2/+2. 3번째 처치에 우로스로 변신하며 처치로 얻은 능력치 유지. | CARD-14 |
| 티그 | `A_TIG` | 2회 공격 키워드(DoubleAttack) 새로 구현. | CARD-11 |
| 유미미 | `A_YUMIMI` | 텍스트대로 적 영웅에게 피해 2. | CARD-13 |
| 스카프곤 | `M_SCARFGON` | 텍스트대로 대상에게 피해 1. | CARD-13 |

**2회 공격**은 새 키워드 `DoubleAttack`입니다. 한 턴에 두 번 공격할 수 있고, 다음 턴에 다시 두 번으로 초기화됩니다. 아티팩트나 `GrantKeywordEffect`로 다른 몬스터에게도 줄 수 있습니다. CSV로 가져올 때 Keywords 열에 `DoubleAttack`이라고 쓰면 됩니다.

## 고유 모듈이 남은 카드 (31장)

그 카드만의 규칙이라 범용 모듈로 아직 옮기지 않은 것들입니다. 오른쪽 열은 같은 종류의 카드가 늘어나면 만들 범용 모듈 후보입니다.

| 이름 | ID | 클래스 | 동작 | 일반화 방향 |
| --- | --- | --- | --- | --- |
| 앨리스 | `A_ALICE` | `AliceProphecySeedEffect` | 예언 카드 3종을 내 덱에 섞음 (뽑으면 운명 카운터, 3종 모으면 승리) | 고유 동작으로 유지 |
| 아네트 | `A_ANNETTE` | `AnnetteForcedAttackEffect` | 선택한 다른 아군이 무작위 적 유닛을 공격 | 강제 공격 모듈(공격자·방어자 선택 방식) |
| 아루코 | `A_ARUKO` | `ArukoDanceBattleEffect` | 모든 유닛이 다른 무작위 유닛을 공격 | 강제 공격 모듈 |
| 바롱 | `A_BARONG` | `GhostDeathMarkEffect` | 유닛에 표식 → 자신 사망 시 표식 유닛 파괴 | 표식 모듈 |
| 벨리타 | `A_BELITA` | `WitchSpellCostAuraEffect` | 내 마법 비용 감소 오라 | 비용 오라 모듈 |
| 림 (혼돈) | `A_CRIM` | `GhostBoardStatsEffect` | 필드 전체 능력치 재설정 (교환/최저/최저~최고 무작위) | 능력치 연산 모듈(StatOperation) 확장 |
| 다야 | `A_DAYA` | `DayaPlayRuleEffect` | 현재 마나 9 이상이면 퓨어샤인 형태로 사용 | 고유 동작으로 유지 |
| 다야 (퓨어샤인) | `A_DAYAPURE` | `DayaPlayRuleEffect` | 현재 마나 9 이상이면 퓨어샤인 형태로 사용 | 고유 동작으로 유지 |
| 엘레나 | `A_ELENA` | `ElenaFusionEffect` | 아군 기계 흡수 → M.E.O.W. 소환 | 고유 동작으로 유지 |
| 에르핀 | `A_ERPIN` | `ErpinCastBreadEffect` | 패의 모든 빵을 자신에게 무료 사용 | 패 조작 모듈 |
| 에스피 | `A_ESPI` | `GhostStealTopEffect` | 상대 덱 맨 위 카드를 내가 뽑음 | 덱 조작 모듈 |
| 잉클 | `A_INKLE` | `InkleCopyHandSpellsEffect` | 패의 모든 마법 복사 | 패 조작 모듈 |
| 키샤 | `A_KISHA` | `KishaMusicEffect` | 배경음악 변경 (연출) | 고유 동작으로 유지 |
| 마요 | `A_MAYO` | `MayoMerchandiseEffect` | 마요 수집품 아티팩트 중 무작위 1장 생성 | 무작위 생성(CreateRandomCard)으로 대체 가능 |
| 미로 | `A_MIRO` | `MiroFourDeckCopiesEffect` | 선택한 유닛 복사본 4장을 내 덱에 섞음 | 덱 조작 모듈(대상 복사본 섞기) |
| 뮤트 | `A_MUTE` | `MuteDestroyTopDeckEffect` | 상대 덱 맨 위 카드 파괴 | 덱 조작 모듈 |
| 네티 | `A_NETTY` | `NettyEquipFromHandEffect` | 패의 무작위 아티팩트를 무료 장착 | 패 조작 모듈 |
| 오팔 | `A_OPAL` | `OpalDamagePenaltyEffect` | 받는 피해 +1 | 피해 보정 모듈 |
| 피라 | `A_PYRA` | `PyraNextCardDiscountEffect` | 다음 카드 비용 -2 | 비용 모듈(다음 카드) |
| 리뉴아 | `A_RENEWA` | `RenewaProtectionEffect` | 이번 턴 아군 피해 면역 | 상태 부여 모듈(면역) |
| 림 | `A_RIM` | `GhostBoardStatsEffect` | 필드 전체 능력치 재설정 (교환/최저/최저~최고 무작위) | 능력치 연산 모듈(StatOperation) 확장 |
| 리츠 | `A_RITZ` | `RitzDefendSwapEffect` | 공격받기 전 공격력·최대 체력 교환 | 능력치 연산 모듈 + 방어 전 트리거 |
| 롤렛 | `A_ROULETTE` | `RouletteBothPlayersEffect` | 4가지 결과 중 하나를 양쪽에 적용 | 고유 동작으로 유지 |
| 루드 | `A_RUDD` | `RuddStatGainEffect` | 능력치 획득 시 추가 +1/+1 | 능력치 획득 트리거 + 추가 강화 |
| 셰이디 | `A_SHAYDI` | `GhostBoardStatsEffect` | 필드 전체 능력치 재설정 (교환/최저/최저~최고 무작위) | 능력치 연산 모듈(StatOperation) 확장 |
| 셰이디 (역전) | `A_SHAYDIT` | `GhostBoardStatsEffect` | 필드 전체 능력치 재설정 (교환/최저/최저~최고 무작위) | 능력치 연산 모듈(StatOperation) 확장 |
| 스피키 | `A_SPEAKI` | `GhostCopyStatsEffect` | 다른 유닛의 공격력·체력 복사 | 능력치 연산 모듈(CopyTarget) |
| 실피르 | `A_SYLPHYR` | `SylphyrFixedStatsEffect` | 공격력·최대 체력 3 고정 | 고유 동작으로 유지 |
| 타이다 | `A_TAIDA` | `TaidaRestEffect` | 공격 후 다음 턴 공격 불가 | 상태 부여 모듈(공격 불가) |
| 바리에 | `A_VARIE` | `WitchRecoverSpellsEffect` | 무덤의 마법을 패로 회수 | 무덤 회수 모듈 |
| 비비 | `A_VIVI` | `ViviHealthCombatEffect` | 아군이 현재 체력으로 전투 피해 | 고유 동작으로 유지 |

## 확인 필요

어느 쪽이 맞는지 정해 주시면 텍스트나 효과 중 하나를 맞추겠습니다.

| 이름 | ID | 차이 |
| --- | --- | --- |
| Levi (Upgraded) | `A_LEVI_UPGRADED` | 이름·텍스트 없음. 사용 여부 확인 필요. |

## 주의

- **Tools › Cards**의 초기화 메뉴(Beastfolk/Elf/Witch/Elemental/Fairy/Trigger Ability Initializer)를 다시 실행하면 위 카드들의 슬롯이 예전 전용 클래스로 되돌아갑니다. 그래서 예전 클래스 파일은 지우지 않았습니다. 모듈 버전을 유지하려면 이 메뉴들을 다시 실행하지 마세요.
- Unity에서 아직 열어 보지 않았습니다. 새 에셋과 스크립트 GUID는 직접 만들었으니, 처음 열 때 콘솔 오류를 확인하고 Test Runner의 **Modules**와 **Cards** 범주를 실행해 주세요.
