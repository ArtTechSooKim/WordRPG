using System;
using NUnit.Framework;
using UnityEngine;
using WordRPG.EditorTools;
using WordRPG.Field;
using WordRPG.UI;

namespace WordRPG.Tests
{
    // 게임이 이름으로 불러오는 소리·그림 파일이 실제로 있는지 (Tools/import_ninja_art.py 로 만든 것)
    public class AudioArtTests
    {
        [Test]
        public void EveryMusicTrackHasAClip()
        {
            foreach (Music track in Enum.GetValues(typeof(Music)))
            {
                if (track == Music.None) continue;
                // 지역 전투곡·보스곡은 Licensed 폴더에만 있음(깃 제외) → 없을 때 대신 틀 곡이 저장소에 있어야 함 (#166)
                var inRepo = Sound.FallbackOf(track) != Music.None ? Sound.FallbackOf(track) : track;
                string path = "Audio/Music/" + inRepo.ToString().ToLowerInvariant();
                Assert.IsNotNull(Resources.Load<AudioClip>(path), $"Resources/{path} 없음");
            }
        }

        [Test]
        public void EverySoundEffectHasAClip()
        {
            foreach (Sfx effect in Enum.GetValues(typeof(Sfx)))
            {
                string path = "Audio/Sfx/" + effect.ToString().ToLowerInvariant();
                Assert.IsNotNull(Resources.Load<AudioClip>(path), $"Resources/{path} 없음");
            }
        }

        // #330 사용자: '쿠구구구'가 보스곡에 묻힘 → 무너짐·지네 포효 동안 음악을 잠깐 줄임. 추격 곡은 파일이 없으면 공용 보스곡으로
        [Test]
        public void ChaseSoundsDuckTheMusicAndChaseMusicFallsBackToBoss()
        {
            Assert.IsTrue(Sound.DucksMusic(Sfx.CaveIn));
            Assert.IsTrue(Sound.DucksMusic(Sfx.CentipedeRoar));
            Assert.IsTrue(Sound.DucksMusic(Sfx.CentipedeGrowl));
            Assert.IsFalse(Sound.DucksMusic(Sfx.Click), "다른 소리는 음악을 건드리지 않음");
            Assert.IsFalse(Sound.DucksMusic(Sfx.CartRoll), "반복 소리는 줄이지 않음");
            Assert.AreEqual(Music.Boss, Sound.FallbackOf(Music.BossChase));
        }

        // #341 사용자 '지네 보스전 노래 너무 유치한 소리야' → CC0 곡으로 바꿔 저장소에 있음, #345 사용자가 고른 메탈 밴드 (Tools/make_chase_music.py).
        // Licensed 폴더가 먼저라, 예전 AI 곡(bosschase.wav)이 거기 남아 있으면 새 곡이 안 나옴
        [Test]
        public void ChaseMusicIsTheNewOneInTheRepo()
        {
            var clip = Resources.Load<AudioClip>("Audio/Music/bosschase");
            Assert.IsNotNull(clip, "Resources/Audio/Music/bosschase 없음");
            Assert.AreEqual(59.5f, clip.length, 0.5f, "메탈 밴드 (#345) — 예전 관현악 편곡은 61.7초");
            Assert.AreEqual(AudioClipLoadType.Streaming, clip.loadType);
            Assert.IsNull(Resources.Load<AudioClip>("Audio/Licensed/bosschase"), "예전 8비트 곡이 남아 있음 — 지울 것");
        }

        // 환경음 (#193): 파일이 저장소에 있고(CC0), 음악처럼 스트리밍·스테레오로 가져옴
        [Test]
        public void EveryAmbienceHasAStreamedStereoClip()
        {
            foreach (Ambience sound in Enum.GetValues(typeof(Ambience)))
            {
                if (sound == Ambience.None) continue;
                string path = "Audio/Ambience/" + sound.ToString().ToLowerInvariant();
                var clip = Resources.Load<AudioClip>(path);
                Assert.IsNotNull(clip, $"Resources/{path} 없음");
                Assert.AreEqual(AudioClipLoadType.Streaming, clip.loadType, $"{sound}: 스트리밍");
                Assert.AreEqual(2, clip.channels, $"{sound}: 스테레오");
                Assert.Greater(clip.length, 10f, $"{sound}: 길이 — 너무 짧으면 반복이 티 남");
            }
        }

        // 지역 전투곡·보스곡 (#166): 이 컴퓨터에 Licensed 파일이 있으면 음악으로 제대로 가져왔는지 (없으면 대신 틀 곡이 나므로 통과).
        // 효과음처럼 가져오면 곡 하나가 통째로 메모리에 올라가고 모노가 됨
        [Test]
        public void LicensedBattleMusicIsStreamedInStereoWhenPresent()
        {
            foreach (Music track in Enum.GetValues(typeof(Music)))
            {
                if (Sound.FallbackOf(track) == Music.None) continue;
                var clip = Resources.Load<AudioClip>("Audio/Licensed/" + track.ToString().ToLowerInvariant());
                if (clip == null) continue;
                Assert.AreEqual(AudioClipLoadType.Streaming, clip.loadType, $"{track}: 스트리밍");
                Assert.AreEqual(2, clip.channels, $"{track}: 스테레오");
                Assert.Greater(clip.length, 30f, $"{track}: 길이");
            }
        }

        // 달리기 흙먼지 (#53): 밟고 지나간 바닥 색을 입힌다. 같은 테마 안에서도 길·풀숲·잔디가 서로 다른 색,
        // 먼지 그림은 회색조(색을 곱해 입힘)
        [Test]
        public void RunDustTakesTheColorOfTheGround()
        {
            foreach (FieldTheme theme in Enum.GetValues(typeof(FieldTheme)))
            {
                var floor = FieldArt.DustColor(theme, FieldTile.Floor);
                Assert.AreNotEqual(floor, FieldArt.DustColor(theme, FieldTile.Grass), $"{theme}: 길과 풀숲");
                Assert.AreNotEqual(floor, FieldArt.DustColor(theme, FieldTile.Lawn), $"{theme}: 길과 잔디");
                Assert.AreEqual(floor, FieldArt.DustColor(theme, FieldTile.Door), $"{theme}: 출입구는 길 색");
                foreach (FieldTile tile in Enum.GetValues(typeof(FieldTile)))
                    Assert.AreEqual(1f, FieldArt.DustColor(theme, tile).a, $"{theme} {tile}");
            }
            Assert.AreNotEqual(FieldArt.DustColor(FieldTheme.Meadow, FieldTile.Floor), FieldArt.DustColor(FieldTheme.Library, FieldTile.Floor),
                "초원 흙길과 서고 돌바닥");

            // 그림은 Tools/import_ninja_art.py가 회색조("gray")로 만든다
            Assert.IsNotNull(Resources.Load<Texture2D>("Art/NinjaAdventure/Fx/dust"));
        }

        // 유료 라이선스 소리는 깃에 없는 Audio/Licensed에 두고 먼저 찾는다 (#66) — 없으면 팩 소리
        [Test]
        public void LicensedSoundIsTriedBeforeThePackSound()
        {
            CollectionAssert.AreEqual(new[] { "Audio/Licensed/newword", "Audio/Sfx/newword" }, Sound.CandidatePaths("Sfx", "newword"));
            CollectionAssert.AreEqual(new[] { "Audio/Licensed/intro", "Audio/Music/intro" }, Sound.CandidatePaths("Music", "intro"), "음악도 (#133)");
        }

        // #133 사용자가 찾은 입장 영상 곡(Licensed/intro.wav)은 음악으로 가져옴 — 스테레오·스트리밍·Vorbis (효과음은 모노·미리 풀어 둠)
        [Test]
        public void LicensedMusicIsImportedAsMusic()
        {
            Assert.IsTrue(UiAssetImporter.IsMusic("Assets/Resources/Audio/Music/meadow.ogg"));
            Assert.IsTrue(UiAssetImporter.IsMusic("Assets/Resources/Audio/Licensed/intro.wav"), "입장 영상 곡");
            Assert.IsTrue(UiAssetImporter.IsMusic("Assets/Resources/Audio/Licensed/HeroSelect.mp3"), "대소문자·확장자 상관없음");
            Assert.IsTrue(UiAssetImporter.IsMusic("Assets/Resources/Audio/Licensed/battleforest.wav"), "지역 전투곡 (#166)");
            Assert.IsTrue(UiAssetImporter.IsMusic("Assets/Resources/Audio/Licensed/bosscave.wav"), "지역 보스곡 (#166)");
            Assert.IsFalse(UiAssetImporter.IsMusic("Assets/Resources/Audio/Licensed/newword.wav"), "효과음");
            Assert.IsFalse(UiAssetImporter.IsMusic("Assets/Resources/Audio/Sfx/click.wav"));
        }

        [Test]
        public void EveryFieldTileHasArtForEveryTheme()
        {
            foreach (FieldTheme theme in Enum.GetValues(typeof(FieldTheme)))
            foreach (FieldTile tile in Enum.GetValues(typeof(FieldTile)))
            {
                if (!FieldThemes.Supports(theme, tile)) continue; // 정글 칸은 정글 그림만 (#80)
                string path = $"Art/NinjaAdventure/Tiles/{theme}_{tile}";
                Assert.IsNotNull(Resources.Load<Texture2D>(path), $"Resources/{path} 없음");
            }
        }

        [Test]
        public void EveryThemeHasLockedDoorArt()
        {
            foreach (FieldTheme theme in Enum.GetValues(typeof(FieldTheme)))
            {
                string path = $"Art/NinjaAdventure/Tiles/{theme}_Door_locked";
                Assert.IsNotNull(Resources.Load<Texture2D>(path), $"Resources/{path} 없음 (보스를 물리쳐야 열리는 출입구)");
                Assert.AreNotSame(FieldArt.ForDoor(theme, null, false), FieldArt.ForDoor(theme, null, true), $"{theme}: 잠긴 출입구는 다른 그림");
            }
            Assert.AreNotSame(FieldArt.ForDoor(FieldTheme.Meadow, FieldTheme.Library, false),
                FieldArt.ForDoor(FieldTheme.Meadow, FieldTheme.Forest, false), "초원 → 숲 출입구는 숲길 입구 그림");
        }

        // 가방·상자·상점에 그림 없는 빈칸이 나오지 않게 (#356 사용자: 기술문서 곡괭이질이 비어 있었음)
        [Test]
        public void EveryItemAndRelicHasAPicture()
        {
            var database = UnityEditor.AssetDatabase.LoadAssetAtPath<WordRPG.Game.GameDatabase>("Assets/Data/GameDatabase.asset");
            var missing = new System.Collections.Generic.List<string>();
            foreach (var item in database.Items) if (UiKit.ItemIcon(item) == null) missing.Add("아이템 " + item.ItemId);
            foreach (var relic in database.Relics) if (UiKit.RelicIcon(relic) == null) missing.Add("성유물 " + relic.RelicId);
            Assert.Greater(database.Items.Count, 0);
            CollectionAssert.IsEmpty(missing, "그림 없음 (Art/NinjaAdventure/Items·Relics/{id}.png)");
        }

        // 주인공 모습마다 (#124): 걷기 시트(4방향 × 걷기·점프·자세 7행)와 고르는 화면의 얼굴
        [Test]
        public void EveryHeroLookHasAWalkSheetAndAFace()
        {
            var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<WordRPG.Heroes.HeroData>("Assets/Data/Hero/hero.asset");
            Assert.AreEqual(8, hero.Looks.Count, "8명 중에서 고름 (사용자)");
            Assert.AreEqual(WordRPG.Heroes.HeroLook.Fallback, hero.DefaultLookId, "기본 = 1.0부터의 소년");
            foreach (var look in hero.Looks)
            {
                Assert.IsFalse(string.IsNullOrEmpty(look.DisplayName), look.LookId);
                var sheet = Resources.Load<Texture2D>(PlayerArt.SheetPathOf(look.LookId));
                Assert.IsNotNull(sheet, $"{look.LookId} 시트 없음");
                Assert.AreEqual(64, sheet.width, $"{look.LookId}: 4방향");
                Assert.AreEqual(112, sheet.height, $"{look.LookId}: 걷기 4 + 공격 + 점프 + 자세");
                Assert.AreEqual(FilterMode.Point, sheet.filterMode, "도트는 Point 필터로 또렷하게");
                Assert.IsNotNull(PlayerArt.Face(look.LookId), $"{look.LookId} 얼굴 없음");
            }
        }
    }
}
