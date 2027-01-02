using System.Collections.Generic;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Game;

namespace WordRPG.UI
{
    public enum Music
    {
        None, Title, Meadow, Library, Battle, Boss, Forest, Jungle, Cave, Intro, HeroSelect,
        // 지역마다 다른 전투곡·보스곡 (#166 — 어느 지역이 어느 곡인지는 테마 표 ThemeLooks). 파일은 Licensed 폴더에만 있음(깃 제외) →
        // 없으면 Battle·Boss로 대신 남 (Sound.FallbackOf). 이름은 Battle…·Boss…로 시작할 것. 곡 다듬기 = Tools/prepare_music.py
        BattleMeadow, BattleLibrary, BattleForest, BattleJungle, BattleCave, BossLibrary, BossForest, BossJungle, BossCave, BattleCave2,
        BossChase // 광산 보스 추격 전용 (#330 사용자: 보스곡을 따로) — 테마가 아니라 추격(FieldScreen.MineChase)이 틈.
                  // #341부터 CC0 곡이라 깃에 있음 — #345 메탈 밴드 (Audio/Music — Tools/make_chase_music.py). Licensed에 예전 bosschase.wav가 남아 있으면 그게 먼저 나니 지울 것
    }

    public enum Sfx
    {
        Click, Correct, Wrong, Hit, Critical, Heal, Shield, Fail, Faint, Encounter,
        Victory, Defeat, LevelUp, NewWord, Coin, Fountain, EvolveLight, Evolve, DexComplete, Door,
        GateOpen, Combo, Respawn, Flee, Preempt,
        // 기술마다 다른 소리 (#164 — 표 SkillLooks, 파일은 Tools/make_skill_sfx.py가 만듦)
        SkillSlash, SkillClaw, SkillHeavy, SkillThunder, SkillInk, SkillWater, SkillPlant, SkillWhip, SkillRock, SkillLight,
        SkillLetters, SkillHighlight, SkillSound, SkillSpore, SkillSwirl, SkillHealLeaf, SkillHealWater, SkillDrain,
        SkillGuardEcho, SkillGuardBook, SkillGuardTime, SkillGuardSeed, SkillHealLight,
        VineGrow,    // 덩굴 다리가 놓임 (#232·#238 — Tools/make_skill_sfx.py)
        HitLight,    // 일반 정답 타격 — 가벼운 '탁' (#238 사용자 A7)
        IntensityUp, // 강도 ×N 글자가 뜰 때 '띵' (#238 사용자 B27)
        ShieldBreak, // 보호막이 깨질 때: '저저적' 금 가는 소리 + 얇은 유리 (#239 사용자 — make_skill_sfx.py)
        ShieldAbsorb, // 보호막이 막아 낼 때 (깨지지 않음) — 깨짐과 다른 소리 (#239 사용자 — make_skill_sfx.py)
        SneakPotion, // 살금살금 물약을 마실 때 '스스슥' (#245 사용자 — make_skill_sfx.py)
        FrogCharge,  // 빈칸두꺼비가 혀 날름 힘을 모을 때 '꾸르륵' (#270 사용자 F2 — 유령 웃음 대신, make_skill_sfx.py)
        // 1.5 깊은 동굴 (#310 — make_skill_sfx.py)
        PickaxeClang, // 곡괭이질 — 맞히면 '깡' (틈이 조금 벌어짐)
        PickaxeTick,  // 곡괭이질 — 틀리면 '팅' (곡괭이가 튕겨 나옴, #321 — 예전엔 '틱' 부스러기)
        MoleDig,      // 파묻두더지가 땅굴을 팔 때·흙뿌리기·구멍에서 두더지 동료
        // 1.5 광산 (#324 — make_skill_sfx.py)
        SkillBlast,    // 단어마이트 '펑' — 전투 기술(SkillFx.Blast)·필드 폭파·추격에서 같이
        BlastFizzle,   // 단어마이트 불발 '피식…' (틀리면)
        CartRumble,    // 광차가 레일을 달림 '덜컹덜컹' (탈 때 한 번 + 달리는 동안 이어서)
        LiftCreak,     // 도르래 승강기 '삐걱'
        TorchIgnite,   // 벽 횃불이 켜짐 '화르륵'
        CentipedeRoar, // 갉아먹지네가 깨어남·쫓아옴
        // #327 사용자 '불붙일까? 치이이익 · 펑!' (make_skill_sfx.py)
        FuseHiss,      // 도화선이 타는 '치이이익' — 단어마이트 문제를 푸는 동안 반복 (PlayLoop)
        WordmiteBang,  // 단어마이트 '펑!' — 필드 폭파·추격 폭탄 (전투 기술은 SkillBlast 그대로)
        // #328 사용자: 광차 굴러가는 소리 · 펑 뒤 천장이 무너지는 '쿠구구구' · 빠진 효과음들
        CartRoll,         // 광차 '드르르르' — 달리는 동안 반복 (PlayRolling)
        CaveIn,           // 천장·바닥·벽이 무너짐 '쿠구구구'
        RailSwitch,       // 선로가 바뀜 '철컥' ([선로 바꾸기])
        FallWhoosh,       // 떨어짐 '휘이익'
        CartStop,         // 광차가 막이에 부딪혀 멈춤 '덜컹 쿵'
        LadderStep,       // 사다리 한 칸 '톡'
        CentipedeSkitter, // 지네 다리 '사사삭' — 바짝 따라붙었을 때
        CentipedeGrowl,   // #330: 짧은 으르렁 — 틀렸을 때·땅속으로 (큰 포효 '쿠오..!!!' CentipedeRoar는 깨어남·페이즈가 바뀔 때만)
        // #341 사용자 '진짜 공포스럽게' (make_skill_sfx.py)
        Heartbeat,        // 심장박동 '쿵-쿵' — 지네가 가까울수록 빠르고 크게 (ChaseDread)
        CentipedeHiss,    // 벽을 타고 오르며 '쉬이익—칵칵'
        CentipedeBite,    // 잡힘 — 얼굴이 덮치며 턱이 '콱!'
        CentipedeScreech, // 잡힘 — 얼굴이 덮치는 순간 '크아아악!' (#352 사용자: 놀래키는 소리)
        TunnelBlast       // 지네의 최후 시네마틱 — 폭탄 셋이 잇달아 터지며 갱도가 통째로 무너짐 (#357, 약 4초)
    }

    // 지역 환경음 (#193): BGM 밑에 깔리는 소리. 어느 지역이 어느 소리인지는 테마 표 ThemeLooks.
    // 파일 = Resources/Audio/Ambience/{소문자}, 다듬기 = Tools/prepare_ambience.py (팩 + CC0 녹음). 초원은 없음 (사용자)
    public enum Ambience
    {
        None, Library, Forest, Jungle, Cave, Raft
    }

    // 배경 음악·효과음 (Ninja Adventure 팩 → Resources/Audio/Music·Sfx, 파일 이름 = 열거형 이름 소문자).
    // 유료 라이선스 소리(Envato Elements 등)는 Resources/Audio/Licensed/{같은 이름} — 있으면 그걸 먼저 쓴다 (음악도 #133).
    // 그 폴더는 공개 저장소에 올리지 않으므로(재배포 금지) 새로 받은 저장소에서는 팩 소리로 대신 난다 (#66)
    // 음량은 설정(GameSettings)을 따른다. 처음 소리를 낼 때 씬이 바뀌어도 남는 'Sound' 오브젝트를 만든다
    public static class Sound
    {
        private const float MusicBase = 0.6f;    // 음악은 효과음보다 조금 작게
        private const float MusicFadeIn = 0.6f;  // 징글이 끝난 뒤 음악이 다시 커지는 시간(초)
        private const float AmbienceBase = 0.6f; // 효과음 설정 × 0.6 — 파일 음량과 합쳐 BGM보다 약 11dB 작게 들림 (#193)
        private const float AmbienceFade = 0.8f; // 환경음이 커지고 줄어드는 시간(초)

        private static AudioSource music, effects, pitched, ambience, loop, rolling;
        private static Music current = Music.None;
        private static Ambience wantedAmbience = Ambience.None, playingAmbience = Ambience.None;
        private static GameSettings settingsOverride;
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static float resumeAt = -1f; // 징글이 끝나 음악을 다시 틀 시각 (-1 = 멈춘 음악 없음)
        private static bool fadingIn;
        private static int battlesStarted; // 지역에 전투곡이 여러 개면 전투마다 번갈아 (#166)
        private static float duckUntil = -1f; // 큰 소리가 나는 동안 음악을 줄임 (#330) — 이 시각까지
        private const float DuckLevel = 0.5f, DuckFade = 0.2f;

        public static Music CurrentMusic => current;
        public static bool IsMusicPausedForJingle => resumeAt >= 0f;
        public static Ambience WantedAmbience => wantedAmbience;
        public static Ambience PlayingAmbience => playingAmbience;

        private static GameSettings Settings =>
            settingsOverride ?? (GameManager.Instance != null ? GameManager.Instance.Settings : null);

        private static float MusicVolume => (Settings?.MusicVolume ?? GameSettings.DefaultMusicVolume) * MusicBase;
        private static float SfxVolume => Settings?.SfxVolume ?? GameSettings.DefaultSfxVolume;

        // 광차 '드르르르'는 다른 효과음보다 크게 (#338 사용자: '광차는 소리 더 키워줘' 두 번째 — 파일도 리미터로 키움, make_skill_sfx.py).
        // 소리 칸은 1을 넘지 못하니 효과음 설정이 크면 1에서 멈춤
        public const float RollingBoost = 1.5f;
        private static float RollingVolume => Mathf.Min(1f, SfxVolume * RollingBoost);
        private static float AmbienceVolume => SfxVolume * AmbienceBase;

        // 설정 화면에서 음량을 바꾸면 바로 반영
        public static void ApplyVolumes(GameSettings settings)
        {
            if (settings != null) settingsOverride = settings;
            if (music != null && !fadingIn) music.volume = MusicVolume;
        }

        // 전투에 들어갈 때 (#166): 그 지역의 전투곡 또는 보스곡
        public static void PlayBattleMusic(FieldTheme theme, bool boss = false) =>
            PlayMusic(ThemeLooks.Of(theme).BattleTrack(boss, boss ? 0 : battlesStarted++));

        // 파일이 Licensed 폴더에만 있는 곡을 못 찾으면 대신 틀 곡 (새로 받은 저장소 등). None = 대신 틀 곡 없음(팩에 있는 곡)
        public static Music FallbackOf(Music track)
        {
            string name = track.ToString();
            if (track != Music.Battle && name.StartsWith("Battle")) return Music.Battle;
            if (track != Music.Boss && name.StartsWith("Boss")) return Music.Boss;
            return Music.None;
        }

        // 같은 곡이면 이어서, 다른 곡이면 처음부터. None = 멈춤
        public static void PlayMusic(Music track)
        {
            if (!Application.isPlaying || track == current || !Ensure()) return;
            current = track;
            resumeAt = -1f;
            fadingIn = false;
            var clip = track == Music.None ? null : LoadMusic(track);
            music.Stop();
            music.clip = clip;
            music.volume = MusicVolume;
            if (clip != null) music.Play();
        }

        // 환경음 (#193): 바꾸면 줄어든 뒤 새 소리가 커진다. 같은 소리면 아무 일도 없어서 매 프레임 불러도 됨
        public static void SetAmbience(Ambience wanted)
        {
            if (!Application.isPlaying) return;
            if (wanted == Ambience.None && ambience == null) // 끌 것이 없음 — 앱을 끄는 중에 소리 오브젝트를 새로 만들지 않게
            {
                wantedAmbience = wanted;
                return;
            }
            if (Ensure()) wantedAmbience = wanted;
        }

        // 소리 기록 (#119, 테스트용): 효과음을 낼 때마다 (효과음, 음높이 — 1 = 기본). 평소엔 null
        public static System.Action<Sfx, float> Recorder;

        public static void Play(Sfx effect)
        {
            Recorder?.Invoke(effect, 1f);
            if (!Application.isPlaying || !Ensure()) return;
            var clip = LoadSfx(effect);
            if (clip == null) return;
            effects.PlayOneShot(clip, SfxVolume);
            if (DucksMusic(effect)) duckUntil = Mathf.Max(duckUntil, Time.unscaledTime + clip.length * 0.8f);
        }

        // 설정 음량의 level배(0~1)로 작게 재생 — 가까울수록 커지는 심장박동 (#341). (Play의 둘째 값은 크기가 아니라 음높이)
        public static void PlaySoft(Sfx effect, float level)
        {
            Recorder?.Invoke(effect, 1f);
            if (!Application.isPlaying || !Ensure()) return;
            var clip = LoadSfx(effect);
            if (clip != null) effects.PlayOneShot(clip, SfxVolume * Mathf.Clamp01(level));
        }

        // 음악을 잠깐 절반으로 줄이는 소리 (#330 사용자: '쿠구구구'가 안 들림 — 보스곡에 묻힘. 폰 스피커 대역에서 음악보다 3dB 작았음)
        public static bool DucksMusic(Sfx effect) =>
            effect == Sfx.TunnelBlast || effect == Sfx.CaveIn || effect == Sfx.CentipedeRoar || effect == Sfx.CentipedeGrowl;

        // 멈출 때까지 반복하는 효과음 하나 (#327 도화선 '치이이익'). 다른 것을 틀면 바뀜
        public static Sfx? Looping { get; private set; }

        public static void PlayLoop(Sfx effect)
        {
            Recorder?.Invoke(effect, 1f);
            Looping = effect;
            if (!Application.isPlaying || !Ensure()) return;
            var clip = LoadSfx(effect);
            if (clip == null) return;
            if (loop.clip == clip && loop.isPlaying) return;
            loop.clip = clip;
            loop.volume = SfxVolume;
            loop.Play();
        }

        public static void StopLoop()
        {
            Looping = null;
            if (loop != null) loop.Stop();
        }

        // 도화선과 따로 바닥에 깔리는 반복 소리 하나 더 (#328 광차 '드르르르' — 문제를 푸는 동안 도화선과 겹쳐도 됨). 같은 소리면 이어서
        public static Sfx? Rolling { get; private set; }

        public static void PlayRolling(Sfx effect)
        {
            if (Rolling == effect) return;
            Recorder?.Invoke(effect, 1f);
            Rolling = effect;
            if (!Application.isPlaying || !Ensure()) return;
            var clip = LoadSfx(effect);
            if (clip == null) return;
            rolling.clip = clip;
            rolling.volume = RollingVolume;
            rolling.Play();
        }

        public static void StopRolling()
        {
            Rolling = null;
            if (rolling != null) rolling.Stop();
        }

        // 음높이를 바꿔 재생 (콤보 단계가 오를수록 높게)
        public static void Play(Sfx effect, float pitch)
        {
            Recorder?.Invoke(effect, pitch);
            if (!Application.isPlaying || !Ensure()) return;
            var clip = LoadSfx(effect);
            if (clip == null) return;
            pitched.pitch = pitch;
            pitched.PlayOneShot(clip, SfxVolume);
        }

        // 짧은 음악(징글): 나오는 동안 배경 음악을 멈췄다가 끝나면 서서히 다시 튼다 (보스를 이겨 길이 열림)
        public static void PlayJingle(Sfx effect)
        {
            if (!Application.isPlaying || !Ensure()) return;
            var clip = LoadSfx(effect);
            if (clip == null) return;
            effects.PlayOneShot(clip, SfxVolume);
            if (music.clip == null) return;
            music.Pause();
            fadingIn = false;
            resumeAt = Time.unscaledTime + clip.length;
        }

        // 음악을 뚝 끊었다가 seconds초 뒤 서서히 다시 (#352): 잡히거나 떨어지는 순간의 정적 — 바로 뒤 괴성이 묻히지 않고 더 놀람.
        // 그 사이에 다른 곡을 틀면(PlayMusic) 그 곡이 바로 나옴
        public static void Hush(float seconds)
        {
            if (!Application.isPlaying || !Ensure() || music.clip == null) return;
            music.Pause();
            fadingIn = false;
            resumeAt = Mathf.Max(resumeAt, Time.unscaledTime + seconds);
        }

        // 'Sound' 오브젝트가 매 프레임 부른다: 징글이 끝났으면 음악을 다시 틀고 서서히 키운다
        private static void Tick()
        {
            if (music == null) return;
            TickAmbience();
            if (resumeAt >= 0f && Time.unscaledTime >= resumeAt)
            {
                resumeAt = -1f;
                fadingIn = true;
                music.volume = 0f;
                music.UnPause();
            }
            if (fadingIn)
            {
                music.volume = Mathf.MoveTowards(music.volume, MusicVolume, MusicVolume * Time.unscaledDeltaTime / MusicFadeIn);
                if (music.volume >= MusicVolume) fadingIn = false;
            }
            else if (resumeAt < 0f && (duckUntil >= 0f || music.volume < MusicVolume))
            {
                // 큰 소리 동안 줄였다가 끝나면 되돌림 (#330)
                bool ducking = Time.unscaledTime < duckUntil;
                if (!ducking) duckUntil = -1f;
                float target = MusicVolume * (ducking ? DuckLevel : 1f);
                music.volume = Mathf.MoveTowards(music.volume, target, MusicVolume * Time.unscaledDeltaTime / DuckFade);
            }
        }

        private static void TickAmbience()
        {
            float step = Mathf.Max(AmbienceVolume, 0.01f) * Time.unscaledDeltaTime / AmbienceFade;
            if (playingAmbience == wantedAmbience)
            {
                if (ambience.clip != null) ambience.volume = Mathf.MoveTowards(ambience.volume, AmbienceVolume, step);
                return;
            }
            ambience.volume = Mathf.MoveTowards(ambience.volume, 0f, step);
            if (ambience.volume > 0f && ambience.clip != null) return;
            playingAmbience = wantedAmbience;
            ambience.Stop();
            ambience.clip = wantedAmbience == Ambience.None ? null : Load("Audio/Ambience/" + wantedAmbience.ToString().ToLowerInvariant());
            ambience.volume = 0f;
            if (ambience.clip != null) ambience.Play();
        }

        private static bool Ensure()
        {
            if (music != null && effects != null && pitched != null && ambience != null)
            {
                if (loop == null) loop = MakeLoop(music.gameObject);
                if (rolling == null) rolling = MakeLoop(music.gameObject);
                return true;
            }
            var go = new GameObject("Sound");
            Object.DontDestroyOnLoad(go);
            music = go.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            effects = go.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            pitched = go.AddComponent<AudioSource>();
            pitched.playOnAwake = false;
            ambience = go.AddComponent<AudioSource>();
            ambience.loop = true;
            ambience.playOnAwake = false;
            loop = MakeLoop(go);
            rolling = MakeLoop(go);
            go.AddComponent<SoundClock>().OnTick = Tick;
            current = Music.None;
            wantedAmbience = playingAmbience = Ambience.None;
            resumeAt = -1f;
            fadingIn = false;
            duckUntil = -1f;
            return true;
        }

        private static AudioSource MakeLoop(GameObject go)
        {
            var source = go.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            return source;
        }

        // 찾는 순서: 라이선스 폴더 → 팩 폴더
        public static string[] CandidatePaths(string folder, string name) =>
            new[] { "Audio/Licensed/" + name, $"Audio/{folder}/" + name };

        private static AudioClip LoadMusic(Music track)
        {
            var clip = LoadFirst("Music", track.ToString().ToLowerInvariant());
            var fallback = FallbackOf(track);
            return clip == null && fallback != Music.None ? LoadFirst("Music", fallback.ToString().ToLowerInvariant()) : clip;
        }

        private static AudioClip LoadSfx(Sfx effect) => LoadFirst("Sfx", effect.ToString().ToLowerInvariant());

        private static AudioClip LoadFirst(string folder, string name)
        {
            foreach (var path in CandidatePaths(folder, name))
            {
                var clip = Load(path);
                if (clip != null) return clip;
            }
            return null;
        }

        private static AudioClip Load(string path)
        {
            if (!Clips.TryGetValue(path, out var clip))
            {
                clip = Resources.Load<AudioClip>(path);
                Clips[path] = clip;
            }
            return clip;
        }
    }

    // 'Sound' 오브젝트에 붙어 징글이 끝난 뒤 음악을 다시 트는 시계
    internal class SoundClock : MonoBehaviour
    {
        public System.Action OnTick;

        private void Update() => OnTick?.Invoke();
    }
}
