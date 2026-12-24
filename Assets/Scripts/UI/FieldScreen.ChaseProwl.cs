using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Game;

namespace WordRPG.UI
{
    // 추격 지네를 무섭게 (#341 사용자: "지네가 너무 만만해보이네 벽도 막 타고 했으면 좋겠는데 진짜 공포스럽게 다가오면 좋겠어") —
    // 규칙(ChaseRun·DeepChase)의 거리는 그대로 두고 화면에 보이는 자리만: 벽 타기 · 멈칫하다 확 달려들기 · 문제를 푸는 동안 스르르 다가옴 ·
    // 빛 밖에선 윤곽과 빨간 눈만 · 가까우면 화면 가장자리가 조여 오고 심장박동 · 벽에서 돌 부스러기와 발톱 자국. 움직임 값 = Game/ChaseProwl
    public partial class FieldScreen
    {
        private const float MineChaseAcross = 14f;   // 레일 추격에선 조금 멀리 봄 (예전 11칸 — 지네가 화면 밖에 있었음)
        private const int MineCentipedeOrder = 15;   // 동굴 어둠(14) 위 — 어두운 곳은 스스로 어둡게 칠함 (Light)
        private const int ChaseFxOrder = 17;         // 지네(15)·눈(16)을 덮는 폭발·돌
        private const float RecoilSpeed = 9f;        // 천장이 무너져 물러나는 빠르기 (칸/초)

        private ChaseDread dread;
        private float prowlClock, seenGap, askedFrom, stalk, surgeWeight, seenAlong, hissLeft, crumbLeft;
        private bool asking, onWall, faceShown;
        private readonly List<GameObject> clawMarks = new List<GameObject>();

        public ChaseDread Dread => dread;                       // 테스트용
        public float SeenGap => seenGap;                        // 테스트용 — 화면에 보이는 거리
        public int WallClimbs { get; private set; }             // 테스트용 — 벽에 올라탄 수
        public int FaceShots { get; private set; }              // 테스트용 — 얼굴 클로즈업 수 (깨어남·잡힘)

        // 광차 앞머리에서 턱 끝까지 화면에 보일 칸 — 동료의 광차 자리를 더함
        private float Behind(float seen) => seen + (riding != null && riding.HasTail ? ChaseProwl.MateRoom : 0f);

        private void BeginProwl()
        {
            if (dread == null) dread = ChaseDread.Create((RectTransform)hudRoot.parent); // 노치까지 덮게 안전 영역 밖
            prowlClock = stalk = surgeWeight = hissLeft = crumbLeft = 0f;
            seenGap = askedFrom = ChaseProwl.SeenGap(ChaseRun.StartGap);
            seenAlong = float.NegativeInfinity;
            asking = onWall = false;
        }

        private void EndProwl()
        {
            if (dread != null) Destroy(dread.gameObject);
            dread = null;
            ClearClawMarks();
        }

        private void ClearClawMarks()
        {
            foreach (var mark in clawMarks) if (mark != null) Destroy(mark);
            clawMarks.Clear();
        }

        // 광산: 동굴 어둠의 밝기 그대로 (주인공 빛·횃불)
        private float MineLight(Vector3 at) => darkness != null && darkness.IsShowing ? darkness.Brightness(at) : 1f;

        // 깊은 갱도엔 어둠 칸이 없어서: 광차에서 멀수록 어둡게
        private float TunnelLight(Vector3 at) => Mathf.Clamp01(1.5f - ((Vector2)(at - player.position)).magnitude / 8f);

        // 달리는 동안 화면에 보일 거리. held = 무너진 돌에 막혀 있음 (달려들지 않음)
        private float Prowl(float gap, float dt, bool held)
        {
            prowlClock += dt;
            surgeWeight = Mathf.MoveTowards(surgeWeight, held ? 0f : 1f, dt * 3f);
            float seen = ChaseProwl.SeenGap(gap) - ChaseProwl.Surge(prowlClock) * ChaseProwl.SurgeCells * surgeWeight;
            if (asking)
            {
                asking = false;
                stalk = seen - seenGap; // 문제 동안 다가온 만큼 — 여기서 이어서 물러나거나(맞힘) 덮침(틀림)
            }
            stalk = Mathf.MoveTowards(stalk, 0f, dt * RecoilSpeed);
            seenGap = Mathf.Max(ChaseProwl.NearestSeen, seen - stalk);
            Feel(dt);
            return seenGap;
        }

        // 문제를 푸는 동안: 세상은 멈췄지만 지네는 스르르 다가오며 몸을 일으킴
        private float Stalk()
        {
            if (!asking)
            {
                asking = true;
                askedFrom = seenGap;
            }
            float progress = preemptView.Progress;
            seenGap = Mathf.Max(ChaseProwl.NearestSeen, askedFrom - ChaseProwl.Creep(askedFrom, progress));
            if (centipede != null) centipede.Loom = Mathf.Max(centipede.Loom, progress);
            Feel(0f);
            return seenGap;
        }

        private void Feel(float dt)
        {
            if (dread != null) dread.Set(seenGap);
            if (centipede == null) return;
            centipede.Rage = ChaseProwl.Dread(seenGap);
            centipede.Loom = Mathf.MoveTowards(centipede.Loom, 0f, dt * 2.5f);
        }

        // 가까우면 땅이 떨림 (카메라는 매 프레임 제자리로 돌아오므로 더하기만)
        private void Tremble()
        {
            if (cam == null) return;
            float strength = 0.05f * ChaseProwl.Dread(seenGap);
            cam.transform.position += new Vector3(Mathf.Sin(Time.unscaledTime * 61f), Mathf.Cos(Time.unscaledTime * 53f), 0f) * strength;
        }

        // 머리를 그 자리로: 앞으로 갈 땐 자취를 늘리고, 물러날 땐 온 길을 되짚음. along = 길 위의 거리
        private void MoveCentipede(Vector3 target, float along, float maxStep = float.PositiveInfinity)
        {
            if (centipede == null) return;
            if (along < seenAlong - 0.001f) centipede.RetreatTo(target);
            else centipede.MoveTo(float.IsPositiveInfinity(maxStep) ? target : Vector3.MoveTowards(centipede.Head, target, maxStep));
            seenAlong = along;
        }

        // 광산 레일에서 지네 머리 자리: 굽은 길은 벽을 질러가고(앞뒤 1.4칸을 고르게), 좌우 벽을 오감. 역보다 뒤면 보스 방 쪽
        private static Vector3 RailProwlPoint(List<Vector3> points, float along, float seen, Vector3 back)
        {
            if (along < 0f) return points[0] + back * -along;
            var center = Vector3.zero;
            for (int i = -2; i <= 2; i++) center += AlongPath(points, along + i * 0.7f).position;
            center /= 5f;
            var ahead = AlongPath(points, along + 1.4f).position - AlongPath(points, along - 1.4f).position;
            var side = new Vector3(-ahead.y, ahead.x, 0f).normalized;
            return center + side * (ChaseProwl.Weave(along) * ChaseProwl.Spread(seen) * Mathf.Clamp01(along / 3f));
        }

        // 벽을 타는 동안: 올라설 때 '쉬이익', 발밑에서 돌 부스러기, 지나간 벽에 발톱 자국
        private void ClimbEffects(bool climbing, float dt, int fxOrder, int markOrder)
        {
            if (centipede == null) return;
            hissLeft -= dt;
            if (climbing && !onWall)
            {
                WallClimbs++;
                if (hissLeft <= 0f)
                {
                    hissLeft = 3.5f;
                    Sound.Play(Sfx.CentipedeHiss);
                }
                StartCoroutine(FieldFx.Play(transform, centipede.Head, Fx.Dust, 2f, animationScale, fxOrder, tint: new Color(0.7f, 0.62f, 0.58f)));
            }
            onWall = climbing;
            if (!climbing) return;
            crumbLeft -= dt;
            if (crumbLeft > 0f) return;
            crumbLeft = 0.17f;
            var at = centipede.Head;
            StartCoroutine(FieldFx.Play(transform, at + new Vector3(Random.Range(-1.6f, 0.6f), Random.Range(-1.8f, -0.6f), 0f), Fx.Rock, 0.7f, animationScale, fxOrder));
            var sprite = ChaseCentipede.ScratchMark;
            if (sprite == null) return;
            foreach (float side in new[] { -1f, 1f })
            {
                var go = new GameObject("ClawMark", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                go.transform.position = at + new Vector3(Random.Range(-0.3f, 0.3f), side * Random.Range(1.2f, 1.8f), 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0, 4) * 15f);
                var view = go.GetComponent<SpriteRenderer>();
                view.sprite = sprite;
                view.sortingOrder = markOrder;
                clawMarks.Add(go);
            }
            while (clawMarks.Count > 40)
            {
                if (clawMarks[0] != null) Destroy(clawMarks[0]);
                clawMarks.RemoveAt(0);
            }
        }

        // 깨어남: 음악이 뚝 → 캄캄 → 눈 → 얼굴이 덮치며 포효. 한 번 본 뒤(잡혀서 다시 할 때)엔 포효만
        private IEnumerator WakeUp()
        {
            Sound.PlayMusic(Music.None);
            if (faceShown)
            {
                Sound.Play(Sfx.CentipedeRoar);
                yield break;
            }
            faceShown = true;
            FaceShots++;
            yield return CentipedeFace.Create(transform).Rise(animationScale);
        }

        // 잡힘: 지네가 덮친 뒤 얼굴이 확 → 턱 '콱' → 검은 화면. 돌려준 얼굴은 어두워지는 막을 덮은 뒤 부른 쪽이 치움
        private CentipedeFace biting;

        private IEnumerator Bitten(Vector3 at)
        {
            if (dread != null) dread.Set(ChaseProwl.NearestSeen);
            if (centipede != null)
            {
                centipede.Underground = false;
                centipede.Loom = 1f;
                centipede.MoveTo(at);
            }
            yield return WaitUnscaled(0.4f);
            FaceShots++;
            biting = CentipedeFace.Create(transform);
            yield return biting.Bite(animationScale);
        }

        private void EndBite()
        {
            if (biting != null) Destroy(biting.gameObject);
            biting = null;
        }
    }
}
