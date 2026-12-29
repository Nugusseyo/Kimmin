# 적 시스템 (JCJ)

네임스페이스는 `JCJ`. 적만 보는 테스트 씬은 `Scenes/EnemyTest.unity`, 팀 전체를 이은 게임은 `Scenes/Game.unity`이다.
무기, 상점, HUD를 적과 잇는 코드는 [Integration/README.md](Integration/README.md)에 따로 적었다.

## 설치
1. 플레이어가 있는 씬을 열고 메뉴 **JCJ > 현재 씬에 적 시스템 추가**를 실행한다. 스포너, 진행, 전투 표시, 효과, 소리가 한 번에 들어온다.
2. 콘솔에 나온 플레이어 이름이 맞는지 본다. 다르면 `EnemySpawner`의 Target Point에 플레이어 가슴 높이의 자식을 넣는다.
3. 적은 `EnemySystem`의 파란 축(+Z)에서 온다. 플레이어를 옮기거나 돌렸으면 `EnemySystem`도 같은 자리와 방향으로 맞춘다.
4. 바리케이드가 있으면 `EnemySpawner`의 Cover에 넣는다.

효과음(`EnemySounds`)과 조준 UI(`WeakPointHud`)는 `EnemySystem` 안에 있으므로 씬에 따로 넣지 않는다. 둘이 되면 소리와 표시가 두 번 나온다.

## 골드 / 상점 / 궁극기 게이지
적이 처치될 때 한 번 발생한다. 보스를 잡은 뒤 물러난 적은 발생하지 않는다.
```csharp
using JCJ;

void OnEnable()  => EnemyEvents.Killed += OnKilled;
void OnDisable() => EnemyEvents.Killed -= OnKilled; // 반드시 해제
void OnKilled(EnemyKilledInfo info) => gold += info.Gold;
```
웨이브를 끝낼 때마다 `SurvivalDirector.WaveRewarded`가 줄 골드를 알린다. 첫 웨이브에 주는 양과 웨이브마다 늘어나는 양은 `SurvivalConfig`의 Wave Gold, Wave Gold Step에 있다.

## 무기
맞은 **콜라이더**에서 찾아야 약점이 구분된다. Rigidbody나 루트에서 찾으면 몸통으로 처리된다.
```csharp
var target = hit.collider.GetComponentInParent<IDamageable>();
target?.TakeDamage(new DamageInfo(damage, hit.point, direction, knockback));
```
- 투사체도 `IDamageable`이라 같은 코드로 격추된다. 보통 한 발이면 터지고 보스의 큰 투사체만 여러 발을 버틴다. 판정은 보이는 크기보다 넓다(`Prefabs/EnemyProjectile`에서 조정).
- 약점 배율은 자동 적용되므로 무기에서 곱하지 않는다.
- 쉴드를 대하는 방법은 `DamageInfo`의 `ShieldRule`로 정한다: 쉴드가 막고 피해도 줄임(Absorb, 기본), 쉴드를 없앰(Break), 쉴드를 무시함(Ignore), 막히지만 줄지 않음(Corrode), 쉴드와 체력을 함께 깎음(Both).
- 스컹크처럼 지속 피해면 일정 간격으로 `TakeDamage`를 호출한다.
- 범위 공격은 몸통과 약점 콜라이더가 함께 잡힌다. `EnemyHealth` 기준으로 한 번만 때린다.
- 딱따구리처럼 붙는 무기는 자식으로 넣지 말고 `enemy.AttachPoint` 위치를 따라간다.
  `enemy.Despawned`(항상 발생)에서 떨어지면 된다. 적은 풀에서 재사용된다.
- 자동 조준은 `EnemySpawner.ActiveEnemies`에서 `IsAlive`인 적만 고른다.

## 플레이어와 바리케이드
플레이어는 `IDamageable`을 구현하고, 가슴 높이에 `AimPoint`라는 자식을 둔다. 설치 메뉴가 이 이름을 찾아 연결한다.
플레이어 `IsAlive`가 false가 되면 `SurvivalDirector.Failed`, 마지막 협회장을 잡고 휴식이 끝나면 `Cleared`가 발생한다(끝이 없는 판에서는 발생하지 않는다). 웨이브는 40초마다 바뀐다. 웨이브 시각이 지나도 남은 적은 물러나지 않고 계속 공격하며, 다 쓰러질 때까지 시간이 멈춘다. 다 쓰러뜨리면 `1웨이브 Clear`처럼 짧게 띄운 뒤 `WaveRestTime`(기본 5초) 동안 쉰 다음 웨이브가 시작된다. 보스를 잡으면 남은 적이 물러나고 `RestTime`(기본 6초) 동안 쉰다. 첫 웨이브 시작에는 쉬지 않는다. 보스가 살아 있는 동안과 휴식 중에도 시간이 멈춘다.

맞을 때 받는 `DamageInfo`의 `Attacker`는 때린 적이다. 투사체는 쏜 적이 들어 있고, 날아오는 사이에 이미 쓰러졌을 수 있으니 `IsAlive`를 확인한다.

바리케이드도 `IDamageable`을 구현해 `EnemySpawner`의 Cover에 넣는다. 부서질 때까지 근접 공격을 대신 맞고, 투사체와 보스의 큰 공격은 막지 못한다.

## 약점 붙이기
1. 적 프리팹을 열고 루트(`Enemy`)를 선택
2. 인스펙터의 **약점 추가**를 누르고 Scene 뷰에서 모델 표면 클릭 (Esc 취소)
3. 핸들로 위치와 크기 조절. 따라갈 본(Follow Bone)은 찍거나 옮긴 자리에 맞춰 저절로 정해진다

보스는 시위 대장, 진압 대장, 퍼리 반대 협회장 순으로 나온다. 앞 보스가 쓰러진 뒤에만 다음이 3초 경고와 함께 나온다. 보스전이 길어져도 시계가 멈추므로, 늦게 잡아도 다음 보스가 바로 나오지 않는다. 휴식 중에 다음 보스 시각이 지났으면 휴식이 끝난 뒤 3초 경고를 하고 나온다. 등장 시각과 프리팹은 `SurvivalConfig`의 Bosses에 있다. 보스 수치는 구간 배율을 곱하지 않는다.
`SurvivalConfig`의 Duration이 0이면 끝나지 않는 아레나다. 마지막 구간이 지나면 40초마다 적이 조금씩 강해지고, 보스 셋이 차례로 되돌아오며 한 바퀴마다 강해진다. 늘어나는 폭은 모두 `SurvivalConfig`에 있다. Duration이 0보다 크면 마지막 보스를 잡고 이긴다.
방패 적은 구간의 무리와 따로, 구간마다 정한 간격으로 한 명씩 나온다. 한꺼번에 있을 수 있는 수(Max Shield Enemies)를 넘지 않고, 진압 대장과 싸우는 동안에는 이 간격으로는 나오지 않는다.

- 시위 대장: 고함 탄막과 시위대 소환. 작은 고함은 쏴서 지운다. 거대한 고함을 모으는 동안 등의 스피커 2개를 모두 부수면 기절하고 고함이 취소된다.
- 진압 대장: 방패줄 소환과 진격. 진압대원은 한 번에 2명, 살아 있는 수가 2명을 넘지 않게 부른다(`SummonPattern`의 Count, Max Alive, Cooldown). 방패 위 경광등을 부수면 기절하고 쉴드가 깨진다.
- 협회장: 연설과 차지. 연설은 확성기, 차지는 어깨를 연다.

보스 패턴 중에만 열리는 약점은 Always Exposed를 끄고 Breakable을 켠 뒤 그 패턴의 Weak Points에 넣는다. 거대한 고함(`BarragePattern`)은 스피커, 진격(`IncitePattern`)은 경광등, 차지(`ChargePattern`)는 어깨, 연설(`RallyPattern`)은 확성기를 연다.
이미 있는 약점을 **복제**하면 목록에도 함께 들어간다.

## 전투 표시 (`WeakPointHud`)
- **약점 마커**: 노출된 약점에 저절로 뜬다. 조준하면 노란색으로 바뀌고, 파괴 가능한 약점은 바깥 고리로 남은 내구도를 보여준다. 모양은 `Prefabs/WeakPointMarker`. 보스 약점에는 기본 마커 대신 테두리 없는 + 모양 붉은 빛과 모이는 과녁 원이 나온다. 바깥 고리가 남은 내구도이고, 줄수록 빨리 번쩍인다. 크기, 색, 박자는 프리팹의 `Flare`에서, 빛의 진하기는 `Shaders/WeakPointLight` 재질에서 고친다.
- **날아오는 투사체**: 과녁에는 빛이 깔리고 화살촉 네 개가 물었다 놓는다. 가까워지면 초승달 고리가 돌면서 조여들고, 안쪽 원에 닿으면 맞는다. 크기, 색, 속도는 `WeakPointHud` 프리팹의 `ProjectileRingGraphic`과 `ProjectileWarningHud`에서, 빛의 진하기는 `Shaders/TargetLight` 재질에서 고친다.
- **체력바**: 일반 적은 맞으면 머리 위에 잠깐 뜬다(`Prefabs/EnemyHealthBar`). 쉴드가 있으면 빨간 체력 위에 파란 쉴드 막대가 따로 뜬다. `EnemyData`의 Is Boss를 켜면 화면 위의 `BossHealthBar`를 쓴다.
- **숫자와 히트 마커**: 몸통, 방패, 약점마다 색이 다르다(`Prefabs/DamageNumber`). 숫자만 끄려면 `HitFeedbackHud.ShowNumbers`를 false로 한다.
- **조준점**: `Crosshair`가 커서 위치에 그려지고 기본 커서를 숨긴다. 상점처럼 커서가 필요한 화면이나 조준점을 따로 만들 때는 이 오브젝트를 끈다.
- 조준점이 마우스가 아니면(화면 중앙, 패드 등) 무기 쪽에서 매 프레임 화면 좌표를 넣는다.
```csharp
weakPointHud.AimScreenPoint = crosshairScreenPosition;
```

## 이벤트
소리나 연출을 더할 때는 아래에서 골라 `Killed`처럼 구독하고 해제한다. 넘어오는 값은 `Scripts/Contracts/EnemyEventInfo.cs`에 있다.

| 이벤트 | 발생하는 때 |
|---|---|
| `EnemyEvents.Spawned` | 적이 나타날 때 |
| `EnemyEvents.Killed` | 적을 처치했을 때 |
| `EnemyEvents.BodyHit` | 약점이 아닌 곳을 맞혔을 때. 방패에 막힌 것도 온다 |
| `EnemyEvents.WeakPointHit` | 약점을 맞혔을 때 |
| `EnemyEvents.Attacked` | 적이 휘두르거나 쏘거나 외치기 시작할 때 |
| `EnemyEvents.ProjectileFired` | 적이 투사체를 쏠 때 |
| `EnemyEvents.ProjectileShotDown` | 플레이어가 투사체를 격추했을 때 |
| `EnemyEvents.GroundShaken` | 보스의 착지, 발걸음, 큰 공격으로 땅이 울릴 때 |
| `EnemyEvents.BossMoment` | 곧 떨어질 자리(바닥 그림자), 분노, 큰 공격의 시작과 저지. 보스 출현 띠와 나팔은 이것이 아니라 실제로 나타나는 순간에 나온다 |
| `EnemyEvents.LastWordsSaid` | 쓰러진 적이 마지막 말을 할 때. 말풍선과 같은 순서의 음성을 낸다 |

웨이브와 승패는 `SurvivalDirector`의 `WaveChanged`, `WaveHoldStarted`, `BossSpawned`, `RestStarted`, `WaveRewarded`, `Cleared`, `Failed`로 온다.

## 외형 교체
적은 퍼리를 싫어하는 사람들이므로 모델도 사람으로 쓴다.
1. 새 모델 파일의 Rig > Animation Type을 **Humanoid**로 바꾼다.
2. 메뉴 **JCJ > 적 외형 바꾸기**에서 적 프리팹과 새 모델을 고르고 새 프리팹으로 저장한다. 키, 소품, 총구, 약점, 발소리, 동작이 새 모델로 옮겨지고, 옮기지 못한 것은 창에 나온다.
3. 저장한 프리팹을 열어 소품을 쥔 모양을 확인하고, 플레이하며 약점이 몸에 붙어 움직이는지 본다. 어긋나면 그 약점을 지우고 다시 찍는다. 피격 범위는 `Hitbox`에서 따로 맞춘다.
4. `SurvivalConfig`에서 원래 프리팹 자리에 새 프리팹을 넣는다.

`Visual` 안의 모델을 손으로 갈아 끼우면 그 안에 있던 총구와 본이 함께 사라져 **보스가 공격하다 멈춘다**. 손으로 했다면 다음을 다시 넣는다.
- 소품 `Prop`: 새 모델의 손이나 머리 본 아래로 옮긴다. 총구 `Muzzle`도 이 안에 있다
- 총구를 넣는 칸: `ProjectileAttack`의 Muzzle, `AttackAnnouncer`의 Source, 보스의 `BarragePattern`과 `ChargePattern`의 Muzzle
- 약점의 Follow Bone, `EnemyView`의 Stun Effect와 Outfits
- 보스의 `BossFootsteps` Feet, `BodyProportions` Parts

끝나면 메뉴 **JCJ > 적 프리팹 점검**을 실행한다. 빈 칸, 움직이지 않는 동작, 맞지 않는 약점을 콘솔에 알려 준다.

Animator를 새로 만들 때 쓰는 파라미터는 다음과 같다. 없는 것은 건너뛴다.
- 트리거: `Attack`, `Hit`, `Die`
- bool: `Moving`, `Telegraph`, `Stunned`, `Cheer`
- float: `MoveSpeed`, `CycleOffset`

공격 동작과 피해 시점이 어긋나면 `EnemyView`의 Attack Lead(동작 시작부터 맞는 순간까지의 초)를 맞춘다.

사람 모델은 `Art/People`에 있다. Quaternius의 Ultimate Modular Men Pack(CC0, `LICENSE.txt`).
모든 모델이 뼈대를 공유하고, 애니메이션은 `Punk.fbx`에만 들어 있으므로 지우지 않는다.
소품에 `EnemyProp`을 붙이면 죽을 때 손에서 떨어진다.
소품을 드는 팔 자세는 `Art/People/Animators/Hold`의 클립이고, Animator의 Hold 레이어가 기본 동작 위에 덧씌운다.

## 추가 / 조정
- 수치와 대사: `Data/` 폴더. 시간대별 스폰, 보스 순서, 휴식 시간, 전체 난이도는 `SurvivalConfig`. 방패 적은 `Max Shield`에 쉴드 피를, `Shield Reduction`에 쉴드가 남아 있는 동안 줄어드는 피해의 비율을 넣는다
- 새 공격: `EnemyAttack` 또는 `TelegraphedAttack` 상속
- 새 보스 패턴: `BossPattern` 상속 후 `BossController` 목록에 추가. 분노 목록이 있으면 체력 절반 아래에서 그 목록만 반복한다. 비워 두면 페이즈가 바뀌지 않는다
- 새 등장 연출: `EnemySpawnMotion`을 상속해 적에 붙인다. 보스의 낙하는 `BossEntrance`

고친 뒤에는 Test Runner(EditMode)에서 `PrefabTests`를 돌린다. 빠진 연결과 데이터를 찾아 준다.

## 화면 흔들림
설치 메뉴가 Main Camera에 `CameraShake`를 붙인다. 보스 착지와 발걸음에 맞춰 흔들리고, 그리는 동안만 움직이므로 조준에는 영향이 없다.
세기는 `CameraShake.Scale`로 바꾸고 0이면 흔들리지 않는다.

## 효과음
적의 소리는 `EnemySounds`가 모두 낸다. 카메라에 AudioListener가 있어야 한다.
- 소리 교체, 타입(Kind), 최소 간격, 음높이 폭, 겹칠 수 있는 수는 `Prefabs/EnemySounds`에서 조정한다. 믹서를 쓰면 Output에 넣는다.
- 크기와 우선순위는 타입이 정한다. 타입마다의 값은 `Resources/SoundTable`에 있다.
- 소리 파일을 넣거나 바꾸면 메뉴 **JCJ > 소리 크기 재기**를 실행한다. 원본 크기를 재서 같은 타입끼리 비슷하게 들리도록 맞춘다. 자세한 규칙은 `JYG/Sound/SOUND_GUIDE.md`에 있다.
- 어떤 적이 무슨 소리로 공격하는지는 적에 붙은 `AttackAnnouncer`의 종류로 정한다.
- 적이 쓰러질 때의 음성은 `JYG/Sound/Siwidae`에 있는 팀의 녹음이다. 적 데이터의 Last Words와 같은 순서로 Last Words Voice에 넣는다.
- 그 밖의 원본은 모두 CC0라 출처 표기 의무가 없다: Kenney의 Impact Sounds, OpenGameArt의 Mech stomp step sound(qubodup).
