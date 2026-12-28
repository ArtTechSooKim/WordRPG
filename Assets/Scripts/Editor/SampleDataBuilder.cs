using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Heroes;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.Words;

namespace WordRPG.EditorTools
{
    // 샘플 데이터(주인공·성유물·스킬·아이템·적 몬스터·출현표·지역 — 초원·서고·숲) 생성. 이미 있는 에셋은 건드리지 않으므로
    // 인스펙터에서 수치를 고친 뒤 다시 실행해도 안전하다. 배치모드: -executeMethod WordRPG.EditorTools.SampleDataBuilder.Build
    public static class SampleDataBuilder
    {
        private const string Root = "Assets/Data";

        public const string HeroPath = Root + "/Hero/hero.asset";

        [MenuItem("WordRPG/Data/Create Sample Data")]
        public static void Build()
        {
            // --- 아이템: 성유물 강화 재료 (전투·보물상자·보스에서 얻음. 상점에서는 팔지 않음) ---
            var shinyInk = Item("shiny_ink", "빛나는 잉크", "깃펜을 강화하는 반짝이는 잉크.", new Color(0.3f, 0.4f, 1f));
            var hardCover = Item("hard_cover", "단단한 표지", "백과사전·기억의 성배를 강화하는 두꺼운 가죽 표지.", new Color(0.55f, 0.35f, 0.2f));
            var sparkleDust = Item("sparkle_dust", "반짝 가루", "등불·마법 지팡이를 강화하는 빛나는 가루.", new Color(1f, 0.9f, 0.4f));

            // --- 누군가의 기록 (#200): 상자에서 얻어 도감에서 읽음. 단어를 찾을수록 일그러진 줄이 선명해짐 ---
            var diaryJournal = Item("journal_diary", "누군가의 일기",
                "누군가 서고에 남기고 간 일기. 모르는 단어가 있는 줄은 글자가 일그러져 읽을 수 없다.",
                new Color(0.55f, 0.32f, 0.2f), ItemKind.Journal);
            var survivalJournal = Item("journal_survival", "누군가의 생존일지",
                "누군가 숲에 남기고 간 생존일지. 진흙투성이다. 모르는 단어가 있는 줄은 글자가 일그러져 읽을 수 없다.",
                new Color(0.4f, 0.45f, 0.22f), ItemKind.Journal);

            // --- 상처약 (상점에서 판매, 필드·전투에서 사용) ---
            var potion = Item("potion", "상처약", "상처에 바르면 HP를 40 회복한다. 필드·전투에서 쓸 수 있다.",
                new Color(0.9f, 0.35f, 0.3f), ItemKind.Consumable, 40);
            var largePotion = Item("potion_large", "큰 상처약", "HP를 120 회복하는 진한 약. 필드·전투에서 쓸 수 있다.",
                new Color(0.85f, 0.2f, 0.3f), ItemKind.Consumable, 120);
            // --- 숲 상점부터 파는 물약 (#146 사용자): 특제 상처약은 큰 상처약에 비례한 값, 효과 물약은 필드에서 마심 ---
            var greatPotion = Item("potion_great", "특제 상처약", "HP를 240 회복하는 특제 약. 필드·전투에서 쓸 수 있다.",
                new Color(0.95f, 0.45f, 0.25f), ItemKind.Consumable, 240);
            var quietPotion = Item("potion_quiet", "살금살금 물약", "마시면 100걸음 동안 몬스터를 만나지 않는다. 필드에서 쓸 수 있다.",
                new Color(0.45f, 0.75f, 0.85f), ItemKind.Consumable, effect: ItemEffect.Quiet, effectAmount: 100);
            var curiousPotion = Item("potion_curious", "호기심 물약", "마시면 전투 문제에 새 단어만 10개 나온다. 보스전에선 듣지 않는다. 필드에서 쓸 수 있다.", // #265
                new Color(1f, 0.82f, 0.3f), ItemKind.Consumable, effect: ItemEffect.NewWords, effectAmount: 10);
            // #232 사용자: 숲은 특제 상처약까지, 효과 물약 두 가지는 정글 상점부터 (값도 밸런스로 올림)
            var forestPotions = new[] { new ShopEntry(potion, 30), new ShopEntry(largePotion, 90), new ShopEntry(greatPotion, 180) };
            var junglePotions = new[] { new ShopEntry(potion, 30), new ShopEntry(largePotion, 90), new ShopEntry(greatPotion, 180),
                new ShopEntry(quietPotion, 2000), new ShopEntry(curiousPotion, 10000) };

            // --- 지역 도감 완성 징표 (지역 특색에 맞는 기념물) ---
            var meadowKeepsake = Item("keepsake_meadow", "네잎클로버 책갈피",
                "초원에서 단어를 모아 받은 증표. 행운을 부르는 네잎클로버가 곱게 눌려 있다.", new Color(0.35f, 0.8f, 0.35f), ItemKind.Keepsake);
            var forestKeepsake = Item("keepsake_forest", "도토리 책갈피",
                "숲에서 단어를 모아 받은 증표. 반질반질한 도토리가 매달려 있다.", new Color(0.6f, 0.4f, 0.2f), ItemKind.Keepsake);
            var libraryKeepsake = Item("keepsake_library", "깃털 책갈피",
                "초원과 잊혀진 서고의 단어를 모두 찾은 증표. 오래된 책장 사이에서 찾은 깃털이 끼워져 있다.", new Color(0.95f, 0.85f, 0.6f), ItemKind.Keepsake);

            // --- 기술: 기본기는 쉬운 영→한, 성유물 기술은 대부분 어려운 한→영 ---
            var swing = Skill("hero_swing", "휘두르기", "들고 있는 사전으로 힘껏 휘두른다.", SkillKind.Damage, SkillTarget.SingleEnemy, 18, QuizDirection.EnglishToMeaning);
            var inkSplash = Skill("nib_ink_splash", "잉크 뿌리기", "적 전체에 잉크를 뿌린다.", SkillKind.Damage, SkillTarget.AllEnemies, 14, QuizDirection.MeaningToEnglish);
            var inkStorm = Skill("quill_ink_storm", "잉크 폭풍", "거센 잉크 폭풍으로 적 전체를 공격한다.", SkillKind.Damage, SkillTarget.AllEnemies, 22, QuizDirection.MeaningToEnglish);
            var bookShield = Skill("shell_book_shield", "책 방패", "두꺼운 책으로 몸을 가려 보호막을 친다.", SkillKind.Guard, SkillTarget.AllAllies, 4, QuizDirection.MeaningToEnglish);
            var encycloWall = Skill("tortoise_encyclo_wall", "백과 방벽", "백과사전을 펼쳐 단단한 방벽을 세운다.", SkillKind.Guard, SkillTarget.AllAllies, 10, QuizDirection.MeaningToEnglish);
            var healingLight = Skill("lumi_healing_light", "쪽잠자기", "잠깐 눈을 붙이고 일어나 HP를 회복한다.", SkillKind.Heal, SkillTarget.AllAllies, 8, QuizDirection.MeaningToEnglish);
            var wisdomLight = Skill("lantern_wisdom_light", "지혜의 빛", "지혜의 빛으로 HP를 크게 회복한다.", SkillKind.Heal, SkillTarget.AllAllies, 14, QuizDirection.MeaningToEnglish);
            var spellBolt = Skill("wand_spell_bolt", "철자 번개", "철자를 정확히 외우면 적 하나에게 번개가 떨어진다.", SkillKind.Damage, SkillTarget.SingleEnemy, 26, QuizDirection.MeaningToEnglish);
            var spellStorm = Skill("wand_thunder_spell", "낙뢰 주문", "긴 주문으로 적 하나에게 거대한 벼락을 떨어뜨린다.", SkillKind.Damage, SkillTarget.SingleEnemy, 34, QuizDirection.MeaningToEnglish);
            var recall = Skill("grail_recall", "되찾은 기억", "잊었던 기억을 되찾아 HP를 회복한다.", SkillKind.Heal, SkillTarget.Self, 16, QuizDirection.EnglishToMeaning);
            var blessing = Skill("grail_blessing", "기억의 축복", "되찾은 기억이 빛이 되어 HP를 크게 회복한다.", SkillKind.Heal, SkillTarget.Self, 26, QuizDirection.EnglishToMeaning);
            var vineLash = Skill("whip_vine_lash", "덩굴 휘감기", "덩굴 채찍으로 적 전체를 휘감아 조인다.", SkillKind.Damage, SkillTarget.AllEnemies, 18, QuizDirection.MeaningToEnglish);
            var thornStorm = Skill("whip_thorn_storm", "가시덩굴 폭풍", "가시 돋친 덩굴이 소용돌이치며 적 전체를 휩쓴다.", SkillKind.Damage, SkillTarget.AllEnemies, 28, QuizDirection.MeaningToEnglish);
            var timePause = Skill("hourglass_pause", "멈춘 시간", "모래시계를 뒤집어 잠깐 시간을 멈추고 보호막을 친다.", SkillKind.Guard, SkillTarget.AllAllies, 8, QuizDirection.MeaningToEnglish);
            var timeRewind = Skill("hourglass_rewind", "되감은 시간", "시간을 되감아 맞을 공격을 미리 막아 낸다.", SkillKind.Guard, SkillTarget.AllAllies, 14, QuizDirection.MeaningToEnglish);
            var sproutHeal = Skill("leaf_sprout_heal", "새싹 치유", "세계수 잎의 새싹 기운으로 HP를 회복한다.", SkillKind.Heal, SkillTarget.Self, 22, QuizDirection.MeaningToEnglish);
            var worldBreath = Skill("leaf_world_breath", "세계수의 숨결", "세계수의 숨결이 온몸을 감싸 HP를 크게 회복한다.", SkillKind.Heal, SkillTarget.Self, 34, QuizDirection.MeaningToEnglish);

            var splat = Skill("slime_splat", "끈적 공격", "끈적한 잉크를 튀긴다.", SkillKind.Damage, SkillTarget.SingleEnemy, 14, QuizDirection.EnglishToMeaning);
            var scratch = Skill("bat_scratch", "낙서 할퀴기", "삐뚤빼뚤한 발톱으로 할퀸다.", SkillKind.Damage, SkillTarget.SingleEnemy, 16, QuizDirection.EnglishToMeaning);
            var forgetFog = Skill("goblin_forget_fog", "망각의 안개", "기억을 흐리는 안개로 주인공을 공격한다.", SkillKind.Damage, SkillTarget.AllEnemies, 10, QuizDirection.EnglishToMeaning);
            var memoryDrain = Skill("boss_memory_drain", "기억 흡수", "빼앗은 기억으로 자신의 HP를 회복한다.", SkillKind.Heal, SkillTarget.Self, 8, QuizDirection.EnglishToMeaning);
            // 까먹대왕 전용 (#120 사용자: 한 방 40 이상 · 힘을 모았다가 기억상실 100 — 까먹깨비 기술과 따로)
            var kingBonk = Skill("boss_forget_bonk", "깜빡 대방망이", "까먹대왕의 커다란 방망이질. 맞으면 머리가 새하얗게 된다.", SkillKind.Damage, SkillTarget.SingleEnemy, 100, QuizDirection.EnglishToMeaning);
            var amnesia = Skill("boss_amnesia", "기억상실", "힘을 잔뜩 모았다가 내리치는 한 방. 맞으면 기억이 하얗게 날아간다.", SkillKind.Damage, SkillTarget.SingleEnemy, 230, QuizDirection.EnglishToMeaning,
                chargeTurns: 1);
            var blankBonk = Skill("goblin_blank_bonk", "깜빡 방망이", "머리를 하얗게 만드는 방망이질.", SkillKind.Damage, SkillTarget.SingleEnemy, 18, QuizDirection.EnglishToMeaning);
            var spore = Skill("mushroom_spell_spore", "철자 포자", "철자를 뒤섞는 포자를 흩뿌린다.", SkillKind.Damage, SkillTarget.AllEnemies, 12, QuizDirection.EnglishToMeaning);
            var squeeze = Skill("snake_squiggle_squeeze", "꼬부랑 조이기", "꼬부랑 글씨처럼 몸을 비틀어 조인다.", SkillKind.Damage, SkillTarget.SingleEnemy, 20, QuizDirection.EnglishToMeaning);
            var peck = Skill("owl_question_peck", "물음표 쪼기", "'그게 뭐더라?' 하며 부리로 쫀다.", SkillKind.Damage, SkillTarget.SingleEnemy, 18, QuizDirection.EnglishToMeaning);
            // 헷갈너구리 (#144 사용자: 서고 보스보다 너무 약함 — 비슷하거나 더 어렵게): 까먹대왕처럼 큰 한 방 + 힘을 모았다가 더 큰 한 방
            var muddle = Skill("raccoon_muddle_whirl", "뒤죽박죽 소용돌이", "힘을 잔뜩 모았다가 단어를 뒤죽박죽 섞는 큰 소용돌이를 일으킨다.", SkillKind.Damage, SkillTarget.AllEnemies, 250, QuizDirection.EnglishToMeaning,
                chargeTurns: 1);
            var tailSlam = Skill("raccoon_tail_slam", "꼬리 후려치기", "커다란 꼬리로 힘껏 후려친다.", SkillKind.Damage, SkillTarget.SingleEnemy, 110, QuizDirection.EnglishToMeaning);
            var acornSnack = Skill("raccoon_acorn_snack", "도토리 간식", "숨겨 둔 도토리를 먹고 HP를 회복한다.", SkillKind.Heal, SkillTarget.Self, 14, QuizDirection.EnglishToMeaning);

            // --- 기술문서로 배우는 기술 (공부 테마). 보스·보물상자에서 문서를 얻는다. 새 기술은 앞으로 더 추가 ---
            var cramBolt = Skill("doc_cram_bolt", "벼락치기", "시험 전날 밤처럼 몰아쳐서 적 하나를 세게 공격한다.", SkillKind.Damage, SkillTarget.SingleEnemy, 30, QuizDirection.MeaningToEnglish);
            var highlightSweep = Skill("doc_highlight_sweep", "형광펜 긋기", "형광펜으로 쭉 그어 적 전체를 공격한다.", SkillKind.Damage, SkillTarget.AllEnemies, 20, QuizDirection.MeaningToEnglish);
            var pencilcaseGuard = Skill("doc_pencilcase_guard", "필통 방패", "단단한 필통으로 몸을 가려 보호막을 친다.", SkillKind.Guard, SkillTarget.AllAllies, 10, QuizDirection.EnglishToMeaning);
            var cramDoc = Item("skilldoc_cram", "기술문서: 벼락치기", "읽으면 기술 '벼락치기'를 배운다. 배워도 사라지지 않아 언제든 다시 배울 수 있다.",
                new Color(0.95f, 0.85f, 0.3f), ItemKind.SkillDocument, taughtSkill: cramBolt);
            var highlightDoc = Item("skilldoc_highlight", "기술문서: 형광펜 긋기", "읽으면 기술 '형광펜 긋기'를 배운다. 배워도 사라지지 않아 언제든 다시 배울 수 있다.",
                new Color(0.5f, 0.85f, 0.35f), ItemKind.SkillDocument, taughtSkill: highlightSweep);
            var pencilcaseDoc = Item("skilldoc_pencilcase", "기술문서: 필통 방패", "읽으면 기술 '필통 방패'를 배운다. 배워도 사라지지 않아 언제든 다시 배울 수 있다.",
                new Color(0.75f, 0.55f, 0.4f), ItemKind.SkillDocument, taughtSkill: pencilcaseGuard);

            // --- 성유물 (예전 아군 몬스터 3마리 → 깃펜·백과사전·등불, 그리고 새로 찾는 마법 지팡이·기억의 성배) ---
            var quill = Relic("relic_quill", "깃펜", "펜촉이가 남긴 깃펜. 손에 쥐면 잊고 있던 문장의 첫 글자가 떠오른다.", MonsterRole.Attacker,
                new Color(0.25f, 0.45f, 0.95f), inkSplash, inkStorm, new MonsterStats(0, 4, 0), new MonsterStats(0, 2, 0), shinyInk);
            var book = Relic("relic_book", "백과사전", "책껍질이 지고 다니던 두꺼운 사전. 몇 페이지는 누군가 뜯어 갔다.", MonsterRole.Defender,
                new Color(0.6f, 0.4f, 0.2f), bookShield, encycloWall, new MonsterStats(10, 0, 4), new MonsterStats(4, 0, 1), hardCover);
            var lantern = Relic("relic_lantern", "등불", "등불이가 남긴 작은 등불. 은은한 불빛 아래 잠깐 눈을 붙이면 기운이 돌아온다.", MonsterRole.Supporter,
                new Color(1f, 0.85f, 0.3f), healingLight, wisdomLight, new MonsterStats(15, 0, 0), new MonsterStats(5, 0, 0), sparkleDust);
            var wand = Relic("relic_wand", "마법 지팡이", "철자를 정확히 외우면 번개가 떨어지는 지팡이. 서고 깊은 곳에 잠들어 있었다.", MonsterRole.Attacker,
                new Color(0.55f, 0.45f, 0.95f), spellBolt, spellStorm, new MonsterStats(0, 6, 0), new MonsterStats(0, 2, 0), sparkleDust);
            var grail = Relic("relic_grail", "기억의 성배", "까먹대왕이 삼켰던 기억이 담긴 잔. 잊었던 힘을 되찾아 준다.", MonsterRole.Supporter,
                new Color(1f, 0.75f, 0.2f), recall, blessing, new MonsterStats(20, 0, 2), new MonsterStats(5, 0, 1), hardCover);
            // 숲 (두 번째 지역): 상자 2개 + 보스 보상
            var whip = Relic("relic_whip", "덩굴 채찍", "숲의 덩굴을 엮어 만든 채찍. 단어를 정확히 외우면 적 전체를 휘감는다.", MonsterRole.Attacker,
                new Color(0.35f, 0.65f, 0.3f), vineLash, thornStorm, new MonsterStats(0, 6, 0), new MonsterStats(0, 2, 0), shinyInk);
            var hourglass = Relic("relic_hourglass", "시간의 모래시계", "뒤집으면 잠깐 시간이 멈추는 모래시계. 버섯 공터 깊은 곳에 묻혀 있었다.", MonsterRole.Defender,
                new Color(0.85f, 0.65f, 0.35f), timePause, timeRewind, new MonsterStats(15, 0, 5), new MonsterStats(5, 0, 2), hardCover);
            var leaf = Relic("relic_leaf", "세계수 잎", "헷갈너구리가 품고 있던 세계수의 잎. 아직 가 보지 않은 땅의 윤곽이 희미하게 비친다.", MonsterRole.Supporter,
                new Color(0.45f, 0.8f, 0.35f), sproutHeal, worldBreath, new MonsterStats(30, 2, 2), new MonsterStats(6, 1, 1), sparkleDust);

            // --- 주인공: 혼자 싸운다. 시작 성유물은 깃펜 하나 ---
            HeroAsset(swing, quill);

            // --- 적 몬스터 ---
            var inkSlime = Monster("ink_slime", "잉크 슬라임", "쏟아진 잉크가 뭉쳐 생긴 슬라임.", MonsterRole.Attacker,
                new Color(0.35f, 0.2f, 0.5f), new MonsterStats(22, 9, 8), new MonsterStats(5, 2, 2), new[] { splat },
                enemyExp: 6, enemyGold: 5, drops: new[] { new ItemDrop(shinyInk, 0.4f), new ItemDrop(hardCover, 0.15f) });
            var scribbleBat = Monster("scribble_bat", "낙서 박쥐", "공책 귀퉁이 낙서에서 태어난 박쥐.", MonsterRole.Attacker,
                new Color(0.5f, 0.5f, 0.55f), new MonsterStats(18, 11, 6), new MonsterStats(4, 2, 1), new[] { scratch },
                enemyExp: 7, enemyGold: 6, drops: new[] { new ItemDrop(sparkleDust, 0.4f), new ItemDrop(shinyInk, 0.15f) });
            var forgetGoblin = Monster("forget_goblin", "까먹깨비", "외운 단어를 까먹게 만드는 도깨비. 던전 깊은 곳에 산다.", MonsterRole.Defender,
                new Color(0.2f, 0.7f, 0.6f), new MonsterStats(40, 12, 10), new MonsterStats(8, 3, 2), new[] { forgetFog, blankBonk },
                enemyExp: 15, enemyGold: 20, drops: new[] { new ItemDrop(hardCover, 0.6f), new ItemDrop(sparkleDust, 0.3f) });

            // --- 보스: 잊혀진 서고 꼭대기의 까먹대왕. 강화 재료 3종 + 성유물 '기억의 성배' ---
            var forgetKing = Monster("boss_forget_king", "까먹대왕", "까먹깨비들의 우두머리. 서고의 기억을 몽땅 먹어 치우고 있다.", MonsterRole.Attacker,
                new Color(0.15f, 0.6f, 0.55f), new MonsterStats(100, 14, 12), new MonsterStats(16, 3, 2), new[] { memoryDrain, amnesia }, // HP 2배 (#120). 깜빡 대방망이는 뺌 (#236 사용자: 보호막 깨기 없앰, 힘 모으기는 남김)
                enemyExp: 25, enemyGold: 30,
                drops: new[] { new ItemDrop(shinyInk, 1f), new ItemDrop(hardCover, 1f), new ItemDrop(sparkleDust, 1f) });

            // --- 숲의 적 (두 번째 지역, Lv7~10) + 보스 헷갈너구리 ---
            var spellMushroom = Monster("spell_mushroom", "철자버섯", "철자를 뒤섞는 포자를 뿜는 버섯. 숲 그늘에 무리 지어 산다.", MonsterRole.Attacker,
                new Color(0.85f, 0.3f, 0.3f), new MonsterStats(26, 12, 9), new MonsterStats(5, 2, 2), new[] { spore },
                enemyExp: 10, enemyGold: 9, drops: new[] { new ItemDrop(shinyInk, 0.35f), new ItemDrop(sparkleDust, 0.2f) });
            var squiggleSnake = Monster("squiggle_snake", "꼬부랑뱀", "몸을 꼬부랑 글씨처럼 비틀어 읽는 사람을 헷갈리게 하는 뱀.", MonsterRole.Attacker,
                new Color(0.4f, 0.65f, 0.3f), new MonsterStats(24, 14, 8), new MonsterStats(5, 3, 1), new[] { squeeze },
                enemyExp: 11, enemyGold: 10, drops: new[] { new ItemDrop(hardCover, 0.35f), new ItemDrop(shinyInk, 0.2f) });
            var questionOwl = Monster("question_owl", "물음표부엉이", "무엇이든 '그게 뭐더라?' 하고 되묻는 부엉이. 밤낮없이 숲을 지킨다.", MonsterRole.Defender,
                new Color(0.85f, 0.5f, 0.25f), new MonsterStats(34, 12, 12), new MonsterStats(6, 2, 2), new[] { peck },
                enemyExp: 13, enemyGold: 12, drops: new[] { new ItemDrop(sparkleDust, 0.4f), new ItemDrop(hardCover, 0.2f) });
            var muddleRaccoon = Monster("boss_muddle_raccoon", "헷갈너구리", "숲의 단어를 뒤죽박죽 섞어 버리는 커다란 너구리. 숲 깊은 공터에 산다.", MonsterRole.Attacker,
                new Color(0.8f, 0.35f, 0.25f), new MonsterStats(100, 16, 14), new MonsterStats(16, 3, 2), new[] { muddle, tailSlam, acornSnack }, // HP·기술 #144
                enemyExp: 45, enemyGold: 60,
                drops: new[] { new ItemDrop(shinyInk, 1f, 2), new ItemDrop(hardCover, 1f, 2), new ItemDrop(sparkleDust, 1f, 2) });

            // --- 수련 (#44): 허수아비. 기술이 없어 공격하지 않고, 맞아도 HP가 줄지 않는다. 레벨 = 주인공 레벨 ---
            Monster("training_scarecrow", "허수아비", "수련장의 허수아비. 아무리 때려도 끄떡없어서 기술을 연습하기 좋다.", MonsterRole.Defender,
                new Color(0.85f, 0.7f, 0.35f), new MonsterStats(30, 10, 10), new MonsterStats(4, 2, 2), new SkillData[0],
                enemyExp: 0, enemyGold: 0, trainingDummy: true);

            // --- 출현표 ---
            var meadowEncounters = Encounters("meadow_field", 1, 2,
                new EncounterTable.Entry(inkSlime, 1, 3, 10),
                new EncounterTable.Entry(scribbleBat, 1, 3, 8));
            var dungeonEncounters = Encounters("word_dungeon", 1, 3,
                new EncounterTable.Entry(forgetGoblin, 3, 5, 5),
                new EncounterTable.Entry(inkSlime, 2, 4, 5),
                new EncounterTable.Entry(scribbleBat, 2, 4, 5));
            var forestEncounters = Encounters("forest_field", 1, 3,
                new EncounterTable.Entry(spellMushroom, 7, 9, 10),
                new EncounterTable.Entry(squiggleSnake, 7, 10, 8),
                new EncounterTable.Entry(questionOwl, 8, 10, 6));

            // 단어장(CSV에서 만들어짐)에 지역 정보와 도감 완성 보상 지정. 이미 지정돼 있으면 건드리지 않음
            WordCsvImporter.ImportAll();
            // 단어장 (#147 사용자): 초원·서고가 150개, 숲·정글·동굴이 300개를 같이 씀. 징표는 지역마다 그대로 — 발견한 수에 닿을 때마다
            ConfigureRegion(CommonWords, "common", "초원·서고",
                new DexReward("meadow", "초원", meadowKeepsake, 500, 75, 1),
                new DexReward("library", "잊혀진 서고", libraryKeepsake, 600, 0, 2));
            SetJournal(CommonWords, diaryJournal);
            // (#62) 서고도 자기 단어장: 교육과정 기본 어휘 중·고 공통 중 어려운 600

            // --- 필드: 초원. 보물상자는 맵의 C를 위→아래, 왼→오른 순으로 대응 (강화 재료·성유물을 얻는 곳) ---
            Area("meadow", "초원", MeadowMap, meadowEncounters,
                AssetDatabase.LoadAssetAtPath<WordDatabase>(CommonWords),
                new ChestContent(sparkleDust, 2),        // 북서: 오래된 숲 풀숲 오솔길 끝
                new ChestContent(hardCover, 2),          // 북동: 작은 못 옆 풀숲
                new ChestContent(null, 0, 50, book),     // 호수 곶 끝 — 두 번째 성유물
                new ChestContent(pencilcaseDoc, 1, 30),  // 서쪽 덤불 속 숨은 상자 — 기술문서: 필통 방패
                new ChestContent(shinyInk, 2),           // 남동: 나무 고리 안 숨은 공터
                new ChestContent(potion, 2));            // 마을 동쪽 길 아래 풀숲

            // --- 마을 상점: 상처약 (강화 재료는 팔지 않음 — 사용자 결정, 진화가 너무 쉬워서) ---
            var meadowShop = ShopAsset("meadow_shop", "초원 마을 잡화점",
                new ShopEntry(potion, 30), new ShopEntry(largePotion, 90));
            AssignShopIfEmpty("Assets/Data/Areas/meadow.asset", meadowShop);

            // --- 던전: 잊혀진 서고 (초원 북쪽 동굴 입구로 연결). 단어장은 서고 것 (#62 — 예전에는 초원과 같았음) ---
            Area("library", "잊혀진 서고", LibraryMap, dungeonEncounters,
                AssetDatabase.LoadAssetAtPath<WordDatabase>(CommonWords),
                new ChestContent(null, 0, 120),          // 보스 앞 회랑 왼쪽 구석
                new ChestContent(diaryJournal, 1),       // 보스 문 앞 회랑 오른쪽 벽감 — 누군가의 일기 (#200)
                new ChestContent(null, 0, 100, lantern), // 서쪽 열람실
                new ChestContent(null, 0, 80, wand),     // 동쪽 잉크 서고
                new ChestContent(largePotion, 1),        // 샘의 방 옆 벽감
                new ChestContent(shinyInk, 3));          // 아래 서가 막다른 곳
            ConfigureAreaIfNew("Assets/Data/Areas/library.asset", so =>
            {
                Prop(so, "theme").enumValueIndex = (int)FieldTheme.Library;
                Prop(so, "encounterRate").floatValue = 0.14f;
                var boss = Prop(so, "boss");
                boss.FindPropertyRelative("species").objectReferenceValue = forgetKing;
                boss.FindPropertyRelative("level").intValue = 7;
                boss.FindPropertyRelative("rewardRelic").objectReferenceValue = grail;
                boss.FindPropertyRelative("rewardItem").objectReferenceValue = cramDoc;
            });
            // --- 두 번째 지역: 숲 (2단계 단어). 초원 마을 동쪽 출입구 — 서고 보스를 물리치면 열린다 ---
            // 상자는 맵의 위→아래, 왼→오른 순 — 미로 상자(#279)가 사이사이에 끼어 있음 (예전 상자는 위치로 그대로 — UpgradeForestMaze)
            var forestMaze = new[]
            {
                new ChestContent(greatPotion, 2),       // 미로: 이끼 언덕 끝 — 특제 상처약 2
                new ChestContent(sparkleDust, 3),       // 미로: 고사리 능선 끝
                new ChestContent(hardCover, 3),         // 미로: 늪가 덤불
                new ChestContent(shinyInk, 3, 100),     // 미로: 안개 골짜기 동쪽
                new ChestContent(null, 0, 200),         // 미로: 열쇠 공터
            };
            Area("forest", "숲", ForestMap, forestEncounters,
                AssetDatabase.LoadAssetAtPath<WordDatabase>(AdvancedWords),
                forestMaze[0],
                forestMaze[1],
                new ChestContent(null, 0, 60, whip),     // 부엉이 골짜기 북서 끝 — 덩굴 채찍
                new ChestContent(hardCover, 3),          // 골짜기 위 풀숲
                new ChestContent(shinyInk, 3),           // 개울 건너 징검다리
                forestMaze[2],
                forestMaze[3],
                new ChestContent(sparkleDust, 3),        // 늪 한가운데
                new ChestContent(null, 0, 60, hourglass),// 버섯 공터 — 시간의 모래시계
                new ChestContent(survivalJournal, 1),    // 야영지 아래 틈 — 누군가의 생존일지 (#200)
                new ChestContent(null, 0, 150),          // 버섯 공터 아래 구석
                forestMaze[4]);
            var forestShop = ShopAsset("forest_shop", "숲속 쉼터 가게", forestPotions);
            AssignShopIfEmpty("Assets/Data/Areas/forest.asset", forestShop);
            SetFullVersionArea("Assets/Data/Areas/forest.asset"); // 숲부터는 정식판 (#40)
            // 보스의 사전 (#45): 보스를 물리치면 그 맵 쉼터의 받침대(L)에 놓인다 — 서고는 샘의 방, 숲은 입구 야영지
            SetDictionary("Assets/Data/Areas/library.asset", "서고의 사전");
            SetDictionary("Assets/Data/Areas/forest.asset", "숲의 사전");
            ConfigureAreaIfNew("Assets/Data/Areas/forest.asset", so =>
            {
                Prop(so, "theme").enumValueIndex = (int)FieldTheme.Forest;
                Prop(so, "encounterRate").floatValue = 0.13f;
                var boss = Prop(so, "boss");
                boss.FindPropertyRelative("species").objectReferenceValue = muddleRaccoon;
                boss.FindPropertyRelative("level").intValue = 12;
                boss.FindPropertyRelative("rewardRelic").objectReferenceValue = leaf;
                boss.FindPropertyRelative("rewardItem").objectReferenceValue = highlightDoc;
            });

            // 보스 방 문 (#76, 사용자 결정): 맵에 숨긴 열쇠(K)를 찾고 그 지역 단어 40개를 발견해야 보스 방(G)이 열린다
            var libraryKey = Item("library_key", "서고 열쇠", "잊혀진 서고 깊은 곳, 보스 방 문을 여는 금빛 열쇠.",
                new Color(1f, 0.8f, 0.25f), ItemKind.Key);
            var forestKey = Item("forest_key", "숲 열쇠", "숲 깊은 곳, 보스 방 문을 여는 은빛 열쇠.",
                new Color(0.8f, 0.82f, 0.86f), ItemKind.Key);
            AddGateToMap("Assets/Data/Areas/library.asset", LibraryMap);
            AddGateToMap("Assets/Data/Areas/forest.asset", ForestMap);
            SetBossGate("Assets/Data/Areas/library.asset", libraryKey, 40);
            SetBossGate("Assets/Data/Areas/forest.asset", forestKey, 40);

            // --- 동료 (#77, 1.1 메아리 정글): 유적 석판 4개 + 정글 단어 60개 → 아라를 만남 (얻는 곳은 정글을 만들 때 붙임) ---
            var araPebble = Skill("ara_pebble", "돌팔매", "돌을 던져 적 하나를 맞힌다.", SkillKind.Damage, SkillTarget.SingleEnemy, 12, QuizDirection.EnglishToMeaning);
            var araSprout = Skill("ara_sprout", "새싹 치유", "새싹의 힘으로 아군 하나를 치유한다.", SkillKind.Heal, SkillTarget.SingleAlly, 20, QuizDirection.MeaningToEnglish);
            var araEcho = Skill("ara_echo", "메아리 방패", "메아리를 둘러 모두를 지킨다.", SkillKind.Guard, SkillTarget.AllAllies, 8, QuizDirection.EnglishToMeaning);
            Companion("ara", "아라", "유적에 갇혀 고대 단어를 지키던 정글 소녀. 석판의 빈칸을 채워 준 주인공을 따라 함께 떠난다.",
                "정글 소녀 · 회복·보조", new MonsterStats(52, 11, 11), new MonsterStats(6, 2, 2), araPebble, (1, araSprout), (8, araEcho));

            // --- 1.1 메아리 정글 (#80, GDD 9-6): 숲 보스 뒤 새 지역(정식판). 보이는 몬스터 + [선제공격], 깊은 강은 뗏목, 유적에서 아라 ---
            var vineFiber = Item("vine_fiber", "덩굴 섬유", "정글 덩굴에서 뽑은 질긴 섬유. 정글의 성유물을 강화한다.", new Color(0.4f, 0.65f, 0.25f));
            var jungleKeepsake = Item("keepsake_jungle", "메아리 풀잎 책갈피",
                "메아리 정글에서 단어를 모아 받은 증표. 귀에 대면 단어가 메아리처럼 들리는 풀잎이 끼워져 있다.", new Color(0.35f, 0.75f, 0.4f), ItemKind.Keepsake);
            var jungleKey = Item("jungle_key", "정글 열쇠", "메아리 정글 깊은 곳, 빈칸두꺼비의 공터 문을 여는 이끼 낀 열쇠.",
                new Color(0.6f, 0.85f, 0.4f), ItemKind.Key);
            var echoVeil = Skill("flute_echo_veil", "메아리 장막", "피리 소리가 메아리 장막이 되어 모두를 지킨다.", SkillKind.Guard, SkillTarget.AllAllies, 10, QuizDirection.MeaningToEnglish);
            var echoWall = Skill("flute_echo_wall", "겹메아리 방벽", "메아리가 겹겹이 울려 단단한 방벽을 세운다.", SkillKind.Guard, SkillTarget.AllAllies, 16, QuizDirection.MeaningToEnglish);
            var gourdSip = Skill("gourd_sip", "조롱박 한 모금", "시원한 정글 샘물을 나눠 마셔 모두의 HP를 회복한다.", SkillKind.Heal, SkillTarget.AllAllies, 12, QuizDirection.MeaningToEnglish);
            var gourdSpring = Skill("gourd_spring", "솟아나는 샘", "조롱박에서 샘물이 솟아 모두의 HP를 크게 회복한다.", SkillKind.Heal, SkillTarget.AllAllies, 20, QuizDirection.MeaningToEnglish);
            var letterShower = Skill("gem_letter_shower", "글자 소나기", "구슬에 갇혀 있던 글자들이 쏟아져 적 전체를 때린다.", SkillKind.Damage, SkillTarget.AllEnemies, 24, QuizDirection.MeaningToEnglish);
            var letterEcho = Skill("gem_letter_echo", "메아리 글자비", "되찾은 글자가 메아리치며 적 전체에 쏟아진다.", SkillKind.Damage, SkillTarget.AllEnemies, 34, QuizDirection.MeaningToEnglish);
            var flute = Relic("relic_flute", "메아리 피리", "유적에 잠들어 있던 피리. 불면 메아리가 장막처럼 둘러싼다.", MonsterRole.Defender,
                new Color(0.75f, 0.55f, 0.3f), echoVeil, echoWall, new MonsterStats(20, 0, 6), new MonsterStats(6, 0, 2), vineFiber);
            var gourd = Relic("relic_gourd", "정글 조롱박", "강 위쪽 모래톱에 떠밀려 온 조롱박. 함께 다니는 동료까지 시원하게 회복시킨다.", MonsterRole.Supporter,
                new Color(0.85f, 0.7f, 0.35f), gourdSip, gourdSpring, new MonsterStats(25, 0, 2), new MonsterStats(6, 0, 1), vineFiber);
            var letterGem = Relic("relic_letter_gem", "글자 구슬", "빈칸두꺼비가 삼켰던 석판의 글자들이 뭉친 구슬.", MonsterRole.Attacker,
                new Color(0.4f, 0.85f, 0.5f), letterShower, letterEcho, new MonsterStats(0, 8, 0), new MonsterStats(0, 3, 0), vineFiber);
            var fillBlank = Skill("doc_fill_blank", "빈칸 채우기", "빈칸에 꼭 맞는 단어를 떠올려 적 하나를 크게 공격한다.", SkillKind.Damage, SkillTarget.SingleEnemy, 38, QuizDirection.MeaningToEnglish);
            var fillBlankDoc = Item("skilldoc_fill_blank", "기술문서: 빈칸 채우기", "읽으면 기술 '빈칸 채우기'를 배운다. 배워도 사라지지 않아 언제든 다시 배울 수 있다.",
                new Color(0.9f, 0.9f, 0.8f), ItemKind.SkillDocument, taughtSkill: fillBlank);

            var tailGrab = Skill("lizard_tail_grab", "말꼬리 잡기", "말꼬리를 붙잡고 늘어져 끝말을 흐리게 만든다.", SkillKind.Damage, SkillTarget.SingleEnemy, 22, QuizDirection.EnglishToMeaning);
            var plateSplash = Skill("kappa_plate_splash", "물접시 튀기기", "머리 접시의 물을 사방에 튀긴다.", SkillKind.Damage, SkillTarget.AllEnemies, 14, QuizDirection.EnglishToMeaning);
            var batchimSwap = Skill("kappa_batchim_swap", "받침 바꾸기", "받침을 몰래 바꿔 철자를 헷갈리게 한다.", SkillKind.Damage, SkillTarget.SingleEnemy, 20, QuizDirection.EnglishToMeaning);
            var inkMimic = Skill("octopus_ink_mimic", "먹물 흉내", "들은 말을 엉터리로 흉내 내며 먹물을 뿜는다.", SkillKind.Damage, SkillTarget.AllEnemies, 16, QuizDirection.EnglishToMeaning);
            // 빈칸두꺼비 숫자는 #88 시뮬레이션으로 맞춤 (아라와 함께 정답률 80%면 10라운드쯤, 혼자·정답률 60%면 도전)
            var tongueLash = Skill("frog_tongue_lash", "혀 날름", "긴 혀를 잔뜩 말아 힘을 모았다가 힘껏 후려친다.", SkillKind.Damage, SkillTarget.SingleEnemy, 270, QuizDirection.EnglishToMeaning,
                chargeTurns: 1); // 보스가 뒤로 갈수록 세게 (#147)
            var blankCroak = Skill("frog_blank_croak", "빈칸 울음", "개굴! 울음소리에 머릿속이 하얗게 빈칸이 된다. 보호막이 있으면 피해가 40 더 크다.", SkillKind.Damage, SkillTarget.AllEnemies, 120, QuizDirection.EnglishToMeaning);
            var gulp = Skill("frog_gulp", "꿀꺽 삼키기", "석판의 글자를 꿀꺽 삼켜 HP를 회복한다.", SkillKind.Heal, SkillTarget.Self, 10, QuizDirection.EnglishToMeaning);
            var tailLizard = Monster("tail_lizard", "말꼬리 도마뱀", "남의 말꼬리를 잡고 늘어지는 도마뱀. 정글 풀숲을 재빠르게 누빈다.", MonsterRole.Attacker,
                new Color(0.5f, 0.75f, 0.35f), new MonsterStats(28, 14, 10), new MonsterStats(5, 3, 2), new[] { tailGrab },
                enemyExp: 14, enemyGold: 13, drops: new[] { new ItemDrop(vineFiber, 0.4f), new ItemDrop(shinyInk, 0.2f) });
            var batchimKappa = Monster("batchim_kappa", "받침갓파", "머리 접시에 받침을 담고 다니며 몰래 바꿔 치는 갓파. 강가 풀숲에 산다.", MonsterRole.Defender,
                new Color(0.85f, 0.35f, 0.3f), new MonsterStats(36, 13, 13), new MonsterStats(7, 2, 3), new[] { plateSplash, batchimSwap },
                enemyExp: 16, enemyGold: 15, drops: new[] { new ItemDrop(vineFiber, 0.35f), new ItemDrop(hardCover, 0.25f) });
            var mimicOctopus = Monster("mimic_octopus", "흉내문어", "들은 말을 엉터리로 흉내 내는 문어. 깊은 강에 살며 뗏목을 쫓아온다.", MonsterRole.Attacker,
                new Color(0.4f, 0.7f, 0.45f), new MonsterStats(30, 15, 9), new MonsterStats(6, 3, 2), new[] { inkMimic },
                enemyExp: 15, enemyGold: 14, drops: new[] { new ItemDrop(sparkleDust, 0.4f), new ItemDrop(vineFiber, 0.25f) });
            var blankFrog = Monster("boss_blank_frog", "빈칸두꺼비", "유적 석판의 글자를 꿀꺽 삼켜 빈칸으로 만든 거대한 두꺼비. 정글의 메아리를 앗아 갔다.", MonsterRole.Attacker,
                new Color(0.45f, 0.7f, 0.35f), new MonsterStats(124, 30, 12), new MonsterStats(16, 5, 1), new[] { tongueLash, blankCroak, gulp }, // HP·기술 #147
                enemyExp: 70, enemyGold: 90,
                drops: new[] { new ItemDrop(vineFiber, 1f, 3), new ItemDrop(shinyInk, 1f, 2), new ItemDrop(hardCover, 1f, 2), new ItemDrop(sparkleDust, 1f, 2) });
            var jungleEncounters = Encounters("jungle_field", 1, 2,
                new EncounterTable.Entry(tailLizard, 12, 14, 10),
                new EncounterTable.Entry(batchimKappa, 13, 15, 8));
            var riverEncounters = Encounters("jungle_river", 1, 2,
                new EncounterTable.Entry(mimicOctopus, 13, 15, 10));

            const string junglePath = "Assets/Data/Areas/jungle.asset";
            // 보물상자 15개 (맵의 C를 위→아래, 왼→오른 순). 강 위쪽·아래쪽 모래톱 4개는 뗏목에서 [확인] (사용자)
            Area("jungle", "메아리 정글", JungleMap, jungleEncounters,
                AssetDatabase.LoadAssetAtPath<WordDatabase>(AdvancedWords),
                new ChestContent(null, 0, 80, gourd),     // 강 위쪽 모래톱 — 정글 조롱박
                new ChestContent(null, 0, 60, flute),     // 유적 북서 방 — 메아리 피리
                new ChestContent(null, 0, 200),           // 유적 북동 방
                new ChestContent(vineFiber, 3),           // 강 위쪽 모래톱 둘째
                new ChestContent(potion, 3),              // 유적 다리 앞 서쪽 풀밭
                new ChestContent(hardCover, 3),           // 보스 길 옆 풀숲
                new ChestContent(shinyInk, 3),            // 동쪽 기슭 (뗏목)
                new ChestContent(vineFiber, 2),           // 얕은 강 남쪽 풀숲
                new ChestContent(sparkleDust, 3),         // 동쪽 기슭 남쪽
                new ChestContent(largePotion, 1),         // 버섯 늪 나루터 옆
                new ChestContent(null, 0, 150),           // 강 아래쪽 모래톱
                new ChestContent(vineFiber, 3),           // 버섯 늪
                new ChestContent(sparkleDust, 2, 60),     // 동쪽 기슭 맨 아래
                new ChestContent(potion, 2),              // 야영지
                new ChestContent(null, 0, 200));          // 강 아래쪽 모래톱 둘째
            var jungleShop = ShopAsset("jungle_shop", "메아리 야영지 가게", junglePotions);
            AssignShopIfEmpty(junglePath, jungleShop);
            SetFullVersionArea(junglePath); // 정식판에 포함 (추가 결제 없음 — 사용자)
            SetDictionary(junglePath, "정글의 사전");
            SetBossGate(junglePath, jungleKey, 80);
            ConfigureAreaIfNew(junglePath, so =>
            {
                Prop(so, "theme").enumValueIndex = (int)FieldTheme.Jungle;
                Prop(so, "encounterStyle").enumValueIndex = (int)EncounterStyle.Roaming;
                Prop(so, "waterEncounters").objectReferenceValue = riverEncounters;
                Prop(so, "shrineCompanion").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CompanionData>($"{Root}/Companions/ara.asset");
                Prop(so, "shrineWords").intValue = 100;
                var boss = Prop(so, "boss");
                boss.FindPropertyRelative("species").objectReferenceValue = blankFrog;
                boss.FindPropertyRelative("level").intValue = 17;
                boss.FindPropertyRelative("rewardRelic").objectReferenceValue = letterGem;
                boss.FindPropertyRelative("rewardItem").objectReferenceValue = fillBlankDoc;
            });

            // --- 1.2 어두운 밀림 동굴 (#115, GDD 9-7): 정글 강 가운데 섬 밑(정식판, 입장 조건 없음 — 사용자). 어둠 · 글자 반딧돌 8개 · 먹물도롱뇽 ---
            //     숫자는 BalanceSimulationTests(동굴 전투·보스)로 맞춤 — 정글 보스를 이긴 주인공 Lv17~19 + 아라 기준
            var glowMoss = Item("glow_moss", "빛이끼", "동굴 벽에서 은은하게 빛나는 이끼. 동굴의 성유물을 강화한다.", new Color(0.4f, 0.85f, 0.8f));
            var caveKeepsake = Item("keepsake_cave", "반딧불 책갈피",
                "숲과 정글과 동굴의 단어를 모두 찾은 증표. 반딧불 한 마리가 깃들어 은은하게 빛난다.", new Color(1f, 0.9f, 0.4f), ItemKind.Keepsake);
            var caveKey = Item("cave_key", "동굴 열쇠", "어두운 밀림 동굴 깊은 곳, 말줄임덩굴의 방 문을 여는 푸른 수정빛 열쇠.",
                new Color(0.6f, 0.8f, 1f), ItemKind.Key);
            var glowFlash = Skill("lamp_glow_flash", "반딧빛 번쩍", "등잔의 반딧빛이 번쩍 터져 적 전체를 눈부시게 때린다.", SkillKind.Damage, SkillTarget.AllEnemies, 26, QuizDirection.MeaningToEnglish);
            var fireflySwarm = Skill("lamp_firefly_swarm", "반딧불 떼", "깨어난 반딧불이 떼 지어 적 전체를 휘감는다.", SkillKind.Damage, SkillTarget.AllEnemies, 38, QuizDirection.MeaningToEnglish);
            var fullStop = Skill("seed_full_stop", "마침표 찍기", "또박또박 마침표를 찍듯 모두에게 단단한 보호막을 친다.", SkillKind.Guard, SkillTarget.AllAllies, 14, QuizDirection.MeaningToEnglish);
            var periodGrove = Skill("seed_period_grove", "마침표 울타리", "씨앗에서 자란 덩굴 울타리가 모두를 겹겹이 지킨다.", SkillKind.Guard, SkillTarget.AllAllies, 22, QuizDirection.MeaningToEnglish);
            var glowLamp = Relic("relic_glow_lamp", "반딧돌 등잔", "동굴의 반딧돌을 모두 밝히자 천장의 반딧불이 내려와 깃든 등잔. 빛으로 적 전체를 공격한다.", MonsterRole.Attacker,
                new Color(0.45f, 0.85f, 1f), glowFlash, fireflySwarm, new MonsterStats(0, 9, 0), new MonsterStats(0, 3, 0), glowMoss);
            var periodSeed = Relic("relic_period_seed", "마침표 씨앗", "말줄임덩굴이 삼켰던 문장의 끝이 뭉친 씨앗. 끝맺은 문장처럼 단단하다.", MonsterRole.Defender,
                new Color(0.4f, 0.35f, 0.5f), fullStop, periodGrove, new MonsterStats(24, 0, 7), new MonsterStats(7, 0, 2), glowMoss);
            var finishSentence = Skill("doc_finish_sentence", "문장 끝맺기", "말줄임표로 끝난 문장을 끝까지 맺어 적 전체를 공격한다.", SkillKind.Damage, SkillTarget.AllEnemies, 30, QuizDirection.MeaningToEnglish);
            var finishSentenceDoc = Item("skilldoc_finish_sentence", "기술문서: 문장 끝맺기", "읽으면 기술 '문장 끝맺기'를 배운다. 배워도 사라지지 않아 언제든 다시 배울 수 있다.",
                new Color(0.75f, 0.7f, 0.9f), ItemKind.SkillDocument, taughtSkill: finishSentence);

            var blinkBrush = Skill("ghost_blink_brush", "깜빡 스침", "스르륵 스쳐 지나가며 방금 외운 단어를 깜빡 잊게 한다.", SkillKind.Damage, SkillTarget.SingleEnemy, 20, QuizDirection.EnglishToMeaning);
            var chew = Skill("larva_chew", "곱씹기", "단어를 곱씹듯 물고 늘어진다.", SkillKind.Damage, SkillTarget.SingleEnemy, 20, QuizDirection.EnglishToMeaning);
            var silkSpray = Skill("larva_silk_spray", "실 뿜기", "끈끈한 실을 뿜어 모두를 휘감는다.", SkillKind.Damage, SkillTarget.AllEnemies, 14, QuizDirection.EnglishToMeaning);
            var tangleWeb = Skill("spider_tangle_web", "엉킴 거미줄", "철자를 엉키게 하는 거미줄을 흩뿌린다.", SkillKind.Damage, SkillTarget.AllEnemies, 16, QuizDirection.EnglishToMeaning);
            var spellBite = Skill("spider_spell_bite", "철자 깨물기", "단어의 철자 하나를 콱 깨물어 떼어 간다.", SkillKind.Damage, SkillTarget.SingleEnemy, 24, QuizDirection.EnglishToMeaning);
            var inkSpit = Skill("newt_ink_spit", "먹물 뱉기", "웅덩이에서 머금은 먹물을 힘껏 뱉는다.", SkillKind.Damage, SkillTarget.SingleEnemy, 22, QuizDirection.EnglishToMeaning);
            var vineSlam = Skill("vine_slam", "덩굴 후려치기", "굵은 덩굴에 힘을 잔뜩 모았다가 내리친다.", SkillKind.Damage, SkillTarget.SingleEnemy, 310, QuizDirection.EnglishToMeaning,
                chargeTurns: 1); // 보스가 뒤로 갈수록 세게 (#147)
            var ellipsisSpore = Skill("vine_ellipsis_spore", "말줄임 포자", "포자를 흩뿌려 하려던 말이 '…'로 끊기게 한다.", SkillKind.Damage, SkillTarget.AllEnemies, 135, QuizDirection.EnglishToMeaning);
            var swallowSentence = Skill("vine_swallow_sentence", "문장 삼키기", "문장의 끝을 꿀꺽 삼켜 HP를 회복한다.", SkillKind.Heal, SkillTarget.Self, 10, QuizDirection.EnglishToMeaning);
            var blinkGhost = Monster("blink_ghost", "깜빡유령", "방금 외운 단어를 깜빡 잊게 만드는 유령. 빛 밖에서 깜빡깜빡 나타났다 사라진다.", MonsterRole.Attacker,
                new Color(0.8f, 0.85f, 0.95f), new MonsterStats(24, 14, 8), new MonsterStats(5, 3, 2), new[] { blinkBrush },
                enemyExp: 15, enemyGold: 14, drops: new[] { new ItemDrop(glowMoss, 0.35f), new ItemDrop(sparkleDust, 0.2f) });
            var chewLarva = Monster("chew_larva", "곱씹애벌레", "단어를 곱씹고 또 곱씹다 꿀꺽 삼켜 버리는 애벌레. 빛이끼 덤불에 산다.", MonsterRole.Defender,
                new Color(0.75f, 0.8f, 0.45f), new MonsterStats(34, 12, 13), new MonsterStats(7, 2, 3), new[] { chew, silkSpray },
                enemyExp: 17, enemyGold: 16, drops: new[] { new ItemDrop(glowMoss, 0.35f), new ItemDrop(hardCover, 0.25f) });
            var tangleSpider = Monster("tangle_spider", "엉킴거미", "철자를 거미줄로 엉키게 하는 거미. 거미 굴 천장에 매달려 지나가는 사람을 노린다.", MonsterRole.Attacker,
                new Color(0.8f, 0.3f, 0.3f), new MonsterStats(32, 16, 10), new MonsterStats(6, 3, 2), new[] { tangleWeb, spellBite },
                enemyExp: 19, enemyGold: 18, drops: new[] { new ItemDrop(glowMoss, 0.4f), new ItemDrop(shinyInk, 0.25f) });
            var inkNewt = Monster("ink_newt", "먹물도롱뇽", "먹물 웅덩이에 숨어 있다가 튀어나오는 도롱뇽. 지나간 자리마다 먹물 방울이 떨어진다.", MonsterRole.Attacker,
                new Color(0.4f, 0.3f, 0.7f), new MonsterStats(30, 15, 9), new MonsterStats(6, 3, 2), new[] { inkSpit },
                enemyExp: 17, enemyGold: 16, drops: new[] { new ItemDrop(glowMoss, 0.3f), new ItemDrop(shinyInk, 0.3f) });
            var ellipsisVine = Monster("boss_ellipsis_vine", "말줄임덩굴", "문장의 끝을 삼켜 '…'만 남기는 거대한 덩굴. 덩굴로 반딧돌을 덮어 동굴을 캄캄하게 만들었다.", MonsterRole.Attacker,
                new Color(0.35f, 0.6f, 0.35f), new MonsterStats(116, 32, 13), new MonsterStats(16, 5, 1), new[] { vineSlam, ellipsisSpore, swallowSentence }, // HP·기술 #147
                enemyExp: 90, enemyGold: 120,
                drops: new[] { new ItemDrop(glowMoss, 1f, 3), new ItemDrop(vineFiber, 1f, 2), new ItemDrop(shinyInk, 1f, 2), new ItemDrop(hardCover, 1f, 2), new ItemDrop(sparkleDust, 1f, 2) });
            // 말줄임덩굴이 키우는 덩굴 (#246 사용자: Lv5 · HP 50 · 약함 — 광역에 한 번에). 경험치·골드 없음
            var vineTap = Skill("vine_minion_tap", "덩굴 톡", "가느다란 덩굴로 톡 때린다.", SkillKind.Damage, SkillTarget.SingleEnemy, 90, QuizDirection.EnglishToMeaning); // #294 위력 30 → 90
            Monster("vine_minion", "덩굴", "말줄임덩굴이 순식간에 뻗어 낸 가는 덩굴. 약하지만 금세 다시 자란다.", MonsterRole.Attacker,
                new Color(0.45f, 0.7f, 0.4f), new MonsterStats(50, 120, 1), new MonsterStats(0, 0, 0), new[] { vineTap }, enemyExp: 0, enemyGold: 0); // #294 공격력 6 → 120
            var caveEncounters = Encounters("cave_field", 1, 2,
                new EncounterTable.Entry(blinkGhost, 15, 17, 10),
                new EncounterTable.Entry(chewLarva, 15, 18, 8),
                new EncounterTable.Entry(tangleSpider, 16, 18, 6));
            var inkPoolEncounters = Encounters("cave_water", 1, 2,
                new EncounterTable.Entry(inkNewt, 16, 18, 10));

            ConfigureRegion(AdvancedWords, "advanced", "숲·정글·동굴",
                new DexReward("forest", "숲", forestKeepsake, 700, 100, 3),
                new DexReward("jungle", "메아리 정글", jungleKeepsake, 800, 200, 4),
                new DexReward("cave", "어두운 밀림 동굴", caveKeepsake, 900, 0, 5));
            SetJournal(AdvancedWords, survivalJournal);
            const string cavePath = "Assets/Data/Areas/cave.asset";
            // 보물상자 10개 (맵의 C를 위→아래, 왼→오른 순). 성유물은 반딧돌을 모두 밝힌 보상(반딧돌 등잔)과 보스(마침표 씨앗)
            Area("cave", "어두운 밀림 동굴", CaveMap, caveEncounters,
                AssetDatabase.LoadAssetAtPath<WordDatabase>(AdvancedWords),
                new ChestContent(null, 0, 250),           // 옛 광부 쉼터 (숨은 방)
                new ChestContent(glowMoss, 3),            // 수정 굴 (열쇠 옆)
                new ChestContent(largePotion, 2),         // 숨은 틈
                new ChestContent(glowMoss, 2),            // 버섯 굴
                new ChestContent(potion, 3),              // 대동굴 서쪽
                new ChestContent(sparkleDust, 3, 80),     // 거미 굴 깊은 곳
                new ChestContent(glowMoss, 2),            // 거미 굴
                new ChestContent(hardCover, 3),           // 개울가 굴 (레버 옆)
                new ChestContent(potion, 2),              // 반딧불 쉼터
                new ChestContent(shinyInk, 3, 200));      // 무너진 갱도 (숨은 방)
            // 동굴엔 상점 없음 (#232 사용자: 동굴 속 가게는 이상함 — 샘 길도 있고 정글에 가게가 있음)
            SetFullVersionArea(cavePath); // 정식판에 포함 (추가 결제 없음)
            SetDictionary(cavePath, "동굴의 사전");
            SetBossGate(cavePath, caveKey, 120); // #233 사용자: 동굴은 열쇠·단어 대신 반딧돌을 모두 밝히면 열림 (맵에 K 없음 — BossGate.OpensWithStones). 열쇠 아이템은 예전 세이브에 남은 것을 치우려고 둠
            ConfigureAreaIfNew(cavePath, so =>
            {
                Prop(so, "theme").enumValueIndex = (int)FieldTheme.Cave;
                Prop(so, "encounterStyle").enumValueIndex = (int)EncounterStyle.Roaming;
                Prop(so, "waterEncounters").objectReferenceValue = inkPoolEncounters; // 나루터가 없어 웅덩이에 숨는 몬스터 (#113)
                Prop(so, "glowStoneRelic").objectReferenceValue = glowLamp;
                var boss = Prop(so, "boss");
                boss.FindPropertyRelative("species").objectReferenceValue = ellipsisVine;
                boss.FindPropertyRelative("level").intValue = 20;
                boss.FindPropertyRelative("rewardRelic").objectReferenceValue = periodSeed;
                boss.FindPropertyRelative("rewardItem").objectReferenceValue = finishSentenceDoc;
            });

            // --- 1.5 깊은 동굴 (#310, GDD 9-18): 말줄임덩굴 방 뒤 돌계단으로 내려감 (정식판). 단어는 숲·정글·동굴 300을 같이 (사용자) ·
            //     열쇠 + 단어 150 (사용자: 다른 지역처럼) — 열쇠는 곡괭이질로 벌리는 갈라진 틈 안, 기술문서 곡괭이질은 무너진 갱도 상자 (사용자) ·
            //     새 몬스터 해골·거미·박쥐 (사용자) · 보스 파묻두더지 (땅굴·눈부심·어둠·흙뿌리기·발톱 — 사용자, BossGimmick.Burrow).
            //     숫자는 동굴 보스를 이긴 주인공(Lv23~) + 아라 기준 — BalanceSimulationTests(보스는 뒤로 갈수록 세게)
            var deepCaveKey = Item("deep_cave_key", "깊은 동굴 열쇠", "갈라진 틈 속에서 반짝이던 낡은 쇠 열쇠. 파묻두더지가 사는 굴의 문을 연다.",
                new Color(0.85f, 0.72f, 0.45f), ItemKind.Key);
            var pickaxe = Skill("doc_pickaxe", "곡괭이질", "곡괭이를 힘껏 내리찍어 적 하나를 크게 공격한다. 필드에서는 갈라진 틈을 벌릴 수 있다.",
                SkillKind.Damage, SkillTarget.SingleEnemy, 42, QuizDirection.MeaningToEnglish);
            var pickaxeDoc = Item("skilldoc_pickaxe", "기술문서: 곡괭이질",
                "읽으면 기술 '곡괭이질'을 배운다. 가지고만 있어도 갈라진 틈을 곡괭이질로 벌릴 수 있다. 배워도 사라지지 않는다.",
                new Color(0.75f, 0.62f, 0.48f), ItemKind.SkillDocument, taughtSkill: pickaxe);

            var boneRattle = Skill("skeleton_bone_rattle", "덜그럭 옛말", "옛말을 덜그럭덜그럭 늘어놓아 모두의 머리를 어지럽힌다.", SkillKind.Damage, SkillTarget.AllEnemies, 16, QuizDirection.EnglishToMeaning);
            var boneThrow = Skill("skeleton_bone_throw", "뼈다귀 던지기", "제 뼈다귀를 쑥 빼서 힘껏 던진다.", SkillKind.Damage, SkillTarget.SingleEnemy, 26, QuizDirection.EnglishToMeaning);
            var veilWeb = Skill("veil_spider_web", "가림 거미줄", "글자 위에 거미줄을 쳐서 모두의 눈앞을 가린다.", SkillKind.Damage, SkillTarget.AllEnemies, 16, QuizDirection.EnglishToMeaning);
            var veilBite = Skill("veil_spider_bite", "가림 깨물기", "가려 둔 글자째 콱 깨문다.", SkillKind.Damage, SkillTarget.SingleEnemy, 25, QuizDirection.EnglishToMeaning);
            var echoScreech = Skill("echo_bat_screech", "되풀이 초음파", "들은 말을 끝없이 되풀이하는 초음파를 쏜다.", SkillKind.Damage, SkillTarget.AllEnemies, 14, QuizDirection.EnglishToMeaning);
            var echoBite = Skill("echo_bat_bite", "되풀이 깨물기", "물고, 또 물고, 또 문다.", SkillKind.Damage, SkillTarget.SingleEnemy, 22, QuizDirection.EnglishToMeaning);
            // 파묻두더지 (#310 사용자): 할퀴기 = 기본(눈이 부실 때 아무나 때리는 기술 — BattleEngine.BasicAttack) · 땅굴 공격 = 땅굴을 파고 한 차례 숨었다가 튀어나와 때림 +
            // 구멍에서 두더지 동료 · 흙뿌리기 = 화면에 흙 · 발톱 공격 = 힘을 모았다가 (뒤로 갈수록 세게 #147)
            var moleScratch = Skill("mole_scratch", "할퀴기", "날카로운 앞발로 할퀸다.", SkillKind.Damage, SkillTarget.SingleEnemy, 110, QuizDirection.EnglishToMeaning);
            var moleBurrow = Skill("mole_burrow_strike", "땅굴 공격", "땅굴을 파고 숨었다가 발밑에서 튀어나와 들이받는다. 숨어 있는 동안은 공격이 닿지 않는다.",
                SkillKind.Damage, SkillTarget.SingleEnemy, 240, QuizDirection.EnglishToMeaning, chargeTurns: 1);
            var moleDirt = Skill("mole_dirt_throw", "흙뿌리기", "파낸 흙을 사방에 뿌려 눈앞을 가린다.", SkillKind.Damage, SkillTarget.AllEnemies, 110, QuizDirection.EnglishToMeaning);
            var moleClaw = Skill("mole_claw", "발톱 공격", "굴을 파던 커다란 발톱에 힘을 모았다가 힘껏 내리찍는다.", SkillKind.Damage, SkillTarget.SingleEnemy, 370, QuizDirection.EnglishToMeaning,
                chargeTurns: 1); // 말줄임덩굴(310)보다 센 한 방 — BalanceSimulationTests.BossesGetHarderInStoryOrder
            var minionScratch = Skill("mole_minion_scratch", "꼬마 할퀴기", "작은 앞발로 바지런히 할퀸다.", SkillKind.Damage, SkillTarget.SingleEnemy, 85, QuizDirection.EnglishToMeaning);
            // 파묻두더지 보상 성유물 (#312 사용자: 두더지 몸이 아니라 '파다가 발견한 보물' — 다른 보스 성유물처럼 보스가 품고 있던 것).
            // 늦게 얻는 적 하나 큰 한 방 (적 전체 성유물은 많고 하나 공격은 마법 지팡이뿐 — 보스 몸통용). 그림 = Tools/make_fossil_relic.py
            var fossilWake = Skill("fossil_wake", "화석 깨우기", "화석 속에 굳어 있던 옛말이 깨어나 돌덩이처럼 적 하나에게 날아간다.",
                SkillKind.Damage, SkillTarget.SingleEnemy, 46, QuizDirection.MeaningToEnglish);
            var fossilAncient = Skill("fossil_ancient_words", "천 년의 옛말", "천 년 동안 묻혀 있던 옛말이 한꺼번에 깨어나 적 하나에게 쏟아진다.",
                SkillKind.Damage, SkillTarget.SingleEnemy, 64, QuizDirection.MeaningToEnglish);
            var fossil = Relic("relic_fossil", "옛말 화석", "파묻두더지가 굴을 파다 캐낸 모래빛 돌. 말이 모래가 되어 흩어지기 전의 한 마디가 화석으로 굳어 남았다. 귀에 대면 모래바람 소리가 난다.",
                MonsterRole.Attacker, new Color(0.75f, 0.72f, 0.6f), fossilWake, fossilAncient, new MonsterStats(0, 10, 0), new MonsterStats(0, 3, 0), glowMoss);

            var oldwordSkeleton = Monster("oldword_skeleton", "옛말뼈다귀", "아무도 쓰지 않는 옛말만 덜그럭덜그럭 되뇌는 해골. 글자 화석 사이를 어슬렁거린다.", MonsterRole.Defender,
                new Color(0.85f, 0.8f, 0.7f), new MonsterStats(38, 15, 14), new MonsterStats(7, 3, 3), new[] { boneRattle, boneThrow },
                enemyExp: 20, enemyGold: 19, drops: new[] { new ItemDrop(glowMoss, 0.35f), new ItemDrop(hardCover, 0.3f) });
            var veilSpider = Monster("veil_spider", "가림거미", "글자 위에 거미줄을 쳐서 가려 버리는 거미. 단과 단 사이 바위 턱에 매달려 있다.", MonsterRole.Attacker,
                new Color(0.95f, 0.7f, 0.25f), new MonsterStats(33, 17, 10), new MonsterStats(6, 3, 2), new[] { veilWeb, veilBite },
                enemyExp: 21, enemyGold: 20, drops: new[] { new ItemDrop(glowMoss, 0.4f), new ItemDrop(shinyInk, 0.25f) });
            var echoBat = Monster("echo_bat", "되풀이박쥐", "들은 말을 끝없이 되풀이하는 박쥐. 메아리 회랑 천장에 떼 지어 산다.", MonsterRole.Attacker,
                new Color(0.95f, 0.6f, 0.2f), new MonsterStats(26, 15, 8), new MonsterStats(5, 3, 2), new[] { echoScreech, echoBite },
                enemyExp: 17, enemyGold: 16, drops: new[] { new ItemDrop(glowMoss, 0.3f), new ItemDrop(sparkleDust, 0.25f) });
            var burrowMole = Monster("boss_burrow_mole", "파묻두더지", "말을 땅속에 파묻는 거대한 두더지. 첫 기록을 모래로 파묻어 빛의 틈을 막았다.", MonsterRole.Attacker,
                new Color(0.7f, 0.35f, 0.3f), new MonsterStats(130, 34, 14), new MonsterStats(18, 5, 1), new[] { moleScratch, moleBurrow, moleDirt, moleClaw },
                enemyExp: 100, enemyGold: 140,
                drops: new[] { new ItemDrop(glowMoss, 1f, 3), new ItemDrop(hardCover, 1f, 2), new ItemDrop(shinyInk, 1f, 2), new ItemDrop(sparkleDust, 1f, 2) });
            // 땅굴 구멍에서 나오는 두더지 동료 (#310 사용자 — 보스 양옆 칸까지): 덩굴처럼 약하지만 한 대가 아픔, 경험치·골드 없음
            Monster("mole_minion", "꼬마두더지", "파묻두더지가 판 구멍에서 쏙 나온 작은 두더지. 약하지만 앞발이 맵다.", MonsterRole.Attacker,
                new Color(0.75f, 0.5f, 0.4f), new MonsterStats(50, 110, 1), new MonsterStats(0, 0, 0), new[] { minionScratch }, enemyExp: 0, enemyGold: 0);
            var deepCaveEncounters = Encounters("deep_cave_field", 1, 2,
                new EncounterTable.Entry(echoBat, 20, 22, 10),
                new EncounterTable.Entry(oldwordSkeleton, 21, 23, 8),
                new EncounterTable.Entry(veilSpider, 21, 23, 8));
            var deepPoolEncounters = Encounters("deep_cave_water", 1, 2,
                new EncounterTable.Entry(inkNewt, 21, 23, 10));

            const string deepCavePath = "Assets/Data/Areas/deep_cave.asset";
            // 보물상자 6개 (맵의 C를 위→아래, 왼→오른 순)
            Area("deep_cave", "깊은 동굴", DeepCaveMap, deepCaveEncounters,
                AssetDatabase.LoadAssetAtPath<WordDatabase>(AdvancedWords),
                new ChestContent(null, 0, 300),           // 뿌리 굴 (첫째 단 동쪽)
                new ChestContent(largePotion, 2),         // 메아리 회랑 서쪽
                new ChestContent(pickaxeDoc, 1),          // 무너진 갱도 — 기술문서: 곡괭이질 (사용자)
                new ChestContent(glowMoss, 3),            // 글자 화석 굴
                new ChestContent(sparkleDust, 3, 100),    // 수정 웅덩이 방
                new ChestContent(shinyInk, 3, 200));      // 첫 기록의 방
            SetFullVersionArea(deepCavePath);
            SetDictionary(deepCavePath, "깊은 동굴의 사전");
            SetBossGate(deepCavePath, deepCaveKey, 150);
            SetDeepCave(deepCavePath, pickaxeDoc,
                // 첫 기록 4줄 (#310 사용자: 시놉시스에 쓴 대로) — 맵의 R 순서: 메아리 회랑 · 글자 화석 굴 · 첫 기록의 방(큰 기록) · 빛의 틈(모래에 깎임)
                "우리는 처음 생긴 말을 돌에 새긴다. 잊지 않으려고.",
                "말은 바람을 타고 모래 너머까지 퍼져 나갔다.",
                "언젠가 모든 말이 모래가 되는 날,\n첫 기록을 기억하는 이가 길을 열리라.",
                "모래 너머 · · · 신전에 · · · 맡긴…");
            ConfigureAreaIfNew(deepCavePath, so =>
            {
                Prop(so, "theme").enumValueIndex = (int)FieldTheme.Cave;
                Prop(so, "encounterStyle").enumValueIndex = (int)EncounterStyle.Roaming;
                Prop(so, "waterEncounters").objectReferenceValue = deepPoolEncounters; // 먹물 웅덩이에 숨는 먹물도롱뇽 (#113)
                var boss = Prop(so, "boss");
                boss.FindPropertyRelative("species").objectReferenceValue = burrowMole;
                boss.FindPropertyRelative("level").intValue = 24;
            });
            SetBossRewardRelicIfEmpty(deepCavePath, fossil); // #312 — 에셋은 #310에 이미 만들어짐

            // --- 1.5 광산 (#324 사용자, GDD 9-19, 이야기 Docs/GameStory/광산_시놉시스.md): 깊은 동굴 갱도 끝 도르래 승강기로 내려감 (파묻두더지를 이긴 뒤, 정식판).
            //     단어는 같은 고급 300 · 열쇠 + 단어 180 (깊은 동굴 150 다음) · 열쇠는 큰 바위 더미 뒤 — 단어마이트(곡괭이질 상위호환)로 폭파 ·
            //     몬스터 = 깊은 동굴 몬스터의 색 바꾼 센 판 + 새 이름 (Lv26~29 — 사용자) · 보스 갉아먹지네 = 추격이 곧 보스전 (턴제 전투 없음 — BossGimmick.Chase)
            var mineKey = Item("mine_key", "광산 열쇠", "큰 바위 더미 뒤에 떨어져 있던 녹슨 열쇠. 옛 광부들이 굳게 잠가 둔 방의 문을 연다.",
                new Color(0.8f, 0.5f, 0.3f), ItemKind.Key);
            var wordmite = Skill("doc_wordmite", "단어마이트", "단어를 꾹꾹 눌러 담은 폭탄을 던져 적 전체를 공격한다. 필드에서는 큰 바위 더미를 날려 버리고 갈라진 틈도 한 번에 벌린다.",
                SkillKind.Damage, SkillTarget.AllEnemies, 38, QuizDirection.MeaningToEnglish);
            var wordmiteDoc = Item("skilldoc_wordmite", "기술문서: 단어마이트",
                "읽으면 기술 '단어마이트'를 배운다. 가지고만 있어도 큰 바위 더미를 폭파하고, 갈라진 틈을 한 번에 벌릴 수 있다. 배워도 사라지지 않는다.",
                new Color(0.85f, 0.35f, 0.3f), ItemKind.SkillDocument, taughtSkill: wordmite);

            var canonScreech = Skill("roundbat_canon", "돌림노래", "같은 말을 돌려 가며 끝없이 불러 모두의 머리를 어지럽힌다.", SkillKind.Damage, SkillTarget.AllEnemies, 16, QuizDirection.EnglishToMeaning);
            var canonBite = Skill("roundbat_bite", "돌림 깨물기", "한 바퀴 돌고 와서 또 문다.", SkillKind.Damage, SkillTarget.SingleEnemy, 24, QuizDirection.EnglishToMeaning);
            var rustyPick = Skill("pickskel_swing", "녹슨 곡괭이", "녹슨 곡괭이를 힘껏 내리찍는다.", SkillKind.Damage, SkillTarget.SingleEnemy, 29, QuizDirection.EnglishToMeaning);
            var rubble = Skill("pickskel_rubble", "돌 부스러기", "곡괭이로 천장을 쳐서 돌 부스러기를 쏟아지게 한다.", SkillKind.Damage, SkillTarget.AllEnemies, 17, QuizDirection.EnglishToMeaning);
            var overwriteWeb = Skill("owspider_web", "덮어쓰기 거미줄", "글자 위에 다른 글자를 덮어쓴 거미줄을 흩뿌린다.", SkillKind.Damage, SkillTarget.AllEnemies, 17, QuizDirection.EnglishToMeaning);
            var overwriteBite = Skill("owspider_bite", "덮어쓰기 깨물기", "깨문 자리에 엉뚱한 글자를 덮어쓴다.", SkillKind.Damage, SkillTarget.SingleEnemy, 27, QuizDirection.EnglishToMeaning);
            var rustSpit = Skill("rustnewt_spit", "녹물 뱉기", "광산 웅덩이의 녹물을 머금었다가 힘껏 뱉는다.", SkillKind.Damage, SkillTarget.SingleEnemy, 25, QuizDirection.EnglishToMeaning);
            // 갉아먹지네 (추격 보스 — 턴제 전투는 없지만 기술은 둠: 다시 싸우기·도감·테스트에서 '공격 기술 하나 이상')
            var gnaw = Skill("centipede_gnaw", "갉아먹기", "낱말석을 갱도째 갉아 먹던 큰 턱으로 문다.", SkillKind.Damage, SkillTarget.SingleEnemy, 380, QuizDirection.EnglishToMeaning);
            var coil = Skill("centipede_coil", "몸통 휘감기", "기다란 몸으로 모두를 휘감아 조인다.", SkillKind.Damage, SkillTarget.AllEnemies, 120, QuizDirection.EnglishToMeaning);
            // 갉아먹지네 보상 성유물 '낱말 원석' (#324 Claude 제안): 지네가 미처 못 삼킨 커다란 낱말석 — 기본 = 적 하나에 원석 조각, 각성 = 원석이 터지며 적 전체.
            // 하나 공격과 전체 공격을 한 성유물에 (다른 성유물은 한쪽만). 그림 = Tools/make_mine_art.py
            var oreShard = Skill("ore_shard", "원석 조각", "낱말석 조각을 떼어 적 하나에게 힘껏 던진다.", SkillKind.Damage, SkillTarget.SingleEnemy, 50, QuizDirection.MeaningToEnglish);
            var oreBurst = Skill("ore_burst", "낱말석 폭발", "원석 속에 굳어 있던 말이 한꺼번에 터져 나와 적 전체를 덮친다.", SkillKind.Damage, SkillTarget.AllEnemies, 42, QuizDirection.MeaningToEnglish);
            var wordOre = Relic("relic_word_ore", "낱말 원석", "갉아먹지네가 미처 삼키지 못한 커다란 낱말석. 땅속 깊이 묻혀 돌이 된 말들이 안에서 희미하게 빛난다.",
                MonsterRole.Attacker, new Color(0.55f, 0.75f, 0.95f), oreShard, oreBurst, new MonsterStats(0, 11, 0), new MonsterStats(0, 3, 0), sparkleDust);

            var roundBat = Monster("round_bat", "돌림노래박쥐", "같은 말을 돌려 가며 끝없이 부르는 박쥐. 광산 천장에 거꾸로 매달려 돌림노래를 한다.", MonsterRole.Attacker,
                new Color(0.4f, 0.75f, 0.95f), new MonsterStats(28, 16, 9), new MonsterStats(5, 3, 2), new[] { canonScreech, canonBite },
                enemyExp: 21, enemyGold: 20, drops: new[] { new ItemDrop(glowMoss, 0.3f), new ItemDrop(sparkleDust, 0.3f) });
            var pickSkeleton = Monster("pick_skeleton", "곡괭이뼈다귀", "광산에서 일하다 남은 옛 광부의 해골. 아직도 녹슨 곡괭이를 놓지 않는다.", MonsterRole.Defender,
                new Color(0.9f, 0.7f, 0.5f), new MonsterStats(40, 16, 15), new MonsterStats(7, 3, 3), new[] { rustyPick, rubble },
                enemyExp: 24, enemyGold: 23, drops: new[] { new ItemDrop(glowMoss, 0.35f), new ItemDrop(hardCover, 0.35f) });
            var overwriteSpider = Monster("overwrite_spider", "덮어쓰기거미", "글자 위에 다른 글자를 덮어써 버리는 거미. 갱도 버팀목 사이에 줄을 친다.", MonsterRole.Attacker,
                new Color(0.55f, 0.85f, 0.4f), new MonsterStats(35, 18, 11), new MonsterStats(6, 3, 2), new[] { overwriteWeb, overwriteBite },
                enemyExp: 24, enemyGold: 23, drops: new[] { new ItemDrop(glowMoss, 0.4f), new ItemDrop(shinyInk, 0.3f) });
            var rustNewt = Monster("rust_newt", "녹물도롱뇽", "광산 웅덩이의 녹물에 숨어 있다가 튀어나오는 도롱뇽. 지나간 자리에 붉은 녹물이 남는다.", MonsterRole.Attacker,
                new Color(0.75f, 0.4f, 0.3f), new MonsterStats(32, 16, 10), new MonsterStats(6, 3, 2), new[] { rustSpit },
                enemyExp: 22, enemyGold: 21, drops: new[] { new ItemDrop(glowMoss, 0.3f), new ItemDrop(shinyInk, 0.35f) });
            var gnawCentipede = Monster("boss_gnaw_centipede", "갉아먹지네", "낱말석을 갱도째 갉아 먹는 거대한 지네. 옛 광부들이 승강기를 멈추고 떠난 까닭이다.", MonsterRole.Attacker,
                new Color(0.6f, 0.3f, 0.45f), new MonsterStats(140, 36, 15), new MonsterStats(19, 5, 1), new[] { gnaw, coil },
                enemyExp: 110, enemyGold: 160,
                drops: new[] { new ItemDrop(glowMoss, 1f, 3), new ItemDrop(hardCover, 1f, 2), new ItemDrop(shinyInk, 1f, 2), new ItemDrop(sparkleDust, 1f, 3) });
            var mineEncounters = Encounters("mine_field", 1, 2,
                new EncounterTable.Entry(roundBat, 26, 28, 10),
                new EncounterTable.Entry(pickSkeleton, 27, 29, 8),
                new EncounterTable.Entry(overwriteSpider, 27, 29, 8));
            var minePoolEncounters = Encounters("mine_water", 1, 2,
                new EncounterTable.Entry(rustNewt, 27, 29, 10));

            const string minePath = "Assets/Data/Areas/mine.asset";
            // 보물상자 6개 (맵의 C를 위→아래, 왼→오른 순)
            Area("mine", "광산", MineMap, mineEncounters,
                AssetDatabase.LoadAssetAtPath<WordDatabase>(AdvancedWords),
                new ChestContent(glowMoss, 3),            // 동쪽 굴 (첫 레일 건너편)
                new ChestContent(wordmiteDoc, 1),         // 첫 갱도 곁방 — 기술문서: 단어마이트 (가장 먼저 얻음)
                new ChestContent(shinyInk, 3, 150),       // 동쪽 굴 바위 더미 뒤 곁방
                new ChestContent(largePotion, 3),         // 서쪽 지름길
                new ChestContent(sparkleDust, 3, 100),    // 아래 굴
                new ChestContent(hardCover, 3, 250));     // 아래 굴 웅덩이 옆
            SetFullVersionArea(minePath);
            SetDictionary(minePath, "광산의 사전");
            SetBossGate(minePath, mineKey, 180);
            SetBlastTool(minePath, wordmiteDoc);
            SetBlastTool(deepCavePath, wordmiteDoc); // 깊은 동굴의 갈라진 틈도 단어마이트로 한 번에 (곡괭이 상위호환)
            // #336 사용자: 승강장 아래 지름길 바위 더미는 아래(서쪽 긴 길로 돌아온 쪽)에서만 — 위에서 터뜨리면 레일·큰 낭떠러지·동쪽 굴을 건너뜀
            SetOneWayBoulders(minePath, new OneWayBoulder(MineShortcutBoulder, Direction.Down));
            // #339 사용자 '추천대로 + 지네가 사사삭 지나가는 연출': 광부의 기록 2 (맵 R) · 경사 레일에서 내리면 지네가 앞을 지나 서쪽(보스 방 쪽) 벽으로
            SetMineOmens(minePath);
            ConfigureAreaIfNew(minePath, so =>
            {
                Prop(so, "theme").enumValueIndex = (int)FieldTheme.Cave;
                Prop(so, "encounterStyle").enumValueIndex = (int)EncounterStyle.Roaming;
                Prop(so, "waterEncounters").objectReferenceValue = minePoolEncounters; // 녹물 웅덩이에 숨는 녹물도롱뇽 (#113)
                var boss = Prop(so, "boss");
                boss.FindPropertyRelative("species").objectReferenceValue = gnawCentipede;
                boss.FindPropertyRelative("level").intValue = 28;
                boss.FindPropertyRelative("rewardRelic").objectReferenceValue = wordOre;
            });

            // --- 도망 등급 (#84 사용자 결정): 약함 = 항상 도망 / 보통 = 1/4 확률로 단어 문제 / 강함 = 늘 단어 문제 (틀리면 차례를 놓침).
            //     초원의 잉크 슬라임·낙서 박쥐·동굴의 깜빡유령은 약함, 숲·정글·동굴의 보통 몬스터는 보통,
            //     던전의 까먹깨비·정글의 받침갓파(방어형)·동굴의 엉킴거미와 보스는 강함
            SetFleeTier(FleeTier.Weak, inkSlime, scribbleBat, blinkGhost, echoBat, roundBat);
            SetFleeTier(FleeTier.Normal, spellMushroom, squiggleSnake, questionOwl, tailLizard, mimicOctopus, chewLarva, inkNewt, veilSpider, overwriteSpider, rustNewt);
            SetFleeTier(FleeTier.Strong, forgetGoblin, batchimKappa, forgetKing, muddleRaccoon, blankFrog, tangleSpider, ellipsisVine, oldwordSkeleton, burrowMole, pickSkeleton, gnawCentipede);

            // --- 출입구 연결 (맵의 D를 위→아래, 왼→오른 순): 초원 0 = 서고, 초원 1 = 숲(서고 보스를 물리치면 열림).
            //     숲 0 = 정글(숲 보스를 물리치면 열림, #80 — 보스 공터 위쪽), 숲 1 = 초원.
            //     정글 0 = 동굴(강 가운데 섬의 'O', 1.2 — 처음부터 열림, #115), 정글 1 = 숲 ---
            const string meadowPath = "Assets/Data/Areas/meadow.asset", libraryPath = "Assets/Data/Areas/library.asset",
                forestPath = "Assets/Data/Areas/forest.asset";
            UpgradeMapIf(forestPath, ForestMap, "DCNnS"); // 숲 보스 공터 위쪽에 정글 출입구가 생김 (#80), 야영지 아래 일지 상자 (#200), 인물 (#209)
            UpgradeMapIf(libraryPath, LibraryMap, "CN"); // 보스 문 앞 일기 상자 (#200), 인물 (#209)
            UpgradeMapIf(meadowPath, MeadowMap, "NS"); // 상점 가판대 3×2 (#210)
            UpgradeMapIf(junglePath, JungleMap, "NnS");
            UpgradeMapIf(cavePath, CaveMap, "nS");
            UpgradeMapIf(cavePath, CaveMap, "D="); // 1.5 (#310): 말줄임덩굴 방 뒤 돌계단 + 깊은 동굴 출입구
            UpgradeMapIf(deepCavePath, DeepCaveMap, "e"); // 1.5 광산 (#324): 갱도 오른쪽 끝 도르래 승강기
            InsertChestIf(libraryPath, 5, 1, diaryJournal); // 상자는 맵의 위→아래 순서라 그 자리에 끼움. 있던 상자 내용물은 그대로
            InsertChestIf(forestPath, 6, 5, survivalJournal);
            UpgradeForestMaze(forestPath, ForestMap, forestMaze); // 1.4 숲 넓히기 (#279) — 예전 36칸 에셋을 72칸으로
            // 비밀 공터 둘 (#292): 이정표를 모두 바로잡으면 숨은 안개(V)가 걷혀 북쪽 열쇠 공터(보스 방 열쇠가 미로 끝에서 이리로) ·
            // 숲 보스를 이긴 뒤 오른쪽 끝 보스 뒤 숨은 안개(Z)가 걷혀 세 번째 출입구 → 비밀의 숲
            UpgradeMapIf(forestPath, ForestMap, "VZDK.:");
            // 비밀의 숲 (#292, GDD 9-17): 숲 보스 뒤 오른쪽 끝 출입구로 오는 공터 — 황금 너구리가 하루 한 번. 몬스터는 없음 (이끼 땅뿐)
            const string secretPath = "Assets/Data/Areas/secret_forest.asset";
            Area("secret_forest", "비밀의 숲", SecretForestMap, forestEncounters, AssetDatabase.LoadAssetAtPath<WordDatabase>(AdvancedWords));
            SetFullVersionArea(secretPath); // 숲 안이라 정식판
            SetSecretForest(secretPath);
            BuildNpcs(meadowPath, libraryPath, forestPath, junglePath, cavePath);
            // 깊은 동굴의 늙은 광부 (#310 — 시놉시스 대사): 계단 바로 아래 뿌리 쉼터. 동굴의 광부와는 다른 사람 (같은 사람이 두 곳에 있지 않게)
            SetNpcs(deepCavePath, Npc("npc_old_miner", "늙은 광부", 0,
                new NpcStage("이 계단… 사람이 깎은 거야.\n아주아주 옛날에.", NpcMotionKind.Pace, null, 0, 0.6f),
                // 파묻두더지를 이긴 뒤 (#324 — 시놉시스 2장 Claude 초안): 갱도 끝 도르래가 풀림
                // #339 사용자 '추천대로': 갉아먹지네 낌새 한 줄 (Claude 초안 — 예전 '…내려가는 승강기야. 우리 할아버지 때 닫았지.')
                new NpcStage("갱도 끝 승강기는 우리 할아버지 때 닫았지.\n아래서 뭔가가 돌을 갉아 먹는다고…", NpcMotionKind.Pace,
                    AssetDatabase.LoadAssetAtPath<FieldArea>(deepCavePath), 0, 0.6f)));
            // 샘 이동 창의 지역 순서 (#216)
            SetStoryOrder(meadowPath, 1);
            SetStoryOrder(libraryPath, 2);
            SetStoryOrder(forestPath, 3);
            SetStoryOrder(junglePath, 4);
            SetStoryOrder(cavePath, 5);
            SetStoryOrder(deepCavePath, 6); // 1.5 (#310)
            SetStoryOrder(minePath, 7); // 1.5 광산 (#324)
            SetStoryOrder(secretPath, 8); // 샘 이동 창에선 맨 뒤 (#292 — 숨은 곳)
            SetAsksReview(cavePath); // 동굴 보스를 이긴 뒤 후기 부탁 (#252)
            // 보스 대사 (#207, 스토리 문서 5장)
            SetBossLines(libraryPath, "잊어버리면… 아플 일도 없어!", "기억을 돌려줘! 아픈 기억도 우리 것이야.",
                "책 속의 글자가 돌아왔다.\n하지만 몇 페이지는 누군가 일부러 뜯어냈다.");
            SetBossLines(forestPath, "이쪽이 맞나? 저쪽이 맞나? 나도 모르겠어!", "길을 헷갈리는 건 괜찮아. 다시 확인하면 돼.",
                "이정표가 제자리를 찾았다.\n숲 깊은 곳에서 오래된 메아리가 들린다.");
            SetBossLines(junglePath, "내가 삼키면 아무도 잊지 않아. 아무도 틀리지 않아!", "빈칸은 끝이 아니야. 다시 채울 수 있어.",
                "정글에 메아리가 돌아왔다.");
            SetBossLines(cavePath, "끝을 말하지 마… 끝나면 다시 아파질 테니까…", "끝맺는다고 모든 것이 사라지는 건 아니야.",
                "마지막 문장이 완성됐다.\n'사막 아래의 첫 기록'이라는 말이 적혀 있다.");
            // 파묻두더지 (#310 — 시놉시스 대사, 승리 뒤 글은 Claude 초안)
            SetBossLines(deepCavePath, "묻어 두면… 아무도 다시 꺼내지 않잖아.", "묻어 둔 말도, 언젠가는 꺼내 줘야 해.",
                "파묻혀 있던 첫 기록이 드러났다.\n빛의 틈에서 모래 냄새가 나는 바람이 불어온다.");
            // 갉아먹지네 (#324 — 시놉시스 5장 Claude 초안)
            SetBossLines(minePath, "다 갉아 먹으면… 잊을 것도 없잖아.", "잊으면 안 되는 말도 있어!",
                "무너진 돌 아래에서 지네가 잠잠해졌다.\n갉아 먹힌 낱말석이 반짝이며 흩어진다.");
            // 보스 기믹 (#236 사용자 ㉑): 까먹대왕 = 보스전 문제마다 크리티컬 시간이 지나면 정답을 까먹음
            SetGimmick("boss_forget_king", BossGimmick.Forget, "까먹대왕 앞에선 빨리 답하자! 크리티컬 시간이 지나면 정답을 까먹어");
            // 빈칸두꺼비 (#237 사용자 ㉝): 빈칸 울음 = 보호막을 깨고 다음 차례 문제 단어 글자의 25%를 빈칸으로
            SetGimmick("boss_blank_frog", BossGimmick.Blank, "빈칸두꺼비 앞에선 단어에 빈칸이 생겨! 남은 글자로 떠올려 보자");
            // 말줄임덩굴 (#246 사용자): 매 차례 덩굴이 없으면 양옆에 덩굴
            SetGimmick("boss_ellipsis_vine", BossGimmick.Overgrow, "덩굴은 쓰러뜨려도 다시 자라! 광역 공격으로 한 번에 쓸어 버리자");
            SetMinion("boss_ellipsis_vine", "vine_minion", 5);
            // 파묻두더지 (#310 사용자): 땅굴(한 차례 숨음 → 땅굴 공격 → 구멍에서 두더지 동료, 양옆 칸까지) · 반딧돌을 다 밝혔으면 눈부심 / 아니면 어둠 · 흙뿌리기.
            // 조언 = 반딧돌을 다 켜지 않고 졌을 때 (다 켜고 졌으면 BattleScreen이 땅굴·동료 조언으로)
            SetGimmick("boss_burrow_mole", BossGimmick.Burrow, "반딧돌을 다 켠다면 어두운 동굴에서 적을 식별할 수 있을 것 같다");
            SetMinion("boss_burrow_mole", "mole_minion", 5);
            SetSkillBool("mole_burrow_strike", "burrows", true);
            SetSkillBool("mole_dirt_throw", "throwsDirt", true);
            // 갉아먹지네 (#324 사용자): 건드리면 쫓아옴 → 추격 레일역에서 광차를 타고 도망치며 단어마이트 — 추격이 곧 보스전 (ChaseRun · FieldScreen.MineChase).
            // 조언 = 잡혔을 때 (벌점 없이 보스 방에서 바로 다시)
            SetGimmick("boss_gnaw_centipede", BossGimmick.Chase, "문제를 맞히면 단어마이트로 천장을 무너뜨려! 틀리면 지네가 바짝 붙어");
            // #294 사용자: 덩굴이 유의미한 피해를 주게 (평타 60) — 공격력 6·위력 30으로는 한 대에 3쯤이었음.
            // 공격력 120 · 위력 90 = 동굴 보스 앞 주인공(Lv23~27, 방어 57~66)에게 한 대 약 60
            SetSkillPower("vine_minion_tap", 90);
            SetMonsterStats("vine_minion", new MonsterStats(50, 120, 1));
            // #294 사용자: 보호막마다 지속 턴이 다르게 (상대 차례를 버티는 수). 센 보호막은 짧고, 약하거나 단단한 보호막은 길게
            foreach (var pair in ShieldTurnsById) SetShieldTurns(pair.Key, pair.Value);
            // 헷갈너구리 (#238 사용자 아이디어 1): 보기가 2초마다 자리를 섞음
            SetGimmick("boss_muddle_raccoon", BossGimmick.Shuffle, "헷갈너구리는 2초마다 보기 자리를 바꿔! 흔들리면 잠깐 기다렸다 고르자");
            // #239 사용자: 보호막 깨기('흡수')는 너무 일찍 나옴 → 3장 사막에서. 대신 보호막이 있으면 피해 40 더
            SetSkillFlags("frog_blank_croak", shattersShields: false, shieldBonusDamage: 40);
            SetSkillDescription("frog_blank_croak", "개굴! 울음소리에 머릿속이 하얗게 빈칸이 된다. 보호막이 있으면 피해가 40 더 크다.");
            // 필드의 보스 그림 크기 (#233 사용자: 작아서 위엄이 없음 → 보스 방에 꽉 차게. 빈칸두꺼비 6배, 말줄임덩굴 가로 5·세로 6배)
            SetBossFieldSize(libraryPath, 5, 5);
            SetBossFieldSize(forestPath, 5, 5);
            SetBossFieldSize(junglePath, 6, 6);
            SetBossFieldSize(cavePath, 5, 6);
            SetBossFieldSize(deepCavePath, 5, 5);
            SetBossFieldSize(minePath, 3, 2); // #346 지네는 숨어 있고 그 자리엔 낱말석 더미 (예전 7×5 = 똬리 튼 지네)
            // 성유물 설명에 이야기 단서 (#207, 스토리 문서 7장). 설명을 사람이 고쳤으면 건드리지 않음
            SetRelicDescriptionIf("relic_quill", "펜촉이가 남긴 깃펜. 잉크를 뿌려 적을 한꺼번에 공격한다.",
                "펜촉이가 남긴 깃펜. 손에 쥐면 잊고 있던 문장의 첫 글자가 떠오른다.");
            SetRelicDescriptionIf("relic_book", "책껍질이 지고 다니던 두꺼운 사전. 펼치면 단단한 방패가 된다.",
                "책껍질이 지고 다니던 두꺼운 사전. 몇 페이지는 누군가 뜯어 갔다.");
            SetRelicDescriptionIf("relic_leaf", "헷갈너구리가 품고 있던 세계수의 잎. 숲의 생명력이 담겨 있다.",
                "헷갈너구리가 품고 있던 세계수의 잎. 아직 가 보지 않은 땅의 윤곽이 희미하게 비친다.");
            SetExitDoorIf(meadowPath, 1, 0, 1);         // 그래서 숲의 초원 출입구는 0번 → 1번
            SetExitDoorIf(forestPath, 0, 0, 1);         // 정글의 'O'(위쪽)가 출입구가 되어 정글의 숲 출입구는 0번 → 1번 (#115)
            SetExitsIfMismatch(meadowPath, (libraryPath, 0, null), (forestPath, 1, libraryPath));
            SetExitsIfMismatch(libraryPath, (meadowPath, 0, null));
            SetExitsIfMismatch(forestPath, (junglePath, 1, forestPath), (meadowPath, 1, null), (secretPath, 0, null)); // 숲 2 = 비밀의 숲 (#292)
            SetExitsIfMismatch(secretPath, (forestPath, 2, null));
            SetExitsIfMismatch(junglePath, (cavePath, 1, junglePath), (forestPath, 0, null)); // 동굴은 빈칸두꺼비 뒤 (#233 사용자: 열쇠보다 동굴을 먼저 가게 됨)
            // 1.5 (#310): 동굴 맨 위에 깊은 동굴 출입구가 생겨 동굴 0 = 깊은 동굴(말줄임덩굴을 물리치면 열림) · 1 = 정글 → 정글의 동굴 출입구는 0번 → 1번
            SetExitsIfMismatch(cavePath, (deepCavePath, 0, cavePath), (junglePath, 0, null));
            SetExitDoorIf(junglePath, 0, 0, 1);
            // 1.5 광산 (#324): 깊은 동굴 1 = 갱도 끝 도르래 승강기(파묻두더지를 물리치면 열림) ↔ 광산 0 = 승강장의 승강기
            SetExitsIfMismatch(deepCavePath, (cavePath, 0, null), (minePath, 0, deepCavePath));
            SetExitsIfMismatch(minePath, (deepCavePath, 1, null));
            // 말줄임덩굴을 이긴 사람은 깊은 동굴의 샘(계단 바로 아래 쉼터)으로 바로 (#314 사용자 — 업데이트 전에 이긴 사람이 계단까지 다시 걷지 않게)
            SetSpringOpenedBy(deepCavePath, cavePath);
            BuildCourses();
            BuildGiftEvents();
            BuildUpdateMails();

            AssetDatabase.SaveAssets();
            GameDatabaseBuilder.Refresh();
            // 정식판 특전 (#233 사용자 ⑨): 호기심 물약 3 + 특제 상처약 5 — 세이브마다 한 번 (FullVersionGift)
            SetFullVersionGift((curiousPotion, 3), (greatPotion, 5));
            Debug.Log("[WordRPG] 샘플 데이터 생성 완료 (기존 에셋은 유지)");
        }

        private static void SetFullVersionGift(params (ItemData item, int count)[] gift)
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>(GameDatabaseBuilder.DatabasePath);
            if (database == null) return;
            var so = new SerializedObject(database);
            var list = Prop(so, "fullVersionGift");
            list.arraySize = gift.Length;
            for (int i = 0; i < gift.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue = gift[i].item;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("count").intValue = gift[i].count;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        // . 길  : 잔디(조우 없음)  , 풀숲(조우)  # 나무  ~ 물  F 회복의 샘  C 보물상자  E 성유물 제단  S 상점  P 시작 위치  D 출입구
        // 38×46. 아래 마을에서 출발 → 남쪽 들판(풀숲 띠) → 강의 여울 두 곳 → 호수 언덕(곶 끝 상자) → 북쪽 오래된 숲의 풀숲 오솔길
        // → 맨 위 동굴(서고). 마을 동쪽 길 끝 출입구는 숲으로 — 서고 보스를 물리치기 전엔 덤불로 막혀 있다
        public const string MeadowMap =
                "##################D###################\n" +
                "##################.###################\n" +
                "#####,,,,,,,C###::.::######,,,,,,#####\n" +
                "####,,,,,,,,,##:::.:::####,,,,,,,,,,##\n" +
                "###,,##########:::.:::###,,##~~~#,,,##\n" +
                "####,::####,,###::.::####,,#~~~~~,,,##\n" +
                "####,::####,,####,,######,,##~~~#,,,##\n" +
                "###,,,,,#,,,,####,,,,,,,,,,,,,,##,,C##\n" +
                "####,,,,,,,,,#####,,,,,,,,,,,,,,######\n" +
                "#######,,########,,###########,,######\n" +
                "#######,,########,,###########,,######\n" +
                "#:::::#:.:#:::::::.::::::#####:.:::::#\n" +
                "#:::::#:.::::.###.........:::::.::#::#\n" +
                "#::#::::.::::.:::::::::::.......:::::#\n" +
                "#::##:::......:::::::~~~~~:::::.:,,,:#\n" +
                "#::##:::,,,,,::::::~~~~~~~~~:::.,,,,,#\n" +
                "#::#::,,,,,,,,,:::~~~~~~~~~~~::.,,,,,#\n" +
                "#::#::,,,,,,,,,:::~~~~~C~~~~~::.,,,,,#\n" +
                "##C##:,,,,,,,,,:::~~~~..~~~~~::.,,,,,#\n" +
                "##,,,:::,,,,,::::::~~~..~~~~:::.,,,,,#\n" +
                "##,,,,::.::::::::::::~....::#::.:,,,:#\n" +
                "#####:::.::::::::#::.......:#::.:::::#\n" +
                "#~~~~~::.:::~~~~~~::::::~~~~~~:.::::~#\n" +
                "#~~~~~~..~~~~~~~~~~~~~~~~~~~~~..~~~~~#\n" +
                "#:::::~..~~~::::::~~~~~~::::::..~~~~:#\n" +
                "#::,,,,,:::::#####::::::::::::..:::::#\n" +
                "#,,,,,,,,,,,,,,,,,,,,,,,,,,,,,:::::::#\n" +
                "#,,,,,,,,,,,,,,,,,,,,,,,,,,,,,:::::::#\n" +
                "#:,,,,,,,:::::::::::.::,,,,,::##,,####\n" +
                "#::,,,,,.............:,,,,,,,:##,,,,##\n" +
                "#:::::::::::.:,,,,,::::,,,,,::##,,,,##\n" +
                "#:::#:::::::.,,,,,,,::::::::::##,,,,##\n" +
                "#::#::::::::.:,,,,,::::::#::::##,,,C##\n" +
                "#:::::::::::.:::::::::::::#:::########\n" +
                "###########..############::::::::::::#\n" +
                "#:::::::::::.:::::::::::#::,,,,,,,:::#\n" +
                "#:#::#.........SSS.#:#::#:,,,,,,,,,::#\n" +
                "#::::...E...F..SSS..::::#::,,,,,,,:::#\n" +
                "#::#:......N........::::#::::::::::::#\n" +
                "#::::............N...................D\n" +
                "#::::.......P........................#\n" +
                "#::::...N...........::::#::,:::::::::#\n" +
                "#:~~:#.............#::::#::,,,,,,,,,##\n" +
                "#:~~::::::::::::::::::#:#::,,,,,,,,,##\n" +
                "#:::::::::::::::::::::::#::#,,,,,,,C##\n" +
                "######################################\n";

        private static void Area(string id, string name, string map, EncounterTable encounters, WordDatabase words,
            params ChestContent[] chests)
        {
            CreateIfMissing<FieldArea>($"{Root}/Areas/{id}.asset", so =>
            {
                Prop(so, "areaId").stringValue = id;
                Prop(so, "displayName").stringValue = name;
                Prop(so, "map").stringValue = map;
                Prop(so, "encounters").objectReferenceValue = encounters;
                Prop(so, "words").objectReferenceValue = words;
                var list = Prop(so, "chests");
                list.arraySize = chests.Length;
                for (int i = 0; i < chests.Length; i++)
                {
                    var element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("item").objectReferenceValue = chests[i].Item;
                    element.FindPropertyRelative("count").intValue = chests[i].Count;
                    element.FindPropertyRelative("gold").intValue = chests[i].Gold;
                    element.FindPropertyRelative("relic").objectReferenceValue = chests[i].Relic;
                }
            });
        }

        private static ShopData ShopAsset(string id, string name, params ShopEntry[] entries)
        {
            return CreateIfMissing<ShopData>($"{Root}/Shops/{id}.asset", so =>
            {
                Prop(so, "displayName").stringValue = name;
                var list = Prop(so, "entries");
                list.arraySize = entries.Length;
                for (int i = 0; i < entries.Length; i++)
                {
                    var element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("item").objectReferenceValue = entries[i].Item;
                    element.FindPropertyRelative("price").intValue = entries[i].Price;
                }
            });
        }

        // 이미 있는 지역 에셋에 상점이 비어 있을 때만 연결 (인스펙터에서 바꾼 값은 유지)
        private static void AssignShopIfEmpty(string areaPath, ShopData shop)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.Shop != null) return;
            var so = new SerializedObject(area);
            Prop(so, "shop").objectReferenceValue = shop;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // . 돌바닥  : 열람실 카펫(조우 없음)  , 흩어진 종이(조우)  # 책장  ~ 잉크 웅덩이  F 회복의 샘  C 보물상자  B 보스  D 출입구(초원으로)
        // 34×48. 아래 입구 홀 → 책장 줄 사이 서가(막다른 곳 상자) → 샘의 방(옆 벽감) → 서쪽 열람실·동쪽 잉크 서고 → 회랑 → 꼭대기 보스 방
        public const string LibraryMap =
                "##################################\n" +
                "#############.........############\n" +
                "############..:::B:::..###########\n" +
                "############.~:::::::~.###########\n" +
                "############.~:::::::~.###########\n" +
                "############...........###########\n" +
                "####C########.........############\n" +
                "####,,,#########GGG#########C#####\n" +
                "####,,,,,,,,,,,,,,,,,,,,,,,,,,####\n" +
                "####,,,,,,##,,,,,,,,,,##,,,,,,####\n" +
                "####,,,,,,,,,,,,,,,,,,,,,,,,,,####\n" +
                "################,,,###############\n" +
                "################...###############\n" +
                "##C,::::::::::##...#,,,,,,,,~~~~##\n" +
                "##,,::::::::::##...#,,,,,,,,~~~~##\n" +
                "##::#:::#:::#:##...#,,,~~~,,~~~~##\n" +
                "##::#:::#:::#:,,...,,,~~~~~,,,,,##\n" +
                "##:::::::::::,,,,.,,,,~~~~~,,,,C##\n" +
                "##::::::::::::##...#,,~~~~~,,,,,##\n" +
                "##::#:::#:::#:##...#,,,~~~,,~~~,,#\n" +
                "##::::::::::::##...#,,,,,,,,~~~,,#\n" +
                "##K:::::::::::##...#,,,,,,,,~~~,,#\n" +
                "####..##########...#,,,,,,,,,,,,##\n" +
                "####..##########...######,,#,,,###\n" +
                "####..####::::::::::::::#,,#######\n" +
                "####.....::::::::F:::::::##..C####\n" +
                "#####....::::::::::::::::.N..#####\n" +
                "#########:::::::::::L::::....#####\n" +
                "##########::::::...:::::##########\n" +
                "##C,,,,,,,,,,,,,...,,,,,,,,,,,,,##\n" +
                "###,,,,,,,,,,,,,,,,,,,,,,,,,,,,,##\n" +
                "#####,,###,,##############,,######\n" +
                "##,,,,,,,,,,,,,~~~~~~~,,,,,,,,,,##\n" +
                "##,,,,,,,,,,,,,~~~~~~~,,,,,,,,,,##\n" +
                "##,,#######,,########,,######,,###\n" +
                "##,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,##\n" +
                "##,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,##\n" +
                "#######,,#######...#####,,########\n" +
                "##~~,,,,,,,,,,,,...,,,,,,,,,,~~~##\n" +
                "##~~,,,,,,,,,,,,...,,,,,,,,,,~~~##\n" +
                "################...###############\n" +
                "###########............###########\n" +
                "##########...::::::::...##########\n" +
                "##########...::::::::...##########\n" +
                "##########...::::::::...##########\n" +
                "##########.......P......##########\n" +
                "###########............###########\n" +
                "#################D################\n";

        // . 흙길  : 이끼 땅(조우 없음)  , 고사리(조우)  # 짙은 덤불  ~ 늪  F 회복의 샘  C 보물상자  E 성유물 제단  S 상점  B 보스  D 출입구(초원으로)
        // X 이정표  M 헷갈 안개(이정표를 바로잡으면 걷힘)  W 맴도는 안개(가짜 길) — #279
        // V 숨은 안개(이정표를 모두 바로잡으면 걷힘 → 북쪽 열쇠 공터 K)  Z 보스 뒤 숨은 안개(숲 보스를 이긴 뒤 → 오른쪽 끝 D = 비밀의 숲) — #292
        // 72×44 (#279, 1.4 — 예전 36×44를 오른쪽으로만 넓힘: 맵 좌표가 아래·왼쪽 기준이라 있던 칸의 (x, y)·상자 id가 그대로).
        // 왼쪽 = 예전 숲: 왼쪽 아래 출입구 옆 야영지(샘·상점·제단) → 굽이진 숲길(고사리 덤불) → 늪 · 부엉이 골짜기 · 버섯 공터 · 개울
        // → 오른쪽 위 공터의 보스 헷갈너구리. 오른쪽 = 뒤섞인 이정표 미로: 버섯 공터 오른쪽 입구 → 입구 고사리밭 ① → 늪가 덤불 ② →
        // 이끼 언덕 ③ → 고사리 능선 ④ → 안개 골짜기 → 열쇠 공터(⑤ = 버섯 공터로 나가는 지름길). 원본 = python Tools/forest_map.py
        public const string ForestMap =
                "#############################D##########################################\n" +
                "###########:::::::::#######:::::#####C###############################C##\n" +
                "#########::::::K::::::##:::::B:::::##::::#::,##,,###,,,,,,#,,,#:::::::##\n" +
                "##C,,,,##:::::::::::::##::.......::##:::::::,,,,,###,,,,,,,,,,,:::::::##\n" +
                "##,,,,,###VV############::.......::##:::::::,,,,,X##,,,,,,,,,,,:::::::##\n" +
                "##,,,,,##,,,,,C###:::::#::.......::###:::::::::::MM.:::::::,##,,,,,,,###\n" +
                "##,,,,,##,,,,,,###:::::##:.......:###,,,,,:::::::MM.:::::::,##,,,##,,###\n" +
                "##,,,,,##,,,,,,####:::#####:::::#####,,,,##::::::###,,,,,,,,,,,,,##,,,##\n" +
                "##,,,,,###,#:::::##:::::###GGG###~~##,,,,##::::::WW#,,,,,,,,,,,,,,,,,,##\n" +
                "##,,,,,,,,,:::::::##:::::.....###~~##,,,,,:::::::WW#,,,,,,,,,,,,,,,,,,##\n" +
                "##,,#,,,#,,:::::::######,,,######~~##,,,,,:::::::#######WW##XMM###WW####\n" +
                "###,,,,,,,,:::::::######,,,####,,,~##########..#########WW###MM###WW####\n" +
                "##,,,,####,,:::::#######,,,###,,,,C######WW##..#########WW###..#########\n" +
                "##,,,#####,,,::#########,,,##,,,,~~######WW##MM##############..#########\n" +
                "##,,,#####,,,::#########,,,##,,##~~##C###WW#XMM###,,#,,,,,,,,,,,,#,,,,##\n" +
                "##,,,#####,,,############......##~~##,,,,,,,,,,###,,,,,,,,,,,,,,,,,,,,##\n" +
                "#,,##,,##,,,,#:::::~~~###:::#,,,#~~##,,,,,,,,,,###,,::::::##::::::::,,##\n" +
                "##,,,,,,,,,,,::::::~~~##:::::,,,#~~##,,::::::,,###,,::##::##:::##:::,,##\n" +
                "##,,#,,,,,,,,:~~~::~~~##::::::,,#~~##,,:::~~:,,####,::##:::::::##:::,,##\n" +
                "##,,,,,,,,,::~~~~~:::::#:::::,,,#~~##,,:::~~:,,###,,::::::::::::::::,,##\n" +
                "##,,,,#,,,,#::~~~~:#:::##:::#,,,#~~###,::::::,,###,,::::::::~:::::::,,C#\n" +
                "###..#######:::::C:::::######,,,#~~##,,,,,,,,,,####,:::::~~~~~~~::::,,##\n" +
                "###..##:::::#::#::~~~::####....##~~##,,,,,,,,,,###,,::::~~~~~~~~~:::,,##\n" +
                "###..::::::::::::~~~~~####,,,####~~######..#######,,:::~~~~~~~~~~~::,,##\n" +
                "####:::::::::##:::~~~#####,,,####~~######..#######,,:::~~~~~~~~~~~::,,##\n" +
                "###..#:::::::###::########,,,####~~######..#######,,:::~~~~~~~~~~~::,,##\n" +
                "###..##:::::####::########,,,####~~##WW##..########,:::~~~~~~~~~~~::,,##\n" +
                "###..###########:::::###..,,,########WW##MM#######,,:::~~~~~~~~~~~,,,,##\n" +
                "####.....########::::::.....#########WW#XMM#######,,::::~~~~~~~~~:,,,###\n" +
                "#####....############,,,#############,,,,,,,,######,:::::~~~~~~~::,,,,##\n" +
                "#######..############,,,#############,,,,,,,,#####,,::::::::~:::::,,,,##\n" +
                "#######..############,,,######,,,C###,::##,,,,####,,::::::::::::::,,,,##\n" +
                "#######..##########..,,,#####,,,,,####::##,,,,####,,:::##:::::::::,,,,##\n" +
                "######:...:######......#####,,,,,,,::,:::,,,,,####,,:::##:::::::::,,,,##\n" +
                "######:...SSS###,,,#########,,,,,,,::,,,,,,::,####,,::::::::::::::::,,##\n" +
                "####E:::F:SSS###,,,#########,,,,,,,##,,,,,,::,####,,,,,,,,,,,,,,,,,,,,##\n" +
                "###::.......::..,,,##########,,,,,################,,,,,,#,,#,,,,,#,,,,##\n" +
                "#..::......N......############,,,,#######:########..################ZZ##\n" +
                "D..::P......::##..#,,,,#,,#,,#,,,,##::#:::::::####..################ZZ##\n" +
                "####::::L::::###...,,,,,,,,,,,,,,###::::::::::......################...D\n" +
                "######:::n:######..............,,,MM::::::::::......################...#\n" +
                "########C##########,,,,,,,,,,,,,,,MM::::::::::##########################\n" +
                "###################,,#,,,,#,,,,,,C##X::::::::C##########################\n" +
                "########################################################################\n";

        // 비밀의 숲 (#292, GDD 9-17) 32×30 — 숲 보스를 이긴 뒤 숲 오른쪽 끝 보스 뒤 숨은 안개(Z)가 걷혀 그 너머 출입구로 오는 곳.
        // 사용자: '나무로 둘러싸인 넓은 공터'. : 이끼 땅(조우 없음)  . 흙길  ~ 연못  F 회복의 샘  D 출입구(왼쪽 끝 = 숲 오른쪽 끝으로). 원본 = python Tools/secret_forest_map.py
        public const string SecretForestMap =
                "################################\n" +
                "################################\n" +
                "################################\n" +
                "################################\n" +
                "################################\n" +
                "#############:::::##############\n" +
                "###########:::::::::############\n" +
                "#########:::::::::::::##########\n" +
                "########::::::::::::::::########\n" +
                "#####::::::::##:::::##::::######\n" +
                "####:::::::::##:::::##:::::#####\n" +
                "####::::F::::::::::::::::::#####\n" +
                "###:::::::::::::::::::::::::####\n" +
                "##::::::::::::::::::::::::::####\n" +
                "##::::::::::::::::::::::::::####\n" +
                "D.P.......::::::::::::::::::####\n" +
                "#.........::::::::::::::::::####\n" +
                "##::::::::::::::::::::::::::####\n" +
                "##::::::::::::::::::::::::::####\n" +
                "##:::::::::::::::::::::::#######\n" +
                "###::~~~~~:::::::::::::::#######\n" +
                "####~~~~~~~::::::::::::::::#####\n" +
                "####~~~~~~~:::::::::::::::######\n" +
                "#####~~~~~:::::##::::::::#######\n" +
                "######:::::::::##::::::::#######\n" +
                "#######:::::::::::::::::########\n" +
                "#########:::::::::::::##########\n" +
                "################################\n" +
                "################################\n" +
                "################################\n";

        // 광산 광부의 기록 (#339 — Claude 초안, 맵의 R 위→아래: ① 첫 갱도 버팀목 사이 · ② 보스 방 문으로 가는 길 횃불 옆)
        public static readonly string[] MineRecords =
        {
            "밤마다 벽 너머에서 사각사각 소리가 난다.\n낱말석을 캔 자리만 골라서.",
            "그놈이 갱도를 통째로 갉아 먹었다. 승강기를 멈춘다.\n아무도 내려오지 마라."
        };

        // 광산 보스 낌새 (#339): 경사 레일 아래 역에서 내리는 칸 → 지네가 동쪽 벽에서 나와 발밑 두 칸 앞을 지나 서쪽(보스 방 쪽) 벽으로 (맵 좌표, y = 아래부터)
        public static readonly Vector2Int MineOmenTrigger = new Vector2Int(51, 26);
        public static readonly Vector2Int[] MineOmenPath =
        {
            new Vector2Int(55, 24), new Vector2Int(50, 24), new Vector2Int(45, 23), new Vector2Int(39, 24),
            new Vector2Int(33, 23), new Vector2Int(28, 22), new Vector2Int(25, 22)
        };

        // 광산 승강장 아래 지름길 바위 더미의 한 칸 (#336 — MineMap 14째 줄 '&&&' 가운데, 맵 좌표 y = 아래부터)
        public static readonly Vector2Int MineShortcutBoulder = new Vector2Int(5, 58);

        // 황금 너구리가 도망가 서는 자리 (맵 좌표 — 입구 앞 → 오른쪽 위 → 오른쪽 아래 → 연못 옆) · 잡으면 주는 골드 (#292 사용자: 100 · 150 · 200 · 1000)
        public static readonly Vector2Int[] GoldRaccoonSpots = { new Vector2Int(10, 11), new Vector2Int(24, 17), new Vector2Int(22, 6), new Vector2Int(12, 8) };
        public static readonly int[] GoldRaccoonGold = { 100, 150, 200, 1000 };

        // 1.1 메아리 정글 (#80, GDD 9-6) 72×88 — 원본은 python Tools/jungle_map.py (Builds/maps/JungleMap.txt를 여기로 옮김).
        // . 진흙길  : 이끼 땅  , 짙은 풀숲(보이는 몬스터 서식지)  # 정글 나무  ~ 깊은 강·골짜기  > < ^ v 얕은 강(물살)  J 나루터(뗏목)
        // Y 레버  H 덩굴 다리  U 유적 돌벽  ; 유적 바닥  T 단어 석판  A 유적 제단(아라)  O 동굴 입구(1.2)  G 보스 방 문  K 열쇠
        // 남서 야영지(D·P·F·S·E·L) → 얕은 강 → 북서 고대 유적 · 북쪽 빈칸두꺼비 공터 · 동쪽 깊은 강(섬·모래톱 상자) · 남동 버섯 늪
        public const string JungleMap =
                "###############################################################################\n" +
                "###############################################################################\n" +
                "##################################################~~~~~~~~~~~~~~~~~::::::::::##\n" +
                "##################################################~~~~~~~~~~~~~~~~~::::::::::##\n" +
                "####UUUUUUUUUUUUUUUUUUUUUUUU######################~~~~~~~~~~~~~~~~~:::::###::##\n" +
                "####U;;;;;UUUUUUUUUU;;;;;;;U###########::#########~~~~~~C~~~~~~~~~~::::::######\n" +
                "####U;C;;;U;;;;;;;;U;;;;;C;U#######:::::::::######~~~~~~~~~~~~~~~~~::::::######\n" +
                "####U;;;;;U;;;;;;;;U;;;;;;;U######:::::::::::#####~~~~~~~~~~~~~~~~~::::K###::##\n" +
                "####U;;Q;;U;;;A;;;;U;;;Q;;;U#####:::::::::::::####~~~~~~~~~~~~~~~~~:::::##:::##\n" +
                "####U;;;;;U;;;;;;;;U;;;;;;;U####:::::::B:::::::###~~~~~~~~~~C~~~~~~:::,:##,::##\n" +
                "####U;;;;;U;;;;;;;;U;;;;;;;U####:::::::::::::::###~~~~~~~~~~~~~~~~~:Q,,,,,,::##\n" +
                "####U;;Q;;U;;;;;;;;U;;;Q;;;U###:::::::::::::::::##~~~~~~~~~~~~~~~~~,,:::,,:::##\n" +
                "####U;;;;;U;;;;;;;;U;;;;;;;U###:::::::::::::::::##~~~~~~~~~~~~~~~~~::,:#:::::##\n" +
                "####U;;;;;UUUU;;UUUU;;;;;;;U####:::::::::::::::###~~~~~~~~~~~~~~~~~:::##:::::##\n" +
                "####U;;;;;;;;;;;;;;;;;;;;;;U#####:::::::::::::####~~~~~~~~~~~~~~~~~:::####:::##\n" +
                "####UUUUUU;;Q;;;;Q;;UUUUUUUU######:::::::::::#####~~~~~~~~~~~~~~~~JJ:#####:::##\n" +
                "####UUT;;U;;;;;;;;;;U;;;;TUU#######:::::::::######~~~~~~~~~~~~~~~~JJ:####::::##\n" +
                "####UU;;;;;;;;;;;;;;;;;;;;UU##########:::#########~~~~~~~~~~~~~~~~~:::#::::::##\n" +
                "####UU;;;;;;;;;;;;;;;;;;;;UU##########:::#########~~~~~~~~~~~~~~~~~:Q::::::::##\n" +
                "####UU;;;U;;;;;;;;;;U;;;;;UU##########GGG#########~~~~~~~~~~~~~~~~~:::::::#::##\n" +
                "####UUUUUU;;;;;;;;;;UUUUUUUU##########...#########~~~~~~~~~~~~~~~~~::::::#:::##\n" +
                "####U;;;;;;;;;;;;;;;;;;;;;;U##########...#########~~~~~~~~~~~~~~~~~::::::#:::##\n" +
                "####U;;;;;;;;;;;;;;;;;;;;;;U##########...#########~~~~~~~~~~~~~~~~~:::::::#####\n" +
                "####UUUUUU;;;;;;;;;;UUUUUUUU##########...#########~~~~~~~~~~~~~~~~~::::::::::##\n" +
                "####UUT;;U;;;;;;;;;;U;;;;TUU##########...#########~~~~~~~~~~~~~~~~~::::::::::##\n" +
                "####UU;;;;;;;;;;;;;;;;;;;;UU##########...#########~~~~~~~~~~~~~~~~~::#:::##::##\n" +
                "####UU;;;;;;;;;;;;;;;;;;;;UU##########...#########~~~~~~~~~~~~~~~~~::##::##::##\n" +
                "####UU;;;U;;Q;;;;Q;;U;;;;;UU##########...#########~~~~~~~~~~~~~~~~~#::::#:::,##\n" +
                "####UU;;;U;;;;;;;;;;U;;;;;UU##########...#########~~~~~~~~~~~~~~~~~##::::,,,:##\n" +
                "####UUUUUU;;;;;;;;;;UUUUUUUU##########...#########~~~~~~~~~~~~~~~~~###::,,,,,##\n" +
                "####UUUUUUUUUU;;UUUUUUUUUUUU##########...#########~~~~~~~~~~~~~~~~~::::,,,,,,##\n" +
                "##############;;######################...#########~~~~~~~~~~~~~~~~~:::::,,,,:##\n" +
                "###~~~~~~~~~~~HH~~~~~~~~~~~~~#########...#########~~~~~~~~~~~~~~~~~::,,,,,#####\n" +
                "###~~~~~~~~~~~HH~~~~~~~~~~~~~#########...#########~~~~~~~~~~~~~~~~~::::,::#::##\n" +
                "##::::::::###:..::::::::::::::::#:,:::..::::::::::~~~~~~~~~~~~~~~~~:::,,::#::##\n" +
                "##:::::::::##:..:::::::::::::::,,:::....:::::,::::~~~~~~~~~~~~~~~~~,Q::::::::##\n" +
                "##:::C:::::#::...:Y:::::::::::,,,#,....,,,:,,C#:::~~~~~~~~~~~~~~~~~::::::::::##\n" +
                "######::::::::....::::::::Q::,,,,....::,,,,,,,#:::~~~~~~~~~~~~~~~~~,:::::::::##\n" +
                "##::###,,##::#::.....::::::,,,,.....:::,:,Q,,,##::~~~~~~~~~~~~~~~~~,,,:::::Q:##\n" +
                "##::##,,,::##::::.....::::,,,.....:::::,,:,,,,:#::~~~~~~~~~~~~~~~~~,,,,###:::##\n" +
                "##:::#,,Q::#::::::::....:::.....::::::::::,,::::::~~~~~~~:::~~~~~~~:,,,####::##\n" +
                "####:::,,,,#::::::#::...:.....,,,##:::::::,:::::::~~~~~~::O::~~~~~~::,,########\n" +
                "#####:,,,,::::#::###::......,##,:##::Q::::,,###:::~~~~~~:::::~~~~~~:::,##:#::##\n" +
                "##::#:,::,:::###::##::....,,,::###::::::::####::::~~~~JJ:::::JJ~~~~:::,,,:#::##\n" +
                "##:::,::::::#####::#::..:,,,,::#::::::::::::#:::::~~~~JJ:::::JJ~~~~:::,,,C#::##\n" +
                "##:::::::::::####::##:..:::,::##::::::::::::::::::~~~~~~:::::~~~~~~::::,:::::##\n" +
                "##:>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>~~~~~~:::::~~~~~~::::Q:::::##\n" +
                "##:>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>~~~~~~:::::~~~~~~::::::::::##\n" +
                "##:>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>~~~~~~~:::~~~~~~~::::::::::##\n" +
                "##::::::::::::::::::::..::::::::,,,,,:::::::::::::~~~~~~~~~~~~~~~~~####::::::##\n" +
                "##::::::,:::::::::Q:::..::::::::,,,C,:::::::::::::~~~~~~~~~~~~~~~~~##::::#:::##\n" +
                "##:::::,,,,,,:::::::::..::::#:::,,,,,:::::::::::::~~~~~~~~~~~~~~~~~:,,::::#::##\n" +
                "##:::,:,,,,,,::::,,::...:::###:::,,,,::::Q::::::::~~~~~~~~~~~~~~~~~,,,::::#####\n" +
                "##::::Q,,,,,::::,,,.....::::###:Q,,,::::::,:::::::~~~~~~~~~~~~~~~~~,Q:,::######\n" +
                "##:::::::,,:::::......:....::##::::::::::::,,,Q:::~~~~~~~~~~~~~~~~~,:,,:::#::##\n" +
                "##::::::::::::......:::..........::::::::::,,,::::~~~~~~~~~~~~~~~~~::,,,:::::##\n" +
                "##::::::::::.....,,:::::::...........::::,,,,,::::~~~~~~~~~~~~~~~~~,::,::::::##\n" +
                "##::::::::::...:,,::::::::::::::.........:,,,,,:::~~~~~~~~~~~~~~~~~::::::::::##\n" +
                "##::::::::::..::::::::::::::::::::::.......:,,,,::~~~~~~~~~~~~~~~~~::::::::::##\n" +
                "###########...##########################...#######~~~~~~~~~~~~~~~~~::,Q,::#::##\n" +
                "##::::::::::..:::::::::::::~~::##::::::::..,,,:,:#~~~~~~~~~~~~~~~~~,:,,,#######\n" +
                "##::::::::::..:::::::::::::~~::##:Q::::::...,:,::#~~~~~~~~~~~~~~~~~,,##########\n" +
                "##::::::::::..:::::::::::::~~:::::::::::::..::::##~~~~~~~~~~~~~~~~~::##,::#::##\n" +
                "##::::::::::..:::::::::::::~~:::::::::::,:..::::##~~~~~~~~~~~~~~~~~::##,:::::##\n" +
                "##::::::::::..:::::::::::::~~::::::::::,::...::#::~~~~~~~~~~~~~~~~~::::,:::::##\n" +
                "##::::::::::..:::::::::::::~~:::::::,:,,,::...::::~~~~~~~~~~~~~~~~~::::,:::::##\n" +
                "##::::::::::..:::::::::::::~~::::Q::,,,,,:::..::::~~~~~~~~~~~~~~~~~:Q:,C:::::##\n" +
                "##::::::::::..:::::::::::::~~::::::,#,,::Q::...:::~~~~~~~~~~~~~~~~~:::::::Q::##\n" +
                "##::::::::::..:::::::::::::~~::::,,,###,:::::...::~~~~~~~~~~~~~~~~~::###:::::##\n" +
                "##::::::::::..:::::::::::::~~:::::,,,####:::::..:JJ~~~~~~~~~~~~~~~~:::###::::##\n" +
                "##::::::Q:::..::::Q:::n:n::~~:::::,,,####:::::...JJ~~~~~~~~~~~~~~~~::,:#:::::##\n" +
                "##::::::::F:..:::::::::n:::~~:::::,:::####:::::..:~~~~~~~~~~~~~~~~~:,,:,:#:::##\n" +
                "##:::::::::...::SSS:::::Y::~~::Q::::::##::#...::::~~~~~~~~~~~~~~~~~,,,#::::::##\n" +
                "##:::E::::...:::SSS::::::::~~::::::::###::....::Q:~~~~~~~~~~~~~~~~~,:,,##::::##\n" +
                "##::::::::..:::::::::::::::HH...::::::#.....::::::~~~~~~~~~~~~~~~~~:::,,##:::##\n" +
                "##::::::::.N:::::::::::::::HH.......::.....:::::::~~~~~~~~~~~~~~~~~:::,:,,:::##\n" +
                "##:::::::...::::::::Q::::::~~::.........,:::::,:::~~~~~~~~~~~~~~~~~::::,,::::##\n" +
                "##::::::...::::::::::::::::~~::::::....,,,::,,,:::~~~~~~~~~~~~~~~~~::::,:#:::##\n" +
                "D.....P...:::::::::::::::::~~:::::::,,,,,:,,,,,C::~~~~~~~~~~~~~~~~~::,Q,,:#::##\n" +
                "#.........:::::::::::Q:::::~~::#:::,#,,,#::,,,::,:~~~~~~~~~~~~~~~~~:::,::::::##\n" +
                "##:::::::::::::::::::::::::~~::#:::###:,:#:,,,::::~~~~~~~~~~~~~~~~~::::::::::##\n" +
                "##:::::::::::::::Q:::::::::~~:::#####,,,,#:Q,,::::~~~~~C~~~~~~~~~~~:::#::::::##\n" +
                "##:::::::::::::L:::::::::::~~::::C::#,,:##,,,:::Q:~~~~~~~~~~~~~~~~~::::#::C::##\n" +
                "##:::::::::::::::::::::::::~~::::::,#:::#:,,:,::::~~~~~~~~~~~~~~~~~::#::#::::##\n" +
                "##::::::Q::::::::::::::C:::~~:::::::::::::::,:::::~~~~~~~~~C~~~~~~~:::#::#:::##\n" +
                "##:::::::::::::::::::::::::~~:::::::::::::::::::::~~~~~~~~~~~~~~~~~:::#::#:::##\n" +
                "###############################################################################\n" +
                "###############################################################################\n";

        // 1.2 어두운 밀림 동굴 (#115, GDD 9-7) 50×62 — 원본은 python Tools/cave_map.py (Builds/maps/CaveMap.txt를 여기로 옮김).
        // . 다져진 길  : 바위 바닥  , 빛이끼 덤불(보이는 몬스터 서식지)  # 바위벽  ~ 먹물 웅덩이·개울(먹물도롱뇽이 숨음)  I 글자 반딧돌
        // Y 레버  H 덩굴 다리  Q 꾸밈  G 보스 방 문  K 열쇠  D 출입구(정글 섬으로)
        // 아래 출입구 → 반딧불 쉼터(F·S·E·L) → 대동굴 → 서쪽 고리(버섯 굴·먹물 호수·개울가 굴 레버) · 동쪽 고리(거미 굴·수정 굴 열쇠) → 맨 위 보스 방
        // 1.5 (#310): 보스 방 뒤 맨 위 = 돌계단 '=' + 출입구 D(깊은 동굴로, 말줄임덩굴을 물리치면 열림) — 출입구 번호가 0 = 깊은 동굴 · 1 = 정글로 바뀜
        public const string CaveMap =
                "#########################D########################\n" +
                "########################===#######################\n" +
                "########################===#######################\n" +
                "########################:::#######################\n" +
                "####################:::::::::#####################\n" +
                "###################:::::::::::::##################\n" +
                "######:::::::#####:::::::::::::::#################\n" +
                "#####::::C::::####::::::::::::::::################\n" +
                "#####:::::::::####:::::::B::::::::################\n" +
                "######:::::::#####:::::::::::::::#####:::::::#####\n" +
                "#######:::::#######::::::::::::::###C:::::::::####\n" +
                "########:::########::::::::::::#####:::::::::::###\n" +
                "#########::#########::::::::::######:::::::::::###\n" +
                "########:::#############:::##########:I:::::::####\n" +
                "########::##############:::##########::::::::#####\n" +
                "########::#::###########:::###########:::::::#####\n" +
                "#######:::::::##########GGG#############::::######\n" +
                "####::::::::::##########...########:#####:::######\n" +
                "####::::I::::::#########...#######::######:::#####\n" +
                "###::::::::::::#########...#####:::C::####:::#####\n" +
                "###:::::::,:,Q:#########...####::::::######:::####\n" +
                "##::C::,:::,,::#######::...::##::::::#######::####\n" +
                "####,,,,,:::,,,######I:::.::::###:::########:::###\n" +
                "####,,:,:::::,#######::::.::::###::#########:::###\n" +
                "#######:::Q:::#######::::.:::###:::#########,,,###\n" +
                "######::::::::#########::.:#####::##########,,####\n" +
                "######:::##::::#####,,,,:.:::##::,#########::,####\n" +
                "#####:::####:,:##:,,,,,,..::::::,,,:#####:::,:####\n" +
                "#####:Q:#####,::#:,,Q,,:..::::,:,,,::###:::,,::###\n" +
                "#####:::######,::~~::,,:..::::Q,,:,:::#::Q,,::::##\n" +
                "#####:::#######,:~~~~:::.I::::,,,,:::::::,,:::::##\n" +
                "######:::######,:::::::..:::::,:::::::::::,,::I::#\n" +
                "######:::######::::::::..:::::::::Q::::::,,,:::###\n" +
                "######:Q:######:,C:::::..::::Q:::::::###::,,,,,###\n" +
                "######:::::::###::,:,:::..:::::::::::####:,,,,,###\n" +
                "####:::::::::,,#,,:,:::::..:::~~~:::#####C:,,,####\n" +
                "####:::::::::,,,,:#,:Q:::..:::~~~::########,:,####\n" +
                "####,,:::::~,:,Q:###::::::.:::::~###########:::###\n" +
                "####I,:::~~~~~:::###::::::..::::############:::###\n" +
                "####,,,,:~~~~~::::####::::..:###############:::###\n" +
                "####,,,:~~~~~~~:::######::..###############:::####\n" +
                "####:,::~~~~~~~:::#####::...###############:::####\n" +
                "####,Q::~~~~~~~:Q:####::...############:,::::#####\n" +
                "####:,:::~~~~~::::###:....############,,,,::::####\n" +
                "####:::::~~~~~:::####...:#############,,,,:,:::###\n" +
                "#####::::::~~~::#####..:##############C,,:::,I:###\n" +
                "#####::Q::::~~::#####..::############,:,~~::,,,,##\n" +
                "#####:::::::~~#######..:::###########::~~~::,,::##\n" +
                "####:::::::::~~#######..:::##########:::~:::,,,:##\n" +
                "####:::##::::~~~####::..:::::#:#######::.:Q:,,,###\n" +
                "####::::::####~~###::::..:::::::######:..::::#####\n" +
                "####:::Q:::::#~~##:::::...::::::::###::.:#########\n" +
                "###:::::::::::~~##::F:::..::::::::###:..:#########\n" +
                "###:::::::::::HH:::::::::.:::::::::::..:::########\n" +
                "###:::::::::::HH::#:::n::.:::::.....:..#:::::#####\n" +
                "###C:I:,,::::#~~###::::::.:::::::....##:::::::::##\n" +
                "####:::,,,Y::#~~###::E:::P:::L::#######:::::::::##\n" +
                "#####,,,,,::##~~##::C::::.:::##########:::::::C::#\n" +
                "#####,:,:,::##~~#####:##...#############:::::::###\n" +
                "########################...##############::::::###\n" +
                "########################...#######################\n" +
                "#########################D########################\n";

        // 1.5 깊은 동굴 (#310, GDD 9-18) 48×76 — 원본은 python Tools/deep_cave_map.py (Builds/maps/DeepCaveMap.txt를 여기로 옮김).
        // 동굴 글자 그대로 + '=' 돌계단 · 'R' 첫 기록(벽 글) · '%' 갈라진 틈(곡괭이질 — 열쇠 방 들머리) · '*' 빛의 틈(1.5엔 막힘 — 2.0에 사막으로)
        // 맨 위 출입구(동굴 보스 방 뒤 계단) → 뿌리 쉼터(P·F·N·L) → 메아리 회랑 → 무너진 갱도(기술문서 곡괭이질) → 글자 화석 굴(숨은 틈 = 열쇠) →
        // 수정 웅덩이 방 → 첫 기록의 방 → 보스 방(파묻두더지) → 빛의 틈. 단과 단은 계단으로만 이어짐 (지그재그로 한 층씩 내려감)
        public const string DeepCaveMap =
                "########D#######################################\n" +
                "#######===######################################\n" +
                "#######===######################################\n" +
                "#######===####################,:################\n" +
                "#######:.:################:::,,:,,:#############\n" +
                "#######:..:::::###########:::,,C,:::############\n" +
                "######:::.:::N::##########::,,,,,:::##::########\n" +
                "#####:F::..::::::::::,::,::Q:,,:::###::,I,:#####\n" +
                "####:::::...::::::......,:,::,::::::#:::,,,:####\n" +
                "####:::::P..........::.....::::,,..::::::,,,:###\n" +
                "###::L::::::::...::::::::..............:::,,::##\n" +
                "###::::::::::::::########:,::::,,,:::...::,:::##\n" +
                "########:::::::#####################:::..,,,:###\n" +
                "####################################:::..::#####\n" +
                "#######################################===######\n" +
                "#######################################===######\n" +
                "#######################################===######\n" +
                "#######################################===######\n" +
                "#######################################===######\n" +
                "#######################################===######\n" +
                "#######################################..:::####\n" +
                "######################################:..::::###\n" +
                "#######::,:,##########R:::::::######::...:::::##\n" +
                "#####:::,I,,,,####:............##::.....::::Q:##\n" +
                "####::::,,,:::::.....................:::::::::##\n" +
                "####:::,,,,.......,,:::::::::::::::::::::::::###\n" +
                "#####:::.......,,,,:,::~~~:::::::::#############\n" +
                "######:..:::::::::,::~~~~~~~:Q::################\n" +
                "######..C::::###:::Q:~~~~~~~,:::############e###\n" +
                "######..::::#####::::::~~~:,,,,:b:::b:o::b::::##\n" +
                "######===############::::::,,,:::::::j::::::::##\n" +
                "######===##############:::#::,:C:::::j::::::::##\n" +
                "######===##################wjjjjjjoojjmjjj::::##\n" +
                "######===#######################################\n" +
                "######===#######################################\n" +
                "######===#######################################\n" +
                "######===#######################################\n" +
                "####::..:::###############################::::##\n" +
                "####:::.:::#######R:::,###################::K:##\n" +
                "###::::..::::#:::::::,,,I:###############:::::##\n" +
                "###::::......::::.....:,,,,:############%%::::##\n" +
                "####:::::::..............,,:,#######::::::######\n" +
                "#######::##:::::,::::::......,:::##::::::,::####\n" +
                "##############:::,,::::::,:.....::::::::,,,::###\n" +
                "###############::C,,::::::::::.........,,,:,:###\n" +
                "###############::,,,:::::####::::::....::~,::###\n" +
                "#################:,,::::##########,:,:...~~:C###\n" +
                "###################################,::...I~::###\n" +
                "####################################::...:######\n" +
                "######################################===#######\n" +
                "######################################===#######\n" +
                "######################################===#######\n" +
                "######################################===#######\n" +
                "########################R#############===#######\n" +
                "#######:::::#######:::::::::#########:..::::####\n" +
                "####:::::::::####:::::::::,,,###::::::.::::::###\n" +
                "###::::::::::####::::::::,,,,::::::....::::::###\n" +
                "###:::::::::::G:.....:::::,..........:I::::::###\n" +
                "###::::B::::::G:.................:::#:::::::####\n" +
                "###:::::::::::G:::::::::::::,,,,,#####::########\n" +
                "####:::::::::#:::::::::::::::,,,,###############\n" +
                "#####:::::::##::::::::::::::C:,:################\n" +
                "#######:::::####:::::I:::::::###################\n" +
                "#######:Q::############:::######################\n" +
                "#######:::::R###################################\n" +
                "########::::::##################################\n" +
                "#########:::::::################################\n" +
                "##########:::::::::#############################\n" +
                "############::::::::::##########################\n" +
                "###############:::::::::########################\n" +
                "##################::::::::######################\n" +
                "#####################:::Q::#####################\n" +
                "#######################:::::####################\n" +
                "#########################:::####################\n" +
                "#########################:::####################\n" +
                "##########################*#####################\n";

        // 1.5 광산 (#324, GDD 9-19) 56×72 — 원본은 python Tools/mine_map.py (Builds/maps/MineMap.txt를 여기로 옮김).
        // 동굴 글자 + 'e' 도르래 승강기(깊은 동굴 갱도 ↔ 광산) · 's' 레일역 · 'c' 보스 추격 레일역 · 'r' 달리는 레일(광차만) · '_' 낭떠러지 ·
        // '&' 큰 바위 더미(단어마이트) · 't' 벽 횃불. 승강장(P·F·L) → 첫 갱도(기술문서 단어마이트) → 레일로 큰 낭떠러지 건너 동쪽 굴 →
        // 경사 레일로 아래 굴 → 바위 더미 뒤 열쇠 방 → 서쪽 보스 방(갉아먹지네) → 추격 레일 → 끝 승강장
        public const string MineMap =
                "########################################################\n" +
                "########################################################\n" +
                "########################################################\n" +
                "#######t#e##t########################_____#######t:#####\n" +
                "#######::jj:::#####################_________####::::::##\n" +
                "#####::::Pj:::::##################___________##t::::::##\n" +
                "####::::::j::::L:###R######t#####_____________#:::::C:##\n" +
                "####::::::::::::::b:::b:::b::###_______________:::::::t#\n" +
                "###:F::::::::::::::::::::::::srrrrrrrrrrrrrrrrrs:::::::#\n" +
                "####::::::::::::::::::::o::::##_________________:::::::#\n" +
                "####:::::::::::::##:::::#######_________________:::::::#\n" +
                "#####:::::::::::###:::::######___________________::::::#\n" +
                "####::::::::::#####::C::######___________________::::::#\n" +
                "####&&&#######################___________________,,,,,:#\n" +
                "####:::#######################___________________,,,,,:#\n" +
                "####:::#######################___________________,,,,,##\n" +
                "####:::#######################___________________,,,,,##\n" +
                "####:::#######################______________:C::_,,,,,##\n" +
                "####:::########################_____________::::&:::::##\n" +
                "####:::########################_____________::::&:::::##\n" +
                "####:::########################_________________###s####\n" +
                "####:::#########################_______________####r####\n" +
                "####:::##########################_____________#####r####\n" +
                "####:::###########################___________######r####\n" +
                "####:::############################_________#######r####\n" +
                "####:::##############################_____#########r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:C:############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################################r####\n" +
                "####:::############################::::::##########r####\n" +
                "####:::############################::K:::##########r####\n" +
                "####:::############################::::::##########r####\n" +
                "####:::############################::::::##########r####\n" +
                "####:::::::::::::::::##########t#####&&############st###\n" +
                "####:::::::::::::::::#########::::::::::::::::::::::::##\n" +
                "####:::::::::::::::::::#######:::C::::::::::::::::::::##\n" +
                "#########t##########:::#######::::::::::::::::::::::::##\n" +
                "#########:##########:::######:::::,,,,,:::::::::::::::##\n" +
                "######:::::::#######:::#####::::,,,,,,,,,:::::::::::::##\n" +
                "####:::::::::::#####:::#####:::,,,,,,,,,,,::::::::::::##\n" +
                "###:::::::::::::####:::t#R#:::::,,,,,,,,,:::::::::::::##\n" +
                "###::::::B::::::#&&G::::::::::::::,,,,,:::::::::::::::##\n" +
                "###:::::::::::::#&&G:::::::::::::::::::::~~~~~~~::::::##\n" +
                "##:::::::::::::::&&G::::::::::::::::::::~~~~~~~~~:::::##\n" +
                "###:::::::::::::##############:::::::::::~~~~~~~::C:::##\n" +
                "###:::::::::::::##############::::::::::::::::::::::::##\n" +
                "###:::::::::::::##############::::b:::::b:::::b:::::::##\n" +
                "####:::::::::::####################################::###\n" +
                "######:::c:::#####################################t::###\n" +
                "#########r######################################::::::##\n" +
                "#########r######################################::::::##\n" +
                "#########r##############rrrrrrrrrrrrr###########::::::##\n" +
                "#########r##############r###########r#############s#####\n" +
                "#########r##############r###########r#############r#####\n" +
                "#########r##############r###########r#############r#####\n" +
                "#########rrrrrrrrrrrrrrrr###########r#############r#####\n" +
                "####################################r#############r#####\n" +
                "####################################rrrrrrrrrrrrrrr#####\n" +
                "########################################################\n" +
                "########################################################\n" +
                "########################################################\n";

        // 새로 만든 지역에만 추가 설정 (보스가 아직 없을 때 = 처음 만들 때). 인스펙터에서 바꾼 값은 유지
        // 정식판을 사야 들어가는 지역 표시 (이미 켜져 있으면 그대로)
        private static void SetFullVersionArea(string areaPath)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.RequiresFullVersion) return;
            var so = new SerializedObject(area);
            Prop(so, "requiresFullVersion").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 보스의 사전 이름 (비어 있을 때만)
        private static void SetDictionary(string areaPath, string name)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.HasDictionary) return;
            var so = new SerializedObject(area);
            Prop(so, "dictionaryName").stringValue = name;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 보스 방 문의 열쇠·필요한 단어 수 (#76, 비어 있을 때만)
        private static void SetBossGate(string areaPath, ItemData key, int words)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.BossKey != null) return;
            var so = new SerializedObject(area);
            Prop(so, "bossKey").objectReferenceValue = key;
            Prop(so, "bossGateWords").intValue = words;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 원본 맵에 보스 방 문(G)·열쇠(K)가 생겼을 때 (#76): 에셋의 맵이 그 칸만 빼고 원본과 같으면 원본으로 바꾼다
        // (인스펙터에서 따로 고친 맵은 건드리지 않음 — 그때는 직접 옮길 것)
        private static void AddGateToMap(string areaPath, string map)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            var prop = Prop(so, "map");
            string current = prop.stringValue.Replace("\r\n", "\n"), source = map.Replace("\r\n", "\n");
            if (current == source || current.IndexOf('G') >= 0 || current.Length != source.Length) return;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != 'G' && source[i] != 'K' && source[i] != current[i]) return;
            prop.stringValue = source;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 도망 등급: 기본값(약함)일 때만 정함 (인스펙터에서 바꾼 값은 유지)
        private static void SetFleeTier(FleeTier tier, params MonsterSpecies[] species)
        {
            foreach (var monster in species)
            {
                if (monster == null || monster.FleeTier != FleeTier.Weak || tier == FleeTier.Weak) continue;
                var so = new SerializedObject(monster);
                Prop(so, "fleeTier").enumValueIndex = (int)tier;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // 원본 맵에 새 칸(added 글자들)이 생겼을 때: 에셋의 맵이 그 칸만 빼고 원본과 같으면 원본으로 바꾼다 (#80 숲의 정글 출입구 D)
        // 말을 잃어 가는 사람들 (#209, GDD 9-10). 맵의 N·n을 위→아래, 왼→오른 순서로 채움
        // 처음에 고르는 외울 단어장 (#273 사용자, GDD 9-12): 수능·내신 = 지역의 기본 단어장 그대로,
        // 비즈니스·의학 용어 = Words/Courses의 CSV (Claude가 고르고 뜻을 씀 → 사용자 검수 — 시판 단어장·학원 자료는 쓰지 않음, GDD 11-2).
        // courseId는 세이브에 적힘 — 출시 뒤 바꾸지 말 것. 이름·설명·예시 단어는 고르는 화면(Figma '단어장 고르기 (#273)')
        [MenuItem("WordRPG/Data/Build Word Courses")]
        public static void BuildCourses()
        {
            const string words = Root + "/Words/";
            WordDatabase Book(string path)
            {
                var book = AssetDatabase.LoadAssetAtPath<WordDatabase>(path + ".asset");
                if (book == null && File.Exists(path + ".csv")) book = WordRPG.EditorTools.WordCsvImporter.Import(path + ".csv");
                return book;
            }
            var common = Book(words + "tier1_common");
            var advanced = Book(words + "tier2_advanced");
            Course("suneung", "수능·내신 영단어", "교과서·수능에 나오는 기본 영단어", 1, new[] { "access", "choice", "evidence" });
            // 설명의 '토익' = #282 사용자 결정 (상표라 쓰지 않기로 했던 #273 규칙을 알고도 넣음 — 심사에서 걸리면 '영어'로 되돌림)
            Course("business", "비즈니스 영단어", "회사·업무에서 자주 쓰는 토익 영어", 2, new[] { "biz_invoice", "biz_deadline", "biz_negotiate" },
                new CourseBook(common, Book(words + "Courses/business_tier1")), new CourseBook(advanced, Book(words + "Courses/business_tier2")));
            var medical = Course("medical", "의학 용어", "병원·의학 공부에 나오는 영어 용어", 3, new[] { "med_gastritis", "med_myocardium", "med_osteitis" },
                new CourseBook(common, Book(words + "Courses/medical_tier1")), new CourseBook(advanced, Book(words + "Courses/medical_tier2")));
            // 의학 용어 확인문제 (#280 사용자: 의대생이 장마다 만든 문제 → 보스전·석판·반딧돌). 보스가 있는 지역마다 세 장씩, 이야기 순서대로
            string examPath = Root + "/Exams/medical_exam";
            var exams = AssetDatabase.LoadAssetAtPath<ExamBook>(examPath + ".asset");
            if (exams == null && File.Exists(examPath + ".csv")) exams = WordRPG.EditorTools.ExamCsvImporter.Import(examPath + ".csv");
            medical.ConfigureExams(exams, new[]
            {
                new CourseExamArea("library", 2, 3, 4),   // 심혈관 · 호흡기 · 소화기
                new CourseExamArea("forest", 5, 6, 7),    // 비뇨기 · 여성생식기 · 남성생식기
                new CourseExamArea("jungle", 8, 9, 10),   // 신경계 · 근골격계 · 피부 (석판도)
                new CourseExamArea("cave", 11, 12, 13),   // 감각 · 내분비계 · 정신 의학 (반딧돌도)
                // 1.5 깊은 동굴 (#310): 장이 더 없음 → 단어장을 같이 쓰는 숲~동굴 장(5~13)을 복습 — 이미 맞힌 문제는 골드를 또 주지 않음 (solvedExams)
                new CourseExamArea("deep_cave", 5, 6, 7, 8, 9, 10, 11, 12, 13),
                // 1.5 광산 (#324): 깊은 동굴처럼 복습 — 단어장을 같이 쓰는 숲~동굴 장(5~13)
                new CourseExamArea("mine", 5, 6, 7, 8, 9, 10, 11, 12, 13),
            });
            medical.ConfigureAnswerTime(5f); // #289 사용자: 의학 용어는 어려워서 단어 문제 시간 +5초 (전투 10 → 15 · 선제공격 6 → 11)
            EditorUtility.SetDirty(medical);
            AssetDatabase.SaveAssets();
            GameDatabaseBuilder.Refresh(); // 세이브의 단어장 id → 에셋
        }

        // 철마다 여는 선물 퀴즈 (#274 사용자): 12월 1~31일에 켜면 크리스마스 단어 3문제 — 기본 선물(특제 상처약 1 + 살금살금 물약 1)
        // + 맞힌 문제마다 하나씩 더, 받기 전엔 무엇인지 비밀, 받은 뒤 개발자의 편지(사용자가 쓴 글 — 고치지 말 것).
        // 단어 = Words/Events/christmas.csv (Claude가 고르고 뜻을 씀). eventId는 세이브에 '{id}_{연도}'로 적힘 — 출시 뒤 바꾸지 말 것
        [MenuItem("WordRPG/Data/Build Gift Events")]
        public static void BuildGiftEvents()
        {
            const string words = Root + "/Words/Events/christmas";
            var book = AssetDatabase.LoadAssetAtPath<WordDatabase>(words + ".asset");
            if (book == null && File.Exists(words + ".csv")) book = WordRPG.EditorTools.WordCsvImporter.Import(words + ".csv");
            var great = AssetDatabase.LoadAssetAtPath<ItemData>(Root + "/Items/potion_great.asset");
            var quiet = AssetDatabase.LoadAssetAtPath<ItemData>(Root + "/Items/potion_quiet.asset");
            string folder = Root + "/Events";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Events");
            string path = folder + "/christmas.asset";
            var gift = AssetDatabase.LoadAssetAtPath<GiftEvent>(path);
            if (gift == null)
            {
                gift = ScriptableObject.CreateInstance<GiftEvent>();
                AssetDatabase.CreateAsset(gift, path);
            }
            gift.Configure("christmas", "크리스마스 선물", "메리 크리스마스!", "크리스마스 선물 퀴즈", "크리스마스 영단어",
                12, 1, 12, 31, 3, book,
                new[] { new ItemGift(great, 1), new ItemGift(quiet, 1) }, new[] { new ItemGift(great, 1), new ItemGift(quiet, 1) });
            gift.ConfigureLetter(BuildMail("christmas_2026_letter", "크리스마스 편지", "개발자의 편지", "A Christmas Letter from the Developer",
                "tree", ChristmasLetter, "Merry Christmas & Happy New Adventure!", "From. Your Game Developer"));
            EditorUtility.SetDirty(gift);
            AssetDatabase.SaveAssets();
            GameDatabaseBuilder.Refresh(); // GameDatabase.SeasonalEvents
        }

        // 업데이트 안내 메일 (#286 사용자: 1.4 안내가 처음엔 창으로 잘 나오는데 메일함에도 남았으면) — 글은 UpdateNotices의 제목·설명 그대로.
        // 업데이트 안내를 본 세이브에만 옴 (Mails.DeliverUpdateNotes). 새 안내에 MailId를 붙이면 여기서 메일 에셋이 생김
        [MenuItem("WordRPG/Data/Build Update Mails")]
        public static void BuildUpdateMails()
        {
            foreach (var notice in UpdateNotices.WithMail())
                BuildMail(notice.MailId, notice.Title, "업데이트 안내", notice.Title, "", notice.Message, "", "", MailDelivery.AfterUpdateNotice);
            AssetDatabase.SaveAssets();
            GameDatabaseBuilder.Refresh(); // GameDatabase.Mails
        }

        // 메일함에 오는 메일 (#275): Assets/Data/Mails/{mailId}.asset. mailId는 세이브에 적힘 — 출시 뒤 바꾸지 말 것
        private static MailData BuildMail(string id, string subject, string tag, string title, string art, string body, string closing, string sign,
            MailDelivery delivery = MailDelivery.ByEvent, string from = "", string to = "", params ItemGift[] gifts)
        {
            string folder = Root + "/Mails";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Mails");
            string path = $"{folder}/{id}.asset";
            var mail = AssetDatabase.LoadAssetAtPath<MailData>(path);
            if (mail == null)
            {
                mail = ScriptableObject.CreateInstance<MailData>();
                AssetDatabase.CreateAsset(mail, path);
            }
            mail.Configure(id, "개발자", subject, tag, title, art, body, closing, sign, gifts, delivery, from, to);
            EditorUtility.SetDirty(mail);
            return mail;
        }

        // 개발자의 편지 (#274 — 사용자가 쓴 글 그대로. 🎄 이모지는 글꼴에 없어 화면 위 나무 그림으로)
        private const string ChristmasLetter =
            "사랑하는 모험가 여러분!\n" +
            "어느덧 한 해의 끝자락, 따뜻한 크리스마스가 찾아왔습니다.\n" +
            "여러분은 올 한 해 어떤 모험을 하셨나요?\n" +
            "새로운 단어를 배우고, 낯선 도전을 마주하며 한 걸음씩 성장해 온 여러분의 여정에 함께할 수 있어 기쁩니다.\n" +
            "크리스마스는 사랑과 평화를 전하기 위해 예수님께서 이 땅에 태어나신 날입니다.\n" +
            "게임 속에서 강한 몬스터를 물리치고 새로운 레벨에 도달하는 것도 멋진 일이지만, 현실에서는 서로를 사랑하고 작은 친절을 나누는 것이 더욱 값진 모험일지도 모릅니다.\n" +
            "이번 크리스마스에는 여러분의 마음에도 평화가 깃들기를 바랍니다. 전쟁과 갈등으로 고통받는 사람들에게도 따뜻한 위로와 희망이 전해지기를 기도합니다.\n" +
            "저희 게임과 함께해 주셔서 진심으로 감사합니다.\n" +
            "여러분의 다음 모험에도 새로운 배움과 즐거움이 가득하기를!";

        private static WordCourse Course(string id, string name, string summary, int order, string[] samples, params CourseBook[] books)
        {
            string folder = Root + "/Courses";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Courses");
            string path = $"{folder}/{id}.asset";
            var course = AssetDatabase.LoadAssetAtPath<WordCourse>(path);
            if (course == null)
            {
                course = ScriptableObject.CreateInstance<WordCourse>();
                AssetDatabase.CreateAsset(course, path);
            }
            course.Configure(id, name, summary, order, samples, books);
            EditorUtility.SetDirty(course);
            return course;
        }

        private static void BuildNpcs(string meadowPath, string libraryPath, string forestPath, string junglePath, string cavePath)
        {
            FieldArea Load(string path) => AssetDatabase.LoadAssetAtPath<FieldArea>(path);
            var library = Load(libraryPath);
            var forest = Load(forestPath);
            var cave = Load(cavePath);

            var elder = Npc("npc_elder", "어르신", 0,
                new NpcStage("……", NpcMotionKind.Sit),
                new NpcStage("내 사전을… 마을 위 어디 뒀더라.", NpcMotionKind.Stroll, library, 0, 0.75f)); // 노인: 아주 천천히
            // #223 사용자: 서고 보스 뒤 다른 샘으로 갈 수 있게 되면, 가까이 갔을 때 한 번 — 샘 이야기를 하고 샘으로 쓩 (다시 안 나옴)
            elder.SetSpringLeap(library,
                "내 사전은 아직 못 찾았지만… 샘 길은 기억났단다!",
                "샘물은 땅 밑으로 다 이어져 있지. 옛날엔 다들 이렇게 다녔어.",
                "얍!");
            EditorUtility.SetDirty(elder);
            var chief = Npc("npc_chief", "촌장", 0,
                new NpcStage("자네 이름이… 펜… 아니, 뭐였더라?", NpcMotionKind.Pace, null, 0, 0.7f), // 뒷짐 지고 느긋하게
                new NpcStage("{이름}! 그래, 그 이름이야!", NpcMotionKind.Stand, library));
            // #293 사용자 (처음 1분 — 초원에 할 게 없음): 새 게임 첫 승리 뒤 촌장이 급하게 달려와 까먹대왕 이야기 + 상처약 → 목표 갱신.
            // 대사 = 사용자가 쓴 글 그대로 (한 따옴표 = 말풍선 하나). 줄은 직접 나눔 — '말이야.' '주게나!'만 둘째 줄로 떨어지지 않게
            chief.SetFirstWinScene(AssetDatabase.LoadAssetAtPath<ItemData>($"{Root}/Items/potion.asset"), 1,
                NpcSceneLine.Npc("허억… 허억… 자네! 잠깐만 기다려 보게!"),
                NpcSceneLine.Npc("이상하구먼…\n벌써 까먹을 나이는 아닌데 말이야."),
                NpcSceneLine.Npc("분명 뭔가 중요한 일이 있었던 것 같은데…\n도무지 기억이 나질 않아."),
                NpcSceneLine.Hero("무슨 일이신가요?"),
                NpcSceneLine.Npc("아무래도 까먹대왕이 다시 나타난 것 같네!"),
                NpcSceneLine.Npc("그 녀석이 나타나면 주변 사람들의\n기억까지 사라진다고 들었지."),
                NpcSceneLine.Npc("부탁이네.\n서고로 가서 까먹대왕을 물리쳐 주게나!"),
                NpcSceneLine.Npc("자네가 아니면\n이 일을 해결할 사람이 없을 것 같네."),
                NpcSceneLine.Gift(),
                NpcSceneLine.Npc("이건 내 작은 성의일세.\n앞으로의 여정에 도움이 될 걸세."),
                NpcSceneLine.Npc("부디 조심하게나!"));
            EditorUtility.SetDirty(chief);
            // #222 사용자: '첫 글자가 뭐였지?'는 부탁(서브퀘스트)처럼 들림 → 땅에 이름을 쓰는 아이의 혼잣말, 단어를 찾을수록 한 글자씩
            var child = Npc("npc_child", "아이", 0,
                new NpcStage("땅에 내 이름을 쓰는 중이에요. 첫 글자가… 음…", NpcMotionKind.Sit),
                new NpcStage("첫 글자가 생각났어요! 그다음은…", NpcMotionKind.Sit, null, 10), // #293 사용자: 25 → 10 (단어를 찾으면 마을이 빨리 반응하게)
                new NpcStage("제 이름 두 글자가 생각났어요. 마지막 하나가 뭐였더라…", NpcMotionKind.Sit, null, 50), // #232 사용자
                new NpcStage("이제 세 글자 다 썼어요!", NpcMotionKind.Wander, null, 75, 1.6f)); // 신나서 뛰어다님
            // #236 사용자 ㉑: 까먹대왕을 조심하라며 상처약 하나 (사서 말투 — 존댓말)
            var librarianGift = AssetDatabase.LoadAssetAtPath<ItemData>($"{Root}/Items/potion.asset");
            var librarian = Npc("npc_librarian", "사서", 0,
                new NpcStage("쉿. 소리 내어 읽으면 도깨비들이 와요.", NpcMotionKind.Pace, null, 0, 0.55f), // 발소리를 죽여 살금살금
                new NpcStage("서쪽 열람실 구석은 보셨나요?", NpcMotionKind.Pace, null, 40, 0.55f));
            librarian.SetGift(librarianGift, 1, library, "까먹대왕을 물리치러 가요?", "까먹대왕은 단어를 잊게 하니까 조심해요! 이거 가져가요.");
            EditorUtility.SetDirty(librarian);
            var woodcutter = Npc("npc_woodcutter", "나무꾼", 0,
                new NpcStage("길을 내가 잃었다, 아니 나를 길이…", NpcMotionKind.Wander, null, 0, 1.25f), // 허둥지둥
                new NpcStage("이정표가 돌아왔군. 늪 너머 공터를 가 봐.", NpcMotionKind.Pace, forest));
            // #234 사용자 ⑲: 숲에 처음 들어오면 달려와 상황을 알려 줌 · 헷갈너구리 뒤 정글 쪽 길 옆에서 배웅 (할머니 = 아라, 이스터에그 — 말로는 밝히지 않음)
            woodcutter.SetCutscenes(
                new[]
                {
                    "이보게, 거기! 잠깐 멈추게!",
                    "이 숲에선 길을 잃기 쉬워. 헷갈너구리 녀석이 이정표를 몽땅 뒤섞어 놨거든.",
                    "나도 벌써 사흘째 같은 자리를 맴돌고 있다네…",
                    "녀석은 북쪽 공터에 숨어 있어. 공터 문은 잠겼는데, 열쇠가 숲 어딘가에 떨어져 있다더군.",
                    "숲의 단어를 많이 찾을수록 힘이 붙을 걸세. 부디 이정표를 되찾아 주게!"
                },
                new[] { "이정표가 돌아왔군!", "고맙네. 덕분에 이제 길을 헷갈릴 일이 없겠어." },
                new[] { "이 너머로 갈 생각인가?", "와서 들어 보게나. 이상한 메아리 소리가 들리지 않나?" },
                new[] { "내 할머니가 메아리를 따라가다가 이 너머에서 실종되었다지…", "위험이 도사리고 있으니 조심하는 게 좋을 거야.", "행운을 빌겠네!" });
            EditorUtility.SetDirty(woodcutter);
            var mule = Npc("npc_mule", "노새", 23,
                new NpcStage("히힝… 입가에 사과 조각이 붙어 있다.", NpcMotionKind.Stand));
            var frog = Npc("npc_frog", "개구리", 16,
                new NpcStage("개굴! (다른 개구리들이 메아리처럼 따라 운다)", NpcMotionKind.Hop)); // #232 사용자: '표결 중'은 뜻이 안 와닿음
            var pilgrim = Npc("npc_pilgrim", "순례자", 0,
                new NpcStage("강을 ___ 건너면 ___에 ___가 있어.", NpcMotionKind.Sit),
                new NpcStage("강을 뗏목으로 건너면 동쪽 기슭에 열쇠가 있어.", NpcMotionKind.Pace, null, 60, 0.65f)); // 경건하게
            // #232 사용자: 움직임이 이상함 → 가만히 서 있고, 말을 걸면 바라보기만
            // #238 사용자 ⑩: 정글에 처음 들어오면 순례자가 달려와 알려 줌 (사용자가 쓴 말 — 빈칸두꺼비가 글자를 삼켜 말에 빈칸. 맞춤법만 고침)
            pilgrim.SetCutscenes(
                new[]
                {
                    "숲을 지나온 건가? 그런 건가? 오랜만에 사람을 만나니 반갑네",
                    "이 정글은 ___정글이야 아이고 이런.",
                    "하얀 ___가 지나간 이후로 ___두꺼비가 폭주___ 내 말에도 자꾸 ___이 생겨.",
                    "___의 할머니? 나도 몰라 ___ 없는데",
                    "두꺼비는 북쪽 ___에 숨어 있어. 그 문을 열 열쇠는… 강 ___ 어딘가에.",
                    "단_를 많이 __수록 내 말의 빈칸도 채워질 거야. 부탁하네! ____를 물리쳐줘",
                    "아 ___ 이 ___에는 유적이 있어 자네라면 __의 수수께끼를 ___수도 있겠네"
                },
                new string[0], new string[0], new string[0]);
            EditorUtility.SetDirty(pilgrim);
            var miner = Npc("npc_miner", "광부", 0,
                new NpcStage("나가는 길은 저쪽으로 쭉 가서…", NpcMotionKind.Stand),
                // #292 사용자: 비밀의 숲(황금 너구리)은 숲에선 비밀 — 동굴 보스 뒤 광부가 귀띔 (그때는 숲 보스를 이겨 너구리 공터 길이 열려 있음)
                new NpcStage("동굴이 환해졌어! 다시 일할 수 있겠다!\n그거 알아?\n숲에 금을 뱉어내는 너구리가 있대!", NpcMotionKind.Stand, cave)); // 줄을 직접 나눔 — '있대!'만 셋째 줄로 떨어지지 않게

            SetNpcs(meadowPath, elder, chief, child);
            // 서고 보스 뒤 [돌아가기]는 초원 시작 지점으로 (#232 사용자)
            var librarySo = new SerializedObject(library);
            Prop(librarySo, "returnAfterBoss").objectReferenceValue = Load(meadowPath);
            librarySo.ApplyModifiedPropertiesWithoutUndo();
            SetNpcs(libraryPath, librarian);
            SetNpcs(forestPath, woodcutter, mule);
            SetNpcs(junglePath, frog, frog, frog, pilgrim);
            SetNpcs(cavePath, miner);

            // 상점의 상인과 호객 말 (#210). 그림 = Npcs/{id}.png, 첫 단계의 움직임만 씀
            SetMerchant("meadow_shop", Npc("npc_merchant_meadow", "잡화점 아주머니", 0, new NpcStage("", NpcMotionKind.Busy)),
                "상처약 있어요, 상처약!", "거기 모험가님, 그냥 가시게요?", "풀숲 가기 전에 하나 챙겨 가요!");
            SetMerchant("forest_shop", Npc("npc_merchant_forest", "약초 할아버지", 0, new NpcStage("", NpcMotionKind.Stand)),
                "이 숲에서 길 잃으면 약도 없어요! 약 사 가요!", "특제 상처약 막 들어왔어요!", "숲이 깊어요. 상처약 넉넉히 챙겨 가요!");
            SetMerchant("jungle_shop", Npc("npc_merchant_jungle", "원숭이 상인", 0, new NpcStage("", NpcMotionKind.Hop, null, 0, 1.5f)),
                "끽끽! 뗏목 타기 전에 하나 챙겨요!", "끽! 살금살금 물약이 정글엔 필수라니까!", "끽! 호기심 물약 마시면 새 단어가 쏟아진대요!",
                "끽! 여기가 제일 싸요, 정글에 여기밖에 없지만!");
        }

        private static void SetMerchant(string shopId, NpcData merchant, params string[] pitches)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopData>($"{Root}/Shops/{shopId}.asset");
            if (shop == null) return;
            var so = new SerializedObject(shop);
            Prop(so, "merchant").objectReferenceValue = merchant;
            var list = Prop(so, "pitches");
            list.arraySize = pitches.Length;
            for (int i = 0; i < pitches.Length; i++) list.GetArrayElementAtIndex(i).stringValue = pitches[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static NpcData Npc(string id, string name, int animalFrameWidth, params NpcStage[] stages)
        {
            var path = $"{Root}/Npcs/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<NpcData>(path);
            if (existing == null)
            {
                EnsureFolder($"{Root}/Npcs");
                existing = ScriptableObject.CreateInstance<NpcData>();
                AssetDatabase.CreateAsset(existing, path);
            }
            existing.Configure(id, name, animalFrameWidth, stages);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void SetAsksReview(string areaPath)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            Prop(so, "asksReviewAfterBoss").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 비밀의 숲 (#292): 숲 그림 · 조우 없음 · 황금 너구리 자리와 골드 (처음 만들 때만 — 인스펙터에서 바꾼 값은 유지)
        private static void SetSecretForest(string areaPath)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.GoldRaccoonSpots.Count > 0) return;
            var so = new SerializedObject(area);
            Prop(so, "theme").enumValueIndex = (int)FieldTheme.Forest;
            Prop(so, "encounterRate").floatValue = 0f;
            var spots = Prop(so, "goldRaccoonSpots");
            spots.arraySize = GoldRaccoonSpots.Length;
            for (int i = 0; i < GoldRaccoonSpots.Length; i++) spots.GetArrayElementAtIndex(i).vector2IntValue = GoldRaccoonSpots[i];
            var gold = Prop(so, "goldRaccoonGold");
            gold.arraySize = GoldRaccoonGold.Length;
            for (int i = 0; i < GoldRaccoonGold.Length; i++) gold.GetArrayElementAtIndex(i).intValue = GoldRaccoonGold[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetStoryOrder(string areaPath, int order)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            Prop(so, "storyOrder").intValue = order;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSpringOpenedBy(string areaPath, string bossAreaPath)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            Prop(so, "springOpenedByBossOf").objectReferenceValue = AssetDatabase.LoadAssetAtPath<FieldArea>(bossAreaPath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetNpcs(string areaPath, params NpcData[] npcs)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            var list = Prop(so, "npcs");
            list.arraySize = npcs.Length;
            for (int i = 0; i < npcs.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = npcs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 보스 대사 (#207)
        private static void SetBossLines(string areaPath, string bossLine, string heroLine, string afterLine)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            var boss = Prop(so, "boss");
            boss.FindPropertyRelative("bossLine").stringValue = bossLine;
            boss.FindPropertyRelative("heroLine").stringValue = heroLine;
            boss.FindPropertyRelative("afterLine").stringValue = afterLine;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 보호막 기술의 지속 턴 (#294 Claude 초안 → #304 사용자가 백과사전·피리를 줄임, 1.5) — 표가 기준, 새 보호막 기술을 만들면 여기에 (SkillDataTests가 빠진 것을 잡음)
        private static readonly Dictionary<string, int> ShieldTurnsById = new Dictionary<string, int>
        {
            ["shell_book_shield"] = 1,      // 책 방패 (백과사전) — #304 사용자: 3 → 1
            ["tortoise_encyclo_wall"] = 2,  // 백과 방벽 (백과사전 각성) — #304 사용자: 4 → 2
            ["doc_pencilcase_guard"] = 2,   // 필통 방패 (기술문서)
            ["ara_echo"] = 2,               // 메아리 방패 (아라)
            ["flute_echo_veil"] = 1,        // 메아리 장막 (피리) — #304 사용자: 2 → 1
            ["flute_echo_wall"] = 2,        // 겹메아리 방벽 (피리 각성) — #304 사용자: 3 → 2
            ["hourglass_pause"] = 1,        // 멈춘 시간 (모래시계) — 잠깐
            ["hourglass_rewind"] = 2,       // 되감은 시간 (모래시계 각성)
            ["seed_full_stop"] = 1,         // 마침표 찍기 (마침표 씨앗) — 세지만 한 번
            ["seed_period_grove"] = 2,      // 마침표 울타리 (마침표 씨앗 각성) — 가장 세고 짧게
        };

        private static void SetShieldTurns(string skillId, int turns)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillData>($"{Root}/Skills/{skillId}.asset");
            if (skill == null) return;
            var so = new SerializedObject(skill);
            Prop(so, "shieldTurns").intValue = turns;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSkillPower(string skillId, int power)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillData>($"{Root}/Skills/{skillId}.asset");
            if (skill == null) return;
            var so = new SerializedObject(skill);
            Prop(so, "power").intValue = power;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetMonsterStats(string speciesId, MonsterStats stats)
        {
            var species = AssetDatabase.LoadAssetAtPath<MonsterSpecies>($"{Root}/Monsters/{speciesId}.asset");
            if (species == null) return;
            var so = new SerializedObject(species);
            var stat = Prop(so, "baseStats");
            stat.FindPropertyRelative("maxHp").intValue = stats.MaxHp;
            stat.FindPropertyRelative("attack").intValue = stats.Attack;
            stat.FindPropertyRelative("defense").intValue = stats.Defense;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSkillFlags(string skillId, bool shattersShields, int shieldBonusDamage = 0)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillData>($"{Root}/Skills/{skillId}.asset");
            if (skill == null) return;
            var so = new SerializedObject(skill);
            Prop(so, "shattersShields").boolValue = shattersShields;
            Prop(so, "shieldBonusDamage").intValue = shieldBonusDamage;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSkillBool(string skillId, string field, bool value)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillData>($"{Root}/Skills/{skillId}.asset");
            if (skill == null) return;
            var so = new SerializedObject(skill);
            Prop(so, field).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 깊은 동굴 (#310): 갈라진 틈을 벌리는 도구(기술문서 곡괭이질) · 첫 기록 글 — 비어 있을 때만 (사용자가 고친 글은 유지)
        private static void SetDeepCave(string areaPath, ItemData crackTool, params string[] records)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            if (area.CrackTool == null) Prop(so, "crackTool").objectReferenceValue = crackTool;
            if (area.Records.Count == 0)
            {
                var list = Prop(so, "records");
                list.arraySize = records.Length;
                for (int i = 0; i < records.Length; i++) list.GetArrayElementAtIndex(i).stringValue = records[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 광산 (#324): 큰 바위 더미를 폭파하는 도구(기술문서 단어마이트) — 비어 있을 때만
        private static void SetBlastTool(string areaPath, ItemData blastTool)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.BlastTool != null) return;
            var so = new SerializedObject(area);
            Prop(so, "blastTool").objectReferenceValue = blastTool;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 광산 갉아먹지네 낌새 (#339) — 광부의 기록 글·이름표·앞말 + 사사삭 지나가는 길. 기록이 비어 있을 때만 (인스펙터에서 바꾼 값은 유지)
        private static void SetMineOmens(string areaPath)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.Records.Count > 0) return;
            var so = new SerializedObject(area);
            var records = Prop(so, "records");
            records.arraySize = MineRecords.Length;
            for (int i = 0; i < MineRecords.Length; i++) records.GetArrayElementAtIndex(i).stringValue = MineRecords[i];
            Prop(so, "recordName").stringValue = "광부의 기록";
            Prop(so, "recordIntro").stringValue = "벽에 옛 광부가 급히 새긴 글이 있다…";
            Prop(so, "bossOmenTrigger").vector2IntValue = MineOmenTrigger;
            var path = Prop(so, "bossOmenPath");
            path.arraySize = MineOmenPath.Length;
            for (int i = 0; i < MineOmenPath.Length; i++) path.GetArrayElementAtIndex(i).vector2IntValue = MineOmenPath[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 한쪽에서만 터뜨릴 수 있는 바위 더미 (#336) — 비어 있을 때만 (인스펙터에서 바꾼 값은 유지)
        private static void SetOneWayBoulders(string areaPath, params OneWayBoulder[] boulders)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.OneWayBoulders.Count > 0) return;
            var so = new SerializedObject(area);
            var list = Prop(so, "oneWayBoulders");
            list.arraySize = boulders.Length;
            for (int i = 0; i < boulders.Length; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("cell").vector2IntValue = boulders[i].Cell;
                entry.FindPropertyRelative("side").enumValueIndex = (int)boulders[i].Side;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSkillDescription(string skillId, string description)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillData>($"{Root}/Skills/{skillId}.asset");
            if (skill == null) return;
            var so = new SerializedObject(skill);
            Prop(so, "description").stringValue = description;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetGimmick(string speciesId, BossGimmick gimmick, string hint)
        {
            var species = AssetDatabase.LoadAssetAtPath<MonsterSpecies>($"{Root}/Monsters/{speciesId}.asset");
            if (species == null) return;
            var so = new SerializedObject(species);
            Prop(so, "gimmick").enumValueIndex = (int)gimmick;
            Prop(so, "gimmickHint").stringValue = hint;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetMinion(string speciesId, string minionId, int level)
        {
            var species = AssetDatabase.LoadAssetAtPath<MonsterSpecies>($"{Root}/Monsters/{speciesId}.asset");
            var minion = AssetDatabase.LoadAssetAtPath<MonsterSpecies>($"{Root}/Monsters/{minionId}.asset");
            if (species == null || minion == null) return;
            var so = new SerializedObject(species);
            Prop(so, "minion").objectReferenceValue = minion;
            Prop(so, "minionLevel").intValue = level;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBossFieldSize(string areaPath, float width, float height)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            Prop(so, "boss").FindPropertyRelative("fieldSize").vector2Value = new Vector2(width, height);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 이미 있는 지역 에셋에 보스 보상 성유물을 나중에 정했을 때 (#312). 사람이 넣은 다른 성유물은 건드리지 않음
        private static void SetBossRewardRelicIfEmpty(string areaPath, RelicData relic)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || relic == null) return;
            var so = new SerializedObject(area);
            var reward = Prop(so, "boss").FindPropertyRelative("rewardRelic");
            if (reward.objectReferenceValue != null) return;
            reward.objectReferenceValue = relic;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRelicDescriptionIf(string relicId, string from, string to)
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicData>($"{Root}/Relics/{relicId}.asset");
            if (relic == null) return;
            var so = new SerializedObject(relic);
            var description = Prop(so, "description");
            if (description.stringValue != from) return;
            description.stringValue = to;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 이미 있는 지역에 상자를 더했을 때 (#200): 내용물 수가 예전 그대로면 맵 순서 자리에 끼운다
        private static void InsertChestIf(string areaPath, int oldCount, int index, ItemData item)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            var chests = Prop(so, "chests");
            if (chests.arraySize != oldCount) return;
            chests.InsertArrayElementAtIndex(index);
            var chest = chests.GetArrayElementAtIndex(index);
            chest.FindPropertyRelative("item").objectReferenceValue = item;
            chest.FindPropertyRelative("count").intValue = 1;
            chest.FindPropertyRelative("gold").intValue = 0;
            chest.FindPropertyRelative("relic").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 단어장에 누군가의 기록 연결 (#200)
        private static void SetJournal(string wordBookPath, ItemData journal)
        {
            var book = AssetDatabase.LoadAssetAtPath<WordDatabase>(wordBookPath);
            if (book == null) return;
            var so = new SerializedObject(book);
            Prop(so, "journal").objectReferenceValue = journal;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 1.4 숲 넓히기 (#279): 예전 숲 에셋(더 좁은 맵) → 넓힌 맵. 예전 칸은 '벽이 열림'(미로 입구·지름길 안개)과 '열쇠 → 이끼'(열쇠를 미로 끝으로)만
        // 다를 때 바꾼다. 상자 내용물은 위치로 옮겨 담음 — 예전 자리 = 그 자리의 예전 내용물(상자 id도 위치라 연 기록과 맞음), 새 자리 = mazeChests 차례로
        private static void UpgradeForestMaze(string areaPath, string map, ChestContent[] mazeChests)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            var mapProp = Prop(so, "map");
            var oldMap = FieldMap.Parse(mapProp.stringValue);
            var newMap = FieldMap.Parse(map);
            if (oldMap.Width >= newMap.Width || oldMap.Height != newMap.Height) return;
            for (int y = 0; y < oldMap.Height; y++)
            for (int x = 0; x < oldMap.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                FieldTile before = oldMap.Get(cell), after = newMap.Get(cell);
                bool same = before == after && (before != FieldTile.Door || oldMap.IsCaveMouth(cell) == newMap.IsCaveMouth(cell));
                bool opened = before == FieldTile.Wall;
                bool keyMoved = before == FieldTile.Key && after == FieldTile.Lawn;
                if (same || opened || keyMoved) continue;
                Debug.LogWarning($"[WordRPG] 숲 넓히기: 예전 칸 {cell}이(가) {before} → {after}로 바뀌어 에셋을 그대로 둠 (맵을 손으로 고쳤는지 확인)");
                return;
            }
            var chests = Prop(so, "chests");
            if (chests.arraySize != oldMap.Chests.Count) return;
            var old = new Dictionary<Vector2Int, (UnityEngine.Object item, int count, int gold, UnityEngine.Object relic)>();
            for (int i = 0; i < oldMap.Chests.Count; i++)
            {
                var c = chests.GetArrayElementAtIndex(i);
                old[oldMap.Chests[i]] = (c.FindPropertyRelative("item").objectReferenceValue, c.FindPropertyRelative("count").intValue,
                    c.FindPropertyRelative("gold").intValue, c.FindPropertyRelative("relic").objectReferenceValue);
            }
            int added = 0;
            foreach (var cell in newMap.Chests)
                if (!old.ContainsKey(cell)) added++;
            if (added != mazeChests.Length)
            {
                Debug.LogWarning($"[WordRPG] 숲 넓히기: 새 상자 {added}개 ≠ 미로 상자 {mazeChests.Length}개");
                return;
            }
            chests.arraySize = newMap.Chests.Count;
            int next = 0;
            for (int i = 0; i < newMap.Chests.Count; i++)
            {
                var c = chests.GetArrayElementAtIndex(i);
                if (old.TryGetValue(newMap.Chests[i], out var o))
                {
                    c.FindPropertyRelative("item").objectReferenceValue = o.item;
                    c.FindPropertyRelative("count").intValue = o.count;
                    c.FindPropertyRelative("gold").intValue = o.gold;
                    c.FindPropertyRelative("relic").objectReferenceValue = o.relic;
                }
                else
                {
                    var m = mazeChests[next++];
                    c.FindPropertyRelative("item").objectReferenceValue = m.Item;
                    c.FindPropertyRelative("count").intValue = m.Count;
                    c.FindPropertyRelative("gold").intValue = m.Gold;
                    c.FindPropertyRelative("relic").objectReferenceValue = m.Relic;
                }
            }
            mapProp.stringValue = map;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[WordRPG] 숲 넓히기 (#279): {oldMap.Width}×{oldMap.Height} → {newMap.Width}×{newMap.Height}, 상자 {oldMap.Chests.Count} → {newMap.Chests.Count}");
        }

        private static void UpgradeMapIf(string areaPath, string map, string added)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null) return;
            var so = new SerializedObject(area);
            var prop = Prop(so, "map");
            string current = prop.stringValue.Replace("\r\n", "\n"), source = map.Replace("\r\n", "\n");
            if (current == source || current.Length != source.Length) return;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != current[i] && added.IndexOf(source[i]) < 0) return;
            prop.stringValue = source;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 도착 지역 맵에 출입구가 늘어 번호가 밀렸을 때: 그 연결의 도착 번호가 from이면 to로
        private static void SetExitDoorIf(string areaPath, int exitIndex, int from, int to)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || exitIndex >= area.Exits.Count || area.Exits[exitIndex].TargetDoorIndex != from) return;
            var target = area.Exits[exitIndex].Target;
            if (target == null || target.Map.Doors.Count <= to) return;
            var so = new SerializedObject(area);
            Prop(so, "exits").GetArrayElementAtIndex(exitIndex).FindPropertyRelative("targetDoorIndex").intValue = to;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureAreaIfNew(string areaPath, Action<SerializedObject> configure)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.Boss != null) return;
            var so = new SerializedObject(area);
            configure(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 출입구 연결: (도착 지역 경로, 도착 지역의 몇 번째 D, 이 지역의 보스를 물리쳐야 열림(없으면 null)).
        // 맵의 출입구 수와 맞고 지금 연결 수와 다를 때만 (인스펙터에서 고친 연결은 유지)
        public static void SetExitsIfMismatch(string areaPath, params (string target, int door, string openedByBossOf)[] exits)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            if (area == null || area.Map.Doors.Count != exits.Length || area.Exits.Count == exits.Length) return;
            var so = new SerializedObject(area);
            var list = Prop(so, "exits");
            list.arraySize = exits.Length;
            for (int i = 0; i < exits.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("target").objectReferenceValue = AssetDatabase.LoadAssetAtPath<FieldArea>(exits[i].target);
                element.FindPropertyRelative("targetDoorIndex").intValue = exits[i].door;
                element.FindPropertyRelative("openedByBossOf").objectReferenceValue =
                    exits[i].openedByBossOf != null ? AssetDatabase.LoadAssetAtPath<FieldArea>(exits[i].openedByBossOf) : null;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 이미 있는 지역이 예전 단어장(from)을 쓰고 있으면 새 단어장(to)으로 (#62 서고가 초원 단어장을 같이 쓰던 것)
        private static void SwitchWordBookIf(string areaPath, string fromPath, string toPath)
        {
            var area = AssetDatabase.LoadAssetAtPath<FieldArea>(areaPath);
            var from = AssetDatabase.LoadAssetAtPath<WordDatabase>(fromPath);
            var to = AssetDatabase.LoadAssetAtPath<WordDatabase>(toPath);
            if (area == null || to == null || area.Words != from) return;
            var so = new SerializedObject(area);
            Prop(so, "words").objectReferenceValue = to;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private const string CommonWords = "Assets/Data/Words/tier1_common.asset", AdvancedWords = "Assets/Data/Words/tier2_advanced.asset";

        private static void ConfigureRegion(string wordBookPath, string regionId, string regionName, params DexReward[] rewards)
        {
            var book = AssetDatabase.LoadAssetAtPath<WordDatabase>(wordBookPath);
            if (book == null)
            {
                Debug.LogWarning($"[WordRPG] 단어장이 없어 지역 설정을 건너뜀: {wordBookPath}");
                return;
            }
            if (!string.IsNullOrEmpty(book.RegionId)) return;

            book.ConfigureRegion(regionId, regionName, rewards);
            EditorUtility.SetDirty(book);
        }

        private static ItemData Item(string id, string name, string description, Color color,
            ItemKind kind = ItemKind.Material, int healAmount = 0, SkillData taughtSkill = null, ItemEffect effect = ItemEffect.None, int effectAmount = 0)
        {
            return CreateIfMissing<ItemData>($"{Root}/Items/{id}.asset", so =>
            {
                Prop(so, "itemId").stringValue = id;
                Prop(so, "displayName").stringValue = name;
                Prop(so, "description").stringValue = description;
                Prop(so, "kind").enumValueIndex = (int)kind;
                Prop(so, "placeholderColor").colorValue = color;
                Prop(so, "healAmount").intValue = healAmount;
                Prop(so, "taughtSkill").objectReferenceValue = taughtSkill;
                Prop(so, "effect").enumValueIndex = (int)effect;
                Prop(so, "effectAmount").intValue = effectAmount;
            });
        }

        // 강화 비용 (+0→+1 … +4→+5): 재료 개수 · 골드
        private static readonly (int items, int gold)[] UpgradeCosts = { (1, 30), (2, 60), (2, 90), (3, 120), (3, 150) };

        private static RelicData Relic(string id, string name, string description, MonsterRole role, Color color,
            SkillData skill, SkillData awakened, MonsterStats baseBonus, MonsterStats perLevel, ItemData material)
        {
            return CreateIfMissing<RelicData>($"{Root}/Relics/{id}.asset", so =>
            {
                Prop(so, "relicId").stringValue = id;
                Prop(so, "displayName").stringValue = name;
                Prop(so, "description").stringValue = description;
                Prop(so, "role").enumValueIndex = (int)role;
                Prop(so, "placeholderColor").colorValue = color;
                Prop(so, "skill").objectReferenceValue = skill;
                Prop(so, "awakenedSkill").objectReferenceValue = awakened;
                Prop(so, "awakenLevel").intValue = 3;
                SetStats(Prop(so, "baseBonus"), baseBonus);
                SetStats(Prop(so, "bonusPerLevel"), perLevel);
                Prop(so, "upgradeItem").objectReferenceValue = material;
                var costs = Prop(so, "upgradeCosts");
                costs.arraySize = UpgradeCosts.Length;
                for (int i = 0; i < UpgradeCosts.Length; i++)
                {
                    costs.GetArrayElementAtIndex(i).FindPropertyRelative("itemCount").intValue = UpgradeCosts[i].items;
                    costs.GetArrayElementAtIndex(i).FindPropertyRelative("gold").intValue = UpgradeCosts[i].gold;
                }
            });
        }

        private static HeroData HeroAsset(SkillData basicSkill, params RelicData[] startingRelics)
        {
            return CreateIfMissing<HeroData>(HeroPath, so =>
            {
                Prop(so, "displayName").stringValue = "주인공";
                Prop(so, "description").stringValue = "단어의 힘을 성유물에 담아 싸우는 견습 모험가.";
                SetStats(Prop(so, "baseStats"), new MonsterStats(60, 14, 10));
                SetStats(Prop(so, "growthPerLevel"), new MonsterStats(8, 3, 2));
                Prop(so, "startLevel").intValue = 3;
                Prop(so, "basicSkill").objectReferenceValue = basicSkill;
                var list = Prop(so, "startingRelics");
                list.arraySize = startingRelics.Length;
                for (int i = 0; i < startingRelics.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = startingRelics[i];
                // 처음에 고르는 모습 8가지 (#124 — 그림은 import_ninja_art.py HERO_LOOKS, 첫 번째가 기본)
                var looks = new[]
                {
                    ("boy", "소년"), ("eskimo", "에스키모"), ("villager", "마을 아이"), ("princess", "공주"),
                    ("hunter", "사냥꾼"), ("sorcerer", "마법사"), ("knight", "기사"), ("villager4", "시골 소년")
                };
                var lookList = Prop(so, "looks");
                lookList.arraySize = looks.Length;
                for (int i = 0; i < looks.Length; i++)
                {
                    var element = lookList.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("lookId").stringValue = looks[i].Item1;
                    element.FindPropertyRelative("displayName").stringValue = looks[i].Item2;
                }
            });
        }

        // 동료 (#77): 기본 기술 + (배우는 레벨, 기술)
        private static CompanionData Companion(string id, string name, string description, string role, MonsterStats baseStats,
            MonsterStats growth, SkillData basicSkill, params (int level, SkillData skill)[] learned)
        {
            return CreateIfMissing<CompanionData>($"{Root}/Companions/{id}.asset", so =>
            {
                Prop(so, "companionId").stringValue = id;
                Prop(so, "displayName").stringValue = name;
                Prop(so, "description").stringValue = description;
                Prop(so, "role").stringValue = role;
                SetStats(Prop(so, "baseStats"), baseStats);
                SetStats(Prop(so, "growthPerLevel"), growth);
                Prop(so, "basicSkill").objectReferenceValue = basicSkill;
                var list = Prop(so, "learnedSkills");
                list.arraySize = learned.Length;
                for (int i = 0; i < learned.Length; i++)
                {
                    var element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("level").intValue = learned[i].level;
                    element.FindPropertyRelative("skill").objectReferenceValue = learned[i].skill;
                }
            });
        }

        // 기술마다 전투 연출 (#137, 그림 = UI SkillLooks). 없는 기술은 Auto(종류대로)
        private static readonly Dictionary<string, SkillFx> SkillFxById = new Dictionary<string, SkillFx>
        {
            ["hero_swing"] = SkillFx.Slash,
            ["nib_ink_splash"] = SkillFx.Ink, ["quill_ink_storm"] = SkillFx.Ink,
            ["wand_spell_bolt"] = SkillFx.Thunder, ["wand_thunder_spell"] = SkillFx.Thunder, ["doc_cram_bolt"] = SkillFx.Thunder,
            ["lamp_firefly_swarm"] = SkillFx.Light, ["lamp_glow_flash"] = SkillFx.Light,
            ["gem_letter_shower"] = SkillFx.Letters, ["gem_letter_echo"] = SkillFx.Letters, ["doc_fill_blank"] = SkillFx.Letters,
            ["doc_highlight_sweep"] = SkillFx.Highlight, ["doc_finish_sentence"] = SkillFx.Heavy,
            ["whip_vine_lash"] = SkillFx.Plant, ["vine_minion_tap"] = SkillFx.Plant, ["whip_thorn_storm"] = SkillFx.Plant,
            ["ara_pebble"] = SkillFx.Rock,
            ["lantern_wisdom_light"] = SkillFx.HealLight, ["lumi_healing_light"] = SkillFx.HealLight,
            ["grail_recall"] = SkillFx.HealLight, ["grail_blessing"] = SkillFx.HealLight,
            ["leaf_sprout_heal"] = SkillFx.HealLeaf, ["leaf_world_breath"] = SkillFx.HealLeaf, ["ara_sprout"] = SkillFx.HealLeaf,
            ["gourd_sip"] = SkillFx.HealWater, ["gourd_spring"] = SkillFx.HealWater,
            ["shell_book_shield"] = SkillFx.GuardBook, ["tortoise_encyclo_wall"] = SkillFx.GuardBook, ["doc_pencilcase_guard"] = SkillFx.GuardBook,
            ["flute_echo_veil"] = SkillFx.GuardEcho, ["flute_echo_wall"] = SkillFx.GuardEcho, ["ara_echo"] = SkillFx.GuardEcho,
            ["hourglass_pause"] = SkillFx.GuardTime, ["hourglass_rewind"] = SkillFx.GuardTime,
            ["seed_full_stop"] = SkillFx.GuardSeed, ["seed_period_grove"] = SkillFx.GuardSeed,
            // 적
            ["slime_splat"] = SkillFx.Ink, ["newt_ink_spit"] = SkillFx.Ink, ["octopus_ink_mimic"] = SkillFx.Ink,
            ["bat_scratch"] = SkillFx.Claw, ["larva_chew"] = SkillFx.Claw, ["owl_question_peck"] = SkillFx.Claw, ["spider_spell_bite"] = SkillFx.Claw,
            ["goblin_blank_bonk"] = SkillFx.Heavy, ["boss_forget_bonk"] = SkillFx.Heavy, ["boss_amnesia"] = SkillFx.Heavy,
            ["raccoon_tail_slam"] = SkillFx.Heavy, ["vine_slam"] = SkillFx.Heavy,
            ["frog_tongue_lash"] = SkillFx.Whip, ["lizard_tail_grab"] = SkillFx.Whip,
            ["goblin_forget_fog"] = SkillFx.Spore, ["mushroom_spell_spore"] = SkillFx.Spore, ["larva_silk_spray"] = SkillFx.Spore,
            ["spider_tangle_web"] = SkillFx.Spore, ["vine_ellipsis_spore"] = SkillFx.Spore,
            ["ghost_blink_brush"] = SkillFx.Swirl, ["kappa_batchim_swap"] = SkillFx.Swirl, ["raccoon_muddle_whirl"] = SkillFx.Swirl,
            ["snake_squiggle_squeeze"] = SkillFx.Swirl,
            ["kappa_plate_splash"] = SkillFx.Water, ["frog_blank_croak"] = SkillFx.Sound,
            ["boss_memory_drain"] = SkillFx.Drain, ["frog_gulp"] = SkillFx.Drain, ["vine_swallow_sentence"] = SkillFx.Drain,
            ["raccoon_acorn_snack"] = SkillFx.HealLeaf,
            // 1.5 깊은 동굴 (#310)
            ["doc_pickaxe"] = SkillFx.Heavy,
            ["skeleton_bone_throw"] = SkillFx.Rock, ["skeleton_bone_rattle"] = SkillFx.Sound,
            ["veil_spider_web"] = SkillFx.Spore, ["veil_spider_bite"] = SkillFx.Claw,
            ["echo_bat_screech"] = SkillFx.Sound, ["echo_bat_bite"] = SkillFx.Claw,
            ["mole_scratch"] = SkillFx.Claw, ["mole_minion_scratch"] = SkillFx.Claw, ["mole_claw"] = SkillFx.Heavy,
            ["mole_burrow_strike"] = SkillFx.Rock, ["mole_dirt_throw"] = SkillFx.Rock,
            ["fossil_wake"] = SkillFx.Rock, ["fossil_ancient_words"] = SkillFx.Letters, // 옛말 화석 (#312)
            // 1.5 광산 (#324)
            ["doc_wordmite"] = SkillFx.Blast, ["ore_shard"] = SkillFx.Rock, ["ore_burst"] = SkillFx.Blast,
            ["roundbat_canon"] = SkillFx.Sound, ["roundbat_bite"] = SkillFx.Claw,
            ["pickskel_swing"] = SkillFx.Heavy, ["pickskel_rubble"] = SkillFx.Rock,
            ["owspider_web"] = SkillFx.Spore, ["owspider_bite"] = SkillFx.Claw,
            ["rustnewt_spit"] = SkillFx.Ink,
            ["centipede_gnaw"] = SkillFx.Claw, ["centipede_coil"] = SkillFx.Whip,
        };

        private static SkillData Skill(string id, string name, string description, SkillKind kind, SkillTarget target,
            int power, QuizDirection direction, int chargeTurns = 0)
        {
            return CreateIfMissing<SkillData>($"{Root}/Skills/{id}.asset", so =>
            {
                Prop(so, "skillId").stringValue = id;
                Prop(so, "displayName").stringValue = name;
                Prop(so, "description").stringValue = description;
                Prop(so, "kind").enumValueIndex = (int)kind;
                Prop(so, "target").enumValueIndex = (int)target;
                Prop(so, "power").intValue = power;
                Prop(so, "quizDirection").enumValueIndex = (int)direction;
                Prop(so, "chargeTurns").intValue = chargeTurns;
                Prop(so, "fx").enumValueIndex = SkillFxById.TryGetValue(id, out var fx) ? (int)fx : (int)SkillFx.Auto;
            });
        }

        private static MonsterSpecies Monster(string id, string name, string description, MonsterRole role, Color color,
            MonsterStats baseStats, MonsterStats growth, SkillData[] skills,
            int enemyExp = 5, int enemyGold = 5, ItemDrop[] drops = null, bool trainingDummy = false)
        {
            return CreateIfMissing<MonsterSpecies>($"{Root}/Monsters/{id}.asset", so =>
            {
                Prop(so, "speciesId").stringValue = id;
                Prop(so, "displayName").stringValue = name;
                Prop(so, "description").stringValue = description;
                Prop(so, "role").enumValueIndex = (int)role;
                Prop(so, "placeholderColor").colorValue = color;
                SetStats(Prop(so, "baseStats"), baseStats);
                SetStats(Prop(so, "growthPerLevel"), growth);

                var skillList = Prop(so, "skills");
                skillList.arraySize = skills.Length;
                for (int i = 0; i < skills.Length; i++) skillList.GetArrayElementAtIndex(i).objectReferenceValue = skills[i];

                Prop(so, "expReward").intValue = enemyExp;
                Prop(so, "goldReward").intValue = enemyGold;
                Prop(so, "trainingDummy").boolValue = trainingDummy;
                var dropList = Prop(so, "drops");
                dropList.arraySize = drops?.Length ?? 0;
                for (int i = 0; i < dropList.arraySize; i++)
                {
                    var element = dropList.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("item").objectReferenceValue = drops[i].Item;
                    element.FindPropertyRelative("chance").floatValue = drops[i].Chance;
                    element.FindPropertyRelative("count").intValue = drops[i].Count;
                }
            });
        }

        private static EncounterTable Encounters(string id, int minGroup, int maxGroup, params EncounterTable.Entry[] entries)
        {
            return CreateIfMissing<EncounterTable>($"{Root}/Encounters/{id}.asset", so =>
            {
                Prop(so, "minGroupSize").intValue = minGroup;
                Prop(so, "maxGroupSize").intValue = maxGroup;
                var list = Prop(so, "entries");
                list.arraySize = entries.Length;
                for (int i = 0; i < entries.Length; i++)
                {
                    var element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("species").objectReferenceValue = entries[i].Species;
                    element.FindPropertyRelative("minLevel").intValue = entries[i].MinLevel;
                    element.FindPropertyRelative("maxLevel").intValue = entries[i].MaxLevel;
                    element.FindPropertyRelative("weight").intValue = entries[i].Weight;
                }
            });
        }

        private static void SetStats(SerializedProperty property, MonsterStats stats)
        {
            property.FindPropertyRelative("maxHp").intValue = stats.MaxHp;
            property.FindPropertyRelative("attack").intValue = stats.Attack;
            property.FindPropertyRelative("defense").intValue = stats.Defense;
        }

        private static T CreateIfMissing<T>(string path, Action<SerializedObject> fill) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            var so = new SerializedObject(asset);
            fill(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static SerializedProperty Prop(SerializedObject so, string name)
        {
            return so.FindProperty(name) ?? throw new ArgumentException($"{so.targetObject.GetType().Name}에 '{name}' 필드가 없습니다");
        }
    }
}
