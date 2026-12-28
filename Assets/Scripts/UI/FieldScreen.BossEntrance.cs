using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Game;

namespace WordRPG.UI
{
    // 필드 > 갉아먹지네의 등장을 감추기 (#346 사용자: '지네가 처음부터 보이니까 별로 안 무서운 것 같아. 처음에는 가리고 등장씬이 나온 뒤에 도망가는 걸로') —
    // 보스 방엔 지네가 없고 갉아 먹다 만 낱말석 더미뿐 (안쪽 벽 횃불 하나 · 벽에 발톱 자국 · 가끔 천장에서 돌가루 · 이름은 '???').
    // 더미 옆 [확인] → 음악이 뚝 → '이빨 자국…?' → 머리 위에서 '사각… 사각…' → 횃불이 훅 꺼짐 → 캄캄한 데서 빨간 눈만 뜬 채 대사 → 얼굴이 덮치며 포효 →
    // 횃불이 다시 켜지며 벽을 뚫고 쏟아져 나옴(온몸은 여기서 처음) → 쫓아옴 (FieldScreen.MineChase). 한 번 본 뒤엔(잡혀서 다시·다시 싸우기) 포효 → 벽만.
    // 규칙 = Field/BossRoom(방·횃불·뚫고 나올 벽) · Game/BossReveal(이름·한 번만) · ChaseProwl.EntrancePath(나오는 길). 글은 Claude 초안 (사용자가 고칠 수 있음)
    public partial class FieldScreen
    {
        private const string BiteMarksLine = "이빨 자국…?\n방금 갉은 것 같은데.";
        private const string ScratchLine = "사각… 사각…";
        private const float EntranceCellsPerSecond = 14f; // 벽에서 쏟아져 나오는 빠르기 — 온몸이 1.2초 만에
        private const float EntranceLookUp = 2.6f;        // 캄캄할 때 카메라를 벽 쪽으로 올림 (칸) — 위쪽 체력·성유물 칸에 가리지 않게
        private const float EyesNear = 3.4f;              // 깜빡인 뒤 다가온 눈에서 주인공까지 (칸)

        private static Sprite pileSprite;
        private HashSet<Vector2Int> bossRoom;             // 숨어 있는 보스의 방 (그런 보스가 없는 지역이면 null)
        private Vector2Int? bossTorch;
        private float dustLeft = 1.5f;
        private Blackout blackout;
        private readonly List<GameObject> bossTraces = new List<GameObject>();

        public int BossEntrances { get; private set; }     // 테스트용 — 등장 수 (다시 도전한 것까지)
        public int CeilingDusts { get; private set; }      // 테스트용 — 보스 방에서 떨어진 돌가루
        public int BossTraceCount => bossTraces.Count;     // 테스트용 — 벽의 발톱 자국
        public bool BossTorchLit => BossTorchView != null && BossTorchView.Lit;
        public float Darkened => blackout != null ? blackout.Alpha : 0f; // 테스트용 — 등장 장면의 캄캄한 막
        public readonly List<string> EntranceLines = new List<string>(); // 테스트용 — 등장 장면에서 나온 말 (이름: 글)

        // 화면에 쓰는 보스 이름: 아직 못 본 보스는 '???'
        private string BossName(FieldArea of) => BossReveal.NameOf(of, session.World);

        // ------------------------------------------------------------------ 빈 방

        private void SetUpBossRoom()
        {
            bossRoom = BossReveal.Hides(area) ? BossRoom.Cells(area.Map) : null;
            bossTorch = bossRoom != null ? BossRoom.Torch(area.Map, bossRoom) : null;
        }

        // 갉아 먹다 만 낱말석 더미 (Field/gnawed_ore — Tools/make_mine_art.py). 크기 = BossEncounter.fieldSize (3×2칸)
        private static Sprite PileSprite()
        {
            if (pileSprite != null) return pileSprite;
            var texture = Resources.Load<Texture2D>("Art/NinjaAdventure/Field/gnawed_ore");
            if (texture == null) return null;
            pileSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.FullRect);
            return pileSprite;
        }

        // 벽의 발톱 자국 (이긴 뒤에도 남음)
        private void DrawBossTraces(FieldArea fieldArea)
        {
            foreach (var trace in bossTraces) if (trace != null) Destroy(trace);
            bossTraces.Clear();
            var sprite = ChaseCentipede.ScratchMark;
            if (!BossReveal.Hides(fieldArea) || sprite == null) return;
            foreach (var cell in BossRoom.ClawedWalls(fieldArea.Map, BossRoom.Cells(fieldArea.Map)))
            {
                var go = new GameObject("BossTrace", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                go.transform.position = CellCenter(cell) + new Vector3(((cell.x * 31 + cell.y * 17) % 5 - 2) * 0.06f, 0f, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, (cell.x * 5 + cell.y) % 3 * 15f - 15f);
                var view = go.GetComponent<SpriteRenderer>();
                view.sprite = sprite;
                view.sortingOrder = 4;
                bossTraces.Add(go);
            }
        }

        private FieldTorch BossTorchView
        {
            get
            {
                int index = bossTorch.HasValue ? torchCells.IndexOf(bossTorch.Value) : -1;
                return index >= 0 ? torches[index] : null;
            }
        }

        // 방에 들어서면 안쪽 벽 횃불 하나가 '화르륵' (탐험 기록에 넣음 = 켜짐, Torches)
        private void LightBossRoom(bool announce)
        {
            if (bossRoom == null || !bossTorch.HasValue || !bossRoom.Contains(walker.Position)) return;
            if (session.World.Reveal(area.AreaId, area.Map.Width, area.Map.Height, bossTorch.Value) == 0 || !announce) return;
            minimap.Redraw();
            RefreshDarkness();
            RefreshTorches(true);
        }

        // 가끔 천장에서 돌가루 — 머리 위 벽 속에 있음
        private void TickBossRoom(float dt)
        {
            if (bossRoom == null || inBattle || transitioning || chaseRunning || IsPanelOpen || !bossRoom.Contains(walker.Position)
                || session.World.IsBossDefeated(area.BossId)) return;
            dustLeft -= dt / Mathf.Max(0.01f, animationScale);
            if (dustLeft > 0f) return;
            dustLeft = Random.Range(2.2f, 4.5f);
            DropDust(player.position + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(-0.5f, 2.5f), 0f), 5);
        }

        private void DropDust(Vector3 ground, int grains)
        {
            CeilingDusts++;
            DustFall.Create(transform, ground, grains, animationScale);
        }

        // ------------------------------------------------------------------ 등장

        // 끝나면 centipede가 주인공 앞(ChaseProwl.EntranceGap)에서 노려보는 채 — 음악은 추격 곡, 그늘·붉은 가장자리도 켜짐
        private IEnumerator BossEntrance(string bossLine, string heroLine, Vector2Int bossCell)
        {
            bool first = BossReveal.IsUnseen(area, session.World);
            BossEntrances++;
            EntranceLines.Clear();
            Sound.PlayMusic(Music.None); // 뚝
            var voice = new GameObject("Voice").transform; // 보이지 않는 목소리가 나는 곳 (말풍선 꼬리)
            voice.SetParent(transform, false);
            if (first)
            {
                yield return HeroSays(BiteMarksLine, 2.6f);
                walker.Face(Direction.Up); // 위를 올려다봄
                playerRenderer.sprite = PlayerArt.Get(walker.Facing, 0);
                voice.position = player.position + Vector3.up * 3.2f;
                StartCoroutine(ScratchOverhead());
                yield return VoiceSays(voice, ScratchLine, 2.6f);
            }

            // 횃불이 훅 → 캄캄. 그동안 주인공은 더미 바로 아래로 물러서 있음 — 어느 쪽에서 살폈든 같은 자리에서 달아나기 시작
            yield return PutOutTorch(first ? 0.22f : 0.1f);
            if (bossGem != null) bossGem.SetActive(false);
            StepBackFrom(bossCell);
            var hero = player.position;
            cameraFocus = CameraTarget(hero) + Vector3.up * EntranceLookUp;
            var wall = CellCenter(BossRoom.EntranceWall(area.Map, bossRoom ?? BossRoom.Cells(area.Map))) + new Vector3(0f, -0.4f, 0f);
            var away = (wall - hero).normalized;

            // 빨간 눈만 뜸 (몸은 막 아래)
            StopChaseViews(keepBlackout: true);
            centipede = ChaseCentipede.Create(transform, wall - away * (ChaseCentipede.HeadBack + 0.3f), away, 9);
            centipede.EyesOpen = 0f;
            Sound.Play(Sfx.Heartbeat);
            if (first)
            {
                yield return WaitUnscaled(0.9f);
                Sound.Play(Sfx.Heartbeat);
                yield return MoveEyes(1f, 0.5f);
                yield return WaitUnscaled(0.3f);
                if (bossLine.Length > 0)
                {
                    voice.position = centipede.HeadTransform.position + Vector3.up * 1f; // 말풍선은 눈 위로
                    yield return VoiceSays(voice, bossLine, 3f);
                }
                // 깜빡 → 어느새 코앞
                yield return MoveEyes(0f, 0.12f);
                yield return WaitUnscaled(0.35f);
                centipede.Loom = 1f;
                centipede.Line(hero + away * (Mathf.Min(EyesNear, (wall - hero).magnitude) - ChaseCentipede.HeadBack), away);
                Sound.PlaySoft(Sfx.CentipedeSkitter, 0.7f);
                Sound.Play(Sfx.Heartbeat);
                yield return MoveEyes(1f, 0.12f);
                if (heroLine.Length > 0) yield return HeroSays(heroLine, 2.5f);
                FaceShots++;
                yield return CentipedeFace.Create(transform).Rise(animationScale); // 얼굴이 덮치며 포효 (#341·#342)
            }
            else
            {
                centipede.EyesOpen = 1f;
                Sound.Play(Sfx.CentipedeRoar);
                yield return WaitUnscaled(0.6f);
            }
            Destroy(voice.gameObject);

            yield return BurstOut(wall, hero, bossCell);
            if (!first) yield break;
            BossReveal.Mark(area, session.World); // 이제 이름을 앎
            SaveNow();
            BuildNameTags();
            RefreshNameTags();
            RefreshHud(); // 목표 글에도 이름
        }

        private IEnumerator HeroSays(string line, float seconds)
        {
            EntranceLines.Add(line);
            bubble.Say(line, seconds + 1f);
            yield return WaitLine(seconds);
            bubble.Hide();
        }

        private IEnumerator VoiceSays(Transform voice, string line, float seconds)
        {
            EntranceLines.Add($"{BossReveal.HiddenName}: {line}");
            bubble.Speak(voice, BossReveal.HiddenName, line, seconds + 1f);
            yield return WaitLine(seconds);
            bubble.Hide();
        }

        // 머리 위 천장 속에서 '사각… 사각…' — 점점 가까이, 돌가루가 떨어짐
        private IEnumerator ScratchOverhead()
        {
            for (int i = 0; i < 7; i++)
            {
                Sound.PlaySoft(Sfx.CentipedeSkitter, 0.35f + i * 0.09f);
                if (i % 2 == 0) DropDust(player.position + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(-0.2f, 0.8f), 0f), 6 + i);
                yield return WaitUnscaled(i == 2 ? 0.75f : 0.24f); // 사각사각사각 … 사각사각
            }
        }

        private IEnumerator PutOutTorch(float seconds)
        {
            if (BossTorchView != null) BossTorchView.SetLit(false);
            Sound.PlaySoft(Sfx.BlastFizzle, 0.8f);
            if (blackout == null) blackout = Blackout.Create(transform, cam);
            float duration = seconds * Mathf.Max(0.01f, animationScale);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                blackout.Set(t / duration);
                yield return null;
            }
            blackout.Set(1f);
        }

        private void StepBackFrom(Vector2Int bossCell)
        {
            var cell = bossCell + Vector2Int.down;
            if (cell != walker.Position && area.Map.IsWalkable(cell) && !bossBody.Contains(cell) && !npcs.IsOccupied(cell)) walker.WarpTo(cell);
            walker.Face(Direction.Up);
            SnapPlayer();
        }

        private IEnumerator MoveEyes(float open, float seconds)
        {
            float from = centipede.EyesOpen, duration = seconds * Mathf.Max(0.01f, animationScale);
            for (float t = 0f; t < duration && centipede != null; t += Time.unscaledDeltaTime)
            {
                centipede.EyesOpen = Mathf.Lerp(from, open, t / duration);
                yield return null;
            }
            if (centipede != null) centipede.EyesOpen = open;
        }

        // 횃불이 다시 확 켜지는 순간 벽을 뚫고 쏟아져 나와 주인공 앞을 휘돎 — 낱말석 더미는 치여서 부서짐
        private IEnumerator BurstOut(Vector3 wall, Vector3 hero, Vector2Int bossCell)
        {
            bossBody = BossBody.None;
            if (BossTorchView != null) BossTorchView.SetLit(true);
            Sound.Play(Sfx.TorchIgnite);
            Sound.Play(Sfx.CaveIn);
            Sound.PlayMusic(Music.BossChase); // 추격 전용 곡 (#330 · #345 메탈 밴드)
            StartCoroutine(ShakeCamera(1f, 0.2f));
            StartCoroutine(FieldFx.Play(transform, wall, Fx.SmokeRing, 2.6f, animationScale, ChaseFxOrder, tint: new Color(0.7f, 0.62f, 0.58f)));
            for (int i = 0; i < 7; i++)
                StartCoroutine(FieldFx.Play(transform, wall + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(-1.6f, 0.4f), 0f), Fx.Rock, 1.6f, animationScale, ChaseFxOrder));

            if (centipede != null) centipede.SetVisible(false); // Destroy는 프레임 끝에 — 눈만 보이던 지네가 불빛에 한 장 비치지 않게
            StopChaseViews(keepBlackout: true);
            var points = new List<Vector3>();
            foreach (var p in ChaseProwl.EntrancePath(wall, hero)) points.Add(p);
            float length = 0f;
            for (int i = 1; i < points.Count; i++) length += (points[i] - points[i - 1]).magnitude;
            centipede = ChaseCentipede.Create(transform, wall, (wall - hero).normalized, MineCentipedeOrder);
            centipede.Line(wall, (wall - hero).normalized, underground: true); // 몸은 아직 벽 속
            centipede.Light = MineLight;
            gloom = ChaseGloom.Create(transform, cam, ChaseGloomMine);
            BeginProwl();

            var pile = CellCenter(bossCell) + Vector3.up * 0.5f;
            float scale = Mathf.Max(0.01f, animationScale), skitter = 0f, elapsed = 0f;
            for (float d = 0f; d < length;)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f) / scale;
                elapsed += dt;
                // 화면이 끊겨 한 번에 많이 가도 굽은 길을 질러가지 않게 잘게 나눠 감 (질러가면 자취가 짧아져 꼬리가 벽 속에 남음)
                for (float to = Mathf.Min(length, d + EntranceCellsPerSecond * dt); d < to;)
                {
                    d = Mathf.Min(to, d + 0.3f);
                    centipede.MoveTo(PointAlong(points, d));
                }
                if (blackout != null) blackout.Set(1f - elapsed / 0.12f); // 불빛이 확
                if ((centipede.Head - pile).magnitude < 2.2f) SmashPile(pile);
                skitter -= dt;
                if (skitter <= 0f)
                {
                    skitter = 0.16f;
                    Sound.Play(Sfx.CentipedeSkitter);
                }
                // 다 나올 즈음 카메라가 주인공으로 돌아옴
                cameraFocus = CameraTarget(hero) + Vector3.up * EntranceLookUp * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(length * 0.6f, length, d)));
                seenGap = (centipede.Head - hero).magnitude;
                Feel(dt);
                Tremble();
                yield return null;
            }
            cameraFocus = null;
            SmashPile(pile);
            ClearBlackout();
        }

        private void SmashPile(Vector3 at)
        {
            if (bigBoss == null || !bigBoss.activeSelf) return;
            bigBoss.SetActive(false);
            for (int i = 0; i < 5; i++)
                StartCoroutine(FieldFx.Play(transform, at + new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(-0.6f, 0.8f), 0f), Fx.Rock, 1.3f, animationScale, ChaseFxOrder, tint: new Color(0.85f, 0.8f, 0.95f)));
        }

        private void ClearBlackout()
        {
            if (blackout != null) Destroy(blackout.gameObject);
            blackout = null;
        }
    }
}
