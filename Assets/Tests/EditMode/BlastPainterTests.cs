using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WordRPG.UI;

namespace WordRPG.Tests
{
    // 지네의 최후 시네마틱 그림 (#357): 그래픽카드 없이 계산만으로 그려짐
    public class BlastPainterTests
    {
        private static PixelArt Solid(int width, int height, Color32 color)
        {
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            return new PixelArt(pixels, width, height);
        }

        private static BlastPainter Painter(PixelArt mate, Color32 hero)
        {
            var wood = new Color32(120, 90, 60, 255);
            return new BlastPainter(Solid(72, 72, new Color32(70, 40, 90, 255)), Solid(72, 72, new Color32(0, 0, 0, 0)), Solid(16, 20, wood), Solid(16, 16, wood),
                Solid(16, 16, new Color32(240, 110, 80, 255)), Solid(16, 16, hero), Solid(16, 16, hero), mate);
        }

        private static long Brightness(BlastPainter painter)
        {
            long sum = 0;
            foreach (var c in painter.Screen) sum += c.r + c.g + c.b;
            return sum / painter.Screen.Length;
        }

        [Test]
        public void EverySceneIsDrawnAndItEndsInTheDark()
        {
            var painter = Painter(null, new Color32(230, 60, 50, 255));
            var seen = new HashSet<long>();
            for (float t = 0f; t < BlastPainter.End; t += 0.25f)
            {
                painter.Paint(t);
                foreach (var c in painter.Screen) if (c.a != 255) Assert.Fail($"{t}초: 안 칠한 점이 있음");
                long hash = 17;
                foreach (var c in painter.Screen) hash = unchecked(hash * 31 + c.r * 65536 + c.g * 256 + c.b);
                Assert.IsTrue(seen.Add(hash), $"{t}초: 앞 장면과 똑같음");
            }
            painter.Paint(BlastPainter.EscapeAt - 0.3f);
            long fuses = Brightness(painter);
            painter.Paint(BlastPainter.DeathAt + 0.3f);
            Assert.Greater(Brightness(painter) * 2, fuses * 3, "도화선은 캄캄, 폭발은 환함");
            painter.Paint(BlastPainter.End);
            Assert.Less(Brightness(painter), 40, "검게 끝나야 필드로 자연스럽게 이어짐");
        }

        [Test]
        public void TheHeroAndTheCompanionRideTheCarts()
        {
            var hero = new Color32(200, 0, 0, 255);
            int Count(BlastPainter painter, System.Func<Color32, bool> match)
            {
                painter.Paint(BlastPainter.EscapeAt + 2f);
                int n = 0;
                foreach (var c in painter.Screen) if (match(c)) n++;
                return n;
            }
            Assert.Greater(Count(Painter(null, hero), c => c.r > 150 && c.g == 0 && c.b == 0), 300, "고른 주인공이 그대로 나옴");
            var green = new Color32(0, 200, 0, 255);
            Assert.AreEqual(0, Count(Painter(null, hero), c => c.g > 130 && c.r == 0 && c.b == 0), "동료가 없으면 광차 한 대");
            Assert.Greater(Count(Painter(Solid(16, 16, green), hero), c => c.g > 130 && c.r == 0 && c.b == 0), 150, "동료는 뒤 광차에");
        }

        [Test]
        public void MissingPicturesAreJustLeftOut()
        {
            var painter = new BlastPainter(null, null, null, null, null, null, null, null);
            for (float t = 0f; t <= BlastPainter.End + 1f; t += 0.5f) Assert.DoesNotThrow(() => painter.Paint(t), $"{t}초");
        }
    }
}
