using NUnit.Framework;
using UnityEngine;
using WordRPG.Game;

namespace WordRPG.Tests
{
    // 추격 지네가 '보이는' 움직임 (#341 사용자: 벽도 막 타고 · 진짜 공포스럽게 다가오게) — 거리·난이도 규칙은 MineRulesTests·DeepChaseTests 그대로
    public class ChaseProwlTests
    {
        [Test]
        public void SeenGapKeepsTheHeadOnScreenAndNeverInsideTheCart()
        {
            float before = 0f;
            for (float gap = 0.5f; gap <= ChaseRun.MaxGap; gap += 0.1f)
            {
                float seen = ChaseProwl.SeenGap(gap);
                Assert.GreaterOrEqual(seen, before, "멀수록 멀게");
                Assert.GreaterOrEqual(seen, ChaseProwl.NearestSeen);
                before = seen;
            }
            Assert.AreEqual(4f, ChaseProwl.SeenGap(4f), 1e-4f, "가까운 거리는 그대로");
            Assert.LessOrEqual(ChaseProwl.SeenGap(ChaseRun.MaxGap) + ChaseProwl.MateRoom, 7.1f, "가장 멀어도, 동료 광차가 있어도 눈과 턱은 화면 안 (레일 추격은 가로 14칸 — 반 7칸)");
        }

        // #346 사용자 '처음에는 가리고 등장씬 뒤에 도망': 벽을 뚫고 온몸이 다 나와 주인공 앞에서 멈춤 — 달아나기 시작할 거리는 예전(#341 자다가 깨어나던 때)과 같음
        [Test]
        public void TheEntrancePoursTheWholeBodyOutAndStopsAtTheSameDistanceAsBefore()
        {
            var hero = new Vector2(9.5f, 18.5f);
            var wall = new Vector2(9.5f, 24.1f); // 광산 보스 방 안쪽 횃불 벽
            var path = ChaseProwl.EntrancePath(wall, hero);
            Assert.AreEqual(wall, path[0], "벽 속에서");
            var end = path[path.Count - 1];
            Assert.AreEqual(3.9f, (end - hero).magnitude, 0.02f, "쫓기 시작할 거리 (난이도)");
            Assert.Less(Vector2.Dot((end - path[path.Count - 2]).normalized, Vector2.up), -0.8f, "주인공을 노려보며 멈춤");
            float length = 0f, nearest = float.MaxValue;
            for (int i = 1; i < path.Count; i++)
            {
                length += (path[i] - path[i - 1]).magnitude;
                nearest = Mathf.Min(nearest, (path[i] - hero).magnitude);
            }
            Assert.GreaterOrEqual(length, 1.3f + 14.8f * 15f / 16f, "머리 + 마디 14개 + 꼬리가 벽에서 다 나올 만큼 — 온몸이 처음 보임");
            Assert.GreaterOrEqual(nearest, 2.4f, "나오는 동안 주인공을 밟지 않음");

            // 벽이 코앞이면 벽과 주인공 사이까지만
            var near = ChaseProwl.EntrancePath(new Vector2(4.5f, 5.1f), new Vector2(4.5f, 3.5f));
            Assert.AreEqual(1.6f, (near[near.Count - 1] - new Vector2(4.5f, 3.5f)).magnitude, 0.02f);
        }

        [Test]
        public void SurgeIsAQuickLungeThatKeepsTheAverageSpeed()
        {
            float sum = 0f, peakAt = 0f, peak = 0f;
            const int steps = 3000;
            float period = ChaseProwl.SurgeEvery * 2f;
            for (int i = 0; i < steps; i++)
            {
                float t = period * (i + 0.5f) / steps, s = ChaseProwl.Surge(t);
                Assert.That(s, Is.InRange(0f, 1f));
                sum += 0.55f + 1.07f * s;
                if (s > peak) { peak = s; peakAt = t; }
            }
            Assert.Less(peakAt, 0.35f, "확 달려듦 (천천히 처짐)");
            Assert.AreEqual(1f, sum / steps, 0.03f, "보스 방에서 쫓아오는 평균 빠르기는 그대로 (난이도)");
        }

        [Test]
        public void CreepsUpToRightBehindTheCartWhileTheQuestionIsOpen()
        {
            foreach (float seen in new[] { 1.7f, 3f, 6f })
            {
                Assert.AreEqual(0f, ChaseProwl.Creep(seen, 0f), 1e-4f);
                float last = 0f;
                for (float k = 0f; k <= 1f; k += 0.05f)
                {
                    float creep = ChaseProwl.Creep(seen, k);
                    Assert.GreaterOrEqual(creep, last - 1e-5f);
                    Assert.GreaterOrEqual(seen - creep, ChaseProwl.NearestSeen - 1e-4f, "잡히기 전엔 광차에 닿지 않음");
                    last = creep;
                }
                Assert.AreEqual(ChaseProwl.NearestSeen, seen - ChaseProwl.Creep(seen, 1f), 1e-3f, "시간이 다 되면 바로 뒤");
            }
        }

        [Test]
        public void DreadGrowsAsItGetsCloserAndTheHeartBeatsFaster()
        {
            Assert.AreEqual(0f, ChaseProwl.Dread(6f));
            Assert.AreEqual(1f, ChaseProwl.Dread(ChaseProwl.NearestSeen));
            Assert.Greater(ChaseProwl.Dread(2.5f), ChaseProwl.Dread(4f));
            Assert.Less(ChaseProwl.BeatSeconds(1f), ChaseProwl.BeatSeconds(0.2f));
        }

        [Test]
        public void WallRunsCrossTheBrokenRailAndStayApart()
        {
            for (int x = DeepTunnel.BrokenFrom; x <= DeepTunnel.BrokenTo; x++)
                Assert.AreEqual(ChaseProwl.UpperWall, ChaseProwl.Row(x, DeepTunnel.LowerRow, 5f), 0.01f, "끊긴 레일은 벽으로 건넘");
            Assert.AreEqual(DeepTunnel.LowerRow, ChaseProwl.Row(DeepTunnel.BrokenFrom, DeepTunnel.LowerRow, ChaseProwl.NearestSeen), 0.01f, "바짝 붙으면 레일 위 바로 뒤로");
            for (int i = 1; i < ChaseProwl.Runs.Length; i++)
                Assert.GreaterOrEqual(ChaseProwl.Runs[i].From - ChaseProwl.Runs[i - 1].To, ChaseProwl.ClimbCells * 2f, $"구간 {i}: 내려왔다가 다시");
            float before = ChaseProwl.Row(0f, DeepTunnel.UpperRow, 5f);
            for (float x = 0f; x < DeepTunnel.EndX; x += 0.1f)
            {
                float row = ChaseProwl.Row(x, DeepTunnel.UpperRow, 5f);
                Assert.Less(Mathf.Abs(row - before), 0.4f, $"{x}: 뚝 끊기지 않고 타고 오름");
                Assert.That(row, Is.InRange(1f, DeepTunnel.Height - 1.5f), "갱도 그림 안");
                before = row;
            }
        }

        [Test]
        public void WallRunsKeepClearOfTheWordsAndTheDive()
        {
            float farthest = ChaseProwl.SeenGap(DeepChase.MaxGap) + ChaseProwl.MateRoom;
            foreach (var step in DeepTunnel.Events)
            {
                if (step.Step != DeepStep.Question && step.Step != DeepStep.Rockfall && step.Step != DeepStep.Bombs) continue;
                for (float seen = ChaseProwl.NearestSeen; seen <= farthest; seen += 0.2f)
                    Assert.GreaterOrEqual(ChaseProwl.Row(step.At - seen, DeepTunnel.LowerRow, seen), DeepTunnel.LowerRow - 0.01f, $"{step.Step} {step.At}: 아래 벽이면 단어 글자와 겹침");
            }
            for (float seen = ChaseProwl.NearestSeen; seen <= farthest; seen += 0.2f)
                Assert.AreEqual(0f, ChaseProwl.Climb(DeepTunnel.DigDiveX - seen), 1e-4f, "땅속으로 들어갈 땐 바닥에 내려와 있음");
            foreach (int phase in new[] { 2, 3 })
                Assert.AreEqual(0f, ChaseProwl.Climb(DeepTunnel.StartOf(phase) - ChaseProwl.SeenGap(6f) - ChaseProwl.MateRoom), 1e-4f, "다시 할 때는 레일 위에서 시작");
        }

        [Test]
        public void WeaveSwingsToBothWalls()
        {
            float min = 0f, max = 0f;
            for (float d = 0f; d < 40f; d += 0.1f)
            {
                min = Mathf.Min(min, ChaseProwl.Weave(d));
                max = Mathf.Max(max, ChaseProwl.Weave(d));
            }
            Assert.Greater(max, 2f);
            Assert.Less(min, -2f);
        }
    }
}
