using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WordRPG.Game;
using WordRPG.Heroes;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.UI;
using static WordRPG.Tests.UiDriver;

namespace WordRPG.Tests
{
    // 타이틀: 저장 없음 → [시작하기], 저장 있음 → [이어하기] + 요약, [처음부터]는 확인 창, 설정에서 저장 지우기
    public class TitleScreenTests
    {
        private string dir;
        private GameDatabase database;
        private HeroData hero;

        [SetUp]
        public void SetUp()
        {
            dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "WordRPG_Title_" + System.Guid.NewGuid().ToString("N"));
            GameManager.SaveDirectoryOverride = dir;
            var quill = TestData.Relic("relic_quill", TestData.Skill("splash", SkillKind.Damage, SkillTarget.AllEnemies, 10),
                new MonsterStats(0, 2, 0)).Set("displayName", "깃펜");
            hero = TestData.Hero(new MonsterStats(30, 10, 5), quill).Set("startLevel", 2);
            database = ScriptableObject.CreateInstance<GameDatabase>();
            database.ReplaceContents(new MonsterSpecies[0], new ItemData[0], null, new[] { quill });
        }

        [TearDown]
        public void TearDown()
        {
            if (GameManager.Instance != null) Object.DestroyImmediate(GameManager.Instance.gameObject);
            GameManager.SaveDirectoryOverride = null;
            if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
        }

        private GameManager StartManager()
        {
            var managerGo = new GameObject("GameManager");
            managerGo.SetActive(false);
            managerGo.AddComponent<GameManager>().Configure(database, hero);
            managerGo.SetActive(true);
            return GameManager.Instance;
        }

        private static TitleScreen MakeTitle(System.Action<bool> onStart)
        {
            var title = new GameObject("TitleUnderTest").AddComponent<TitleScreen>();
            title.Configure(onStart);
            return title;
        }

        [UnityTest]
        public IEnumerator NoSaveTapStartsNewGame()
        {
            var manager = StartManager();
            bool? started = null;
            var title = MakeTitle(newGame => started = newGame);
            yield return null;
            yield return null;
            var root = title.transform;

            Assert.IsFalse(manager.HasSave);
            Assert.AreEqual("영단어와 함께 떠나는 모험", root.Find("TitleCanvas/SafeArea/Subtitle").GetComponent<UnityEngine.UI.Text>().text);
            Assert.IsNull(root.Find("TitleCanvas/SafeArea/Word_apple"), "떠다니는 영단어(apple·memory 등)는 없앰 (2026-10-04)");
            Assert.IsNull(root.Find("TitleCanvas/SafeArea/ContinueButton"), "이어하기·처음부터 버튼 없음 (2026-10-06)");
            Assert.IsNull(root.Find("TitleCanvas/SafeArea/NewGameButton"));
            Assert.AreEqual("화면을 터치하세요", root.Find("TitleCanvas/SafeArea/TapLabel").GetComponent<UnityEngine.UI.Text>().text);
            Assert.IsFalse(root.Find("TitleCanvas/SafeArea/SaveCard").gameObject.activeSelf, "저장이 없으면 요약 없음");

            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.AreEqual(true, started, "저장이 없으면 화면을 누르면 바로 새 게임");
            Assert.IsTrue(manager.HasSave, "시작하면 바로 저장 → 다음에 켜면 이어하기");

            Object.Destroy(title.gameObject);
            yield return null;
        }

        // 더 새 버전 앱의 세이브 (예: TestFlight에서 예전 빌드를 설치): 치우거나 덮어쓰지 않고, 업데이트를 안내하며 시작을 막는다 (#48)
        [UnityTest]
        public IEnumerator SaveFromNewerAppIsKeptAndTitleAsksToUpdate()
        {
            var system = new WordRPG.Save.SaveSystem(dir);
            System.IO.Directory.CreateDirectory(dir);
            const string newer = "{\"version\": 99, \"note\": \"from a newer app\"}";
            System.IO.File.WriteAllText(system.MainPath, newer);

            var manager = StartManager();
            Assert.IsTrue(manager.SaveBlocked);
            StringAssert.Contains("업데이트", manager.StatusMessage);
            manager.MarkPlaying();
            manager.Save();
            Assert.AreEqual(newer, System.IO.File.ReadAllText(system.MainPath), "덮어쓰지 않음");
            Assert.AreEqual(1, System.IO.Directory.GetFiles(dir).Length, "깨진 파일처럼 치우지 않음");

            bool? started = null;
            var title = MakeTitle(newGame => started = newGame);
            yield return null;
            yield return null;
            var root = title.transform;
            Assert.AreEqual("앱을 업데이트해 주세요", root.Find("TitleCanvas/SafeArea/TapLabel").GetComponent<UnityEngine.UI.Text>().text);
            StringAssert.Contains("더 새 버전", AllText(root.Find("TitleCanvas/SafeArea/SaveCard")));
            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.IsNull(started, "업데이트 전에는 시작하지 않음");

            Object.Destroy(title.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SavedGameTapContinues()
        {
            var manager = StartManager();
            manager.MarkPlaying();
            manager.Session.Inventory.AddGold(77);
            manager.Save();

            bool? started = null;
            var title = MakeTitle(newGame => started = newGame);
            yield return null;
            yield return null;
            var root = title.transform;
            var summary = AllText(root.Find("TitleCanvas/SafeArea/SaveCard"));
            StringAssert.Contains("주인공 Lv2  ·  성유물 1개", summary);
            StringAssert.Contains("발견한 단어 0", summary);

            // 설정을 연 동안에는 화면을 눌러도 시작하지 않음
            FindButton(root, "SettingsButton").onClick.Invoke();
            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.IsNull(started);
            title.HandleBack();

            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.AreEqual(false, started, "기본은 이어하기");
            Assert.AreEqual(77, manager.Session.Inventory.Gold, "기록 그대로");
            Object.Destroy(title.gameObject);
            yield return null;
        }

        // 안드로이드 뒤로가기: 설정을 닫고, 아무것도 없으면 끝낼지 물음
        // #236 사용자 ⑭: 정식판을 처음부터 살 수 있게 타이틀 왼쪽 위에 작은 [정식판] — 이야기 순서로 첫 정식판 지역(숲)의 안내, 사면 숨김
        [UnityTest]
        public IEnumerator TitleOffersTheFullVersionUntilBought()
        {
            var words = ScriptableObject.CreateInstance<Words.WordDatabase>().Set("regionId", "t").Set("regionName", "숲");
            words.ReplaceWords(TestData.SampleWords());
            var cave = ScriptableObject.CreateInstance<Field.FieldArea>().Set("areaId", "cave").Set("displayName", "동굴")
                .Set("map", "###\n#P#\n###").Set("words", words).Set("requiresFullVersion", true).Set("storyOrder", 5);
            var forest = ScriptableObject.CreateInstance<Field.FieldArea>().Set("areaId", "forest").Set("displayName", "숲")
                .Set("map", "###\n#P#\n###").Set("words", words).Set("requiresFullVersion", true).Set("storyOrder", 3);
            database.ReplaceContents(new MonsterSpecies[0], new ItemData[0], new[] { cave, forest }, database.Relics);
            var manager = StartManager();
            bool? started = null;
            var title = MakeTitle(newGame => started = newGame);
            yield return null;
            yield return null;
            var root = title.transform;
            Assert.IsTrue(title.IsFullVersionButtonVisible, "무료판이면 보임");

            FindButton(root, "TitleFullVersionButton").onClick.Invoke();
            Assert.IsTrue(title.Paywall.IsOpen);
            StringAssert.Contains("숲 너머의 모험", AllText(title.Paywall.Root.transform), "이야기 순서로 첫 정식판 지역");
            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.IsNull(started, "안내가 떠 있으면 화면을 눌러도 시작 안 함");
            title.HandleBack();
            Assert.IsFalse(title.Paywall.IsOpen, "뒤로가기 = 닫기");

            manager.Entitlements.Grant(Entitlements.FullVersion);
            Assert.IsFalse(title.IsFullVersionButtonVisible, "사면 숨김");
            Object.Destroy(title.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackButtonClosesSettingsThenAsksToQuit()
        {
            StartManager();
            var title = MakeTitle(_ => { });
            yield return null;
            yield return null;
            var root = title.transform;
            var dialog = root.Find("TitleCanvas/SafeArea/ConfirmDialog").gameObject;

            FindButton(root, "SettingsButton").onClick.Invoke();
            title.HandleBack();
            Assert.IsFalse(title.IsSettingsOpen, "뒤로가기 → 설정 닫힘");
            Assert.IsFalse(title.IsDialogOpen);

            title.HandleBack();
            Assert.IsTrue(title.IsDialogOpen);
            StringAssert.Contains("게임을 끝낼까요?", AllText(dialog.transform));
            title.HandleBack();
            Assert.IsFalse(title.IsDialogOpen, "한 번 더 누르면 취소");

            Object.Destroy(title.gameObject);
            yield return null;
        }

        // 처음부터 다시 하기는 설정에서, 실수로 지우지 않게 두 번 묻는다
        [UnityTest]
        public IEnumerator RestartInSettingsAsksTwiceThenStartsFresh()
        {
            var manager = StartManager();
            manager.MarkPlaying();
            manager.Session.Inventory.AddGold(77);
            manager.Save();

            bool? started = null;
            var title = MakeTitle(newGame => started = newGame);
            yield return null;
            yield return null;
            var root = title.transform;
            FindButton(root, "SettingsButton").onClick.Invoke();
            var settings = root.Find("TitleCanvas/SafeArea/SettingsView");
            var dialog = settings.Find("ConfirmDialog");

            // 1차 [처음부터] → 2차에서 [취소]: 그대로
            FindButton(settings, "RestartButton").onClick.Invoke();
            StringAssert.Contains("처음부터 다시 할까요?", AllText(dialog));
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsTrue(dialog.gameObject.activeSelf, "한 번 더 묻는다");
            StringAssert.Contains("정말 지울까요?", AllText(dialog));
            Assert.IsTrue(manager.HasSave, "아직 안 지움");
            FindButton(dialog, "DialogCancelButton").onClick.Invoke();
            Assert.IsTrue(manager.HasSave);
            Assert.AreEqual(77, manager.Session.Inventory.Gold);

            // 두 번 다 확인하면 지운다 → 요약이 사라지고, 화면을 누르면 새 게임
            FindButton(settings, "RestartButton").onClick.Invoke();
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsFalse(manager.HasSave, "저장 파일 삭제");
            Assert.IsFalse(title.IsSettingsOpen);
            Assert.IsFalse(root.Find("TitleCanvas/SafeArea/SaveCard").gameObject.activeSelf);
            Assert.IsNull(started, "지우기만 하고 바로 시작하지는 않음");

            // 지운 뒤 그냥 꺼도 빈 세이브를 만들지 않음 (시작하기 전에는 저장 안 함)
            manager.Save();
            Assert.IsFalse(manager.HasSave);

            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.AreEqual(true, started);
            Assert.AreEqual(0, manager.Session.Inventory.Gold, "새 게임");

            Object.Destroy(title.gameObject);
            yield return null;
        }

        // 1.2 세이브(동굴 안내를 이미 봄)는 1.3 안내부터 (#213) — 1.4·1.5 안내가 이어짐
        [UnityTest]
        public IEnumerator A12SaveOnlySeesTheNewNotice()
        {
            var system = new WordRPG.Save.SaveSystem(dir);
            system.Save(GameSession.NewGame(hero).ToSaveData(System.DateTime.UtcNow).WithNotices(new[] { UpdateNotices.Cave.Id }));

            StartManager();
            var title = MakeTitle(_ => { });
            yield return null;
            yield return null;
            var dialog = title.transform.Find("TitleCanvas/SafeArea/ConfirmDialog");
            Assert.IsTrue(title.IsDialogOpen);
            StringAssert.Contains("말을 잃어 가는 사람들이 나타났습니다!", AllText(dialog));
            StringAssert.DoesNotContain("동굴", AllText(dialog));
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsTrue(title.IsDialogOpen, "이어서 1.4 단어장 고르기 안내 (#273)");
            StringAssert.Contains("외울 단어장을 고를 수 있어요", AllText(dialog));
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsTrue(title.IsDialogOpen, "이어서 1.5 깊은 동굴 안내 (#310)");
            StringAssert.Contains("깊은 동굴", AllText(dialog));
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsFalse(title.IsDialogOpen, "새 안내 셋으로 끝");
            Object.Destroy(title.gameObject);
            yield return null;
        }

        // 업데이트 안내 (#115): 예전 세이브(본 안내 칸이 없음 = 업데이트한 사람)로 켜면 타이틀에 한 번 — 사용자가 정한 문구, [확인] 하나.
        // 띄우는 순간 본 것으로 저장돼 다음에 켜면 안 뜸. 새 게임으로 시작한 사람에겐 안 뜸 (다른 테스트의 세이브가 그 경우)
        [UnityTest]
        public IEnumerator UpdateNoticeShowsOnceForAnOlderSave()
        {
            var system = new WordRPG.Save.SaveSystem(dir);
            var old = GameSession.NewGame(hero).ToSaveData(System.DateTime.UtcNow).WithNotices(new string[0]);
            system.Save(old);

            var manager = StartManager();
            bool? started = null;
            var title = MakeTitle(newGame => started = newGame);
            yield return null;
            yield return null;
            var root = title.transform;
            var dialog = root.Find("TitleCanvas/SafeArea/ConfirmDialog");
            Assert.IsTrue(title.IsDialogOpen, "업데이트 안내 창");
            StringAssert.Contains("업데이트 해주셔서 감사합니다", AllText(dialog));
            StringAssert.Contains("새로운 지역 동굴이 열렸습니다!", AllText(dialog));
            StringAssert.Contains("숲 지역에 있는 동굴을 찾아보세요!", AllText(dialog));
            Assert.IsFalse(FindButton(dialog, "DialogCancelButton").gameObject.activeSelf, "버튼은 [확인] 하나");
            CollectionAssert.Contains(system.Load().Data.Notices, UpdateNotices.Cave.Id, "띄우는 순간 본 것으로 저장");

            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.IsNull(started, "안내 창이 떠 있는 동안은 시작하지 않음");
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsTrue(title.IsDialogOpen, "더 오래된 세이브는 이어서 1.3 안내 (#213)");
            StringAssert.Contains("말을 잃어 가는 사람들이 나타났습니다!", AllText(dialog));
            CollectionAssert.Contains(system.Load().Data.Notices, UpdateNotices.People.Id);
            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.IsNull(started, "두 번째 안내가 떠 있는 동안에도 시작하지 않음");
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsTrue(title.IsDialogOpen, "그다음 1.4 단어장 고르기 안내 (#273)");
            StringAssert.Contains("1.4 업데이트 안내", AllText(dialog), "제목 (#282 사용자 문구)");
            StringAssert.Contains("숲이 두 배로 넓어졌어요", AllText(dialog), "숲 미로 한 줄 (#282)");
            CollectionAssert.Contains(system.Load().Data.Notices, UpdateNotices.Courses.Id);
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsTrue(title.IsDialogOpen, "마지막 1.5 깊은 동굴 안내 (#310)");
            StringAssert.Contains("1.5 업데이트 안내", AllText(dialog));
            StringAssert.Contains("이미 물리쳤다면 샘에서 바로 갈 수 있어요!", AllText(dialog), "말줄임덩굴을 이긴 사람은 샘에서 바로 (#314 사용자)");
            CollectionAssert.Contains(system.Load().Data.Notices, UpdateNotices.DeepCave.Id);
            FindButton(dialog, "DialogConfirmButton").onClick.Invoke();
            Assert.IsFalse(title.IsDialogOpen);
            FindButton(root, "TapToStart").onClick.Invoke();
            Assert.AreEqual(false, started, "닫으면 이어하기");
            Object.Destroy(title.gameObject);
            yield return null;

            // 다시 켜면 안 뜸
            Object.DestroyImmediate(manager.gameObject);
            StartManager();
            var again = MakeTitle(_ => { });
            yield return null;
            yield return null;
            Assert.IsFalse(again.IsDialogOpen, "한 번 본 안내는 다시 안 뜸");
            Object.Destroy(again.gameObject);
            yield return null;
        }

        // 입장 영상 다시 보기 (#138, 타이틀 설정): 영상이 뜨고 그동안 시작되지 않음, 끝나면 타이틀 + 본 기록 저장
        [UnityTest]
        public IEnumerator ReplayIntroFromTitleSettings()
        {
            var system = new WordRPG.Save.SaveSystem(dir);
            var manager = StartManager();
            manager.MarkPlaying();
            manager.Save();

            bool? started = null;
            var title = MakeTitle(newGame => started = newGame);
            yield return null;
            yield return null;
            FindButton(title.transform, "SettingsButton").onClick.Invoke();
            FindButton(title.transform.Find("TitleCanvas/SafeArea/SettingsView"), "IntroReplayButton").onClick.Invoke();
            Assert.IsFalse(title.IsSettingsOpen, "설정을 닫고");
            Assert.IsTrue(title.Intro.IsOpen, "영상");
            FindButton(title.transform, "TapToStart").onClick.Invoke();
            Assert.IsNull(started, "영상 동안은 시작하지 않음");

            title.Intro.Skip();
            Assert.IsFalse(title.Intro.IsOpen);
            CollectionAssert.Contains(system.Load().Data.Tutorials, TutorialProgress.Intro, "본 기록 저장");

            // 영상을 못 열면: 안내 창 + 본 것으로 치지 않음
            FindButton(title.transform, "SettingsButton").onClick.Invoke();
            FindButton(title.transform.Find("TitleCanvas/SafeArea/SettingsView"), "IntroReplayButton").onClick.Invoke();
            title.Intro.FailForTest();
            Assert.IsTrue(title.IsDialogOpen, "못 열었다고 알려 줌");
            Object.Destroy(title.gameObject);
            yield return null;
        }

        // 튜토리얼 다시 보기 (타이틀 설정): 본 안내를 지우고 바로 시작
        [UnityTest]
        public IEnumerator ReplayTutorialFromTitleClearsAndStarts()
        {
            var manager = StartManager();
            manager.MarkPlaying();
            manager.Session.Tutorials.MarkAll();
            manager.Save();

            bool? started = null;
            var title = MakeTitle(newGame => started = newGame);
            yield return null;
            yield return null;
            FindButton(title.transform, "SettingsButton").onClick.Invoke();
            FindButton(title.transform.Find("TitleCanvas/SafeArea/SettingsView"), "TutorialReplayButton").onClick.Invoke();
            Assert.AreEqual(false, started, "이어서 시작");
            Assert.IsFalse(manager.Session.Tutorials.Has(TutorialProgress.Field), "안내를 다시 볼 수 있게");
            Assert.IsTrue(manager.Session.Tutorials.FieldGuideDue(99), "싸워 본 사람도 다시 보기를 누르면 필드에서 걷기 안내 (#316)");

            Object.Destroy(title.gameObject);
            yield return null;
        }
    }
}
