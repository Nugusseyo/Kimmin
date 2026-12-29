# 통합 게임 (Integration)

팀원의 무기(JYG), 상점(JJM), HUD와 설정(NKT)을 적 시스템(JCJ)과 잇는 코드와 프리팹. 씬은 `JCJ/Scenes/Game.unity`.
팀원 프리팹은 고치지 않고 씬에 그대로 놓았으므로, 팀원이 프리팹을 바꾸면 이 씬에도 바로 나온다.

## 무엇이 무엇을 잇나
| 컴포넌트 | 있는 곳 | 하는 일 |
|---|---|---|
| `PlayerControls` | Player | 설정 화면의 키와 감도로 조준, 발사, 교체, 궁극기(우클릭). 발사 간격은 무기가 잰다. JYG의 `WeaponInput` 대신 쓰므로 그쪽은 꺼 둔다 |
| `WeaponUpgrades` | Player | 상점 수치를 무기에 적용 |
| `WeaponHits`, `ShotEffects` | Player | 상점에는 있지만 무기에 없는 능력(폭발, 관통, 약점 추가 피해, 둔화) |
| `CombatHudLink` | GameLinks | 웨이브, 시간, 체력, 무기를 HUD에 표시. 장전 중에는 조준점이 돈다 |
| `ShopLink` | GameLinks | Tab으로 상점(Esc로도 닫힘), 처치하거나 웨이브를 끝내서 번 골드를 지갑에. 살 수 있는 것이 있으면 상점 안내를 강조 |
| `ShopAlert` | GameUI의 ShopHint | 느낌표가 딸랑거린다. 웨이브 사이에는 더 세게 울리고 안내가 커져 튄다. 크기, 각도, 박자는 이 컴포넌트에서 |
| `SkillShake` | GameLinks | 강한 공격에 화면을 흔든다. 세기는 무기, 궁극기, 황금 폭탄 자료의 Shake(0이면 없음). 보스 그로기는 보스 프리팹의 Stun Shake, 쓰러짐은 Ground Impact의 Strength |
| `GoldCounter` | GameLinks | HUD의 골드 숫자. 처치한 자리의 아이콘이 날아와 닿을 때 차오른다 |
| `SettingsLink` | GameLinks | 화면 흔들림과 데미지 숫자 설정 |
| `BarricadeHealth`, `BarricadeView` | Barricade | 근접 적이 때리는 엄폐물 |
| `RankingLink` | GameLinks | 생존 시간, 번 골드, 준 피해, 처치 수를 모아 판이 끝나면 랭킹에 보냄 |
| `HurtFlash`, `ResultScreen`, `SkillReadyCue` | GameUI | 피격 테두리, 결과 창, 스킬 준비 표시 |
| `WaveClearNotice` | GameUI | 웨이브를 비웠을 때 위에 잠깐 뜨는 판. 머무는 시간과 색을 여기서 바꾼다 |
| `GameSounds` | GameSounds | 적을 뺀 모든 효과음 |

무기 번호는 어디서나 같다: 0 강아지 대포, 1 고양이 연발, 2 딱따구리, 3 고슴도치 샷건, 4 벌 스나이퍼, 5 스컹크 방사형.
Player의 `WeaponController` 목록, 상점의 `WeaponType`과 `ShopView`의 단추, HUD의 무기, `GameSounds`의 Shots가 모두 이 순서여야 한다.

## 새로 들어오면 바꿀 곳
- **벌 스나이퍼 차징**: `JYG/Scripts/Weapons/SniperGun.cs`. 누르면 모으고 떼면 쏜다. 100%까지 모으는 시간은 상점의 충전 시간이다. 누르자마자 뗐을 때와 100%일 때의 위력(0.5~2배), 100%를 넘겨 모을 수 있는 한도(Max Charge Ratio, 150%), 독, 쏜 뒤 쉬는 시간은 `Integration/Weapons/4_BeeSniper.asset`에서 바꾼다. 100%를 넘기면 시간과 위력이 함께 늘어난다. `ChargeGun.cs`와 `Integration/Weapons/BeeSniper.prefab`은 이제 쓰지 않는다.
- **게이지로 쏘는 무기**: 무기 스크립트에 `Kimmin.UI.IGaugeWeapon`(남은 양, 최대, 최소)을 붙이면 조준점에 저절로 나온다. 스컹크(`Flamethrower.cs`)가 이렇게 되어 있다. 차징하는 동안에는 `ScopeView`가 조준점 둘레를 확대해 보여 주고(배율은 CombatHUD 프리팹의 `Aim/Scope/Lens/View`), `ScopeMarks`가 약점, 말풍선 같은 표시를 확대된 자리로 옮긴다. 다른 무기와 바꿔 넣으면 HUD의 무기 모습과 회전판 말도 같은 순서로 바꾼다. 회전판에는 앞의 다섯 개만 보인다.
- **궁극기**: 무기 프리팹의 Ultimate 자료(`JYG/Data/Ultimate_*.asset`)에 있다. 이름, 색, 게이지에 나오는 얼굴, 시간과 피해, 게이지를 끊어 쓰는 단위(Gauge Step)를 이 자료에서 바꾼다. 자료가 비어 있는 무기는 레이저를 쏜다. 한동안 이어지는 궁극기는 무기 스크립트에 `ILastingUltimate`를 붙이면 게이지에 남은 양이 나온다.
- **궁극기 강화**: 한 무기를 상점에서 다섯 번 강화할 때마다 한 단계, 항목 하나를 끝까지 올리면 효과 하나가 붙는다. 어느 항목이 어느 효과인지는 `WeaponUpgrades`의 `MaxedPerks`, 효과의 세기는 `JYG/Data/Ultimate_*.asset`의 강화 칸이다. 상점 항목의 종류를 바꾸면 `MaxedPerks`도 함께 바꾼다.
- **무기를 바꾼 뒤 쉬는 시간**: Player의 `WeaponController`에 있는 Min Swap Delay(초). 발사 간격이 더 긴 무기는 발사 간격만큼 쉰다.
- **무기 모델**: `Integration/Weapons`의 해당 에셋에서 Weapon Prefab과 Projectile Prefab을 바꾼다. 상점에 있는 수치는 상점 값이 덮어쓴다.
- **몸이 흔들리는 정도**: 씬의 `Gunplay`에 있는 `JellyRecoil`(쏠 때 몸이 젖혀지는 각도와 멈추는 빠르기)과 `JellyMesh`(꼬리)에서 바꾼다. 무기마다의 세기는 `Integration/Weapons` 에셋의 Recoil이다.
- **플레이어 모델**: JygSce의 캐릭터(`Gunplay`)를 Player 아래에 두었다. 무기를 따라 서는 `CharacterWeaponIK`, 반동 `JellyRecoil`, `JellyMesh`의 Weapon Controller 칸이 Player를 가리켜야 한다. 임시로 만든 `PlayerCat` 프리팹과 `PlayerView`는 씬에서 쓰지 않으니 지워도 된다.
- **엄폐(숨기)**: Player의 `PlayerCover`. 스페이스를 누르고 있는 동안 바리케이드 뒤에 숨고, 피해는 바리케이드가 대신 받는다. 바리케이드가 없거나 무너지면 숨을 수 없다. 숨는 시간과 총을 내리는 자리는 `PlayerCover`에서, 몸을 숙이는 정도는 `Gunplay`의 `CharacterWeaponIK`(Crouch)에서 바꾼다. 바리케이드를 다른 것으로 바꾸면 `PlayerCover`의 Barricade 칸을 다시 잇는다.
- **쉴드를 대하는 방법**: 무기 스크립트의 `ShieldRule`. 보통은 쉴드가 막고(Absorb), 딱따구리는 쉴드를 없애고(Break), 벌 스나이퍼는 침과 독이 모두 쉴드를 무시한다(Ignore). 스컹크는 쉴드에 막히지만 피해가 줄지 않는다(Corrode).
- **적의 탄환에 주는 피해**: `Integration/Weapons` 에셋의 Bullet Damage Rate. 스컹크만 5배다.
- **오토에임 너비**: 기본 너비는 Player의 `WeaponAim`(Auto Aim Radius), 무기마다의 배수는 `Integration/Weapons` 에셋의 Auto Aim Scale. 스나이퍼는 0.12라서 조준점이 가리킨 적만 잡고, 앞의 적 너머로 보이는 적도 맞힌다.
- **폭발, 관통이 무기에 생기면**: `ShotEffects`와 `WeaponHits`를 뗀다. 둘 다 두면 피해가 두 번 들어간다.

## 소리
적의 소리는 `EnemySounds`, 무기의 발사음과 궁극기 소리는 Player의 `WeaponSounds`, 나머지는 `GameSounds`가 낸다. 무기 프리팹의 Fire Sound가 비어 있으면 `GameSounds`의 Shots를, Reload Sound가 비어 있으면 Reload Start를 쓴다.
소리마다 아래를 정할 수 있다.
- **Weights**: 클립마다 나올 비중. 고양이는 meow 7, meow. 3이다.
- **Pitch Variation**: 음높이를 랜덤으로 낮추거나 높이는 폭. 앞의 소리와는 늘 뚜렷이 다르게 고른다.
- **Kind, Trim**: 타입이 크기와 우선순위를 정한다. 자리가 모자라면 덜 중요한 타입부터 끊거나 내지 않는다. 한 소리만 조금 다르게 하려면 Trim(dB)을 쓴다.
- **Max Voices, Min Interval**: 같은 소리가 겹칠 수 있는 수와, 이 시간 안에 다시 나면 무시하는 간격.
- **Focus Time, Focus Volume**: 이 소리가 나는 동안 덜 중요한 소리를 줄인다. 고양이와 딱따구리 궁극기의 음성이 쓴다(`JYG/Data/Ultimate_...`의 Sounds).

딱따구리가 쪼는 소리와 길고양이의 발사음은 Player의 `WeaponSounds`에 있는 Peck, Helper Cat Fire다. 궁극기의 소리는 Health로 플레이어 체력에 따라 고를 수 있고, 나누는 기준은 데이터의 Health Line이다.
타입마다의 크기, 소리를 넣는 순서, 고칠 때의 규칙은 `JYG/Sound/SOUND_GUIDE.md`에 있다.

## 결과 화면
쓰러지면 NKT의 `GameOverScreen`이, 버텨 내면 `ResultScreen`이 뜬다. 지금은 끝나지 않는 아레나라 버텨 내는 끝이 없다. 처치 수와 골드는 `ResultScreen`이 세어 넘긴다.
이긴 화면도 따로 생기면 `ResultScreen`과 GameUI의 `Result`를 통째로 지운다.
게임 오버의 다시 하기와 타이틀의 게임 시작은 빌드 설정에 있는 씬만 열 수 있으므로 Game 씬을 목록에서 빼지 않는다.

## 랭킹
최장 생존 시간, 최다 골드, 최다 데미지, 최다 킬 네 가지. 게임 오버의 **랭킹** 버튼으로 연다. UGS를 연결하기 전에는 이 PC에 저장한 기록이 나온다.

**UGS 연결하기**: 패키지(`com.unity.services.leaderboards`, `com.unity.services.authentication`)는 설치되어 있다.
1. Project Settings > Services에서 팀의 프로젝트에 연결되어 있는지 본다.
2. 메뉴의 Services > Deployment를 열고, 아래 네 개를 골라 **Deploy**를 누른다. 설정은 `Ranking/Ugs`의 `.lb` 파일에 있고 파일 이름이 ID다. 대시보드에서 직접 만들어도 된다(Descending, Keep Best).

| ID | 값 |
|---|---|
| `survival_time` | 생존 시간(초) |
| `gold_earned` | 한 판에 번 골드. 상점에서 써도 줄지 않는다 |
| `damage_dealt` | 한 판에 실제로 깎은 적의 체력과 쉴드 |
| `kill_count` | 한 판에 처치한 적. 물러난 적은 세지 않는다 |

화면 아래 글자가 "온라인 순위"로 바뀌면 연결된 것이다. 연결이 끊기면 이 PC의 기록을 보여 주고, 못 보낸 기록은 게임을 끄기 전까지 다시 보낸다.

- **다른 화면에 버튼 달기**: `Integration/Prefabs/RankingButton`을 캔버스 아래에 놓고 Host 칸에 그 화면(`TitleScreen`, `GameOverScreen`)을 넣는다. 랭킹이 열린 동안 뒤의 메뉴가 키에 반응하지 않는다. 랭킹 화면은 버튼이 만든다.
- **생존 시간**은 HUD와 결과 화면에 나오는 시간이다. 보스가 살아 있는 동안에는 멈추므로 보스를 두고 버텨도 오르지 않는다.
- **판이 끝나야** 보낸다. 도중에 타이틀로 나가면 남지 않는다.
- **이름과 색**은 랭킹 화면 오른쪽에서 고른다. UGS에는 이름 뒤에 색 번호를 붙여(`냥이_3`) 플레이어 이름으로 보낸다. 색을 더하려면 `RankingScreen` 프리팹의 Player Colors 끝에 더하고 Swatches에 칸을 하나 늘린다. 앞의 순서를 바꾸면 이미 올린 사람들의 색이 달라진다.
- **다른 서버를 쓰려면** `IRankingService`를 구현해 `Rankings.Use`에 넣는다.

## 연결이 끊겼는지 확인하기
Test Runner(EditMode)에서 `SceneLinkTests`를 돌리면 비어 있는 칸을 "오브젝트의 컴포넌트: 칸" 형태로 알려준다. 1초면 끝난다.
`GameFlowTests`와 `WeaponLinkTests`는 실제로 플레이하며 확인하므로 1분쯤 걸린다.
