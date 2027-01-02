# CLAUDE.md — WordRPG (영단어 RPG)

> Claude Code가 세션 시작 시 자동으로 읽는 프로젝트 컨텍스트.
> 결정 사항·게임 규칙·진행 현황은 `Docs/GDD.md`, 원본 기획은 `Docs/PRD.txt`. 큰 기능 작업 전에 GDD를 확인할 것.

## 개발현황보고서 (사용자 요청 — 반드시 지킬 것)

- 세션을 시작하면 루트의 `개발현황보고서.txt`를 먼저 읽고 어디까지 했는지 파악한다
- **작업을 할 때마다** 같은 파일을 갱신한다 (작업을 마치고 사용자에게 보고하기 전에):
  1. 맨 위 `[현재 상태]`: 마지막 업데이트 날짜, 마지막 커밋, 지금 해볼 수 있는 것, PRD STEP 진행도, 아직 안 되는 것
  2. `[다음 작업]`, `[사용자가 직접 해야 할 일]`: 끝난 항목은 지우거나 [x] 처리, 새 항목 추가
  3. `[작업 로그]` 맨 위에 새 항목: `[날짜] #번호 제목 (커밋 해시)` + 무엇을 했는지, 검증 결과, 남은 문제
- 사용자가 나중에 읽고 이어서 시작할 수 있게 쉬운 한국어로, 코드 용어는 최소화. 형식은 일반 텍스트(.txt)

## 사용자와 정한 작업 방식

- 작업이 끝나면 테스트 → 보고서 갱신 → **커밋·푸시까지** 한다 (사용자가 권한을 줌). 사용자에게는 한국어로 짧게 보고
- 화면(UI)은 **Figma에 먼저 그리고** 게임에 옮긴다. 에셋 팩에 없는 UI도 Figma로 그려서 맞춘다
- 맵·시스템은 **나중 기능(미니맵 등)까지 고려**해서 만든다 — 맵은 글자 데이터 유지, 저장이 필요한 기능은 일찍 결정 받기
- 그림·소리는 Ninja Adventure 팩. 몬스터 이름·컨셉은 유지하고 비슷한 그림을 씌우며, 맞는 그림이 없으면 임시 도형으로 둔다
- 대화 기록은 이어지지 않으므로 Figma 노드 id·캡처 방법 같은 작업 메모는 `Docs/작업메모.md`에 남긴다

## 프로젝트 개요

- **장르**: 주인공 + 성유물 수집·강화 턴제 RPG + 영단어 학습. "공부하려고 켜는 게임"이 아니라 "게임하다 보니 단어를 외우고 있는 게임"
  (2026-10-02 사용자 결정으로 몬스터 3마리 육성 → 주인공 혼자 + 성유물. 몬스터는 적으로만)
- **엔진**: Unity 6000.3.11f1 (2D, Built-in RP) / **플랫폼**: 모바일, **세로 고정**, **아이폰 앱스토어 + 구글플레이** (2026-11-03 사용자 결정: 1.2는 앱스토어 먼저, 구글플레이는 준비되는 대로 — `Docs/안드로이드출시방법.txt`, `Docs/구글플레이정보.md`) / **개발**: 1인
- **핵심 루프**: 탐험 → 랜덤 조우 → 전투(기술마다 단어 문제) → 보상(경험치·재료·성유물) → 레벨업·성유물 강화(+3 각성) → 새 지역·어려운 단어
- **현재 단계**: MVP 이후 확장 — 초원(마을)·잊혀진 서고(던전)·숲(2번째 지역, 서고 보스를 물리치면 열림), 주인공 + 성유물 8개(3칸 장착),
  적 6종 + 보스 2 (+ 1.1 메아리 정글 — 2026-10 출시, 가지 release-1.1: 숲 보스 공터 위 출입구, 적 3종 + 빈칸두꺼비, 동료 아라)
  (+ 1.2 어두운 밀림 동굴 — 2026-11-04 앱스토어 출시 #153, 빌드 1.2 (3): 정글 강 가운데 섬의 'O' 출입구(입장 조건 없음), 적 4종 + 말줄임덩굴, 설계 GDD 9-7) (+ 1.3 말을 잃어 가는 사람들·보스 기믹·지역 음악 — 2026-11-11 앱스토어 출시 #263, 빌드 1.3 (7)) (+ 1.5 깊은 동굴 — #310 main에 만듦(설계 #309): 말줄임덩굴 방 뒤 돌계단으로 내려가는 새 지역, 적 3종 + 파묻두더지, **사막(2.0)은 깊은 동굴 맨 아래 '빛의 틈'에서** + 사막 입장 영상 — GDD 9-18, `Docs/GameStory/깊은동굴_시놉시스.md`). 단어 = 2022 개정 교육과정 영어과 기본 어휘(교육부 고시, 저작권 없음 — GDD 11-2)에서 **단어장 2개를 지역들이 같이 씀**(#147 사용자: 초원·서고 = 중·고 공통 150 `tier1_common` · 숲·정글·동굴·깊은 동굴 = 고급 300 `tier2_advanced`, 전체 2,198개 중 450개).
  남은 단어는 `Docs/단어_예비_중고공통.csv`(1050)·`Docs/단어_예비_고급.csv`(698) — 위에서부터, 버전마다 300개쯤 (6~7버전까지, GDD 9-8). 단어장에서 빠진 단어의 세이브 기록은 그대로 남음.
  비즈니스·의학 단어장도 예비가 있음 `Docs/단어_예비_비즈니스.csv`(2151)·`Docs/단어_예비_의학.csv`(1991 — 의대생 자료 #280) — 새 지역 단어장을 만들 때 같은 수만큼 위에서부터 (#276, GDD 9-12).
  뜻은 Claude 초안 + 사용자 검수. 맵은 2026-10-03에 넓이 4배. 보스 방은 열쇠 + 그 단어장 단어 N개 발견으로 열림(#76, #147: 서고 40 · 숲 40 · 정글 80 · 유적 100 · 동굴 120 · 깊은 동굴 150)

## 기술 규칙 (반드시 준수)

1. **게임 데이터는 ScriptableObject**: 주인공(HeroData), 성유물(RelicData), 적 몬스터, 스킬, 아이템, 출현표, 단어장. 하드코딩 금지
   - 단어는 `Assets/Data/Words/*.csv`를 고치면 같은 이름의 `WordDatabase` .asset이 자동 갱신됨.
     여러 지역이 단어장 하나를 같이 쓸 수 있고(#147), 한 단어는 한 단어장에만 (RegionDataTests). 단어를 늘릴 땐 남의 사이트·사전을 긁어 오지 않는다 (GDD 11-2)
2. **로직과 UI 분리**: `Words/ Monsters/ Heroes/ Items/ Battle/`은 순수 C# (MonoBehaviour 없음). UI는 `BattleEngine`이 돌려주는 `BattleEvent` 목록을 연출만 한다
3. **새 로직에는 EditMode 테스트**: `Assets/Tests/EditMode/`. SO는 `TestData` 도우미로 생성
4. **시간·랜덤은 주입**: 로직에서 `DateTime.UtcNow`, `UnityEngine.Random` 직접 사용 금지 → `DateTime nowUtc` / `System.Random` 파라미터로 받기 (테스트 결정성)
5. **저장 데이터는 id 문자열로 참조**: wordId, itemId, relicId, areaId. 에셋 이름이 바뀌어도 세이브가 깨지지 않게 (세이브 v2: 주인공 + 성유물, v1 몬스터 파티는 불러올 때 변환)
   - 아이템·성유물·몬스터·지역을 새로 만들면 `WordRPG > Data > Refresh Game Database` 실행 (안 하면 세이브에서 불러올 수 없음, DataIntegrityTests가 잡음). 아이템·성유물은 그림도 같이 (없으면 가방이 빈칸 — AudioArtTests `EveryItemAndRelicHasAPicture` #356)
   - 성유물은 시작·보물상자(ChestContent.relic)·보스(BossEncounter.rewardRelic)·반딧돌 보상(FieldArea.glowStoneRelic) 중 하나에서 얻을 수 있어야 하고, 강화 재료는 적 드롭·상자에서 얻을 수 있어야 함.
     상점은 회복 아이템과 효과 물약만 판다 (강화 재료는 안 팜) — 사용자 결정 (TownTests가 검사). 효과 물약 (#146, 정글 상점부터 #232 — 숲은 특제 상처약까지, 동굴은 상점 없음): ItemData `effect`(`ItemEffect` — 에셋에 번호로 저장, 새 효과는 맨 뒤)·`effectAmount` →
     가방에서 `GameSession.UseEffectItem` → `PotionEffects`(세이브 칸 newWordsLeft·quietStepsLeft): 호기심 물약 = `WordQuizService` wantNewWord(새 단어가 실제로 나올 때만 줄어듦, 보스전·다시 싸우기에선 쉼 `PotionEffects.WantsNewWord` #265 — 새 단어는 뜻 카드 뒤에 물어서) · 살금살금 물약 = 걸음 수 + `RoamingMonsters.Quiet`. 알약은 `FieldScreen.RefreshEffects`
   - 기술문서(ItemKind.SkillDocument)는 taughtSkill이 있어야 하고 상자·보스(BossEncounter.rewardItem)에서 얻을 수 있어야 함 (SkillDocumentDataTests).
     전투 기술 = 기본 기술 자리(휘두르기 — 바꿀 수 있음 #147: `Hero.BasicSeat`·`PutBackBasicSkill`, 세이브 칸 basicSeat, 공격 기술은 하나 남김 `CanReplace`) + 기술 칸 3개(성유물 기술·기술문서 기술), 세이브에는 칸 순서를 키 문자열로 저장
   - 이미 출시된 id는 바꾸지 말 것. SaveData에 필드 추가는 자유(예전 세이브는 기본값), 기존 필드 의미를 바꿀 때만 version 올리고 변환.
     version을 올리면 예전 앱은 그 세이브를 '너무 새로움'으로 보고 건드리지 않음 (GameManager.SaveBlocked, 깨진 세이브와 구분)
   - 게임 진행 상태는 `GameManager.Instance.Session`에서 얻고, 바뀌면 `GameManager.Save()` 호출
   - 동료 (#77, 1.1): 데이터 = `CompanionData` SO(companionId — 출시 뒤 바꾸지 말 것, 얼굴 = Art/NinjaAdventure/Companions/{id}.png). 세이브 칸 companions·partyCompanionId.
     전투는 `GameSession.PartyMembers`(주인공 → 동료 차례), 경험치는 둘 다(`BattleRewardCalculator.ApplyTo`), 이긴 뒤에도 쓰러진 동료는 쓰러진 채 HP 0(#294 사용자 — 예전 #77은 HP 1) · 주인공만 쓰러진 채 동료가 이기면(도망도) 주인공은 HP 1 (#337 사용자 `GameSession.AfterBattle` — 예전엔 다음 전투에서 둘 다 다 회복) · 쓰러진 동료는 앱을 껐다 켜도 쓰러진 채(#343 사용자 — 세이브의 HP 0 = 쓰러짐, 주인공까지 0이면 패배 직후라 둘 다 회복)
     → 필드에서 따라다니지 않음(`FieldScreen.FollowingCompanion`, 동굴 횃불도 없음, HUD 얼굴 어둡게), 샘·패배 회복(`RestoreHero`)으로 다시 따라다님.
     상처약은 누구에게 사용할지 고름 (#294): 전투 = 둘 다 사용할 수 있으면 아군 카드를 눌러(`BattleEngine.UseItem` target), 가방 = `ConfirmDialog.ShowChoice`(`GameSession.UseHealingItem(item, target)`·`CanTakePotion`) — 쓰러진 아군은 안 됨(샘에서). 얻기 = `FieldScreen.MeetCompanion`(조우 연출) — 동료를 새로 만들면 Refresh Game Database (CompanionDataTests)
   - 세션을 쓰기 시작하는 화면(필드·전투)은 `MarkPlaying()`을 불러야 저장된다 (타이틀에서 시작 전엔 저장 안 함)
   - 주인공 이름·모습 (#124, 1.1): 모습 = HeroData `looks`(`HeroLook` lookId — 출시 뒤 바꾸지 말 것, 그림 Art/NinjaAdventure/Player/{id}_sheet·{id}_face,
     import_ninja_art.py HERO_LOOKS) — 모습만 다르고 능력은 같음. 세이브 칸 heroName·heroLook (빈 값 = 아직 안 정함 → 필드에서 한 번 고르는 화면
     `FieldScreen.HeroSetup`, 1.0 세이브도). `Hero.Rename`(규칙 `HeroNames`: 한글·영어·숫자 8글자)·`SetLook`, 그림은 `PlayerArt.SetLook`.
     이름 뒤 조사는 꼭 `UiKit.WithJosa` (플레이어가 지은 이름이라 받침이 정해져 있지 않음)
   - 업데이트 안내 (#115): `UpdateNotices`(세이브 칸 notices) — 예전 세이브로 켠 사람(= 업데이트한 사람)만 타이틀에서 한 번 (`TitleScreen.ShowUpdateNotice`,
     `ConfirmDialog.ShowNotice` [확인] 하나). 새 게임은 모두 본 것으로 시작, 튜토리얼과 따로. 다음 업데이트 안내는 `UpdateNotices.All` 맨 뒤에 새 id로 (지금 1.2 동굴 · 1.3 인물 #213 · 1.4 단어장 고르기 #273 · 1.5 깊은 동굴 #310·#314 — 이스터에그는 안내에 쓰지 않음).
     메일함에도 남기려면 안내에 `mailId`(#286 — 1.4 = update_1_4, 출시 뒤 바꾸지 말 것) → `WordRPG > Data > Build Update Mails`가 같은 글로 메일 에셋(`MailDelivery.AfterUpdateNotice`)을 만듦 →
     안내를 본 세이브만 필드에서 받음(`Mails.DeliverUpdateNotes`), 새 게임은 가장 최근 안내 메일 하나만 (#323 사용자 — `UpdateNotices.LatestWithMail`, 지난 것은 `Mailbox.Skip`) (MailTests가 글이 같은지 검사)
   - 말을 잃어 가는 사람들 = NPC (#209, GDD 9-10): 맵 글자 N(바닥)·n(잔디) = 서는 자리 (칸 종류는 바닥·잔디, `FieldMap.NpcSpots`), FieldArea `npcs`를 맵 순서로. 데이터 `NpcData`(npcId, 출시 뒤 바꾸지 말 것) + 단계 `NpcStage`(조건 = 보스 처치·찾은 단어 수 → 말·움직임·빠르기 `pace` #211 — 1 = 보통, 성격에 맞게), 규칙 `NpcLines`·`NpcMotion`(순수), 화면 `FieldNpcs`·`FieldScreen.Npcs`. 세이브 칸 없음.
     그림 Art/NinjaAdventure/Npcs/{npcId}.png (import_ninja_art.py NPC_SHEETS). 대사는 말풍선 한두 줄, 목표·보상·빨간 점 없음 (사용자). 데이터 기준 = `SampleDataBuilder.BuildNpcs`.
     인물 컷씬 (#234 숲 나무꾼): NpcData `entryLines`(그 지역에 처음 들어오면 달려와 알려 줌) · `bossThanksLines`·`exitCallLines`·`exitStoryLines`(보스 뒤 보스가 연 길 옆에서 배웅 — 주인공이 한 칸 뒤따라 같이 걸어감 `WalkTogether` #245) → `FieldScreen.Cutscenes`, 한 번만 = WorldState 이벤트.
     첫 승리 뒤 (#293 초원 촌장 — 처음 1분): `firstWinLines`(`NpcSceneLine` = 인물 말·주인공 말·Gift(그 자리에서 `firstWinGift`)) → 새 게임 첫 승리 뒤 화면 밖에서 달려와 주인공 옆(좌우 먼저 — 말풍선이 주인공을 가리지 않게)에서 주고받음 → 제자리로 → '목표 갱신!' (`FirstWinCutscene`·`GoalReminder`). 대사는 사용자 글 그대로. 대사를 기다리는 코루틴은 `WaitLine`(시간이 다 되거나 [확인]으로 다음 줄 #245 사용자 — 부르는 쪽은 그동안 `transitioning`을 켜서 [확인]이 옆 물건을 누르지 않게 #251)
   - 상점 가판대 (#210): 맵의 이어진 S 칸 = 가판대 하나 (`FieldMap.ShopBlocks`, 지금 3×2, 상인·이름표는 윗줄 가운데). 그림 Tiles/{테마}_Stall_back·front·roof.png (`python Tools/make_shop_stalls.py`, 차양은 주인공 위). ShopData `merchant`(NpcData — 첫 단계 움직임만)·`pitches`(호객 말, 규칙 `ShopPitch`). 새 지역 상점도 같은 모양으로
   - 보스 대사 (#207): BossEncounter `bossLine`·`heroLine`·`afterLine` (`SampleDataBuilder.SetBossLines`, 규칙 `BossLines.Intro`). 새 보스를 만들면 셋 다 필요 (BossLinesTests). 글 기준 = 스토리 문서
   - 누군가의 기록 (#201, 이스터에그 — 설계 `Docs/GameStory/누군가의기록_설계.md`): 단어장마다 기록 하나 (WordDatabase `journal`, ItemKind.Journal). 상자에서 얻어 도감에서 연다 (`DexView` → `JournalView`).
     규칙 `Journals`: 세이브 칸 없음 — 얻었는지는 소지품, 읽히는 줄은 찾은 단어. **목표·보상·빨간 점·안내·진행 숫자를 넣지 말 것, 새 단어 순서도 바꾸지 말 것** (사용자: 스트레스 받지 않게).
     문장 = 단어 CSV example·story·story_heading ← 원문 TSV, `python Tools/journal_lines.py --apply` (사용자 검수본 #204 — 문장을 함부로 다시 쓰지 말 것). 못 찾은 줄은 글자 대신 그림 `Resources/UI/Journal/smudge.png` (줄은 곧게 — 사용자)
   - **테스터 메뉴** (#229, 사용자): 설정 > 정보 칸 [테스터 메뉴] = 레벨 ±5·골드 1만·재료·살금살금 상시·무료 상태로(#251 — `Entitlements.TesterFree`·`TesterFreeStore`: 앱을 다시 켜도 유지, 사면 결제 없이 돌아옴)·지역까지 건너뛰기·단어 발견·튜토리얼 건너뛰기(#351 — `MarkAll`, 첫 승리 뒤 촌장 이야기도 건너뜀) (규칙 `TesterTools`, 화면 `TesterMenuView`·`FieldScreen.Tester`). **테스트 빌드에만** — 코드는 `#if WORDRPG_TESTER || UNITY_EDITOR` 안에 (에디터에선 `TesterBuild.Enabled`를 테스트에서만 켬). TestFlight = `MobileBuild.BuildIosTester`, **앱스토어 심사 = `BuildIos`로 빌드 번호를 따로** (테스터 코드가 심사 빌드에 들어가면 안 됨)
   - 설정(`GameSettings`: 음량·진동·전투 강도 `BattleIntensity` #147 — 0 = 매번 고르기, 1~ = 묻지 않고 그 강도, 첫 전투부터 지킴 #350 — 전투 2번 뒤에 열리는 건 묻는 화면뿐, 먼저 정한 사람에게도 그때 안내 한 번 #351 · 왼손 모드 `LeftHanded` #215 — 스틱과 [확인]·[선제공격] 자리 표 `HandLayout`, 적용 `FieldScreen.ApplyHand`)은 세이브가 아니라 PlayerPrefs. `GameManager.Settings` / `SaveSettings()`
   - **수익화** (GDD 9-3): 산 상품(`Entitlements`, 정식판 id `com.arttechsoo.wordrpg.full` — 바꾸지 말 것)도 세이브가 아니라 PlayerPrefs.
     결제는 `IStore`(실제 `UnityIapStore` = Unity IAP 5 — 앱스토어·구글플레이, 상품 id 같음, 구매 복원 흐름은 스토어마다 다름 #149, 계정 이름 문구 `StoreLabels`, 테스트는 가짜 — `GameManager.StoreOverride`/`FieldScreen.Configure`).
     정식판이 필요한 지역은 FieldArea `requiresFullVersion` (숲·정글·동굴) → 입구에서 `PaywallView`, 어디서든 설정 > 정식판(보기·구매 복원), 타이틀 왼쪽 위 [정식판] (#236). 안내 문구 = `PaywallOffer.For`·`FirstFullVersionArea`(이야기 순서).
     정식판 특전 (#233): GameDatabase `fullVersionGift`(호기심 물약 3 · 특제 상처약 5) → `FullVersionGift.Claim` 세이브마다 한 번(WorldState 이벤트), 정식판이면 가방 > 주인공 [모습 바꾸기] (`FieldScreen.ChangeLook`).
     앱 버전(PlayerSettings.bundleVersion)은 앱스토어 버전과 같아야 함 (지금 앱스토어 = **1.4** — 2026-12-03 출시 #308, 심사 코드 태그 v1.4-build4. 1.3은 2026-11-11 출시 #263, 태그 v1.3-build7. **다음 = 1.4 고침 패치(#271 사용자: 호기심 물약 보스전·큰 보스 [확인]·달려드는 몸짓·두꺼비 소리 #265~#270) — 앱 버전 1.4, 가지 `release-1.4`, 빌드 번호 1부터** (TestFlight 1.4 (3) = 태그 v1.4-build3 #285 — 단어장 고르기·숲 미로·선물·메일함·의학 해골까지. **1.4 심사 제출 = 1.4 (4) 태그 v1.4-build4 #296 (2026-12-02), 1.4 고침은 가지 `release-1.4`에서 다음 빌드 번호 5. main = 1.5 개발 — 앱 버전 1.5, 빌드 번호 1부터 (#304)**). 1.3 고침은 가지 `release-1.3` — #212 사용자: 1.4로 나누지 않고 NPC·상점까지 1.3에. 가지는 내기 전과 2.0 코드를 넣기 전에 main까지 올림, 앱 버전 1.3 (#221 — AI 곡 포함, 사용자 결정). **1.2 고침은 가지 `release-1.2`**(태그 v1.2-build3에서 뜸 #164)에서. **1.1 출시·고침은 가지 `release-1.1`**에서 빌드하고
     고친 것은 main에도 합침 — main에서 1.1을 빌드하지 말 것. 1.0 심사 코드는 태그 v1.0-build3, 1.0을 고쳐 다시 내야 하면 그 태그에서 가지를 땀). 지원·개인정보 웹 페이지 = `gh-pages` 브랜치 (작업메모)
   - **외울 단어장 고르기** (#273, 1.4 — GDD 9-12): 새 게임에서 한 번(입장 영상 뒤·모습 앞 `FieldScreen.ChooseCourse` → `CourseSelectView`, Figma '단어장 고르기 (#273)'), 나중에 바꾸지 않음 (사용자).
     데이터 `WordCourse`(courseId suneung·business·medical — 출시 뒤 바꾸지 말 것, GameDatabase `courses`) = 기본 단어장 → 대신 쓰는 단어장 `CourseBook`.
     지역의 단어는 `WordDatabase.Words`가 `WordCourses.Active`를 보고 바꿔 줌 (전투·도감·보스 문·사전·석판·수련 모두 그대로 따라감) — 에셋 자체 단어는 `OwnWords`(누군가의 기록 문장).
     Active는 GameSession이 정함 (만들거나 불러오면 기본부터, `ChooseCourse`) — 테스트에서 바꾸면 TearDown에서 null로. 세이브 칸 course (빈 값 = 안 고름, 예전 세이브는 불러올 때 수능·내신).
     단어 = `Assets/Data/Words/Courses/{business|medical}_tier{1|2}.csv` (id 앞글자 biz_·med_, 기본 단어장과 같은 수 150·300 — WordCourseTests). 비즈니스 = Claude가 고르고 뜻을 씀 → 사용자 검수 (시판 단어장·학원 자료는 넣지 않음, GDD 11-2 — 사용자의 토익 목록은 어려운 정도만 참고, 단어를 옮기지 않음).
     **의학 = 의대생 '의학용어 암기장' 그대로** (#280 사용자, GDD 9-16 — 원본 `Docs/의학용어_원본.html` → `python Tools/medical_course.py --apply`, 장 순서·글자 그대로 — 뜻을 고치거나 검수로 바꾸지 말 것. 설명 = 단어 칸 `note`(도감·단어 카드). 쉬운 말·같은 뜻·품사 규칙은 의학엔 안 씀).
     **조각 → 그 조각이 든 단어** (#348·#349 의사 검수 — 사용자 대신 전문의가 재검수): 새 조각(endo-)을 알면 바로 다음 새 단어 = 그 조각이 든 단어(endo/cardium), 그 뒤엔 해금된 단어 사이에 새 조각이 1/3쯤 섞임. 조합은 조각을 **하나라도** 알아야 나옴(anuria = an- 또는 -uria). 데이터 = 단어 CSV `parts` 열(조각 id, `medical_course.py`가 만듦 — 초반 단어가 쓰는 접두사 8개는 EARLY로 초원·서고 단어장에),
     규칙 `WordParts`(전투 출제·호기심 물약·보스의 사전). 새 단어를 고르는 곳을 만들면 `WordParts.PickNew`를 거칠 것.
     단어 문제 시간 = 단어장 `extraAnswerSeconds`(#289 사용자 — 의학 +5초: 전투 10 → 15 · 선제공격 6 → 11, 크리티컬 3초는 그대로) → `WordCourses.ExtraAnswerSeconds`를 `BattleConfig.AnswerTimeLimitSeconds`·`Preemptive.AnswerSeconds`가 더함.
     **확인문제** (#280·#281): 의대생이 장마다 만든 문제 221개 = `Assets/Data/Exams/medical_exam.csv` → `ExamBook`(임포터 `ExamCsvImporter`), 단어장 `WordCourse.exams`·`examAreas`(지역 areaId → 장 번호: 서고 2~4 · 숲 5~7 · 정글 8~10 · 동굴 11~13), `WordCourses.ExamFor(areaId)`.
     규칙 `ExamQuestion`(5지선다 ①~⑤·[보기] 목록을 화면용으로 읽기만) · `ExamQuiz`(보기 만들기). **내는 곳은 힐끔해골뿐** (#281 사용자 — 친구(의대생) 의견: 단어만 외우는 사람은 못 풂, 보스·몹·석판·반딧돌엔 넣지 말 것):
     의학 용어 + 그 지역 보스를 이기면 보석 가까운 벽(책장·나무·바위) 뒤에서 얼굴 반만 내민 해골(팩 Skeleton → Npcs/exam_skull·_face, #283) — 힐끔·'…키킥'. 화면 이름표는 '???' (#284 사용자 — 화면 글에 '해골'이라고 쓰지 말 것, `ExamSkull.DisplayName`).
     [확인] = '○○ 문제인데… 한번 풀어 볼래?' → [풀어보기] = 번쩍 → 해골의 방 3문제(`ExamSkullQuiz`), 틀리면 깔봄, 처음 바로 맞힌 새 문제마다 20G(세이브 칸 `solvedExams`), 바로 맞힌 게 2개 이상이면 슬금슬금 도망 → 다음 벽.
     규칙 `ExamSkull`(있는지 · 숨는 벽 `PeekSpots` · 고를 문제) · 화면 `FieldScreen.Skull`·`SkullQuizView`(Figma '힐끔해골 — 말 걸기 (#283)'·'힐끔해골의 방 — 문제 (#283)')
     예비 = `Docs/단어_예비_비즈니스·의학.csv` (#276, 비즈니스는 자주 쓰는 말부터 · 분야 열 group / 의학은 #280부터 의대생 자료 장 순서 · group = 장 이름). **수능 중·고 공통 단어와 겹치거나 비슷한 말(파생어)은 초원·서고 단어장에만** — 숲부터 쓰는 단어장·예비에는 넣지 않음, 비즈니스는 아주 흔한 말도 (사용자, `HarderCourseWordsSkipEasySuneungWords`). 예비 안에 같은 뜻 두 번 금지 (한 단어장에 들어가면 보기가 같아짐)
     만들기 = `WordRPG > Data > Build Word Courses` (Create Sample Data에도 포함). 'TOEIC·토익'은 앱 이름·단어장 이름·로고처럼 공식인 것처럼 보이는 곳에는 쓰지 않음 (상표) — 비즈니스 단어장 설명 한 줄 '회사·업무에서 자주 쓰는 토익 영어'처럼 서술하는 말은 됨 (#282 사용자). 토익 기출 문제·지문은 넣지 않음
   - **크리스마스 선물 퀴즈** (#274, 1.4 — GDD 9-13): 데이터 `GiftEvent`(eventId christmas — 세이브에 `{id}_{연도}`로 적히니 출시 뒤 바꾸지 말 것, GameDatabase `SeasonalEvents`, 만들기 `WordRPG > Data > Build Gift Events`) ·
     규칙 `GiftEvents`(여는 날 = 현지 날짜 12/1~12/31, 세이브마다 해마다 한 번 — WorldState 이벤트, 받는 것 = BaseGift + 맞힌 수 × RewardPerCorrect = 선물 상자 `Boxes`) · `GiftQuiz`(겹치지 않게 3문제, 문제마다 한 번, 숙련도 기록 없음) ·
     화면 `FieldScreen.Gifts`(그 시기에 들어오면 바로 — 처음 시작 흐름·걷기 안내 중엔 끝난 뒤 #275, 첫 승리 뒤 촌장 이야기·목표 갱신도 끝난 뒤 #323 · [나중에] = 메일함 맨 위 선물 줄(메일 아님 — 세이브 칸 없음, 받을 때까지) #323 · 저절로 뜨는 창은 세이브마다 그해 한 번 `GiftEvents.PopUp`(뜬 기록 = WorldState 이벤트 `gift_shown:{받은 기록 id}` #331 사용자: 다시 켰더니 또 나옴)) + `GiftQuizView`(Figma '크리스마스 선물 (#274)'). **선물은 상자를 열 때까지 비밀** — 안내·문제 화면에 아이템 이름을 쓰지 말 것 (사용자). 받은 뒤 개발자의 편지 = GiftEvent `letter`(MailData — 메일함에도 들어감, 사용자가 쓴 글이니 고치지 말 것).
     단어 = `Assets/Data/Words/Events/christmas.csv`(id xmas_ — 지역 단어장이 아님, 테스트는 `GiftEventTests.EventBooks()`로 뺌). 그림 = Art/Event/gift_box·tree (`Tools/make_christmas_art.py`). 테스터 메뉴 [선물 퀴즈]
   - **메일함** (#275, 1.4 — GDD 9-14): 데이터 `MailData`(mailId — 세이브에 적히니 출시 뒤 바꾸지 말 것, `Assets/Data/Mails`, GameDatabase `Mails`·`FindMail` — 새 메일은 Refresh Game Database) ·
     보내는 때 `MailDelivery` OnLaunch(켤 때, fromDate~toDate) / ByEvent(크리스마스 편지 = 선물 퀴즈를 마치면 `GiftEvents.Claim`) · 세이브 칸 `mailbox`(`Mailbox` — 받은 날·읽음·선물 받음·지움, 지운 메일은 다시 오지 않음) ·
     규칙 `Mails`(DeliverDue·Visible 최근 것부터·NeedsAttention·Claim·Delete = 안 받은 선물은 넣고 지움) · 화면 오른쪽 메뉴 [메일함] + 빨간 점(튜토리얼과 따로) → `MailboxView`(Figma '메일함 (#275)'·'Mail Row'), 편지 종이는 `LetterPaper`(선물 퀴즈와 같이 씀) · `FieldScreen.Mail`
   - 새 단어장은 regionId·regionName·도감 보상 `rewards`(`DexReward` 한 줄 = 보상 id·이름·징표(종류 Keepsake)·골드·wordsNeeded(0 = 다 채웠을 때)·storyOrder(징표 진열장 순서) — #147. 보상 id는 세이브에 적히니 출시 뒤 바꾸지 말 것)를 지정해야 함 (RegionDataTests가 검사)
   - 수련용 허수아비는 MonsterSpecies `trainingDummy`(맞아도 HP 그대로, 기술 없음) — 게임에 하나, 출현표에 넣지 말 것 (TrainingTests)
   - 필드 맵은 FieldArea의 글자 맵 (GDD 7·9장). 상자 수 = 내용물 수, 출입구 수 = 연결 수(서로 왕복), B ↔ 보스 지정,
     모든 상자·샘·출입구 도달 가능 (AreaDataTests·DungeonDataTests가 검사). 지역을 새로 만들면 Refresh Game Database
   - 샘으로 다른 지역 가기 (#216, GDD 9-11): 샘 옆 [확인] → 회복 + 다른 지역의 샘으로 (규칙 `SpringWarp`, 화면 `FieldScreen.Springs`·`SpringWarpView`, 쏙 들어갔다 나오는 연출·안내 `TutorialProgress.Spring` #217 — 이야기 글은 창에 쓰지 말 것, 사용자. 이야기 = 주인공 혼잣말 + 초원 어르신이 샘으로 뛰어드는 1회 컷씬 #223: NpcData `springLeapAfter`·`springLeapLines`, 규칙 `SpringLeap`, 세이브 `WorldState.events` — 한 번만 일어난 일 목록). 갈 곳 = 이미 본 샘(탐험 기록 — 세이브 칸 없음) + 정식판, 첫 보스(서고) 뒤에만 (#232 `SpringWarp.IsOpen`). 미리 열리는 샘 = FieldArea `springOpenedByBossOf` (#314 사용자: 깊은 동굴 = 말줄임덩굴을 이기면 가 본 적 없어도 — `SpringWarp.CanReach`, 깊은 동굴만). 보스를 이긴 뒤 [돌아가기] 갈 곳 = FieldArea `returnAfterBoss` (서고 → 초원 #232). 샘은 지역마다 하나, 문·다리 밖 쉼터에 (SpringWarpTests). 새 지역은 FieldArea `storyOrder` 필수 (`SampleDataBuilder.SetStoryOrder`). 게임 안에서는 '샘'이라고만 — '이정표'는 큰 지역 안의 빠른 이동, 따로 (사용자)
   - 맵 글자 'L' = 사전 받침대: 보스가 있는 맵마다 쉼터에 하나, FieldArea `dictionaryName` 필수 (BossDictionaryTests). 하루 한 번 읽기 = `BossDictionary`
   - 맵 글자 'G' = 보스 방 문, 'K' = 열쇠 받침대 (#76): 보스가 있는 맵마다 G 한 덩어리(가운데 칸에 이름표)·K 하나 + FieldArea `bossKey`(종류 Key)·`bossGateWords`(40).
     열쇠 + 그 단어장 단어 N개 발견 → [확인]으로 열림 (규칙 `BossGate`, 세이브 `WorldState.openedGates`). 열면 열쇠는 소지품에서 사라짐 (#147 — 받침대는 `BossGate.KeyTaken`, 예전 세이브는 불러올 때 `DiscardUsedKey`). 열쇠는 문 밖, 보스는 문 안에서만 닿아야 함 (BossGateDataTests). 반딧돌 문 (#233, 동굴): K가 없고 반딧돌 I가 있으면 다 밝히는 순간 열림 (`BossGate.OpensWithStones`, 카메라 연출 `FieldScreen.OpenStoneGate`). 보스 그림 크기 = BossEncounter `fieldSize`(칸, #233) — 그림에 보이는 몸 전체가 막히고 몸 어느 칸 옆에서든 [확인] = 보스 (`BossBody`, 투명한 테두리·벽·출입구는 뺌 #267). 보스 기믹 = MonsterSpecies `gimmick`(`BossGimmick` — 번호로 저장, 새 기믹은 맨 뒤)·`gimmickHint`(패배 조언) — 까먹대왕 Forget(문제마다 크리티컬 시간이 지나면 정답 버튼이 사라짐, `BattleScreen` RunQuiz, #236) · 헷갈너구리 Shuffle(보기 버튼이 2초마다 자리를 섞음, 직전에 흔들림 — `BattleScreen.ShuffleChoices`, #238) · 말줄임덩굴 Overgrow(매 차례 덩굴이 없으면 양옆에 MonsterSpecies `minion`·`minionLevel` 둘 — `BattleEngine.GrowMinions`, 사건 MinionsGrown, 카드 `BattleScreen.PlaceMinion`, `BattleUnit.IsSummoned` = 보상 없음·보스가 쓰러지면 시듦 #246. 덩굴 한 대 약 60 = 공격력 120·위력 90 #294 사용자 '평타 60' — 광역 ×1.5로 한 번에 쓸어야 함) · 빈칸두꺼비 Blank(싸우는 동안 늘 `BattleEngine.WordsBlanked` → 문제 단어 25% 빈칸 `WordBlanks`, 답하면 채워 보여 줌 `ShowFilledWords` #245 · `shieldBonusDamage` 40 = 보호막이 있는 쪽에 피해 더, 사건 Damage.ShieldBonus #239. 보호막을 깨는 `shattersShields`·`ShieldShattered`는 3장 사막용으로 남김 — 사용자) · 파묻두더지 Burrow(#310 — `BattleScreen.Burrow`: SkillData `burrows` = 한 차례 땅속(`IsHidden` — 단일 공격이 안 닿음) → 땅굴 공격 → 구멍에서 `minion`(양옆 칸까지) · 반딧돌을 다 밝혔으면 처음·땅굴에서 나올 때 눈부심(아무나 할퀴기 `BasicAttack`, 자기 편·자신 포함) → 적응 / 다 안 밝혔으면 `BeginBattle(arenaDark)` → 아군 한 명 공격이 아무나에게(사건 Groping) · SkillData `throwsDirt` = 화면 흙 얼룩(다음 문제에서 단어 하나에 답할 때까지 그대로, 답하면 0.6초에 사라짐 #323 사용자). 어둠은 다른 보스엔 영향 없음) · 갉아먹지네 Chase(#324 — 턴제 전투 대신 광차 추격, 위 광산). 이긴 보스 자리엔 보라색 보석이 남음(막힌 칸 — FieldTiles의 Boss는 끝나도 안 열림, 그림 Field/boss_gem.png, `DrawBossGem`, 이름표 '보스의 기억 · 다시 싸우기' #251·#252 — 이야기 = 기억의 결정 #255 — 성유물과 같은 그림은 쓰지 말 것) — 옆에서 [확인] = 다시 싸우기(경험치·골드만, `FieldScreen.OfferRematch` #236), 부딪히면 승리 뒤 글을 다시 — 그 지역에 들어와 한 번만, 다른 지역에 다녀오면 또 (#288 사용자: 여운 글이 너무 잦음, `bossAfterLineSaidIn`). 후기 (#252·#254): FieldArea `asksReviewAfterBoss`(동굴) → 그 보스를 이긴 뒤 세이브마다 한 번 애플 기본 창(`ReviewPrompt.NativeRequest`, 돌아가기 묻기가 끝난 뒤 `AskForReview`) + 설정 [후기 남기기] = 스토어 링크 — 앱이 직접 만든 후기 요청 창은 쓰지 말 것(애플 규정 5.6.1), 보상도 붙이지 말 것. 인물 선물 = NpcData `giftItem`·`giftLines`(가까이 오면 한 번, #236 서고 사서)
   - 맵 글자 ':' = 잔디(걸을 수 있고 조우 없음). 출입구 연결(AreaExit)의 openedByBossOf = 그 지역 보스를 물리쳐야 열림 →
     보스를 이기면 FieldScreen이 카메라로 그 출입구를 보여 주는 연출(GateCutscene). 잠긴 길은 진짜 보스가 열어야 함 (GateDataTests)
   - 맵 원본은 SampleDataBuilder의 MeadowMap·LibraryMap·ForestMap·JungleMap·CaveMap·DeepCaveMap 상수. 이미 있는 에셋은 Create Sample Data가 덮어쓰지 않으므로
     맵을 바꿀 땐 에셋의 map 칸도 같이 고칠 것 (상자 id는 위치 기준이라 상자를 옮기면 새 상자)
   - 조우 방식은 FieldArea `encounterStyle`: Grass(풀숲 확률 조우) / Roaming(보이는 몬스터 — 마른 덤불 ','이 서식지, 발견하면 쫓아옴·부딪히면 전투,
     가까우면 [선제공격] = QTE(기회 슬로모션 → 줄어드는 원 + 이미 본 단어 한 문제), 맞히면 HP 20%. 규칙 `RoamingMonsters`·`Preemptive`, 그림 `FieldRoamerViews`·`PreemptView`, #73~75. 정글부터 — 1.1).
     Roaming 지역도 풀숲 ','을 밟으면 확률 조우 (#123) — 단 보이는 몬스터가 나를 발견·쫓는 중(`RoamingMonsters.HuntingPlayer`, 동굴은 거품 중도)엔 없음,
     전투가 끝나면 2초 동안 새로 알아채지 않음 (`RoamingMonsters.Calm`, `RoamingRules.CalmSeconds`).
     FieldArea `waterEncounters`가 있으면 뗏목이 다니는 강에도 물에 사는 몬스터(`Roamer.Aquatic`, 정글의 흉내문어 #81). 첫 선제공격 기회엔 `PauseTutorial` 설명(#79).
     나루터가 없는 맵(동굴)이면 waterEncounters = 웅덩이에 숨는 몬스터(`Roamer.Lurker`, 먹물도롱뇽 #113): 이어진 물 덩어리마다 1~2마리 숨어 있다가(안 보임)
     2칸 안에 오면 거품(Surfacing 0.8초) → 옆 땅으로 튀어나와 쫓음 → 놓치면 웅덩이로 돌아가 다시 숨음 (RoamingRules Lurk*)
   - 정글 맵 글자 (#80, 1.1): '>' '<' '^' 'v' 얕은 강(걸을 수 있음, 물살 방향으로 걸으면 빨라짐 — `FieldMap.StreamDirection/IsWithStream`) ·
     'J' 나루터(여기서 깊은 강 쪽으로 가면 뗏목 — `FieldWalker.Rafting`, 뗏목이 다니는 물 = 나루터에 이어진 물 `FieldMap.IsRaftWater`, 세이브 `WorldState.Rafting`.
     #121부터 2×2 나무 부두(뭍 한 줄 + 물 쪽 한 줄): 그림 Jungle_Dock_auto(물 쪽만 말뚝), 이름표·묶인 뗏목은 부두마다 하나 `FieldMap.DockGroup`·`MooringSpots`) ·
     'Y' 레버 → 가장 가까운 'H' 덩굴 다리가 놓임(`FieldMap.BridgeOf`, 규칙 `Levers`, 세이브 pulledLevers) · 물살 어귀 (#235): 뗏목으로 뗏목 물에 흘러드는 얕은 강을 3칸까지 거슬러 갔다가 밀려남 (규칙 `RaftCurrent`, `FieldWalker.Drift`, 화면 `FieldScreen.Jungle` UpdateRaftCurrent) · 'U' 유적 돌벽 · ';' 유적 바닥 ·
     'T' 단어 석판(세이브 solvedTablets) · 'A' 유적 제단(FieldArea `shrineCompanion` + `shrineWords` 60, 규칙 `Ruins`) ·
     'O' 동굴 입구 = 출입구(#115 — 'D'와 같이 Door·출입구 번호에 들어가고 그림만 3×3 동굴 `FieldMap.IsCaveMouth` · `FieldArt.CaveMouthProp`).
     정글 칸은 정글 테마에서만 (`FieldTiles` 표의 테마 칸 = `FieldThemes.Supports` — 다른 테마에 쓰려면 거기에 더하고 그림을 만듦). 칸 상태(끝난 모습·지나갈 수 있음)는 `CellState`,
     도달 검사(모든 상자·출입구)는 걷기 + 뗏목 `FieldReach.Flood`. 칸보다 큰 그림(석상·동굴)은 `FieldArt.Prop`(Tiles/{테마}_{종류}_prop.png).
     'Q' 꾸밈(#86, 막힘): 종류는 둘레로 정함 `FieldDecor.Variant` (그림 Tiles/{테마}_Decor_{종류}.png, 1×2는 _prop), 막지 않는 흩뿌림은 `FieldScatter`(Tiles/{테마}_Scatter_{바닥}_n.png).
     정글 맵 원본 = Tools/jungle_map.py (마지막에 widen_maps.widen을 나무만 걷게 해서 한 칸 통로를 넓힘) → Builds/maps/JungleMap.txt를 상수·에셋에 옮김
     → #121 `Tools/widen_river.py`로 큰 강을 넓히고(72 → 79칸) 나루터를 2×2 부두로 (한 번만 — 맵을 처음부터 다시 만들면 이 단계도 다시)
   - 동굴 (#112, 1.2 — GDD 9-7): 테마 `FieldTheme.Cave` = 어두운 지역 (`FieldDarkness.IsDark` = 테마 표 `ThemeLooks.Dark`). 맵 글자 'I' = 글자 반딧돌(규칙 `GlowStones`, 세이브 `WorldState.litStones`),
     동굴 칸 = 기본 칸 + 레버·덩굴 다리·꾸밈·반딧돌 (`FieldTiles` 표). 빛 규칙 `CaveLight`·`DarknessMap`(순수): 주인공 3.5칸 + 동료 횃불 1칸 · 밝힌 반딧돌 6칸 ·
     쉼터 물건(샘·가게·제단·사전) 4칸 · 출입구 2.5칸 · 지나간 곳 Memory. 그리기 `FieldDarkness`(칸마다 2×2픽셀 한 장, 주인공 빛이 1/4칸 움직일 때만 다시 칠함, 알파 1 —
     Linear라 0.97만 돼도 바닥이 비침). 빛 밖 몬스터는 빨간 눈만 (`FieldRoamerViews.UpdateEyes` — 사용자: 적의 눈은 모두 빨간색), 꺼진 반딧돌은 희미하게 깜빡(`FieldScreen.Cave`).
     반딧돌 [확인] = `GlowStoneQuizView`(Figma #111) + `TabletQuiz(provider, 1, EnglishToMeaning)` — 석판과 같은 규칙(틀려도 벌점 없음), 밝히면 빛이 퍼지고(`FieldDarkness.Grow`)
     모두 밝히면 동굴 전체가 은은하게(`CaveLight.AllLitGlow`) + FieldArea `glowStoneRelic`(동굴 = 반딧돌 등잔, `GlowStones.ClaimAllLitReward`).
     목표 한 줄은 열쇠를 찾기 전까지 `ObjectiveKind.LightStones` (별 없음). 동굴 지역 = cave.asset (#115, 정글 출입구 0번 ↔ 동굴 출입구 0번)
     그림 = import_ninja_art.py `build_cave` (Cave_Wall_auto = 바위 윗면 + 밝은 테 + 절벽면), 시안 = Tools/cave_mockup.py
   - 숲 이정표 미로 (#279, 1.4 — GDD 9-15): 숲 72×44 (예전 36칸을 **오른쪽으로만** 넓힘 — 맵 좌표가 아래·왼쪽 기준이라 위·오른쪽으로 넓혀야 상자 id·탐험 기록이 그대로).
     맵 글자 'X' 이정표 → [확인] = 뒤섞인 철자 문제(`SpellingQuiz`·`SignpostQuiz`, 화면 `SignpostQuizView` Figma #279) · 'M' 헷갈 안개(가장 가까운 이정표가 맡음 `FieldMap.HazeOf` — 바로잡으면 걷힘) ·
     'W' 맴도는 안개(가짜 길). 부딪히면 맴돌다 제자리 (`FieldScreen.Forest`). 이정표·석판·반딧돌의 단어 = `FieldScreen.PuzzleWords`(같이 쓰는 한 바퀴 — 문제마다 새 TrainingQuizProvider를 만들면 같은 단어가 또 나옴 #290). 규칙 `Signposts`, 세이브 `WorldState.fixedSignposts`. 열쇠는 미로 끝(#292부터 이정표를 모두 바로잡으면 드러나는 북쪽 열쇠 공터) → 목표 `ObjectiveKind.FixSignposts`. 보스 방 문은 열쇠 + 이정표 5개 모두(⑤ 지름길까지) + 단어 40 (`BossGate` NeedSignposts #291 사용자: 숲 보스 뒤 '이정표를 되찾아 고맙다'와 맞게).
     맵 원본 = `python Tools/forest_map.py [--apply]`, 에셋 = Create Sample Data의 `UpgradeForestMaze`(상자는 위치로 옮겨 담음), 그림 = `Tools/make_signpost_art.py`
   - **비밀 공터 둘 · 황금 너구리** (#292 사용자 — GDD 9-17, 콘텐츠를 한 번에 소비하지 않게 따로): 둘 다 가짜 길 'W'와 똑같이 보이는 숨은 안개(부딪히면 맴돎).
     ① 'V' = 이정표를 **모두** 바로잡으면 걷힘(`Signposts.AllFixed`, 마지막 이정표 뒤 카메라 연출 `FieldScreen.RevealSecretPath`) → 예전 숲 북쪽 **열쇠 공터**(1.3 열쇠 자리의 위 — 보스 방 열쇠 K가 미로 끝에서 이리로).
     ② 'Z' = 숲 보스를 이긴 뒤 가까이(4칸) 가면 한 번 스르르 걷힘(WorldState 이벤트 `boss_haze:{areaId}`, `Signposts.BossHazeDue`, `FieldScreen.RevealBossHaze` — 보스 직후 연출로 알려 주지 않음, 숲에선 비밀이고 귀띔은 동굴 보스 뒤 광부 말) →
     오른쪽 끝 세 번째 출입구 ↔ 지역 `secret_forest`(areaId — 출시 뒤 바꾸지 말 것, 왼쪽 끝으로 들어옴, '나무로 둘러싸인 넓은 공터' 32×30, 몬스터 없음, 샘 하나, 정식판, storyOrder 6). 같은 테마 출입구도 길 + 빛 (`FieldArt.ExitGlow`).
     황금 너구리 = FieldArea `goldRaccoonSpots`(맵 좌표, 차례대로)·`goldRaccoonGold`(100·150·200·1000 — 사용자), 규칙 `GoldRaccoon`(하루 한 번 = 현지 날짜, 세이브 칸 `goldRaccoonDay`·`goldRaccoonCaught` — 중간에 나가면 다음 자리부터),
     화면 `FieldScreen.GoldRaccoon`: 들어오면 0.5초 뒤 앞에서 춤 → 다음 자리로 도망(카메라가 따라감) → 옆에서 [잡기](너구리 옆이면 [확인] 글자가 바뀜) = 동전 '띠링' + 골드 → 또 춤·도망 ×3 → 마지막 = 동전 파바바박 + 춤추며 사라짐. **너구리는 말하지 않음**(말풍선 없음, 사용자).
     그림 = 팩 GoldRacoon 시트·Coin2 → Field/gold_raccoon·coin_spin (`import_ninja_art.py` FIELD_EXTRAS), 안개 = make_signpost_art.py. 맵 원본 = `forest_map.py`·`secret_forest_map.py [--apply]`(너구리 자리도). 테스터 메뉴 '비밀의 숲'으로 건너뛰면 너구리를 처음부터
   - **깊은 동굴** (#310 사용자, 1.5 — GDD 9-18, 이야기 `Docs/GameStory/깊은동굴_시놉시스.md`): 지역 `deep_cave`(areaId — 출시 뒤 바꾸지 말 것) 48×76 동굴 테마, storyOrder 6.
     입구 = 동굴 맵 맨 위 'D'(말줄임덩굴을 이기면 열림) — 동굴 출입구 번호가 밀려 정글 0 ↔ 동굴 **1**, 동굴 0 ↔ 깊은 동굴 0. 같은 테마 출입구도 특수 그림 Tiles/{테마}_Door_{테마} (`FieldArt.ForDoor`, 돌계단 = Cave_Door_Cave).
     맵 글자: '=' 돌계단 · 'R' 첫 기록([확인] = FieldArea `records` 한 줄, 맵 순서 — 글은 시놉시스 그대로) · '%' 갈라진 틈(이어진 덩어리 = 하나, 규칙 `PickCracks`, 세이브 = WorldState 이벤트 `crack:{id}`) ·
     '*' 빛의 틈(1.5엔 막힘 — 걸음 거리로 퍼지는 따뜻한 빛 `CaveLight.CrackLights`, 2.0에 사막 출입구 — **옛말 화석이 틈을 엶** #314 사용자, 1.5엔 화석을 가지면 혼잣말 '화석이 희미하게 떨린다…' `PickCracks.FossilStirs`). 곡괭이질 = FieldArea `crackTool`(기술문서 곡괭이질 — **가지고만 있어도**, 무너진 갱도 상자) →
     선제공격과 같은 QTE(`PreemptView` + `PreemptLook` 글·소리 바꾸기) 한 문제씩, 맞히면 '깡', 연속 깡 3번 = 벌어짐 · 한 번이라도 틀리면 '팅' 하고 끝 → 다시 하면 처음부터 (#321 사용자, `PickaxeDig.Failed`, 화면 `FieldScreen.DeepCave`). 열쇠 K는 틈 안 (DeepCaveDataTests).
     **2.0에선 깊은 동굴 보스 뒤 '시작 지점으로 돌아갈까요?'를 없앰** (#321 사용자 — 그대로 있어야 빛의 틈 → 사막으로 이어짐, GDD 9-18)
     맵 원본 = `python Tools/deep_cave_map.py` → Builds/maps/DeepCaveMap.txt → 상수, 그림 = `python Tools/make_deep_cave_art.py`. 보스 파묻두더지 = 기믹 Burrow (아래 보스 기믹) ·
     무너진 갱도 꾸밈 (#324 — 광산처럼): 'j' 낡은 레일(걸음 — 이웃 레일·광차로 모양 `FieldAutotile`, 변형 끊김·녹) · 'm' 광차(막힘 — 바닥은 레일, 광차는 `FieldArt.Prop`) · 'o' 돌무더기 · 'b' 나무 버팀목 · 'w' 넘어진 광차 (막힘, 동굴 테마).
     그림 = `python Tools/make_mine_art.py`(레일은 코드, 소품 = Tools/MineArt PixelLab 16px + 진한 테두리). 갱도 오른쪽 끝 'e' = 광산으로 내려가는 도르래 승강기 (아래 광산) ·
     보상 성유물 옛말 화석 `relic_fossil` (#312 — 두더지가 파다 캐낸 보물, 적 하나 공격 46 → 64, 그림 = `python Tools/make_fossil_relic.py` 손으로 찍은 16px)
   - **광산** (#324 사용자, 1.5 — GDD 9-19, 이야기 `Docs/GameStory/광산_시놉시스.md`): 지역 `mine`(areaId — 출시 뒤 바꾸지 말 것) 56×72 동굴 테마, storyOrder 7(비밀의 숲 8), 정식판.
     입구 = 깊은 동굴 갱도 오른쪽 끝 'e' 도르래 승강기 — 출입구 번호에 들어가지만 막힌 칸이라 옆에서 [확인] (`FieldScreen.Mine` UseLift, 도착 = `MineLift.ArrivalCell` 승강기 바로 앞).
     파묻두더지를 이기기 전엔 '도르래가 꿈쩍도 안 한다…'(openedByBossOf), 이긴 뒤 '내려가볼까?' → 어두워짐 → 내려가는 연출 `LiftCutsceneView`(흙·돌 벽이 올라가고 양옆 횃불이 짝지어 켜짐, 내려갈 때만 = `MineLift.GoesDown` storyOrder) → 광산. 올라갈 땐 '올라가볼까?'만.
     도르래가 실제로 돎 (#326 사용자): 바퀴가 시계 반대로 돌고 왼쪽 줄 내려감·오른쪽 줄 올라감 = `LiftArt`(Field/lift_turn 6장, 0번 = 칸 그림 — 올라갈 땐 거꾸로) — 탈 때 1초 돌다 어두워짐 · 도착하면 그곳 바퀴가 천천히 멈춤 · 연출에서도 (`FieldScreen.Mine` TurnLiftWheel) · 파묻두더지를 이긴 뒤 길 열림 카메라 연출에서도 돌다 멈춤 (#334 `WakeLiftWheel`) · 내려가는 연출의 위 밧줄 = 꼬인 줄 무늬가 벽과 같은 빠르기로 위로 흐름 (#334 사용자, `LiftCutsceneView` RopeTexture). 승강기 이름표는 그림 꼭대기(`NameTagTop`)
     깊은 동굴 출입구: 0 = 동굴 · 1 = 광산 승강기. 맵 글자: 's' 레일역(막힘, 옆에서 [확인] = 광차로 'r' 레일을 따라 끝 역까지 `MineRails`, 지나간 곳은 탐험 기록) · 'c' 보스 추격 레일역(이기기 전엔 '…이 광차로 도망쳐야겠어',
     끝 역 → 보스 방 쪽은 이기기 전엔 못 탐 `MineRails.CanRide` — 도달 검사 `FieldReach.Flood(chaseOpen)`도 같음) · 'r' 달리는 레일 · '_' 낭떠러지 · '&' 큰 바위 더미(붙은 덩어리 = 하나, 세이브 = WorldState 이벤트 `boulder:{id}`, `Boulders`) ·
     't' 벽 횃불(탐험 기록에 들어오면 켜짐 '화르륵' — 세이브 칸 없음 `Torches`, 그림 Field/torch_lit·off `FieldTorch`, 빛 `CaveLight.TorchRadius`).
     **단어마이트** = 기술문서 `skilldoc_wordmite`(첫 상자 — 승강장 가까이) = FieldArea `blastTool`(광산·깊은 동굴, **가지고만 있어도**): 바위 더미·갈라진 틈 [확인] → '단어마이트를 써 볼까?' → 선제공격 QTE 한 문제(`PreemptLook` '펑!'/'피식…') —
     맞히면 덩어리가 한 번에 날아감(틈은 곡괭이 세 번 대신 한 번), 틀리면 불발 → 다시 [확인] (#324 사용자 '한 문제로 펑'). 배우면 전투 광역 기술 '단어마이트'(SkillFx.Blast). 열쇠 K는 바위 더미 뒤 (MineDataTests). 보스 방 문 = 자물쇠 'G' 1줄(바깥) + 문 안 바위 더미 2줄 — 열쇠로 열고 단어마이트로도 터뜨려야 보스 방 · 승강장 방 바로 아래 바위 더미 = 아래 굴 서쪽 길로 가는 지름길 (#335 사용자) — 아래에서만 터짐, 위에선 '반대쪽에서라면' 귀띔 (#336 사용자: FieldArea `oneWayBoulders` · `Boulders.CanBlastFrom` — 맵에서 옮기면 `SampleDataBuilder.MineShortcutBoulder`도).
     **보스 갉아먹지네 = 기믹 Chase** (#324 사용자 '추격이 곧 보스전' — 턴제 전투 없음, `FieldScreen.MineChase`): 낱말석 더미 옆 [확인] → 등장(#346 아래) → 주인공 자취를 쫓아옴(걷기보다 조금 느림) →
     보스 방 아래 'c' 옆에 닿으면 저절로 광차 → 레일 추격 `ChaseRun`(광차 6 · 지네 7칸/초, 출발 거리 6, 몇 초마다 한 문제 — 맞히면 천장이 무너져 1.4초 막힘 / 틀리면 2.5칸 바짝, 끝 역 3칸 앞부터는 문제 없음) →
     끝 역 = 1페이즈 끝 → **2·3페이즈 = 더 깊은 갱도** (#327 사용자 '추격 3배': '휴.. 따돌린 것 같아' → '쿠오..!!!' → '무슨소리지?' → 바닥이 꺼져 떨어짐 — 규칙 `Game/DeepChase.cs` `DeepChase`·`DeepTunnel`(맵 186×13 글자, 광산 맵과 따로 TunnelOrigin 아래에 그림 — #328 사용자 '눈이 바쁨': 해야 할 일(문제·[선로 바꾸기]·낙석·땅속·폭탄)끼리 `MinCalmCells` 14칸(2초) 넘게, DeepChaseTests가 검사), 화면 `FieldScreen.DeepChase`):
     2페이즈 = 벽을 뚫고 바로 뒤까지 + 갈림길(위 레일 끊김 → [선로 바꾸기] = **[확인] 자리 그대로** 글자·금빛 고리만 바뀜, 꼭 눌러야 함 — 안 누르면 떨어짐) · 3페이즈 = 낙석(맞히면 빨라져 피함) · 땅속 앞지르기(지네가 땅속으로 → 앞쪽 땅이 불룩 → [선로 바꾸기]로 피함) · 폭탄 3개(문제 3개를 맞혀 하나씩 불붙임 → 펑 셋 = 갱도가 무너져 승리).
     대사는 사용자 글 그대로(아라 줄 '폭탄을 여러개 써볼까?' = 동료, 없으면 주인공). 2·3페이즈에서 잡히면 **그 페이즈 처음부터**(본 대사는 건너뜀), 1페이즈는 예전처럼 보스 방. 폭탄으로 이기면 보상 글 → 사다리 (#328 사용자 글 그대로: '근데 어떻게 올라가지?' → '저기봐 사다리가 있어!'(동료, 없으면 주인공) → '올라가보자' → 막다른 곳 `LadderX` 사다리를 타고 올라감 `ClimbOutOfTunnel`) → 1페이즈 끝 역 옆 구멍에서 올라옴(`RiseFromLadder`, 그림 Field/mine_ladder·mine_ladder_top) → '휴 다행이다' → `WinBoss`.
     광차 타기 (#328 사용자: 광차 밑에 있는 것처럼 보임): `RidingCart`(MineViews — SortingGroup: 광차 뒤 → 타는 사람 윗부분만 잘라 `Top` → 광차 앞 테두리 `FrontOf`), 동료가 있으면 광차 두 대를 이어 붙임(뒤 광차 = 동료 `SetMate`)
     지네 = 마디가 길에 따라 이어지는 몸 `ChaseCentipede`(UI `ChaseViews.cs`, 그림 = `python Tools/make_centipede_art.py` → Field/centipede_body.png 몸 96px·centipede_parts.png 땅 24px — #341에서 타일과 같은 점 크기로 크고 사납게 새로) — 한 장 그림은 도감용, 보스 방에서 자는 모습(#328)은 #346에서 없앰, 보스전 화면 어둡게 `ChaseGloom`(광산 0.75 · 깊은 갱도 0.85).
     소리: 단어마이트 '불붙일까?' 동안 도화선 '치이익' `Sfx.FuseHiss`(반복 `Sound.PlayLoop`/`StopLoop` — 후보 A) → 맞히면 '펑' `Sfx.WordmiteBang`(후보 B #328, 필드·추격 — 전투 기술 SkillBlast는 그대로).
     #328 소리: 광차 구르는 소리 `Sfx.CartRoll`(#334 사용자 '너무 작아' → 폰 대역 +8dB, 광산 음악보다 3dB 큼 → #338 '더' = 리미터 +5dB + 재생 음량 효과음 × `Sound.RollingBoost` 1.5 — #344 사용자 '지금이 좋아' 확정 · 반복 — 도화선과 다른 채널 `Sound.PlayRolling`/`StopRolling`, 문제 창이 열리면 멈춤) · 펑 뒤 천장 무너짐 '쿠구구구' `CaveIn` · 선로 바꾸기 `RailSwitch` · 떨어짐 `FallWhoosh` · 광차 멈춤 `CartStop` · 사다리 `LadderStep` · 지네 다리 `CentipedeSkitter`(가까우면)
     #330 사용자 '현장감·쿠구구구가 안 들림·전투 브금 따로': 지네 큰 포효 '쿠오..!!!' `CentipedeRoar`(깨어남·페이즈가 바뀔 때만) · 짧은 으르렁 `CentipedeGrowl`(틀림·잡힘·땅속) · `CaveIn` = CC0 실제 녹음 (make_skill_sfx.py `ROAR` = Builds/music_pilot/roar, 깃 밖 — 폰 스피커는 200Hz 아래를 못 내니 가운데 소리가 있는 녹음으로) ·
     이 셋이 나는 동안 음악을 절반으로 `Sound.DucksMusic` · 추격 곡 = `Music.BossChase`(#341 사용자 '너무 유치한 소리야' → AI 8비트 곡을 뺌 → **#345 사용자가 고른 메탈 밴드** CC0 'Boss Battle #9 Metal'(nene), 다듬기 숫자는 고를 때 들은 그대로 `python Tools/make_chase_music.py` → Audio/Music/bosschase.ogg, 깃에 있음 — **Licensed에 예전 bosschase.wav가 있으면 그게 먼저 나니 지울 것**, AudioArtTests가 검사)
     끝 역 = 따돌림 = 승리(보상은 전투와 같은 셈 `BattleRewardCalculator`, 보석·성유물 `relic_word_ore` 낱말 원석·사전·돌아가기 = `WinBoss` — 전투 승리와 같은 함수) / 잡히면 벌점 없이 보스 방에서 바로 다시 (사용자). 다시 싸우기도 추격(경험치·골드만).
     화면 아래(알림 밑·스틱 위) 거리 막대 '…와의 거리'. 숫자를 바꾸면 EditMode MineRulesTests·DeepChaseTests · PlayMode MineScreenTests 확인.
     **지네를 무섭게** (#341 사용자 '너무 만만해보이네 · 벽도 막 타고 · 진짜 공포스럽게 다가오면'): **보이는 움직임만** 바꿈 — 거리·문제·잡힘 규칙(ChaseRun·DeepChase)은 그대로라 난이도가 안 바뀜.
     규칙 `Game/ChaseProwl`(순수: 화면 거리 `SeenGap` · 멈칫하다 확 `Surge` · 문제를 푸는 동안 스르르 `Creep` · 벽 타기 = 광산 레일 `Weave`·깊은 갱도 `Runs`(끊긴 레일은 벽으로 건넘) · 가까움 `Dread`), 화면 `FieldScreen.ChaseProwl`:
     문제 창이 열려 있는 동안 지네가 다가오며 몸을 일으킴(`Loom`) → 맞히면 물러남(`RetreatTo`) / 틀리면 그대로 덮침 · 빛 밖에선 윤곽과 빨간 눈만(`Light`) · 벽에서 돌 부스러기·발톱 자국 · 화면 가장자리가 검붉게 + 심장박동 `ChaseDread` ·
     처음 나타날 때 얼굴이 덮치며 포효(`CentipedeFace.Rise` — 순서는 아래 #346) · 잡힐 때 = 얼굴이 확 + 턱 '콱'(`Bite`). 얼굴 그림 = `python Tools/make_centipede_face.py`
     (#342 사용자가 고름: 사람 얼굴 같은 건 흉측 → **무섭기보다 멋있게** — 후보 A 투구 무사의 넓은 얼굴 + 후보 B의 입(톱니 집게·작은 턱판), 살짝 아래에서 올려다봄, 배 없이 얼굴·턱만(배 자리는 검게), 뿔은 위로 서서 끝이 보는 쪽으로 굽음. 게임 에셋처럼 점이 굵게 가로 72점·13색 — 정교하게 다시 그리지 말 것).
     레일 추격 카메라 14칸(예전 11 — 지네가 화면 밖이었음). 소리 Heartbeat·CentipedeHiss·CentipedeBite. 크기를 정해 내는 소리 = `Sound.PlaySoft` (`Sound.Play`의 둘째 값은 음높이). 숫자를 바꾸면 EditMode ChaseProwlTests.
     **떨어짐·괴성** (#352 사용자 '떨어지는 걸 안 보여줘서 죽은 줄 모름 · 잡혔을 때 괴물 소리가 안 남'): 갈림길을 놓치면 `FallIntoPit` = 레일 끝을 미끄러져 넘음 → 허공에서 '으아아아아!!' → 돌며 작고 어둡게(`RidingCart.Tumble`, 되돌리기 `StandUp`) → 아래에서 '쿵'.
     잡히면 음악이 뚝(`Sound.Hush`) → 0.4초 정적 → 얼굴이 덮치는 **그 순간** `Sfx.CentipedeScreech`(`CentipedeFace.Bite`) → 턱 '콱'. 잡힐 때 으르렁(CentipedeGrowl)은 뺌 — 얼굴보다 먼저 나서 놀람이 사라졌음. 달리는 광차의 자리는 `CartBottom(cart)` — `cart.transform.position`은 늘 맵 원점이라 쓰지 말 것
     **지네의 최후 시네마틱** (#357 사용자 '폭발을 뒤로하고 광차로 탈출하며 지네 죽는 거 — 이게 없어서 밋밋했음'): 폭탄 셋을 다 붙이면 `FieldScreen.DeepWin` → `BlastCinematicView`(9.3초, [건너뛰기]·뒤로가기, 소리 표) →
     검게 끝나고 필드의 무너진 갱도로. 그림 = `BlastPainter`(순수 계산 135×300 도트 한 장 — 도화선 → 탈출 → 최후(불티 + 영어 글자) → 탈출 성공, 시각 상수도 여기). 영상 파일이 아니라 고른 주인공 모습·동료가 그대로 나옴.
     다시 싸우기에서도 나옴. 그래픽카드 없이도 그려지니 고칠 땐 배치로 장면을 뽑아 볼 것 (작업메모). 폭발 소리 `Sfx.TunnelBlast` — 펑 셋의 때는 `BlastPainter.Bangs`와 같이 바꿀 것
     피·잔인한 그림은 넣지 말 것 (어린 사용자도 있음 — 심사 때 나이 등급 '공포' 문항 확인)
     **등장을 감추기** (#346 사용자 '지네가 처음부터 보이니까 별로 안 무서워 — 처음에는 가리고 등장씬 뒤에 도망'): 화면 `FieldScreen.BossEntrance`, 규칙 `Field/BossRoom`(방 = 문·바위를 넘지 않고 닿는 곳 · 안쪽 횃불 · 뚫고 나올 벽 · 발톱 자국 벽) · `Game/Mine.cs` `BossReveal`.
     보스 방엔 지네가 없고 갉아 먹다 만 낱말석 더미(Field/gnawed_ore, BossEncounter fieldSize 3×2)뿐 — 들어서면 안쪽 횃불 하나가 켜짐·가끔 돌가루. 보스 이름은 처음 나타날 때까지 '???'(이름표·지도·목표 — **보스 이름을 화면에 쓸 땐 `BossReveal.NameOf`**, 만나기 전에 읽는 글에 '지네'를 쓰지 말 것 — MineDataTests).
     [확인] → 음악 뚝 → '이빨 자국…?' → 머리 위 '사각…' → 횃불이 꺼짐(`Blackout`) → 빨간 눈만 뜬 채 대사 → 얼굴 → 벽을 뚫고 온몸이 처음 나옴(`ChaseProwl.EntrancePath`) + 추격 곡. 주인공은 늘 더미 바로 아래에서, 거리 `EntranceGap` 3.9(예전과 같음)로 달아나기 시작.
     처음 한 번 = WorldState 이벤트 `boss_seen:{areaId}`(출시 뒤 바꾸지 말 것), 잡혀서 다시·다시 싸우기는 포효 → 벽만. 낌새 장면(#339)도 검은 윤곽과 눈만
     **지네 낌새** (#339 사용자 '뜬금없이 지네가 나오나? → 추천대로 + 지네가 사사삭 지나가는 연출'): 맵 'R' = 광부의 기록 둘 (깊은 동굴 첫 기록과 같은 칸 — FieldArea `records` 맵 순서 + `recordName` '광부의 기록'·`recordIntro` 앞말) ·
     늙은 광부 두더지 뒤 말 '…아래서 뭔가가 돌을 갉아 먹는다고…' · 보스 낌새 = FieldArea `bossOmenTrigger`·`bossOmenPath`(맵 좌표 꺾은선 — 처음·끝은 벽 속) → 규칙 `BossOmen`(보스 전, 그 칸(옆 칸까지)에 처음 서면 세이브마다 한 번 = WorldState 이벤트 `boss_omen:{areaId}`),
     화면 `FieldScreen.Mine` PlayBossOmen(마디 지네 `ChaseCentipede` — 벽 속은 흙더미 없이 숨김 `ShowsMound`, 빛 밖은 빨간 눈만, 다리 '사각사각' → '…방금 뭐가 지나갔지?!'). 광산 = 경사 레일 아래 역에서 내리는 칸 (51,26) → 아래 굴을 지나 보스 방 쪽 벽으로.
     맵 = mine_map.py 9b, 글·길 = SampleDataBuilder `MineRecords`·`MineOmenTrigger`·`MineOmenPath` (`SetMineOmens` — 기록이 비어 있을 때만). 글은 Claude 초안 (사용자가 고칠 수 있음)
     몬스터 = 깊은 동굴 몬스터 색 바꾼 센 판 Lv26~29 (`python Tools/make_mine_monsters.py`): 돌림노래박쥐 round_bat · 곡괭이뼈다귀 pick_skeleton · 덮어쓰기거미 overwrite_spider · 웅덩이 녹물도롱뇽 rust_newt.
     맵 원본 = `python Tools/mine_map.py` → Builds/maps/MineMap.txt → SampleDataBuilder `MineMap`, 그림 = `python Tools/make_mine_art.py`(승강기·레일역·레일·낭떠러지·바위 더미·횃불·승강기 연출 그림), 소리 Sfx SkillBlast·BlastFizzle·CartRumble·LiftCreak·TorchIgnite·CentipedeRoar·FuseHiss·WordmiteBang·CartRoll·CaveIn·RailSwitch·FallWhoosh·CartStop·LadderStep·CentipedeSkitter·CentipedeGrowl·CentipedeScreech·TunnelBlast (make_skill_sfx.py — 사용자가 들어 보고 고를 것, `SYNTH` = ffmpeg 합성 잡음 층 #327)
   - 통로는 두 칸 너비 (사용자 요청 #67): 새 맵은 `python Tools/widen_maps.py --only {상수} [--apply]`로 한 칸 통로를 넓힘 (상수·에셋 같이)
6. **네이밍**: PascalCase 클래스/메서드/프로퍼티, camelCase 필드. SO 필드는 `[SerializeField] private` + 읽기 전용 프로퍼티. 클래스명은 영문, 화면 표시명은 한국어 필드(`displayName = "펜촉이"`). 주석은 한국어
7. **Git LFS 사용 중**: 이미지·오디오·영상(mp4, #129)·폰트·네이티브 플러그인. 새 바이너리 타입 추가 시 `.gitattributes` 확인 (새로 클론하면 `git lfs install` 먼저)
8. **입력은 Input System 전용**: EventSystem에 `InputSystemUIInputModule` 사용 (`StandaloneInputModule` 금지).
   뒤로가기 = Escape 키 (`FieldScreen.BackPressed`, 안드로이드 뒤로 버튼·PC Esc) → 새 창(패널)을 만들면 각 화면의 `HandleBack`에 닫기 순서를 추가.
   아이폰은 앱이 스스로 꺼지면 안 됨 → 종료는 `GameManager.CanQuit`일 때만.
   새 기능에 처음 하는 사람용 안내가 필요하면 `TutorialProgress`에 id를 더하고 그 상황에서 `GuideHints.Run` — 글은 한 줄,
   화면을 막지 않고, 손끝(Drag·Tap)·화살표로 보여 주고, 해 보면(DoneWhen) 끝 (GDD 7-1, #61). 전투에 들어가면 `Encounter`가 안내·말풍선을 치우고, 못 끝낸 안내는 전투 뒤 그 상황에서 다시 (#251).
   화면을 멈추는 설명(`PauseTutorial`)은 사용자가 원한 곳만 (지금: 정글 첫 [선제공격] #79 · 처음 시작 환영과 첫 승리 뒤 목표 #124 · 제단 안내 #142 · 가방의 끼우기/기술 넣기 설명 #147 · 주인공 탭 (+숫자) = 성유물 강화 #233 — `PauseTutorial.Tell`/`Run`, 시간을 멈추고 버튼이나 글을 눌러야 넘어감 #145).
   처음 시작 흐름 (#124, `FieldScreen.Prologue`): (입장 영상을 아직 못 봤으면 — 새 게임·하던 세이브 모두 한 번 #131, 본 기록 `TutorialProgress.Intro`(1.2부터 intro_played — #138)는
   튜토리얼 다시 보기로 안 지워짐, 못 열면(`IntroCinematicView.Failed`) 기록 안 함, 설정 > [입장 영상 다시 보기] 필드·타이틀 · 영상 #129 `IntroCinematicView` — Resources/Video/intro.mp4 + 자막표 intro_captions.json,
   `python Tools/build_intro_video.py`가 Flow 컷들을 이어 만듦 — 자막은 스크립트의 CAPTIONS 표(#133 10줄), [건너뛰기]·뒤로가기) → 모습 고르기 → 환영 → 혼잣말 → 깃펜으로 떠오른 이름 → 걷기·달리기 →
   풀숲 가는 길(#133 `ShowWayToGrass`: 카메라가 가장 가까운 풀숲(`FieldReach.PathToNearest`)으로 따라가며 반투명 분신 `FieldGhost`가 잔상을 남기고 걸어 들어감 → 주인공에게 돌아옴) →
   '풀숲으로 가서 몬스터와 싸워 보세요'(알약은 스틱 위 — 주인공을 가리지 않게, 화살표는 목표 한 줄) → 첫 승리 뒤 목표.
   한 번도 싸우지 않은 사람은 풀숲 두 번째 칸에서 반드시 조우 (`FirstFightPending` → `EncounterCounter.GuaranteeWithin`, #133).
   음악: 입장 영상 `Music.Intro` · 캐릭터 고르기 `Music.HeroSelect`(고르면 지역 음악) — #133, 사용자가 찾은 곡은 Licensed 폴더에.
   테스트는 `Configure(..., setup: true, intro: true)`로 켬 (기본 끔 — 실제 씬은 켜짐). 메뉴 빨간 점은 `MenuBadges`, 목표 한 줄은 `Objectives` (유적처럼 보스와 나란한 목표는 둘째 줄 `Objectives.Side` #147)
9. **한국어 조사**: 이름 뒤 조사는 `UiKit.WithJosa(name, "이", "가")`로 (펜촉이가 / 책껍질이, 깃펜기사로 / 백과거북으로)
10. **세로 화면 기준 UI**: 1080×1920 레퍼런스, 한 손 조작, 4지선다 버튼은 화면 하단
11. **UI는 Figma UI 키트를 따른다** (https://www.figma.com/design/UUDRmdKgisU6B59saw5gJr): 프리팹 없이 코드로 만들고 `UiKit` 도우미를 쓴다
    - 색은 `Palette`(Figma 변수와 같은 값), 모서리 `UiKit.RadiusSm/Md/Lg`(8/16/24): `RoundPanel`, `Pill`(양끝 완전 둥글게), `Outline`(테두리)
    - 위아래로 미는 목록(ScrollRect)은 오른쪽에 스크롤 막대 `UiKit.VerticalScrollbar`(Figma 'Scrollbar', 넘칠 때만 보임 — #122 사용자:
      밀 수 있다는 걸 알 수 없음). 목록 칸 오른쪽을 0.945까지로 비우고 막대는 0.955~0.97 (성유물 제단·단어 도감)
    - 글꼴: 제목·숫자·버튼 = Jua(`UiKit.Display`, `MakeButton` 기본), 본문 = Noto Sans KR(`Label`, Bold 지원). `Assets/Resources/UI/Fonts/` (OFL)
    - **단어·뜻·보기처럼 한 줄인 글은 bestFit만 쓰지 말 것** (#287 사용자: 'invoice ·' / '청구서'처럼 이상하게 꺾임 — bestFit은 줄을 바꿔 큰 글자를 먼저 고름):
      `OneLineFit.Apply(label[, 최소 크기])` = 한 줄에 들어가면 글자를 줄여 한 줄, 가장 작게도 안 되면 여러 줄(Wrap) 또는 끝 '...'(Ellipsis — 한 줄 칸이 아래와 겹칠 때).
      보기 버튼의 최소 = `OneLineFit.ReadableMin`(70%). 가로로 늘어선 칩 = `ChipRowFit`(모든 줄 같은 크기). 긴 의학 용어(56자)로 확인 — 화면 테스트 `OneLineTextTests`
    - 아이콘: `UiKit.Icon("gold")`, 아이템은 `UiKit.ItemIcon(item)`. PNG를 `Assets/Resources/UI/Icons/`에 넣으면 `UiAssetImporter`가 스프라이트로 설정
    - 새 화면은 Figma에 먼저 그리고 같은 컴포넌트로 조립. 기호(✓ ▲ ◀ 등)는 Jua에 없을 수 있으니 Noto 글꼴로 (✕는 Noto에도 없음 → ×)
    - 본문 글꼴 Noto는 한자·가나를 뺀 부분 집합 (#93 앱 크기 — 원본 `Tools/FontSource/`, `python Tools/subset_fonts.py`).
      한글 11,172자는 전부 있음. 단어 뜻·코드 문자열에 새 한자·기호를 쓰면 EditMode `FontCoverageTests`가 잡음 → 스크립트 다시 실행 또는 다른 기호로.
      (`font.HasCharacter`는 에디터에서 OS 글꼴까지 찾아 주므로 글꼴 검사에 못 씀 — 테스트는 cmap 표를 직접 읽음)
12. **도트 그림·소리는 Ninja Adventure 팩(CC0)**: `python Tools/import_ninja_art.py` 가 쓸 파일만 골라 복사·가공한다 (원본 팩 경로는 스크립트 안)
    - 적 몬스터: `Assets/Resources/Art/NinjaAdventure/Monsters/{speciesId}.png` → `WordRPG > Data > Link Monster Art`(Create All Scenes에도 포함)가 Sprite 칸에 연결
      (파묻두더지·꼬마두더지는 PixelLab #311 — 팩 보스를 예시로 48px → `Tools/pixel_downscale.py` 40px + 얼굴 손질, import 표에 없음. 전투 카드는 그림 전체를 같은 칸에 맞추므로 캔버스가 작을수록 점이 커 보임 — 보스는 40~62px)
    - 성유물: `Art/NinjaAdventure/Relics/{relicId}.png` (`UiKit.RelicIcon`, RelicData.icon이 비면 사용 — 옛말 화석은 팩에 없어 `Tools/make_fossil_relic.py`가 찍음 #312), 상처약 등 도트 아이템: `Art/NinjaAdventure/Items/{itemId}.png` (특제 상처약·살금살금·호기심 물약은 PixelLab #147 — 팩에 없어 import 표에 안 넣음)
    - 주인공 얼굴: HeroData.portrait가 비면 필드 주인공 정면 (`UiKit.HeroPortrait`)
    - 필드 타일 `FieldArt`(Tiles/{테마}_{종류}[_done].png — 같은 종류 변형 _v1·_v2…가 있으면 칸 위치로 섞음 `FieldDecor.TileVariant` #98, 예: 서고 책장·바랜 종이), 주인공 `PlayerArt`(4방향×걷기 4프레임 시트를 코드로 자름, 달리기 = 걷기 + 점프 행 `GetRun`). 없으면 `PlaceholderArt`
    - `Assets/Resources/Art/` 그림은 가져올 때 16px = 1칸, Point 필터 (`UiAssetImporter`)
    - 소리: `Sound.PlayMusic(Music.X)` / `Sound.Play(Sfx.X)`, 파일 = `Resources/Audio/Music|Sfx/{열거형 소문자}`. 음량은 설정을 따름.
      `UiKit.AddButton`/`MakeButton`은 누르면 딸깍 소리 (`clickSound: false`로 끔). 새 소리를 쓰면 열거형 + 스크립트 표에 같이 추가 (AudioArtTests가 검사). 선제공격 '카칭'(preempt)만 팩에 없어 `Tools/make_preempt_sfx.py`로 합성 (#147 — #177~#185에서 AI·칼 녹음과 비교한 뒤 사용자가 이 소리로 정함 #186).
      기술마다 다른 소리 (#164): 표 `SkillLooks` Sound 칸 → `Sfx.Skill*`, 파일은 `python Tools/make_skill_sfx.py`(팩 소리 겹치기, 표가 스크립트 안). 맞는 순간 재생, 크리티컬이면 크리티컬 소리를 겹침 — 단 아군의 일반(크리티컬 아닌) 타격은 가벼운 '탁' `Sfx.HitLight` 하나 (#238 사용자 A7), 강도 ×N 글자는 '띵' `Sfx.IntensityUp`. 살금살금 물약 '스스슥' `Sfx.SneakPotion` #247. 보호막은 막아 냄 `Sfx.ShieldAbsorb`('둥') · 깨짐 `Sfx.ShieldBreak`(얼음 금 → 0.7초 뒤 얇은 유리 + 짤랑 꼬리, 덜 깎는 GLASS_TONE #242 + 리미터로 평균을 키움 #247, 유리 조각 연출도 그때 `BattleScreen.SkillFx` ShatterDelay — 같이 바꿀 것. 표의 ICE = CC0 얼음 녹음) — 다른 소리 (#239~#242 사용자). 표의 폴더 칸 CC0 = 받은 CC0 녹음(Builds/music_pilot/glass/pack75, 깃 밖). 새 연출 종류는 소리도 따로 (SkillLooksTests). 높은음은 스크립트의 TONE으로 깎음 (#165 사용자: 귀가 아픔 — 최고 음량을 맞춘 뒤에 깎을 것). 너무 깎으면 음악에 묻힘 (#167 — 깎은 뒤 LIFT_MAX까지 들어 올림, 곡 음량과 같이 볼 것)
    - **지역별 전투곡·보스곡** (#166, 1.3): 테마 표 `ThemeLooks`의 BattleMusic(여러 개면 전투마다 번갈아)·BossMusic → `Sound.PlayBattleMusic`. 파일 = `Licensed/{이름}.wav` (AI 생성 곡 — `Docs/음악계획.md`, 표와 다듬기 = `python Tools/prepare_music.py`: 반복 이음새·음량). 깃에 없음 → 없으면 공용 Battle·Boss로 대신 남(`Sound.FallbackOf`, 곡 이름은 Battle…·Boss…로 시작). 게임에 넣어 출시하기 전에 권리 서면 확인 (음악계획)
    - **지역 환경음** (#193, 1.3): 테마 표 `ThemeLooks` Ambience 칸(`Ambience` 열거형) → `Sound.SetAmbience`. FieldScreen이 매 프레임 `ThemeLooks.AmbienceNow`로 정함: 지역 BGM이 나올 때만(전투·영상엔 없음), 뗏목이면 `Ambience.Raft`. 음량 = 효과음 설정 × 0.6. 파일 = `Resources/Audio/Ambience/{소문자}.ogg` (CC0라 깃에 있음 — Licensed 폴더를 찾지 않음), 다듬기 = `python Tools/prepare_ambience.py`(표·서고 시계 자리 CLOCK_AT가 스크립트 안, 출처 = 음악계획). 초원은 없음 (사용자)
    - **유료 라이선스 소리(Envato Elements)**: `Resources/Audio/Licensed/{같은 이름}.wav`에 두면 팩 소리보다 먼저 쓰임. 이 폴더·받은 원본(`*-utc/`)·
      라이선스 증명서는 .gitignore — 공개 저장소에 올리면 재배포라 안 됨. 저장소엔 팩 소리가 대신 있음 (지금: newword, 작업메모 #66). 음악도 같은 방식 (#133)
    - 보스가 부서지는 연출 (#354·#355 사용자 '디스인티그레이션' — 갉아먹지네(추격)만 빼고 모든 보스): `BossCrumble`(그림의 점 하나하나 = 조각, 메시 한 장, 시간 표는 그 안의 상수) + `BattleScreen.Events` CrumbleBoss —
      굳으며 커짐 → 발끝부터 흩날림 → 보라색으로 모여 보석(필드에 남는 '보스의 기억'과 같은 그림). 다시 싸우기는 두 배 빠르게. 사이사이 **영어 글자**(#355 사용자: 영단어니까 — 한글 말고) + 보스마다 다른 것 = 표 `Styles`(기믹마다 한 줄: 굳는 색·모양·바람/떨어짐·소리):
      까먹대왕 책장 · 너구리 나뭇잎+뒤집힌 글자 · 두꺼비 물방울+빈칸 네모 · 덩굴 마른 잎+'…' · 두더지 흙덩이+반딧돌 빛. 새 보스는 여기에 한 줄 (없으면 예전 연기). 덩굴·꼬마두더지가 같이 쓰러지면 그쪽이 먼저 사라지고 보스가 마지막 (PlayEvents `CrumblingBoss`)
    - 전투: 효과 `BattleFx`(Fx 열거형 = Art/NinjaAdventure/Fx/{소문자}.png 정사각 프레임 시트), 배경은 지역 타일(`BattleScreen.SetBackdrop`).
      **기술마다 연출** (#137, 1.2): `SkillData.fx`(`SkillFx` — 에셋에 번호로 저장, 새 종류는 맨 뒤) → UI 표 `SkillLooks`(몸짓 Lunge/Cast · 효과 그림·색·크기 ·
      날아가는 그림 · 화면 번쩍 · 흔들림 · 특수 Letters/Highlight/Rings · 빛 색 · 회복 알갱이) → 그리기 `BattleScreen.SkillFx`(겹쳐 돌려서 기다리는 시간은 그대로).
      회복 = 발밑 마법진·빛기둥·알갱이·카드 빛·HP 막대가 차오름, 보호막 = 막이 튕김 + 남아 있는 동안 카드 테두리(`UnitView.PulseShield`) + 물결·깨짐.
      새 기술은 `SampleDataBuilder.SkillFxById`와 에셋 fx를 같이 (SkillLooksTests: Auto 금지·회복/보호막/공격 종류와 맞는지·표·그림 빠짐)
      필드에서 같은 효과를 월드에 그리려면 `FieldFx.Play`(1 = 한 칸 크기, tint로 색 입히기) — 다시 일어남(Heal·Sparkle),
      달리기 먼지(Dust = 회색조 그림 × 바닥 색 `FieldArt.DustColor` — 새 바닥 타일을 만들면 색도 정할 것).
      지역 사이 길의 출입구(초원↔숲↔정글, #120) = 옆 길과 이어진 바닥(`FieldAutotile.DoorFloorMask`, 맵 밖으로도 이어짐) + 맵 끝에서 비치는 빛
      (`FieldArt.ExitGlow` 색 — 새 지역 길을 잇으면 거기에 더함). 서고 입구·동굴처럼 원래 그림을 쓰는 출입구는 null
    - Linear 색공간이라 반투명 검정은 알파를 높게(0.7~0.8) 잡아야 눈에 보이는 만큼 어두워진다
13. **맵은 글자 데이터로만**: 미니맵·지도(`MapViews.cs`)가 FieldMap에서 자동으로 그려진다. 탐험 안개는 `WorldState.Reveal/IsExplored`
    (지역별 비트 기록 `ExploredArea`, 세이브에 포함). **맵 글자 표 `FieldTiles`** (#116): 칸 종류마다 한 줄 — 글자·걷기·몬스터가 걷는 땅·[확인]·이름표(기본 글자)·
    끝난 모습·끝나면 열림·쉼터 물건·쓰는 테마. 게임 규칙은 이 표만 보고, 화면 모습은 UI 쪽 표가 칸 종류로 찾는다 (미니맵 색 = `MinimapArt` 테마별 표, 먼지 색 = `FieldArt.DustColor` 표).
    새 칸 종류 = `FieldTile` 맨 뒤 + 표 한 줄 + 그림 Tiles/{테마}_{종류}.png + 미니맵 색 + `PlaceholderArt` 한 줄
    (+ [확인]이면 `FieldScreen` Interact, 끝난 모습이면 `CellState.IsDone`). 빠진 것은 FieldTilesTests·AudioArtTests가 잡음.
    **테마 표 `ThemeLooks`** (#118, UI): 테마마다 화면 모습 한 줄 — 음악·맵 밖 색·전투 배경 바닥·바닥 안개(`FieldFog`)·어둠(`FieldDarkness.IsDark`)·환경음(#193). 값만 담고 그리는 일은 각 클래스.
    새 테마 = `FieldTheme` 맨 뒤(에셋에 번호로 저장) + ThemeLooks 한 줄 + `MinimapArt`·`FieldArt.DustColor` 표 한 줄씩 + 그림·음악(`Music` 열거형).
    빠지면 ThemeTableTests가 잡음 (예전엔 초원 모습으로 조용히 보였음). 새 칸·테마를 넣고 EditMode 테스트를 돌리면 실패 글이 채울 곳을 알려 줌 (#118 실험: 사막 테마 + 모래 칸 → 7개)
    길·물은 이웃 모양으로 테두리 조각을 고른다 (FieldAutotile → FieldArt.AutoTile, 그림 = Tiles/{테마}_{Floor|Water}_auto.png 256칸).
    벽·풀숲도 그림이 있는 테마만: 초원 덤불 Meadow_Wall_auto(짙은 덤불 + 그늘 바탕, #100) · 숲 나무 Forest_Wall_auto·_v1_auto·_v2_auto(나무 3가지, #141 — 변형 아틀라스 = {테마}_{종류}_v{n}_auto, 없으면 기본) · 초원 풀숲 Meadow_Grass_auto(풀숲이 아닌 쪽은 풀잎 모양 테두리, #102) ·
    서고 바닥 안개 = 몬스터 칸은 돌 + 위에 이어진 안개 한 장 `FieldFog`(그림은 규칙 `FogMap`이 맵에서 바로 — 구름 무늬, 벽엔 안 번짐, 쓰는 테마·색 = 테마 표 `ThemeLooks.Fog` #103·#118).
    구름 무늬는 천천히 흘러감(초당 1px = 1초에 한 번만 다시 칠함 — FogMap.Prepare 자리 고정 + Paint 무늬, #104·#105).
    필드 그림을 바꿀 땐 벽과 땅이 한눈에 구분되는지 실제 맵 시안으로 먼저 확인 (사용자 #100)

## AI가 코드를 고칠 때 확인 방법 (#117 분석 → #118 사용자와 정함)

테스트 통과가 곧 안전은 아니다. 고치는 곳에 따라 확인을 더 한다 (#117: 규칙 코드에 버그 12개를 심어 보니 테스트가 다 잡음 — 화면·세이브·결제는 그 밖)
- **게임 규칙** (Battle·Words·Heroes·Items·Monsters, Field 규칙·FieldTiles, Game의 규칙 클래스): 고치고 EditMode 테스트면 충분
- **동작은 그대로 두는 리팩터링**: 바꾸기 전 코드를 임시 테스트에 그대로 옮겨 새 코드와 모든 입력(모든 칸·테마·실제 맵)에서 비교 → 같으면 그 임시 테스트는 지움 (#117·#118).
  테스트가 정말 잡는지 의심되면 버그를 몇 개 일부러 심어 보고 되돌림 (못 잡으면 테스트를 더함)
- **세이브·id·버전**: 테스트 통과로 끝내지 않음 — 출시된 id(wordId·itemId·relicId·areaId·companionId·상품 id)가 그대로인지 git diff로 보고,
  SaveData 필드 의미를 바꾸면 version + 변환 + 예전 세이브 불러오기 테스트 (#89 방식)
- **결제**: 가짜 상점 테스트만으로 안전하다고 보지 않음 → 결제 코드를 바꾸면 보고서 [사용자가 직접 해야 할 일]에 TestFlight · 구글플레이 내부 테스트 결제·구매 복원 확인을 넣음
- **화면·연출**: 테스트는 결과만 봄 → 바꾸기 전·후 캡처를 `_캡처/`에 남겨 비교 (사용자 확인). 전투 사건 연출은 PlayMode `BattleEventPlaybackTests`가 순서·빠짐·기다리는 횟수를 못 박음 (#119 —
  연출을 일부러 바꾸면 그 기대 순서도 같이 고치고 무엇이 왜 바뀌는지 보고. 기록 = `BattleScreen.CueRecorder`·`Sound.Recorder`, 테스트용·평소엔 null)
- **빌드·출시 설정** (번들 ID·앱 버전·release-1.1 가지·ProjectSettings·워크플로): 사용자 확인 후

## 폴더 구조

```
Assets/
  Scripts/              WordRPG.asmdef (런타임)
    Core/               CSV 파서 등 공용
    Words/              단어, 숙련도(VocabularyProgress), 출제(WordSelector), 4지선다(QuizGenerator), 수련 출제(TrainingQuizProvider — 이미 본 단어만)
    Monsters/           적 몬스터 MonsterSpecies·SkillData SO(+ 전투 연출 종류 SkillFx #137), MonsterInstance, ICombatant(싸우는 것 공통), LevelCurve
    Heroes/             HeroData SO(주인공), Hero(레벨·HP·성유물 3칸·기술 칸 3개 SkillSlot), RelicData SO(성유물: 기술·각성·보너스·강화 비용), RelicUpgrade(강화 규칙),
                        CompanionData SO + Companion(동료 #77: 레벨·경험치·HP, 기본 기술 + 레벨에 배우는 기술, 성유물 없음 — 파티 = 주인공 + 동료 1명)
    Items/              ItemData SO(재료·상처약·징표·기술문서), Inventory, ShopData SO + Shop(구매 규칙)
    Battle/             BattleEngine(기술·강도(단어 n개 연속)·상처약·도망(Flee, 보스전 canFlee=false — 몬스터 등급 MonsterSpecies.fleeTier: 약함 바로·보통 1/4·강함 늘 단어 문제 #84)·연속 정답 수,
                        적 회복은 HP 절반 아래·한 전투 두 번까지 #88, 보호막은 기술마다 정한 턴(상대 차례 수)만큼 — SkillData `shieldTurns`, 표 = `SampleDataBuilder.ShieldTurnsById`, 겹마다 남은 턴(곧 사라질 겹부터 깎임 `BattleUnit`), 사건 ShieldTicked, 카드 태그 '12·2턴' #294 (그 전엔 다 깎일 때까지 #120),
                        힘 모으기 = SkillData.chargeTurns → 고른 차례엔 BattleEvent.Charging만, 다음 차례에 발동 #120 — 까먹대왕 기억상실), 경험치는 레벨 차이 비율 BattleConfig.ExpFactor(25%씩·최소 5% #88) —
                        숫자를 바꾸면 EditMode BalanceSimulationTests(정글 전투·보스) 확인, 표는 [Explicit] BalanceReport, Combo(콤보 단계·글자·추가 피해), BattleFormulas, BattleReward,
                        BattleSummary(한 판 결산: 새 단어·틀린 단어·기술별 피해·최대 콤보 — 결산 화면용), Preemptive(선제공격: HP 20%·이미 본 단어만)
    Field/              FieldMap(맵 글자→격자), FieldTiles(맵 글자 표 — 칸 종류마다 글자·성질·이름표·테마, #116), FieldWalker(이동), StickInput(스틱 값→4방향·달리기), EncounterCounter(조우), FieldInteraction([확인] 대상·이름표 규칙), FieldAutotile(길·물가 테두리 모양),
                        FieldArea(지역 SO: 테마·출입구 연결·보스·상자·상점·조우 방식·물의 몬스터·유적 동료), EncounterTable, RoamingMonsters(보이는 몬스터: 어슬렁·발견·쫓기·포기·부딪힘), NpcData·NpcMotion(인물: 말 단계·움직임 #209),
                        FieldReach(시작 칸에서 갈 수 있는 칸 — 걷기 + 뗏목, 문·다리를 연/닫은 기준, #80), CaveLight(동굴 빛 규칙 + DarknessMap — #112)
    Game/               GameSession(진행 상태 전체), GameManager(씬 간 유지 + 자동 저장 + 설정 + 결제 창구), GameDatabase(id→에셋), PlayerRecord,
                        Entitlements(산 상품) · IStore + UnityIapStore(애플 인앱 결제),
                        Dex(도감 규칙), Keepsakes(징표 진열장), GameSettings(음량·진동), TutorialProgress(본 튜토리얼 id, 세이브에 저장),
                        Objectives(목표 한 줄) · MenuBadges(메뉴 빨간 점) · BattleUnlocks(강도 고르기는 전투 2번 뒤),
                        BossDictionary(보스의 사전: 받침대 L, 하루 한 번 새 단어 — 읽은 날은 WorldState),
                        BossGate(보스 방 문: 열쇠 K + 단어 40개 → G가 열림 — #76),
                        Ruins(유적: 석판 T 4개 + 정글 단어 60개 → 제단 A에서 동료) · Levers(레버 Y → 덩굴 다리 H) · CellState(칸의 끝난 모습·지나갈 수 있음) — #80,
                        TabletQuiz(석판 3문제: 틀리면 벌점 없이 다시, 숙련도는 처음 답만 — #81), GlowStones(글자 반딧돌: 밝힘·밝힌 수·모두 밝힌 보상 — #112·#115),
                        UpdateNotices(업데이트 안내: 업데이트한 사람만 타이틀에서 한 번 — #115), PotionEffects(효과 물약이 남긴 효과 — #146),
                        RelicTutorials(성유물 안내 규칙: 언제 · 가장 가까운 제단과 그 앞 칸 — #142), Journals(누군가의 기록 규칙 — #201), SpringWarp(샘으로 다른 지역 가기 — #216), ExamSkull(힐끔해골: 의학 용어 확인문제 — #281), GoldRaccoon(비밀의 숲 황금 너구리: 하루 한 번 — #292), PickCracks·PickaxeDig(깊은 동굴 갈라진 틈·곡괭이질 — #310), Mine(광산: MineRails·Boulders·Wordmite·Torches·MineLift·ChaseRun — #324), DeepChase(지네 추격 2·3페이즈 깊은 갱도: DeepTunnel 맵·사건표 + DeepChase 진행 — #327), ChaseProwl(추격 지네가 보이는 움직임: 벽 타기·달려들기·다가옴 — #341)
    Save/               SaveData(JSON 형식), SaveSystem(임시파일+백업으로 안전 저장)
    UI/                 FieldScreen(필드·지역 이동·HUD·가상 스틱 + 왼쪽 [확인]), BattleScreen(필드 위에 덮이는 전투 + 보스 결정타 연출(이기는 기술의 마지막 타격 하나 — #294) + 전투 결산, 단독 연습 모드도 있음)
                        — 둘 다 partial로 나눔 (#93): FieldScreen.cs(상태·이동·입력) + .Places([확인] 장소)·.Jungle(정글 기믹)·.Battles(조우·전투 뒤·수련)·
                        .Roamers(보이는 몬스터·선제공격)·.World(타일 그리기)·.Hud(HUD·안내·메뉴)·.Cave(동굴 어둠·반딧돌 #112)·.RelicGuides(성유물 바꾸기·제단 안내 #142)·.Springs(샘: 회복·다른 지역으로 #216)·.Sparkles(아직 안 연 상자·열쇠 반짝임 #233)·.Skull(힐끔해골 #281)·.GoldRaccoon(황금 너구리 #292)·.DeepCave(첫 기록·갈라진 틈·빛의 틈 #310)·.Mine(승강기·광차·단어마이트·횃불 #324)·.MineChase(보스 추격 #324)·.DeepChase(추격 2·3페이즈 깊은 갱도 #327)·.ChaseProwl(추격 지네를 무섭게: 벽 타기·다가옴·얼굴 #341)·.BossEntrance(지네 등장 감추기 #346) / BattleScreen.cs(전투 흐름) + .Menus·.Result·.Fx·.Layout·.Events(사건 연출: 사건 종류마다 Show… 함수 — #119)·.SkillFx(기술 연출: 몸짓·회복·보호막·특수 — #137)·.Burrow(파묻두더지: 땅굴·흙 얼룩 #310).
                        새 기능은 맞는 파일에, 기능 묶음이 커지면 새 partial 파일로,
                        DexView(도감) + JournalView(누군가의 기록 #201), RelicAltarView(성유물 제단·강화) + AwakeningCutscene(각성 연출), ShopView(상점), SkillLearnView(기술 배우기·바꾸기), SpringWarpView(샘 이동: 지역 고르기 #216),
                        InventoryView(소지품: 주인공·성유물·아이템(넘치면 스크롤, 놓는 순서 `ItemData.BagOrder` #147)·징표) + HeroViews(HeroInfoPage·RelicPage·RelicSlotsRow·SkillRowView),
                        HeroSetupViews(처음 시작: CharacterSelectView 모습 8명 · NameEntryView 이름 — #124) · IntroCinematicView(입장 영상 + 자막 + [건너뛰기] — #129),
                        SettingsView(설정) + ConfirmDialog(확인 창 · ShowNotice = [확인] 하나), SwitchView, GateCutscene(보스가 연 길을 보여 주는 연출),
                        TrainingView(수련 창: 전체적 암기·오답 위주 암기 → BattleScreen.BeginTraining, 허수아비),
                        SpeechBubble(머리 위 말풍선 — 팩 DialogInfo·Emote: 점점점·느낌표 풍선, 글자 풍선. 사전 읽기·혼잣말·인물의 말. 말하는 캐릭터를 띄울 때 넘김 `Speak(Transform, …)` → 꼬리 끝은 늘 그 머리, 몸통만 화면 안으로, 인물이 화면 밖이면 닫힘 #231),
                        FieldNameTags(오브젝트 이름표),
                        TitleScreen(타이틀), Haptics(진동), UnitView, VirtualStick(가상 스틱 — 누른 자리에 생김, 끝까지 밀면 달리기) · HandLayout(왼손 모드 자리 — #215),
                        GuideHints(튜토리얼: 화면을 막지 않는 한 줄 알약 + 손끝 끌기·톡톡·화살표, 해 보면 끝 — #61),
                        PauseTutorial(예외로 화면을 멈추는 단계 설명 — 정글 첫 선제공격 기회 #79, 강조할 버튼만 막 위로),
                        TabletQuizView(단어 석판 문제 창 — #81) · FieldStreams(얕은 강 물결선 — #81) · FieldDarkness(동굴 어둠 한 장 — #112) ·
                        GlowStoneQuizView(글자 반딧돌 문제 창 — #113), MineViews(광산 벽 횃불 FieldTorch · 승강기 내려가는 연출 LiftCutsceneView — #324 · 돌아가는 도르래 그림 LiftArt — #326 · 광차에 탄 모습 RidingCart — #328), ChaseViews(마디로 이어진 지네 ChaseCentipede · 보스전 어둠 ChaseGloom — #327 · 조여 오는 가장자리+심장박동 ChaseDread · 얼굴 클로즈업 CentipedeFace — #341 · 캄캄한 막 Blackout · 돌가루 DustFall — #346), BlastPainter·BlastCinematicView(지네의 최후 시네마틱 — #357),
                        PaywallView(정식판 안내: 구매·구매 복원·나중에), CompanionViews(가방 > 동료 탭 CompanionPage · 동료 조우 연출 CompanionCutscene — #77),
                        FieldFollower(필드에서 주인공 자취를 한 칸 뒤 따라오는 동료 그림 — 보이기만 함, 칸 영향 없음 #78) · CharacterSheet(주인공과 같은 배치의 캐릭터 시트 자르기), FieldRoamerViews(필드 위 보이는 몬스터 그림·'!') · PreemptView([선제공격] QTE: 집중선·줄어드는 원·2×2 선택지·결과 도장 + TargetLock 조준 괄호),
                        UiRing(두께가 일정한 원 테두리 — 코드로 만들 땐 CanvasRenderer를 먼저 붙임),
                        UiMotion(숫자 굴러 올라가기·톡 커지기·떠오르는 글자 — 결산 능력치·골드, HUD 골드 #127),
                        ThemeLooks(테마 표: 테마마다 음악·맵 밖 색·전투 바닥·안개·어둠 — #118), SkillLooks(기술 연출 표: SkillFx마다 몸짓·효과·색 — #137),
                        FieldArt(필드 타일·잠긴/지역별 출입구) · PlayerArt(주인공) · PlaceholderArt(그림이 없을 때 임시 도트), Sound(음악·효과음·징글),
                        BattleFx(전투 효과) + FieldFx(필드 위 효과) + IdleBob, MapViews(미니맵·지도),
                        UiKit(Palette·글꼴·둥근 패널·아이콘 + WithJosa 한국어 조사), AutoPill — 세로 1080x1920
    Editor/             WordRPG.Editor.asmdef — CSV 임포터, 샘플 데이터 생성기, UiAssetImporter(아이콘·도트·소리 가져오기 설정),
                        MonsterArtLinker(몬스터 그림 연결), MobileBuild(모바일 설정·아이폰 Xcode/안드로이드 빌드)
  Resources/UI/         Fonts(Jua, Noto Sans KR + OFL 라이선스), Icons(UI 아이콘 128px) — 아이템 그림은 모두 도트 Art/NinjaAdventure/Items (#96: 매끈한 256px 4개를 도트로 통일.
                        Icons/Items/{itemId}.png를 두면 그게 먼저 쓰이지만 그림체가 섞이니 쓰지 말 것)
  Resources/Art/NinjaAdventure/  Monsters(speciesId.png), Relics(relicId.png), Items(itemId.png), Player(Boy 시트), Tiles(합성 타일 + _auto 테두리 아틀라스 + _prop 큰 그림),
                                 Field(raft.png 뗏목 · ripple.png 물살 물결 — 필드 위 그림, #80),
                                 Title(title_scene.png 타이틀 배경 풍경), LICENSE.txt(CC0)
  Resources/Audio/      Music(6곡 ogg), Sfx(21개 wav) — Ninja Adventure. Ambience(지역 환경음 5개 ogg, #193). 징글(새 단어 발견·길 열림)은 Sound.PlayJingle(음악 잠깐 멈춤)
  Branding/             AppIcon.png (앱 아이콘 1024px, Figma 'App Icon (#28)')
  Tests/EditMode/       WordRPG.Tests.EditMode.asmdef (로직)
  Tests/PlayMode/       WordRPG.Tests.PlayMode.asmdef (UI 버튼을 눌러 전투 한 판 진행)
  Data/                 Words, Hero(hero.asset), Relics, Monsters(적), Skills, Items, Encounters, Areas, Shops (SO 에셋), GameDatabase.asset
  Scenes/               Title.unity (빌드 첫 씬) → Field.unity (본 게임), Battle.unity (전투만 반복하는 연습 씬)
Docs/                   PRD.txt, GDD.md, 아트에셋목록.md, 아이폰출시방법.txt(TestFlight 올리는 순서), 작업메모.md
.github/workflows/      ios-testflight.yml (GitHub Mac 서버에서 서명·TestFlight 업로드)
Tools/                  import_ninja_art.py (에셋 팩 → 프로젝트, Pillow 필요), zip_ios_for_mac.py (Xcode 프로젝트 → Mac용 zip, 실행 권한 유지),
                        widen_maps.py (맵의 한 칸 통로 → 두 칸), subset_fonts.py (본문 글꼴에서 한자·가나 빼기 — 앱 크기, fontTools 필요),
                        pixellab_client.py (PixelLab AI 도트: Ninja 그림을 예시로 16px 64장·4방향 — 키는 환경변수, 저장소에 적지 말 것, 결과는 _캡처/PixelLab #94), pixel_downscale.py (도트 그림을 팔레트 그대로 더 작은 캔버스로 — 점을 크게, #311), trim_wordbooks.py (지역 단어장 150개로 + 예비 단어장, wordfreq 필요), desert_map.py (3장 사막 144×176 맵 생성 + 미리보기), jungle_map.py (1.1 메아리 정글 72×88 맵 초안 + 미리보기), cave_map.py (1.2 어두운 밀림 동굴 50×62 맵 초안 + 미리보기·어둠 미리보기, GDD 9-7), cave_mockup.py (동굴 그림 시안: 팩 타일 임시 합성 + 어둠 → _캡처/111_동굴시안, #111), deep_cave_map.py (1.5 깊은 동굴 48×76 계단식 맵 + 미리보기·어둠 미리보기 #309·#310 — 7.6 무너진 갱도 꾸밈 #324), make_deep_cave_art.py (깊은 동굴 칸 그림: 돌계단·첫 기록·갈라진 틈·빛의 틈·계단 출입구 #310), make_mine_art.py (갱도 꾸밈 칸: 레일 자동 이음 아틀라스·광차·돌무더기·버팀목·넘어진 광차 #324), mine_map.py (1.5 광산 맵 56×72 + 미리보기·검사 — 레일역·낭떠러지·바위 더미·추격 레일 #324), make_mine_monsters.py (광산 몬스터 4종 = 깊은 동굴 몬스터 그림 색 바꾸기 #324), make_centipede_art.py (추격 지네 그림: 몸 96px·땅 24px, `--portrait` = 도감 그림 색 맞추기(한 번만) #327·#341), make_centipede_face.py (지네 얼굴 클로즈업 72점을 코드로 찍음 #342), make_chase_music.py (추격 곡: CC0 메탈 밴드 곡 다듬기 #345 — 예전 관현악 편곡은 깃 기록 436933a), make_fossil_relic.py (성유물 옛말 화석 16px을 코드로 찍음 #312), desert_cinematic.py (사막 입장 영상: 새 컷 구도 스케치 `sketch` · 가편집 = 그림·자막·곡 → Builds/cinematic_desert/animatic.mp4, 컷 영상은 clips/ #309), forest_map.py (1.4 숲 72×44 = 예전 숲 + 오른쪽 이정표 미로, 검사·미리보기·--apply #279 + 숨은 안개 V(열쇠 공터)·Z(비밀의 숲) #292), secret_forest_map.py (비밀의 숲 공터 32×30 + 황금 너구리 자리 #292), make_signpost_art.py (이정표·헷갈 안개 그림 #279), medical_course.py (의대생 의학 용어 → 의학 단어장 150·300 + 예비 + 확인문제 CSV #280 — 문제는 힐끔해골이 냄 #281), store_screenshots.py (앱스토어 스크린샷 = PlayMode StoreScreenshots[Explicit] 화면 + 문구), make_preempt_sfx.py (선제공격 '카칭' 소리 합성 #147), make_skill_sfx.py (기술마다 다른 소리: 팩 소리 겹치기 #164),
                        check_android_bundle.py (구글플레이에 올리기 전 AAB 검사: 대상 API·게임 표시·뒤로 가기·권한·16KB 페이지·크기 #149),
                        make_shop_stalls.py (상점 가판대 그림: 팩 조각 조립 #210), journal_lines.py (누군가의 기록 문장 검사·CSV에 넣기 #201 · 글 파일 만들기 --text #202 · 고친 글 받아들이기 --import #204), make_journal_smudge.py (못 찾은 줄의 필기 그림 #201),
                        prepare_ambience.py (지역 환경음: 팩·CC0 녹음 다듬기 → Resources/Audio/Ambience + BGM과 섞은 미리듣기, #193), prepare_music.py (받은 곡 → 게임용: 끝 무음 빼기·반복 이음새 찾아 겹치기·음량 맞추기 → Licensed 폴더, `--later` = 아직 안 쓰는 2.0 곡을 Builds로, imageio-ffmpeg·numpy 필요 #166·#172),
                        build_intro_video.py (입장 영상: Flow 컷 이어 붙이기·Veo 표시 잘라냄·자막표 → Resources/Video, imageio-ffmpeg 필요, #129 —
                        컷 원본은 저장소 밖 Builds/cinematic_pixellab/Videos, release-1.1 폴더에선 그 경로를 인자로),
                        ad_motion/ (광고 영상: edit.jsx = Higgsedit 모션그래픽, pack_skill_clips.py·pack_adventure.py·pack_real.py = PlayMode AdCapture로 찍은 기술 연출·모험·실제 시간 장면 묶기, cut_cells.sh = 4분할 칸 자르기, mix_audio.py = 팩 소리 넣기, make_landscape.py = 가로판, skill_sound_preview.py = 기술 소리 미리보기 영상(#164) — 작업메모 #154·#155·#157~#161),
                        pixelize_stills.py (영상용 그림을 입장 영상 컷과 같은 도트로: 224×400·48색 → 1080×1920, #187), cinematic_storyboard.py (입장 시네마틱 7컷 = 영화 구도 스케치 → Builds/cinematic_v2, Figma 'Cinematic (#128)' — Flow img to img로 영상, #128)
```

## 명령어

에디터 메뉴: `WordRPG > Data > Import Word CSVs`, `WordRPG > Data > Create Sample Data` (없는 에셋만 생성), `WordRPG > Data > Refresh Game Database`, `WordRPG > Scenes > Create All Scenes` (타이틀·필드·전투 씬 다시 생성 + 빌드 순서), `WordRPG > Save > Delete Save Data / Open Save Folder`,
`WordRPG > Build > Apply Mobile Settings / iOS Xcode 프로젝트 (앱스토어용, Mac에서 열기) / iOS Xcode 프로젝트 — 테스트 빌드 (TestFlight, 테스터 메뉴 #229) / Android APK (폰 테스트용) / Android AAB`
(각 플랫폼 Build Support 모듈 필요, 결과는 `Builds/iOS/`·`Builds/Android/`. AAB는 올림 열쇠 필요 — 환경변수 `WORDRPG_ANDROID_KEYS`, 순서는 `Docs/안드로이드출시방법.txt`. 번들 ID `com.arttechsoo.wordrpg` 확정 — 바꾸지 말 것, companyName도 그대로)

게임 실행: `Assets/Scenes/Title.unity`를 열고 Play (Game 뷰를 세로 비율로, 예: 1080x1920). 필드부터 바로: `Field.unity`, 전투만 연습: `Battle.unity`

배치모드 (Unity 에디터가 이 프로젝트를 열고 있으면 실행 불가):

```bash
UNITY="C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe"
# 테스트 (-testPlatform EditMode 또는 PlayMode)
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults results.xml -logFile tests.log
# 아이폰 Xcode 프로젝트 (iOS 모듈 필요) → Mac으로 옮길 zip (Mac 단계는 Docs/아이폰출시방법.txt) / 안드로이드 APK
#   사용자 프로젝트의 플랫폼을 바꾸지 않으려면 Library 없는 복사본에서 빌드 (Docs/작업메모.md)
"$UNITY" -batchmode -quit -projectPath . -buildTarget iOS -executeMethod WordRPG.EditorTools.MobileBuild.BuildIos -logFile build-ios.log
#   TestFlight 시험용은 BuildIosTester (테스터 메뉴 #229) — 심사에 내는 빌드만 BuildIos
python Tools/zip_ios_for_mac.py [Xcode 프로젝트 폴더, 기본 Builds/iOS]
# Mac 없이 TestFlight로: zip을 릴리스로 올리면 .github/workflows/ios-testflight.yml이 서명·업로드 (gh = C:\Program Files\GitHub CLI, PATH에 있음)
gh release create ios-build-0.1-1 Builds/WordRPG-iOS-0.1-build1.zip --prerelease --title "iOS 빌드 0.1 (1)"
"$UNITY" -batchmode -quit -projectPath . -buildTarget Android -executeMethod WordRPG.EditorTools.MobileBuild.BuildAndroidApk -logFile build-android.log
# 샘플 데이터 + 씬 생성
"$UNITY" -batchmode -quit -nographics -projectPath . -executeMethod WordRPG.EditorTools.SceneBuilder.CreateAllScenes -logFile build.log
```

## 환경 메모

- F: 드라이브는 소유권을 기록하지 않는 파일시스템이라 Git이 `safe.directory` 등록을 요구함 (등록 완료)
- **그래픽카드를 쓰는 Unity 배치 실행(-nographics 없이 — 화면 캡처)은 사용자에게 먼저 알리고** (2026-12-29 #346: 두 번 연속 블루스크린 0x3B로 PC가 꺼짐, 드라이버 391.35 → 475.14로 올린 뒤엔 두 번 찍어도 괜찮았음), 찍기 전에 커밋. 테스트는 늘 `-nographics`로
- 상위 폴더 `F:\GameProject`는 별개 저장소(Spiritual-Warfare)이므로 거기서 git 명령 실행 주의
- **파생 게임 변리사RPG** (#277, 2026-11-19 사용자): `F:\GameProject\PatentAttorneyRPG` = 비공개 저장소 `ArtTechSooKim/PatentAttorneyRPG` (이 저장소 main fefb375을 복사, 기록은 따로).
  변리사RPG 작업은 그 폴더에서 — 이 저장소에 섞지 말 것 (노트·문제는 비공개). 여기서 엔진 버그를 고치면 변리사RPG에도 필요한지 보고
- **파생 게임 Korean Word RPG** (#278, 2026-11-20 사용자): 외국인용 한국어 단어 RPG — `F:\GameProject\KoreanWordRPG` = 공개 저장소 `ArtTechSooKim/KoreanWordRPG`
  (이 저장소 main 4b02ee8을 복사, 기록은 따로, 처음부터 유료 1,000원·화면 영어). 작업은 그 폴더에서. 엔진 버그를 고치면 두 파생 게임에도 필요한지 보고
- **저장소가 공개**: 애플 키(.p8)·인증서는 .gitignore로 막혀 있음. 키 번호·발급자 ID 같은 값도 저장소 문서에 적지 말 것 (GitHub 비밀값으로만)
- **라이선스 = 독점(All Rights Reserved)** (#150 사용자, 그 전 커밋은 MIT). 공개 저장소지만 사용 허락 아님. 외부 자료를 새로 넣으면 `LICENSE`의 외부 자료 목록에 더할 것
- **구글플레이 올림 열쇠** = `F:\WordRPG_builds\keys` (열쇠 파일 + 비밀번호가 든 설정 파일). 저장소 밖 — `F:\GameProject`도 별개 저장소라 그 안에 두지 말 것. 비밀번호를 화면·문서·로그에 내지 말 것
