# 통합 게임 (Integration)

팀원의 무기(JYG), 상점(JJM), HUD와 설정(NKT)을 적 시스템(JCJ)과 잇는 코드와 프리팹. 씬은 `JCJ/Scenes/Game.unity`.
팀원 프리팹은 고치지 않고 씬에 그대로 놓았으므로, 팀원이 프리팹을 바꾸면 이 씬에도 바로 나온다.

## 무엇이 무엇을 잇나
| 컴포넌트 | 있는 곳 | 하는 일 |
|---|---|---|
| `PlayerControls` | Player | 설정 화면의 키와 감도로 조준, 발사, 교체, 스킬. JYG의 `WeaponInput` 대신 쓰므로 그쪽은 꺼 둔다 |
| `WeaponUpgrades` | Player | 상점 수치를 무기에 적용 |
| `WeaponHits`, `ShotEffects` | Player | 상점에는 있지만 무기에 없는 능력(폭발, 관통, 쪼기, 약점 추가 피해) |
| `CombatHudLink` | GameLinks | 웨이브, 시간, 체력, 무기를 HUD에 표시. 장전 중에는 조준점이 돈다 |
| `ShopLink`, `ShopWeaponTabs` | GameLinks, GameUI | Tab으로 상점, 처치 골드를 지갑에 |
| `SettingsLink` | GameLinks | 화면 흔들림과 데미지 숫자 설정 |
| `BarricadeHealth`, `BarricadeView`, `BarricadeBreakNotice` | Barricade | 근접 적이 때리는 엄폐물 |
| `HurtFlash`, `ResultScreen`, `SkillReadyCue` | GameUI | 피격 테두리, 결과 창, 스킬 준비 표시 |
| `GameSounds` | GameSounds | 적을 뺀 모든 효과음 |

무기 번호는 어디서나 같다: 0 강아지 대포, 1 고양이 연발, 2 딱따구리, 3 고슴도치 샷건, 4 벌 스나이퍼.
Player의 `WeaponController` 목록, 상점의 `WeaponType`, HUD의 무기, `GameSounds`의 Shots가 모두 이 순서여야 한다.

## 새로 들어오면 바꿀 곳
- **무기 모델**: `Integration/Weapons`의 해당 에셋에서 Weapon Prefab과 Projectile Prefab을 바꾼다. 상점에 있는 수치는 상점 값이 덮어쓴다.
- **플레이어 모델**: JYG의 Player 프리팹에 넣으면 끝이다. 임시로 만든 `PlayerCat` 프리팹과 `PlayerView`는 씬에서 쓰지 않으니 지워도 된다.
- **엄폐(숨기)**: 숨은 동안 피해를 막는 일은 `PlayerHealth.TakeDamage`에서 한다. 숨은 동안 쏘지 못하게 하려면 `PlayerControls.Update`의 첫 줄 조건에 더한다.
- **폭발, 관통, 쪼기가 무기에 생기면**: `ShotEffects`와 `WeaponHits`를 뗀다. 둘 다 두면 피해가 두 번 들어간다.

## 게임오버 화면을 NKT의 GameOverScreen으로 바꾸기
`ResultScreen`은 이겼을 때와 졌을 때를 모두 맡는다. GameOverScreen은 졌을 때만 쓰므로 진 쪽만 뗀다.
1. 씬에 `GameOverScreen` 프리팹을 놓고 Settings 칸에 씬의 SettingsScreen을 넣는다.
2. `ResultScreen`에 `[SerializeField] private GameOverScreen gameOver;`를 더하고 `OnFailed`를 바꾼다. 처치 수와 골드는 이미 여기서 센다.
   ```csharp
   private void OnFailed() => gameOver.Show(new RunResult(director.Wave, director.Elapsed, kills, gold));
   ```
   쓰러지는 모습을 보여주려면 `delay`만큼 기다렸다가 부른다.
3. 쓰지 않게 된 `failedColor`와 `Show`의 `isCleared`를 지운다. 시간 정지와 커서는 GameOverScreen이 스스로 한다.
4. **빌드 설정에 Game 씬을 넣는다.** 다시 하기는 빌드 설정에 있는 씬만 연다.

이긴 화면도 따로 생기면 `ResultScreen`과 GameUI의 `Result`를 통째로 지운다.

## 타이틀에서 시작하기
Title 씬 `TitleScreen`의 Game Scene을 `Game`으로 바꾸고 빌드 설정에 Game 씬을 넣는다. 지금은 `NKT`를 연다.

## 연결이 끊겼는지 확인하기
Test Runner(EditMode)에서 `SceneLinkTests`를 돌리면 비어 있는 칸을 "오브젝트의 컴포넌트: 칸" 형태로 알려준다. 1초면 끝난다.
`GameFlowTests`와 `WeaponLinkTests`는 실제로 플레이하며 확인하므로 1분쯤 걸린다.
