using System;
using System.Collections.Generic;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Heroes;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.Save;
using WordRPG.Words;

namespace WordRPG.Game
{
    public class ChestResult
    {
        public bool WasEmpty { get; }  // 이미 연 상자 (또는 내용물 미지정)
        public ItemData Item { get; }
        public int Count { get; }
        public int Gold { get; }
        public OwnedRelic Relic { get; } // 새로 얻은 성유물 (없으면 null)

        public ChestResult(bool wasEmpty, ItemData item, int count, int gold, OwnedRelic relic = null)
        {
            WasEmpty = wasEmpty;
            Item = item;
            Count = count;
            Gold = gold;
            Relic = relic;
        }
    }

    // 플레이어 한 명의 게임 진행 상태 전체: 주인공(레벨·성유물), 동료, 소지품, 단어 학습 기록, 전적, 필드 위치·연 상자.
    // 세이브 파일(SaveData)과 서로 변환된다. MonoBehaviour가 아니라 테스트에서 바로 만들 수 있다
    public class GameSession
    {
        private readonly List<string> loadWarnings = new List<string>();
        private readonly List<Companion> companions = new List<Companion>();

        public Hero Hero { get; }
        public IReadOnlyList<Companion> Companions => companions;   // 얻은 동료 (#77)
        public Companion PartyCompanion { get; private set; }       // 함께 다니는 동료 (없으면 null) — 파티 = 주인공 + 동료 1명
        // 주인공 모습·이름을 아직 안 정함 (#124): 새 게임, 또는 1.0 세이브로 업데이트한 뒤 처음 → 필드에서 한 번 고르는 화면
        public bool NeedsHeroSetup => !Hero.HasChosenLook;
        // 막 시작한 게임 (프롤로그 대사를 보여 줌): 싸운 적도, 걷기 안내를 본 적도 없음
        public bool IsFreshStart => Record.BattlesFought == 0 && !Tutorials.Has(TutorialProgress.Field);

        // 전투에 나서는 순서 (차례도 이 순서): 주인공 → 동료
        public IReadOnlyList<ICombatant> PartyMembers =>
            PartyCompanion != null ? new ICombatant[] { Hero, PartyCompanion } : new ICombatant[] { Hero };
        public Inventory Inventory { get; }
        public VocabularyProgress Vocabulary { get; }
        public PlayerRecord Record { get; }
        public WorldState World { get; }
        public TutorialProgress Tutorials { get; private set; } = new TutorialProgress(); // 이미 본 안내 (#36)
        public UpdateNotices Notices { get; private set; } = new UpdateNotices();       // 이미 본 업데이트 안내 (#115)
        public PotionEffects Effects { get; private set; } = new PotionEffects();       // 효과 물약이 남긴 효과 (#146)
        public Mailbox Mailbox { get; private set; } = new Mailbox();                    // 메일함 (#275)
        public IReadOnlyList<string> LoadWarnings => loadWarnings;

        // 처음에 고른 외울 단어장 (#273, GDD 9-12). 빈 id = 아직 안 고름(새 게임) → 필드에서 한 번 고르는 화면. 고른 뒤엔 바꾸지 않음
        public string CourseId { get; private set; } = "";
        public WordCourse Course { get; private set; } // null = 기본 단어장(수능·내신) 그대로
        public bool NeedsCourseChoice => string.IsNullOrEmpty(CourseId);

        // 단어장을 정한다: 지역의 단어가 바로 이 단어장의 것으로 (WordCourses.Active). null = 수능·내신
        public void ChooseCourse(WordCourse course)
        {
            Course = course;
            CourseId = course != null ? course.CourseId : WordCourses.DefaultId;
            WordCourses.Active = course;
        }

        // 연속 정답 수 (전투 콤보). 전투가 끝나도 이어지지만 세이브에는 넣지 않는다 — 게임을 다시 켜면 0부터
        public int ComboStreak { get; set; }

        private DateTime? comboIdleSinceUtc; // 마지막 전투가 끝난 시각 (전투 중이면 null)

        // 전투를 시작할 때: 지난 전투가 끝나고 Combo.Expiry(3분)가 넘었으면 콤보를 0부터. 이어갈 연속 정답 수를 돌려준다
        public int StartBattleCombo(DateTime nowUtc)
        {
            if (comboIdleSinceUtc.HasValue && nowUtc - comboIdleSinceUtc.Value > Battle.Combo.Expiry) ComboStreak = 0;
            comboIdleSinceUtc = null;
            return ComboStreak;
        }

        // 전투가 끝날 때: 이때부터 3분을 잰다 (전투가 길어져도 그동안은 끊기지 않음)
        public void EndBattleCombo(DateTime nowUtc) => comboIdleSinceUtc = nowUtc;

        // 콤보를 0으로 (#83 사용자 결정: 수련에 들어갈 때와 나올 때 — 수련 콤보는 실제 전투로 이어지지 않음, 실제 전투 콤보도 수련으로 안 이어짐)
        public void ResetCombo()
        {
            ComboStreak = 0;
            comboIdleSinceUtc = null;
        }

        public bool CanFight => !Hero.IsFainted;

        private GameSession(Hero hero, Inventory inventory, VocabularyProgress vocabulary, PlayerRecord record, WorldState world)
        {
            Hero = hero;
            Inventory = inventory;
            Vocabulary = vocabulary;
            Record = record;
            World = world;
            WordCourses.Active = null; // 게임은 한 번에 하나 — 새로 만든(불러온) 세션은 기본 단어장부터, 고른 단어장은 ChooseCourse가 정함
        }

        // level을 안 주면 HeroData의 시작 레벨. 시작 성유물을 가지고(앞에서부터 끼운 채로) 시작한다.
        // 업데이트 안내 창은 모두 본 것으로 (#115 — 새로 시작한 사람은 업데이트한 사람이 아님).
        // 안내 메일은 가장 최근 것 하나만 메일함에 (#323 사용자: 처음부터 했더니 메일함에 1.5 업데이트 내용이 없음) — 지난 안내는 건너뜀 (#286)
        public static GameSession NewGame(HeroData heroData, int? level = null)
        {
            var session = new GameSession(CreateHero(heroData, level ?? heroData.StartLevel), new Inventory(), new VocabularyProgress(),
                new PlayerRecord(), new WorldState());
            session.Notices.MarkAll();
            var latest = UpdateNotices.LatestWithMail();
            foreach (var notice in UpdateNotices.WithMail())
                if (notice != latest) session.Mailbox.Skip(notice.MailId);
            return session;
        }

        // 샘·패배 뒤 회복: 주인공과 동료 모두
        public void RestoreHero()
        {
            Hero.RestoreFully();
            foreach (var companion in companions) companion.RestoreFully();
        }

        // 전투가 끝난 뒤(이김·도망): 쓰러진 동료는 쓰러진 채(HP 0)로 남는다 — 필드에서 따라다니지 않아 쓰러진 걸 알 수 있음,
        // 샘·패배 회복(RestoreHero)으로 다시 일어나 따라다님 (#294 사용자. 예전 #77은 HP 1로 일어났음).
        // 주인공만 쓰러진 채 동료가 이겼으면 주인공은 HP 1로 (#337 사용자 — 예전엔 HP 0으로 걷다가 다음 전투가 시작될 때 둘 다 다 회복됐음.
        // 쓰러진 아군을 일으키는 부활 물약은 2.0 — #333)
        public void AfterBattle()
        {
            Hero.ReviveIfFainted();
        }

        public Companion FindCompanion(CompanionData data) => companions.Find(c => c.Data == data);

        public bool HasCompanion(CompanionData data) => FindCompanion(data) != null;

        // 동료를 얻는다 (#77): 주인공 레벨로 합류하고, 함께 다니는 동료가 없으면 바로 파티에. 이미 있으면 그 동료
        public Companion AddCompanion(CompanionData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            var existing = FindCompanion(data);
            if (existing != null) return existing;
            var companion = new Companion(data, Hero.Level);
            companions.Add(companion);
            if (PartyCompanion == null) PartyCompanion = companion;
            return companion;
        }

        // 함께 다닐 동료 (null = 아무도 안 데려감). 얻은 동료만 고를 수 있다
        public bool SetPartyCompanion(Companion companion)
        {
            if (companion != null && !companions.Contains(companion)) return false;
            PartyCompanion = companion;
            return true;
        }

        // 회복 아이템(상처약)을 필드에서 쓴다. target = 사용할 아군 (#294 사용자: 누구에게 사용할지 고름 — 주인공 또는 함께 다니는 동료, null이면 주인공).
        // 쓰러졌거나 HP가 가득이거나 아이템이 없으면 쓰지 않고 0
        public int UseHealingItem(ItemData item, ICombatant target = null)
        {
            target = target ?? Hero;
            if (item == null || !item.IsHealingItem || !CanTakePotion(target)) return 0;
            if (Inventory.GetCount(item) <= 0) return 0;
            Inventory.TryRemove(item);
            return target.Heal(item.HealAmount);
        }

        // 상처약을 사용할 수 있는 아군인지: 파티(주인공·함께 다니는 동료)에 있고, 쓰러지지 않았고, HP가 가득이 아님
        public bool CanTakePotion(ICombatant member)
        {
            if (member == null || (member != Hero && member != PartyCompanion)) return false;
            return !member.IsFainted && member.CurrentHp < member.Stats.MaxHp;
        }

        // 효과 물약을 쓴다 (#146). 없으면 쓰지 않고 false
        public bool UseEffectItem(ItemData item)
        {
            if (item == null || !item.IsEffectItem || !Inventory.TryRemove(item)) return false;
            Effects.Apply(item);
            return true;
        }

        // 성유물을 얻는다 (보물상자·보스). 이미 가진 것이면 null
        public OwnedRelic GrantRelic(RelicData relic) => relic != null ? Hero.AddRelic(relic) : null;

        // 가방에 있는 기술문서로 기술을 배운다 (문서는 남는다). 칸이 가득이면 replace 칸과 바꾼다
        public bool LearnSkill(ItemData document, int replace = -1) =>
            document != null && document.IsSkillDocument && Inventory.GetCount(document) > 0 && Hero.LearnSkill(document, replace);

        // 단어를 정해진 수만큼 발견한 도감 보상(징표 + 골드)을 지급한다 (#147 — 단어장 하나에 보상 여러 개). 보상마다 한 번만.
        // 나중에 단어가 추가돼 완성률이 내려가도 받은 보상은 그대로 유지
        public List<DexCompletion> ClaimDexRewards(IEnumerable<WordDatabase> regions)
        {
            var completed = new List<DexCompletion>();
            foreach (var region in regions)
            {
                if (region == null) continue;
                var progress = Dex.GetProgress(region, Vocabulary);
                foreach (var reward in region.Rewards)
                {
                    if (string.IsNullOrEmpty(reward.RegionId) || Record.HasClaimedRegion(reward.RegionId)) continue;
                    if (!Dex.IsEarned(reward, progress)) continue;

                    Record.MarkRegionClaimed(reward.RegionId);
                    if (reward.Keepsake != null) Inventory.Add(reward.Keepsake);
                    if (reward.Gold > 0) Inventory.AddGold(reward.Gold);
                    completed.Add(new DexCompletion(region, reward));
                }
            }
            return completed;
        }

        // 보물상자는 상자마다 한 번만 열린다 (세이브에 기록). 강화 재료·골드·성유물을 얻는 곳
        public ChestResult OpenChest(FieldArea area, Vector2Int position)
        {
            string chestId = area.ChestId(position);
            if (World.IsChestOpened(chestId)) return new ChestResult(true, null, 0, 0);

            var content = area.GetChestContent(position);
            World.MarkChestOpened(chestId);
            if (content == null) return new ChestResult(true, null, 0, 0);

            if (content.Item != null && content.Count > 0) Inventory.Add(content.Item, content.Count);
            if (content.Gold > 0) Inventory.AddGold(content.Gold);
            var relic = GrantRelic(content.Relic);
            return new ChestResult(false, content.Item, content.Count, content.Gold, relic);
        }

        // 지도 화면의 '남은 보물상자' — 맵의 상자 칸 중 아직 안 연 것
        public int RemainingChests(FieldArea area)
        {
            var map = area.Map;
            int remaining = 0;
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                if (map.Get(cell) == FieldTile.Chest && !World.IsChestOpened(area.ChestId(cell))) remaining++;
            }
            return remaining;
        }

        // 지도 화면의 '탐험 N%' — 벽이 아닌 칸 중 가 본 칸
        public (int explored, int total) ExplorationProgress(FieldArea area)
        {
            var map = area.Map;
            int explored = 0, total = 0;
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                if (map.Get(cell) == FieldTile.Wall) continue;
                total++;
                if (World.IsExplored(area.AreaId, cell)) explored++;
            }
            return (explored, total);
        }

        public SaveData ToSaveData(DateTime nowUtc)
        {
            var relics = new List<RelicSaveData>();
            foreach (var relic in Hero.Relics)
                relics.Add(new RelicSaveData(relic.Data.RelicId, relic.Level, Hero.SlotOf(relic)));
            var skills = new List<string>();
            foreach (var slot in Hero.SkillSlots) skills.Add(slot.Key);
            var savedCompanions = new List<CompanionSaveData>();
            foreach (var companion in companions)
                savedCompanions.Add(new CompanionSaveData(companion.Data.CompanionId, companion.Level, companion.Exp, companion.CurrentHp));
            return new SaveData(nowUtc, new HeroSaveData(Hero.Level, Hero.Exp, Hero.CurrentHp), relics,
                    Inventory, Vocabulary, Record, World).WithSkillSlots(skills, Hero.BasicSeatSlot?.Key).WithTutorials(Tutorials.Seen)
                .WithNotices(Notices.Seen).WithCompanions(savedCompanions, PartyCompanion?.Data.CompanionId).WithHeroLook(Hero.CustomName, Hero.LookId)
                .WithPotionEffects(Effects.NewWordsLeft, Effects.QuietStepsLeft).WithCourse(CourseId).WithMailbox(Mailbox);
        }

        // 세이브에 있는 성유물을 찾을 수 없으면(삭제·id 변경) 빼고 경고를 남긴다. 성유물이 하나도 없으면 시작 성유물로 채운다.
        // v1(몬스터 파티) 세이브는 파티에서 가장 높은 레벨을 주인공 레벨로 — 가장 소중한 단어 학습 기록은 그대로 유지
        public static GameSession FromSaveData(SaveData data, GameDatabase database, HeroData heroData)
        {
            var warnings = new List<string>();
            Hero hero;
            if (data.Version < 2)
            {
                int level = heroData.StartLevel;
                foreach (var monster in data.LegacyParty) level = Math.Max(level, monster.Level);
                hero = new Hero(heroData, level);
                warnings.Add($"예전 세이브(몬스터 파티)를 주인공 Lv{hero.Level}로 바꿨습니다");
            }
            else
            {
                hero = new Hero(heroData, data.Hero.Level, data.Hero.Exp);
                foreach (var saved in data.Relics)
                {
                    var relic = database != null ? database.FindRelic(saved.RelicId) : null;
                    if (relic == null)
                    {
                        warnings.Add($"세이브의 성유물 '{saved.RelicId}'를 찾을 수 없어 제외했습니다");
                        continue;
                    }
                    hero.RestoreRelic(relic, saved.Level, saved.Slot);
                }
            }
            hero.Rename(data.HeroName); // 이름·모습 (#124) — 예전 세이브는 빈 문자열 = 아직 안 정함
            hero.SetLook(data.HeroLook);

            if (hero.Relics.Count == 0)
            {
                foreach (var relic in heroData.StartingRelics) if (relic != null) hero.AddRelic(relic);
            }

            // 전에 끼운 칸이 사라져 하나도 안 끼운 상태면 가진 것부터 끼운다
            if (hero.EquippedCount == 0)
                foreach (var relic in hero.Relics) hero.Equip(relic);

            if (data.HasSkillSlots) RestoreSkillSlots(hero, data, database, warnings);
            else
            {
                // 기술 칸 정보가 없는 예전 세이브: 끼운 칸 순서대로 성유물 기술 (예전과 같은 기술 구성)
                for (int i = 0; i < hero.SlotCount; i++)
                {
                    var relic = hero.SlotAt(i);
                    if (relic != null && hero.HasSkillRoom) hero.PlaceRelicSkill(relic);
                }
            }

            if (data.Version >= 2 && data.Hero.CurrentHp > 0) hero.SetHp(data.Hero.CurrentHp);
            else hero.RestoreFully(); // v1이거나 쓰러진 채로 저장됐다면(패배 직후 앱 종료 등) 회복한 것으로

            var session = new GameSession(hero, data.Inventory, data.Vocabulary, data.Record, data.World);
            session.Tutorials = new TutorialProgress(data.Tutorials);
            session.Notices = new UpdateNotices(data.Notices);
            session.Effects = new PotionEffects(data.NewWordsLeft, data.QuietStepsLeft);
            session.Mailbox = data.Mailbox;
            RestoreCourse(session, data, database, warnings);
            RestoreCompanions(session, data, database, warnings);
            session.loadWarnings.AddRange(warnings);
            if (database != null)
                foreach (var area in database.Areas)
                    if (area != null) BossGate.DiscardUsedKey(area, session); // 예전 세이브에 남은 다 쓴 열쇠 (#147)
            return session;
        }

        // 단어장 (#273): 1.3까지의 세이브엔 칸이 없음 → 이미 하던 세이브(단어를 만났거나·싸웠거나·모습을 정함)는 수능·내신,
        // 막 만든 세이브(고르는 화면에서 앱을 끔)는 빈 채로 → 다시 고름. 모르는 id(더 새 버전의 단어장)는 id를 지키고 기본 단어로
        private static void RestoreCourse(GameSession session, SaveData data, GameDatabase database, List<string> warnings)
        {
            string id = data.Course;
            bool started = data.Vocabulary.Entries.Count > 0 || data.Record.BattlesFought > 0 || !string.IsNullOrEmpty(data.HeroLook);
            if (string.IsNullOrEmpty(id))
            {
                if (!started) return;
                id = WordCourses.DefaultId;
            }
            var course = database != null ? database.FindCourse(id) : null;
            if (course == null && id != WordCourses.DefaultId) warnings.Add($"세이브의 단어장 '{id}'를 찾을 수 없어 기본 단어로 합니다");
            session.Course = course;
            session.CourseId = id;
            WordCourses.Active = course;
        }

        // 동료 (#77): 찾을 수 없는 동료는 빼고 경고. 쓰러진 채(HP 0) 저장됐으면 쓰러진 채로 (#343 사용자 — 앱을 껐다 켜면 HP가 가득 차서 돌아왔음).
        // 주인공까지 쓰러진 채 저장됐으면(패배 직후 앱 종료) 둘 다 회복한 것으로 — RestoreHero와 같게
        private static void RestoreCompanions(GameSession session, SaveData data, GameDatabase database, List<string> warnings)
        {
            foreach (var saved in data.Companions)
            {
                var companionData = database != null ? database.FindCompanion(saved.CompanionId) : null;
                if (companionData == null)
                {
                    warnings.Add($"세이브의 동료 '{saved.CompanionId}'를 찾을 수 없어 제외했습니다");
                    continue;
                }
                if (session.HasCompanion(companionData)) continue;
                var companion = new Companion(companionData, saved.Level, saved.Exp);
                if (saved.CurrentHp > 0 || data.Hero.CurrentHp > 0) companion.SetHp(saved.CurrentHp);
                session.companions.Add(companion);
                if (saved.CompanionId == data.PartyCompanionId) session.PartyCompanion = companion;
            }
        }

        // 저장된 기술 칸 순서대로 되살린다. 끼우지 않은 성유물·찾을 수 없는 기술문서는 건너뜀
        // (저장된 칸 정보가 없는 예전 세이브는 FromSaveData가 끼운 성유물 기술로 채운다)
        private static void RestoreSkillSlots(Hero hero, SaveData data, GameDatabase database, List<string> warnings)
        {
            hero.ClearSkillSlots();
            var seat = SlotFromKey(hero, data.BasicSeat, database); // 먼저 — 그래야 그 기술이 기술 칸에 또 들어가지 않음
            if (seat != null && (seat.Relic == null || hero.IsEquipped(seat.Relic))) hero.RestoreBasicSeat(seat);
            foreach (var key in data.SkillSlots)
            {
                if (key == null) continue;
                if (key.StartsWith("relic:"))
                {
                    var relic = database != null ? database.FindRelic(key.Substring(6)) : null;
                    var owned = relic != null ? hero.Find(relic) : null;
                    if (owned != null) hero.PlaceRelicSkill(owned);
                }
                else if (key.StartsWith("doc:"))
                {
                    var document = database != null ? database.FindItem(key.Substring(4)) : null;
                    if (document == null || !document.IsSkillDocument || !hero.LearnSkill(document))
                        warnings.Add($"세이브의 기술 '{key}'를 찾을 수 없어 기술 칸에서 뺐습니다");
                }
            }
        }

        private static SkillSlot SlotFromKey(Hero hero, string key, GameDatabase database)
        {
            if (string.IsNullOrEmpty(key) || database == null) return null;
            if (key.StartsWith("relic:"))
            {
                var relic = database.FindRelic(key.Substring(6));
                var owned = relic != null ? hero.Find(relic) : null;
                return owned != null ? new SkillSlot(owned) : null;
            }
            if (!key.StartsWith("doc:")) return null;
            var document = database.FindItem(key.Substring(4));
            return document != null && document.IsSkillDocument ? new SkillSlot(document) : null;
        }

        private static Hero CreateHero(HeroData heroData, int level)
        {
            if (heroData == null) throw new ArgumentNullException(nameof(heroData), "주인공 데이터가 없습니다");
            var hero = new Hero(heroData, level);
            foreach (var relic in heroData.StartingRelics) if (relic != null) hero.AddRelic(relic);
            hero.RestoreFully();
            return hero;
        }
    }
}
