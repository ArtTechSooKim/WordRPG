using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Words;

namespace WordRPG.UI
{
    // 필드 > 1.5 광산 (#324 사용자, GDD 9-19 · Docs/GameStory/광산_시놉시스.md): 도르래 승강기 'e'(내려가는 연출) · 레일역 's'(광차 타기) ·
    // 큰 바위 더미 '&'(단어마이트 한 문제로 '펑') · 벽 횃불 't'(가까이 가면 '화르륵'). 규칙 = Game/Mine.cs, 보스 추격은 FieldScreen.MineChase
    public partial class FieldScreen
    {
        private const float CartCellsPerSecond = 8f; // 보통 광차 빠르기 (추격은 ChaseRun.CartSpeed)

        private readonly List<FieldTorch> torches = new List<FieldTorch>();
        private readonly List<Vector2Int> torchCells = new List<Vector2Int>();
        private Vector3? cartSeat;   // 광차에 탄 동안 동료가 앉는 자리 = 뒤 광차 (LateUpdate)
        private RidingCart riding;   // 지금 탄 광차 (#328 — 타는 동안 주인공·동료 그림은 이 안에, 아래를 잘라 머리만 위로)
        private Direction cartFacing;
        private Vector2Int blastCell;
        private bool blastCrack;     // 단어마이트로 갈라진 틈을 벌리는 중 (아니면 바위 더미)
        private TrainingQuizProvider blastQuiz;

        public int LiftRides { get; private set; }       // 테스트용
        public int LiftDescents { get; private set; }    // 긴 내려가는 연출을 본 수
        public int LiftWheelFrames { get; private set; } // 필드 승강기 바퀴 그림을 넘긴 수 (#326)
        public int LiftCutsceneWheelFrames { get; private set; } // 내려가는 연출에서 넘긴 수 (#326)
        public float LiftCutsceneRopeMoved { get; private set; } // 내려가는 연출에서 위 밧줄 무늬가 흘러간 거리 (#334)
        public int CartRides { get; private set; }
        public int BouldersBlasted { get; private set; }
        public int BlastFizzles { get; private set; }
        public int TorchesLit { get; private set; }      // 이번에 켜는 것을 본 횃불 수
        public bool IsBlasting => blastQuiz != null;
        public string LastMineLine { get; private set; } // 테스트용 — 마지막 혼잣말

        private void SayMine(string line, float seconds)
        {
            LastMineLine = line;
            bubble.Say(line, seconds);
            bubbleKeepUntil = Time.unscaledTime + 1.5f;
        }

        // ------------------------------------------------------------------ 벽 횃불

        private void DrawTorches(FieldArea fieldArea)
        {
            foreach (var torch in torches) if (torch != null) Destroy(torch.gameObject);
            torches.Clear();
            torchCells.Clear();
            var map = fieldArea.Map;
            for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var cell = new Vector2Int(x, y);
                if (map.Get(cell) != FieldTile.Torch) continue;
                torches.Add(FieldTorch.Create(transform, CellCenter(cell), Torches.IsLit(fieldArea, session.World, cell), 6));
                torchCells.Add(cell);
            }
        }

        // 탐험 기록이 늘면: 새로 들어온 횃불이 켜짐 (announce = '화르륵' 소리·불티)
        private void RefreshTorches(bool announce)
        {
            if (torches.Count == 0 || area == null) return;
            bool any = false;
            for (int i = 0; i < torches.Count; i++)
            {
                var torch = torches[i];
                if (torch == null || torch.Lit || !Torches.IsLit(area, session.World, torchCells[i])) continue;
                torch.SetLit(true);
                TorchesLit++;
                any = true;
                if (announce) StartCoroutine(FieldFx.Play(transform, CellCenter(torchCells[i]), Fx.Spark, 0.9f, animationScale, 12, tint: new Color(1f, 0.75f, 0.4f)));
            }
            if (any && announce) Sound.Play(Sfx.TorchIgnite);
        }

        // ------------------------------------------------------------------ 보스 낌새 — 사사삭 지나감 (#339)

        private const float OmenCellsPerSecond = 12f; // 사사삭 — 광차(8)보다 빠르게
        public int BossOmens { get; private set; }     // 테스트용 — 본 낌새 수
        public bool IsOmenRunning { get; private set; }
        public int OmenSegmentsSeen { get; private set; } // 테스트용 — 땅 위로 보인 마디 수의 최대

        // 서 있을 때 (UpdateNpcs): 보스를 이기기 전 그 칸 가까이 처음 오면 (#339 사용자: '지네가 사사삭 지나가는 연출')
        private void MaybeStartBossOmen()
        {
            if (cutsceneRunning || springJumping || IsOmenRunning) return;
            if (!BossOmen.IsDue(area, session.World, walker.Position)) return;
            StartCoroutine(PlayBossOmen());
        }

        // 보스가 벽 속에서 나와 앞을 사사삭 지나가 벽으로 사라짐 → 주인공 '…방금 뭐가 지나갔지?!'. 카메라는 주인공 그대로 —
        // 빛 밖(어둠)에선 몸이 가려지고 빨간 눈만 (몬스터와 같은 규칙). 세이브마다 한 번 (BossOmen)
        private IEnumerator PlayBossOmen()
        {
            IsOmenRunning = true;
            transitioning = true;
            if (moving) SnapPlayer();
            guide.Hide();
            BossOmen.Mark(area, session.World);
            SaveNow();

            var map = area.Map;
            var points = new List<Vector3>();
            foreach (var cell in area.BossOmenPath) points.Add(CellCenter(cell));
            float pathLength = 0f;
            for (int i = 1; i < points.Count; i++) pathLength += (points[i] - points[i - 1]).magnitude;
            var lastDir = (points[points.Count - 1] - points[points.Count - 2]).normalized;
            float total = pathLength + (ChaseCentipede.Segments + 3) * ChaseCentipede.Spacing; // 꼬리까지 벽 속으로

            var centipede = ChaseCentipede.Create(transform, points[0], points[0] - points[1], 12);
            centipede.ShowsMound = false;
            centipede.Line(points[0], points[0] - points[1], underground: true);
            centipede.Underground = true;
            var eyes = new GameObject("OmenEyes", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            eyes.transform.SetParent(transform, false);
            eyes.sprite = FieldRoamerViews.RedEyes();
            eyes.sortingOrder = 15; // 어둠(14) 바로 위 — 빛 밖에선 눈만
            eyes.transform.localScale = Vector3.one * 1.3f;
            eyes.gameObject.SetActive(false);

            float speed = OmenCellsPerSecond / Mathf.Max(0.05f, animationScale);
            bool emerged = false, gone = false;
            float skitter = 0f;
            var before = points[0];
            OmenSegmentsSeen = 0;
            for (float d = 0f; d < total; )
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); // 프레임이 끊겨도 순간이동하듯 건너뛰지 않게 (한 프레임 최대 0.6칸)
                d = Mathf.Min(total, d + speed * dt);
                var head = d <= pathLength ? PointAlong(points, d) : points[points.Count - 1] + lastDir * (d - pathLength);
                var dir = (head - before).sqrMagnitude > 1e-6f ? (head - before).normalized : lastDir;
                before = head;
                var cell = new Vector2Int(Mathf.FloorToInt(head.x), Mathf.FloorToInt(head.y));
                bool inRock = !map.IsWalkable(cell);
                if (!inRock && !emerged)
                {
                    emerged = true;
                    bubble.ShowIcon(SpeechBubble.Icon.Exclaim); // 벽에서 튀어나옴!
                    StartCoroutine(FieldFx.Play(transform, head, Fx.SmokeRing, 1.1f, animationScale, 12, tint: new Color(0.55f, 0.45f, 0.35f)));
                }
                if (emerged && inRock && !gone)
                {
                    gone = true; // 끝 벽으로 파고듦 — 그 뒤로는 계속 벽 속 (벽 너머 통로에서 다시 보이지 않게)
                    StartCoroutine(FieldFx.Play(transform, head, Fx.SmokeRing, 1.1f, animationScale, 12, tint: new Color(0.55f, 0.45f, 0.35f)));
                }
                centipede.Underground = inRock || gone;
                centipede.MoveTo(head);
                OmenSegmentsSeen = Mathf.Max(OmenSegmentsSeen, centipede.VisibleSegments);

                bool dark = darkness != null && darkness.IsShowing && darkness.Brightness(head) < CaveLight.EyesBelow;
                eyes.gameObject.SetActive(!centipede.Underground && dark);
                if (eyes.gameObject.activeSelf) eyes.transform.position = head + dir * 0.35f + new Vector3(0f, 0.1f, 0f);

                // 다리 '사사삭': 가까울수록 촘촘히, 멀어지면 드문드문 → 끊김
                float away = (head - player.position).magnitude;
                skitter -= dt;
                if (emerged && !gone && skitter <= 0f && away < 12f)
                {
                    Sound.Play(Sfx.CentipedeSkitter);
                    skitter = away < 6f ? 0.2f : 0.4f;
                }
                yield return null;
            }
            Destroy(eyes.gameObject);
            Destroy(centipede.gameObject);
            BossOmens++;
            yield return WaitUnscaled(0.3f);
            SayMine("…방금 뭐가 지나갔지?!\n엄청 길었는데… 저쪽으로 갔어", 3.5f);
            yield return WaitUnscaled(0.4f);
            transitioning = false;
            IsOmenRunning = false;
        }

        // 꺾은선 위, 처음부터 잰 거리 d의 자리 (마디 길이가 제각각인 길)
        private static Vector3 PointAlong(List<Vector3> points, float d)
        {
            for (int i = 1; i < points.Count; i++)
            {
                float length = (points[i] - points[i - 1]).magnitude;
                if (d <= length && length > 1e-5f) return Vector3.Lerp(points[i - 1], points[i], d / length);
                d -= length;
            }
            return points[points.Count - 1];
        }

        // ------------------------------------------------------------------ 도르래 승강기

        private void UseLift(Vector2Int cell)
        {
            if (transitioning) return;
            if (moving) SnapPlayer();
            var exit = area.GetExit(cell);
            if (exit == null || exit.Target == null)
            {
                SayMine("승강기가 멈춰 있다…", 2.5f);
                return;
            }
            if (IsDoorLocked(cell))
            {
                SayMine("도르래가 꿈쩍도 안 한다…", 2.5f); // 파묻두더지를 이기기 전 (#324 사용자)
                return;
            }
            if (IsPaywalled(cell))
            {
                ShowPaywall(cell);
                return;
            }
            StartCoroutine(RideLift(exit, cell));
        }

        // '내려가볼까?' → 도르래가 돌기 시작(#326) → 어두워짐 → (내려갈 때만) 승강기 연출 → 어두워짐 → 도착 지역 승강기 옆, 그 도르래가 천천히 멈춤 (#324 사용자)
        private IEnumerator RideLift(AreaExit exit, Vector2Int liftCell)
        {
            transitioning = true;
            guide.Hide();
            var target = exit.Target;
            var doors = target.Map.Doors;
            if (exit.TargetDoorIndex < 0 || exit.TargetDoorIndex >= doors.Count)
            {
                Debug.LogError($"[FieldScreen] {area.name}의 승강기가 {target.name}의 {exit.TargetDoorIndex}번 출입구를 가리키지만 없음");
                transitioning = false;
                yield break;
            }
            bool down = MineLift.GoesDown(area, target);
            LastMineLine = down ? "내려가볼까?" : "올라가볼까?";
            bubble.Say(LastMineLine, 1.6f);
            yield return WaitLine(1.3f);
            bubble.Hide();
            Sound.Play(Sfx.LiftCreak);
            // 바퀴가 천천히 돌기 시작해 빨라지는 것을 잠깐 보여 주고 어두워짐 (어두워지는 동안에도 돎)
            StartCoroutine(TurnLiftWheel(liftCell, down, (LiftSpinUpSeconds + 0.4f) * animationScale, LiftSpin.SpeedUp));
            yield return new WaitForSecondsRealtime(LiftSpinUpSeconds * animationScale);
            var cutscene = GateCutscene.Create(transform);
            yield return cutscene.Fade(0f, 1f, 0.4f * animationScale);
            if (down)
            {
                hudCanvas.enabled = false;
                var view = LiftCutsceneView.Create(transform, PlayerArt.Get(Direction.Down, 0));
                yield return cutscene.Fade(1f, 0f, 0.3f * animationScale);
                yield return view.Play(animationScale);
                LiftCutsceneWheelFrames += view.WheelFrames;
                LiftCutsceneRopeMoved += view.RopeMoved;
                yield return cutscene.Fade(0f, 1f, 0.35f * animationScale);
                Destroy(view.gameObject);
                hudCanvas.enabled = true;
                LiftDescents++;
            }
            var lift = doors[exit.TargetDoorIndex];
            EnterArea(target, MineLift.ArrivalCell(target.Map, lift));
            walker.Face(Direction.Down);
            SnapPlayer();
            LiftRides++;
            SaveNow();
            StartCoroutine(TurnLiftWheel(lift, down, LiftSlowDownSeconds * animationScale, LiftSpin.SlowDown)); // 막 도착한 승강기 — 밝아지며 바퀴가 천천히 멈춤
            yield return cutscene.Fade(1f, 0f, 0.4f * animationScale);
            Destroy(cutscene.gameObject);
            transitioning = false;
            interactCooldown = 0.5f;
            ShowToast(area.DisplayName, 1.5f);
        }

        private const float LiftSpinUpSeconds = 1.0f;   // 어두워지기 전 바퀴가 도는 것을 보여 주는 시간 (#326)
        private const float LiftSlowDownSeconds = 1.1f; // 도착한 뒤 바퀴가 멈출 때까지
        private const float LiftWakeSeconds = 2.0f;     // 보스를 이겨 승강기가 움직이는 연출에서 바퀴가 돌다 멈출 때까지 (#334 — 글이 떠 있는 2.2초 안)

        // 바퀴 빠르기: 빨라지며 돎(탈 때) · 돌다가 멈춤(도착) · 풀려 돌기 시작했다가 천천히 멈춤(보스를 이긴 뒤 길이 열리는 연출 #334)
        private enum LiftSpin { SpeedUp, SlowDown, StartThenStop }

        // 보스를 이겨 승강기가 움직이는 연출 (#334 사용자: '두더지를 처치한 후 카메라로 비출 때 도르래가 움직이는 모션이 나왔으면') — 내려가는 방향(시계 반대)으로
        private void WakeLiftWheel(Vector2Int cell) => StartCoroutine(TurnLiftWheel(cell, true, LiftWakeSeconds * animationScale, LiftSpin.StartThenStop));

        // 도르래 바퀴 돌리기 (#326 사용자): 그 칸 큰 그림(Tiles/Cave_Lift_prop)을 LiftArt 장으로 넘김. down = 바퀴가 시계 반대(왼쪽 줄 내려감).
        // spin = 빠르기 모양 (LiftSpin). 멈출 땐 멈춘 장 그대로 — 처음 그림으로 튀지 않게. 지역이 바뀌어 그림이 지워지면 그냥 끝
        private IEnumerator TurnLiftWheel(Vector2Int cell, bool down, float seconds, LiftSpin spin)
        {
            var frames = LiftArt.Frames();
            if (frames == null || !propAt.TryGetValue(cell, out var prop) || prop == null) yield break;
            var renderer = prop.GetComponent<SpriteRenderer>();
            if (renderer == null) yield break;
            float scale = Mathf.Max(0.01f, animationScale);
            float turned = 0f;
            int shown = 0;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (prop == null) yield break;
                float k = seconds > 0f ? t / seconds : 1f;
                float speed = spin == LiftSpin.SpeedUp ? Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(k * 1.6f))
                    : spin == LiftSpin.SlowDown ? Mathf.Lerp(1f, 0.2f, k)
                    : k < 0.55f ? Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(k / 0.35f)) : Mathf.Lerp(1f, 0.15f, (k - 0.55f) / 0.45f);
                turned += LiftArt.FramesPerSecond * speed * Time.unscaledDeltaTime / scale;
                int index = LiftArt.Index(turned, frames.Length, down);
                if (index != shown)
                {
                    shown = index;
                    renderer.sprite = frames[index];
                    LiftWheelFrames++;
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------------ 광차

        private bool ChaseOpen => area.Boss != null && session.World.IsBossDefeated(area.BossId);

        private void RideStation(Vector2Int station)
        {
            if (transitioning || chaseRunning) return; // 추격 중엔 레일역 옆에 닿으면 저절로 탐 (MineChase)
            if (moving) SnapPlayer();
            var map = area.Map;
            if (map.IsChaseStation(station) && !ChaseOpen)
            {
                // 보스 방의 추격 레일역 — 보스를 깨우면 이 광차로 도망침 (MineChase)
                SayMine($"{UiKit.WithJosa(area.Boss != null ? area.Boss.Species.DisplayName : "무언가", "이", "가")} 깨어나면…\n이 광차로 도망쳐야겠어", 3.5f);
                return;
            }
            if (!MineRails.CanRide(map, station, ChaseOpen))
            {
                SayMine(MineRails.Destination(map, station).HasValue
                    ? "광차 바퀴가 녹슬어 꿈쩍도 안 한다…\n저쪽에서 힘껏 밀고 오면 모를까" // 보스를 이기기 전, 끝 역에서 거꾸로 (#324)
                    : "레일이 끊겨 있다…", 3.5f);
                return;
            }
            StartCoroutine(RideCart(station, MineRails.Ride(map, station)));
        }

        // 광차를 타고 레일 끝 역까지: 카메라가 따라가며 지나는 곳을 탐험 기록에 · 덜컹 소리·불티 → 도착 역 옆에 내림
        private IEnumerator RideCart(Vector2Int station, List<Vector2Int> path)
        {
            transitioning = true;
            guide.Hide();
            bubble.Hide();
            var points = new List<Vector3> { CellCenter(station) };
            foreach (var cell in path) points.Add(CellCenter(cell));
            var dest = path[path.Count - 1];
            var cart = BeginCart(station, dest);
            Sound.Play(Sfx.CartRumble);
            float travelled = 0f, total = points.Count - 1, spark = 0.3f;
            var lastCell = station;
            var facing = walker.Facing;
            while (travelled < total)
            {
                float dt = Time.unscaledDeltaTime / Mathf.Max(0.01f, animationScale);
                travelled = Mathf.Min(total, travelled + dt * CartCellsPerSecond);
                var (position, direction) = AlongPath(points, travelled);
                facing = direction ?? facing;
                PlaceCart(cart, position, facing, PathPoint(points, travelled - FieldFollower.Gap));
                var cell = new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));
                if (cell != lastCell)
                {
                    lastCell = cell;
                    if (session.World.Reveal(area.AreaId, area.Map.Width, area.Map.Height, cell) > 0)
                    {
                        minimap.Redraw();
                        RefreshTorches(true);
                    }
                    RefreshDarkness();
                }
                spark -= dt;
                if (spark <= 0f)
                {
                    spark = 0.5f;
                    StartCoroutine(FieldFx.Play(transform, position + new Vector3(0f, -0.35f, 0f), Fx.Spark, 0.5f, animationScale, 12,
                        tint: new Color(1f, 0.8f, 0.45f)));
                }
                yield return null;
            }
            Sound.Play(Sfx.CartStop);
            EndCart(cart, station, dest, facing);
            CartRides++;
            SaveNow();
            transitioning = false;
            interactCooldown = 0.5f;
        }

        // 역에 선 광차를 숨기고 움직이는 광차를 만듦 (#328 사용자: 광차 안에 앉은 모습 — 동료가 따라다니면 광차 두 개를 이어 붙임)
        private GameObject BeginCart(Vector2Int from, Vector2Int to)
        {
            SetStationCart(from, false);
            SetStationCart(to, false);
            riding = RidingCart.Create(transform, FieldArt.Prop(FieldTile.Station, area.Theme, false), FieldArt.Prop(FieldTile.Minecart, area.Theme, false),
                FollowingCompanion != null);
            playerRenderer.enabled = false; // 타는 동안은 광차 안의 그림으로 (머리만 위로)
            Sound.PlayRolling(Sfx.CartRoll); // '드르르르' — 내릴 때까지 (문제를 푸는 동안은 쉼)
            return riding.gameObject;
        }

        // 광차 자리 (칸 가운데). tail = 뒤 광차 자리 (없으면 달리는 쪽 반대로 한 칸)
        private void PlaceCart(GameObject cart, Vector3 center, Direction facing, Vector3? tail = null)
        {
            var behind = tail ?? center - (Vector3)(Vector2)facing.ToOffset() * FieldFollower.Gap;
            player.position = RidingCart.SeatOf(center); // 진짜 주인공 그림은 숨김 — 말풍선이 보이는 머리에 붙게
            playerRenderer.sprite = PlayerArt.Get(facing, 0);
            cartFacing = facing;
            var ride = cart != null ? cart.GetComponent<RidingCart>() : null;
            if (ride != null)
            {
                ride.Place(center, behind);
                ride.SetHero(playerRenderer.sprite);
            }
            cartSeat = ride != null && ride.HasTail ? RidingCart.SeatOf(behind) : (Vector3?)null;
            cameraFocus = CameraTarget(center);
        }

        // 광차에서 내림: 광차를 치우고 주인공·동료 그림을 다시 보임 · 굴러가는 소리 멈춤
        private void DropCart(GameObject cart)
        {
            if (cart != null) Destroy(cart);
            riding = null;
            cartSeat = null;
            playerRenderer.enabled = true;
            if (follower != null) follower.BodyHidden = false;
            Sound.StopRolling();
        }

        private void EndCart(GameObject cart, Vector2Int from, Vector2Int dest, Direction facing)
        {
            DropCart(cart);
            SetStationCart(from, true);
            SetStationCart(dest, true);
            cameraFocus = null;
            var exitCell = MineRails.ExitCell(area.Map, dest, c => walker.CanStand(c)) ?? walker.Position;
            walker.WarpTo(exitCell);
            var away = exitCell - dest;
            walker.Face(away == Vector2Int.up ? Direction.Up : away == Vector2Int.left ? Direction.Left : away == Vector2Int.right ? Direction.Right : Direction.Down);
            SnapPlayer();
            session.World.SetPosition(area.AreaId, walker.Position);
            session.World.Reveal(area.AreaId, area.Map.Width, area.Map.Height, walker.Position);
            minimap.Redraw();
            RefreshDarkness();
            RefreshNameTags();
        }

        private void SetStationCart(Vector2Int cell, bool visible)
        {
            if (propAt.TryGetValue(cell, out var prop) && prop != null) prop.SetActive(visible);
        }

        // 꺾은선 위 거리 d의 자리 — 0보다 작으면 첫 마디를 거꾸로 늘인 곳 (뒤 광차가 출발할 때)
        private static Vector3 PathPoint(List<Vector3> points, float d)
        {
            if (points.Count == 0) return Vector3.zero;
            if (d >= 0f || points.Count == 1) return AlongPath(points, d).position;
            var first = (points[1] - points[0]).normalized;
            return points[0] + first * d;
        }

        // 꺾은선 위 거리 d의 자리와 그때 가는 방향
        private static (Vector3 position, Direction? direction) AlongPath(List<Vector3> points, float d)
        {
            if (points.Count == 0) return (Vector3.zero, null);
            if (d <= 0f || points.Count == 1) return (points[0], points.Count > 1 ? StepDirection(points[0], points[1]) : (Direction?)null);
            int i = Mathf.Min(points.Count - 2, Mathf.FloorToInt(d));
            float k = Mathf.Clamp01(d - i);
            return (Vector3.Lerp(points[i], points[i + 1], k), StepDirection(points[i], points[i + 1]));
        }

        private static Direction? StepDirection(Vector3 from, Vector3 to)
        {
            var delta = to - from;
            if (delta.sqrMagnitude < 1e-6f) return null;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) return delta.x > 0 ? Direction.Right : Direction.Left;
            return delta.y > 0 ? Direction.Up : Direction.Down;
        }

        // ------------------------------------------------------------------ 단어마이트 (큰 바위 더미 · 갈라진 틈)

        private void TouchBoulder(Vector2Int cell)
        {
            if (transitioning || Boulders.IsBlasted(area, session.World, cell)) return;
            if (moving) SnapPlayer();
            if (!Boulders.CanBlastFrom(area, cell, walker.Position))
            {
                // #336 사용자: 지름길 바위는 먼 길로 돌아온 쪽에서만 — 여기선 '저쪽에서라면' 귀띔만 (단어마이트가 있든 없든)
                SayMine("바위 더미가 빈틈없이 꽉 박혀 있다…\n반대쪽에서라면 터뜨릴 수 있을 것 같다", 3.5f);
                return;
            }
            if (!Wordmite.Has(area, session))
            {
                SayMine("커다란 바위 더미가 길을 막고 있다…\n폭탄이라도 있으면 날려 버릴 텐데", 3.5f);
                return;
            }
            OfferBlast(cell, false);
        }

        // #324 사용자 '한 문제로 펑': 도화선이 타는 동안(곡괭이와 같은 시간) 뜻을 맞히면 펑 / 틀리면 '피식…' 불발 → 다시 [확인]
        // #327 사용자: 묻는 말 '불붙일까?' · 문제를 푸는 동안 도화선 '치이이익'(반복) · 맞히면 '펑!'
        private void OfferBlast(Vector2Int cell, bool crack)
        {
            crackDialog.Show("불붙일까?",
                crack ? "도화선이 다 타기 전에 단어의 뜻을 맞히면\n틈이 한 번에 벌어진다!\n틀리면 불발 — 다시 해 보면 된다."
                      : "도화선이 다 타기 전에 단어의 뜻을 맞히면\n바위 더미가 날아간다!\n틀리면 불발 — 다시 해 보면 된다.",
                "불붙이기", false, () => StartBlast(cell, crack), "skill_attack", "나중에");
        }

        private void StartBlast(Vector2Int cell, bool crack)
        {
            var books = Preemptive.QuizBooks(area.Words != null ? area.Words.Words : null,
                TrainingBooks().ConvertAll(b => (IReadOnlyList<WordEntry>)b.Words), session.Vocabulary);
            if (books.Count == 0)
            {
                SayMine("단어를 더 만나면 힘이 날 것 같다", 3f);
                return;
            }
            blastQuiz = PuzzleWords(books); // 이정표·석판·반딧돌과 같은 한 바퀴 (#290)
            blastCell = cell;
            blastCrack = crack;
            guide.Hide();
            var question = blastQuiz.NextQuestion(QuizDirection.EnglishToMeaning);
            var look = new PreemptLook
            {
                Banner = "단어마이트!",
                BannerSub = "도화선이 다 타기 전에 뜻을 맞혀라!",
                HitTitle = "펑!",
                HitSub = crack ? "틈이 한 번에 벌어졌다!" : "바위 더미가 날아갔다!",
                MissTitle = "피식…",
                MissSub = "불발… 다시 해 보자",
                TimeoutSub = "도화선이 꺼졌다… 다시 해 보자",
                HitSound = Sfx.WordmiteBang,
                MissSound = Sfx.BlastFizzle,
                Slash = false
            };
            Vector2? Focus() => MarkPoint(CellCenter(blastCell));
            Sound.PlayLoop(Sfx.FuseHiss); // 치이이익 — 답할 때까지
            preemptView.Show(question, Preemptive.AnswerSeconds, index =>
            {
                Sound.StopLoop();
                bool correct = question.IsCorrect(index);
                blastQuiz?.SubmitAnswer(question, correct);
                blastQuiz = null;
                if (correct) StartCoroutine(Blast(blastCell, blastCrack));
                else
                {
                    BlastFizzles++;
                    StartCoroutine(FieldFx.Play(transform, CellCenter(blastCell), Fx.Smoke, 0.8f, animationScale, 14, tint: new Color(0.7f, 0.7f, 0.7f)));
                    interactCooldown = 0.8f;
                }
            }, Focus, TilePixels, 0, settings != null && settings.Vibration, look);
        }

        // '펑' — 바위 더미 덩어리가 한꺼번에 날아감 (세이브에 바로) / 갈라진 틈은 곡괭이 세 번 대신 한 번에
        private IEnumerator Blast(Vector2Int cell, bool crack)
        {
            transitioning = true;
            var opened = crack ? PickCracks.Open(area, session.World, cell) : Boulders.Blast(area, session.World, cell);
            SaveNow();
            var tile = crack ? FieldTile.Crack : FieldTile.Boulder;
            var center = Vector3.zero;
            foreach (var c in opened) center += CellCenter(c);
            if (opened.Count > 0) center /= opened.Count;
            StartCoroutine(FieldFx.Play(transform, center, Fx.Explosion, 2.4f, animationScale, 14, tint: new Color(1f, 0.85f, 0.65f)));
            StartCoroutine(ShakeCamera(0.45f, 0.14f));
            yield return WaitUnscaled(0.15f);
            foreach (var c in opened)
            {
                tilemap.SetTile(new Vector3Int(c.x, c.y, 0), TileFor(tile, true, area.Theme));
                StartCoroutine(FieldFx.Play(transform, CellCenter(c), Fx.Rock, 1.4f, animationScale, 14, tint: new Color(0.85f, 0.8f, 0.75f)));
            }
            if (crack) CracksOpened++;
            else BouldersBlasted++;
            Sound.PlayJingle(Sfx.GateOpen);
            ShowToast(crack ? "틈이 벌어졌다! 안쪽으로 들어갈 수 있다" : "바위 더미가 날아갔다! 길이 열렸다", 2.5f);
            AfterFieldChange();
            yield return WaitUnscaled(0.6f);
            transitioning = false;
            interactCooldown = 0.5f;
        }

        // 카메라 흔들림 (주인공을 비추는 중일 때만 — 연출이 카메라를 쥐고 있으면 그 위에 더함)
        private IEnumerator ShakeCamera(float seconds, float strength)
        {
            float duration = seconds * animationScale;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                if (cam != null)
                {
                    float fade = 1f - t / duration;
                    cam.transform.position += new Vector3(Mathf.Sin(t * 83f), Mathf.Cos(t * 71f), 0f) * strength * fade;
                }
                yield return null;
            }
        }
    }
}
