# 적 시스템 (JCJ)

네임스페이스는 `JCJ`. 테스트 씬은 `Scenes/EnemyTest.unity`.

## 골드 / 상점 / 궁극기 게이지
적이 처치될 때 한 번 발생한다. 시간 종료 등으로 치워진 적은 발생하지 않는다.
```csharp
using JCJ;

void OnEnable()  => EnemyEvents.Killed += OnKilled;
void OnDisable() => EnemyEvents.Killed -= OnKilled; // 반드시 해제
void OnKilled(EnemyKilledInfo info) => gold += info.Gold;
```

## 무기
맞은 **콜라이더**에서 찾아야 약점이 구분된다. Rigidbody나 루트에서 찾으면 몸통으로 처리된다.
```csharp
var target = hit.collider.GetComponentInParent<IDamageable>();
target?.TakeDamage(new DamageInfo(damage, hit.point, direction, knockback));
```
- 투사체도 `IDamageable`이라 같은 코드로 격추된다. 한 발이면 터지고, 판정은 보이는 크기보다 넓다(`Prefabs/EnemyProjectile`에서 조정).
- 약점 배율은 자동 적용되므로 무기에서 곱하지 않는다.
- 스컹크처럼 지속 피해면 일정 간격으로 `TakeDamage`를 호출한다.
- 범위 공격은 몸통과 약점 콜라이더가 함께 잡힌다. `EnemyHealth` 기준으로 한 번만 때린다.
- 딱따구리처럼 붙는 무기는 자식으로 넣지 말고 `enemy.AttachPoint` 위치를 따라간다.
  `enemy.Despawned`(항상 발생)에서 떨어지면 된다. 적은 풀에서 재사용된다.
- 자동 조준은 `EnemySpawner.ActiveEnemies`에서 `IsAlive`인 적만 고른다.

## 플레이어
`IDamageable`을 구현하고, 그 자식에 조준점을 만들어 `EnemySpawner`의 Target Point에 넣는다.
플레이어 `IsAlive`가 false가 되면 `SurvivalDirector.Failed`, 시간을 버티면 `Cleared`가 발생한다.

## 약점 붙이기
1. 적 프리팹을 열고 루트(`Enemy`)를 선택
2. 인스펙터의 **약점 추가**를 누르고 Scene 뷰에서 모델 표면 클릭 (Esc 취소)
3. 핸들로 위치와 크기 조절. 움직이는 모델이면 Follow Bone에 본 지정

보스 차지 중에만 열리는 약점은 Always Exposed를 끄고 Breakable을 켠 뒤 `ChargePattern`의 Weak Points에 넣는다.

## 약점 표시 UI
노출된 약점에 조준 마커가 자동으로 뜬다. 조준하면 노란색으로 바뀌고, 파괴 가능한 약점은 바깥 고리로 남은 내구도를 보여준다.
- 본 게임 씬에서는 메뉴 **JCJ > 현재 씬에 약점 UI 추가**를 한 번 실행한다. (`EnemySpawner`가 있어야 한다)
- 색, 크기, 속도, 선 두께는 `Prefabs/WeakPointMarker`에서 조정한다.
- 조준점이 마우스가 아니면(화면 중앙, 패드 등) 무기 쪽에서 매 프레임 화면 좌표를 넣는다.
```csharp
weakPointHud.AimScreenPoint = crosshairScreenPosition;
```

### 체력바
일반 적은 맞으면 머리 위에 3초간 뜬다. `EnemyData`의 Is Boss를 켜면 화면 상단에 고정된다.
모양은 `Prefabs/EnemyHealthBar`와 `WeakPointHud` 안의 `BossHealthBar`에서 조정한다. 이름은 `EnemyData`의 Display Name.

### 조준점
`WeakPointHud` 프리팹의 `Crosshair`가 커서 위치에 그려지고 기본 커서를 숨긴다.
상점처럼 커서가 필요한 화면이나, 무기 쪽에서 조준점을 따로 만들 때는 `Crosshair` 오브젝트를 끈다.

### 타격 연출
약점을 맞히면 데미지 숫자(`Prefabs/DamageNumber`)와 조준점의 X자 히트 마커가 뜬다. 파괴나 처치 때는 더 크고 붉게 나온다.
무기 쪽 연출을 더하려면 `EnemyEvents.WeakPointHit`을 구독한다. (`Damage`, `Position`, `Broke`, `Killed`)

## 외형 교체
프리팹의 `Visual` 자식만 바꾼다. 피격 범위는 `Hitbox`에서 따로 맞춘다.
Animator에 `Spawn`, `Attack`, `Hit`, `Die` 트리거와 `Moving`, `Telegraph` bool이 있으면 자동으로 실행된다.
공격 동작과 피해 시점이 어긋나면 `EnemyView`의 Attack Lead(동작 시작부터 맞는 순간까지의 초)를 맞춘다.

사람 모델은 `Art/People`에 있다. Quaternius의 Ultimate Modular Men Pack(CC0, `LICENSE.txt`).
모든 모델이 뼈대를 공유하고, 애니메이션은 `Punk.fbx`에만 들어 있으므로 지우지 않는다.
소품(피켓, 확성기 등)은 모델 안 손/머리 본의 자식 `Prop`이다. `EnemyProp`을 붙이면 죽을 때 손에서 떨어진다.
소품을 드는 팔 자세는 `Art/People/Animators/Hold`의 클립이고, Animator의 Hold 레이어가 기본 동작 위에 덧씌운다.

## 추가 / 조정
- 수치: `Data/` 폴더. 시간대별 스폰은 `SurvivalConfig`
- 새 공격: `EnemyAttack` 또는 `TelegraphedAttack` 상속
- 새 보스 패턴: `BossPattern` 상속 후 `BossController` 목록에 추가

## 화면 흔들림

플레이어 카메라에 `CameraShake`를 붙이면 보스 착지와 발걸음에 맞춰 흔들린다. 그리는 동안만 움직이므로 조준에는 영향이 없다.
직접 만들려면 `EnemyEvents.GroundShaken`을 구독한다(`Strength`: 착지 1, 발걸음은 약하게).

## 효과음

본 게임 씬에 `Prefabs/EnemySounds`를 하나 넣으면 착지, 발걸음, 확성기, 피격 소리가 난다. 카메라에 AudioListener가 있어야 한다.
- 원본은 모두 CC0라 출처 표기 의무가 없다: Kenney의 Impact Sounds, OpenGameArt의 Male Grunt/Yelling sounds(HaelDB)와 Mech stomp step sound(qubodup).
- 소리 교체, 크기, 최소 간격은 프리팹 인스펙터에서 조정한다. 믹서를 쓰면 Output에 넣는다.
- 확성기를 든 적에는 `MegaphoneShout`를 붙인다. 총소리는 무기 담당 몫이라 넣지 않았다.
- 다른 시스템에서 쓸 때는 `EnemyEvents.BodyHit`, `WeakPointHit`, `Shouted`, `GroundShaken`을 구독한다.

## 보스 연출

`BossEntrance`(낙하 등장), `BossFootsteps`(발걸음), `GroundImpact`(먼지), `BodyProportions`(체형)는 `Enemy_Boss`에 붙어 있다.
다른 등장 연출은 `EnemySpawnMotion`을 상속해 붙이면 된다.
