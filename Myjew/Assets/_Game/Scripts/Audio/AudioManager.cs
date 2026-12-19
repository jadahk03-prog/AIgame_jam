using System.Collections.Generic;
using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Enemies;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Audio
{
    // 소리 관리자. 게임을 시작하면 저절로 하나 생긴다(장면에 따로 둘 필요 없음).
    // 소리 파일은 Assets/_Game/Resources/AudioCatalog.asset 칸에 넣는다. 비어 있으면 조용히 넘어간다.
    // - 한 번 울리는 소리: GameAudio.Play 신호 + 플레이어·개·경찰 상태가 바뀌는 순간
    // - 계속 깔리는 소리: 바람, 사이렌, 노출 고음, 심장, 헬기, 물속, 배경 드론
    [DefaultExecutionOrder(50)]
    public sealed class AudioManager : MonoBehaviour
    {
        const int Voices = 12;
        [SerializeField] AudioCatalog catalog;
        [SerializeField] float fadeSpeed = 2.5f, helicopterRange = 30;
        [SerializeField] Vector2 cityStreet = new(458, 524);
        [SerializeField] float streetCeiling = -1.5f;
        [SerializeField] Vector2 rooftops = new(522, 619);

        readonly List<AudioSource> voices = new();
        int nextVoice;
        AudioSource music, crowd, shiver, gasp, ambience, wind, siren, lightTone, heartbeat, helicopter, underwater;

        PlayerController player;
        ExposureMeter exposure;
        PlayerState lastState;
        LightEscape.Gimmicks.BreathMeter breath;
        float lastBreathless = -99;
        float lastEat = -99;
        readonly AudioCatalog.Loop gaspLoop = new();
        readonly Dictionary<PatrolDog, PatrolDog.Mode> dogs = new();
        readonly Dictionary<PoliceSearcher, bool> police = new();
        Helicopter[] helicopters = System.Array.Empty<Helicopter>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (FindFirstObjectByType<AudioManager>()) return;
            new GameObject("Audio Manager").AddComponent<AudioManager>();
        }

        void Awake()
        {
            if (!catalog) catalog = Resources.Load<AudioCatalog>("AudioCatalog");
            for (int i = 0; i < Voices; i++)
            {
                var source = new GameObject("Voice " + i).AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 14;
                source.maxDistance = 55;
                voices.Add(source);
            }
            music = MakeLoop("Music");
            crowd = MakeLoop("City Crowd");
            shiver = MakeLoop("Shiver");
            gasp = MakeLoop("Gasp");
            ambience = MakeLoop("Ambience");
            wind = MakeLoop("Wind");
            siren = MakeLoop("Siren");
            lightTone = MakeLoop("Light Tone");
            heartbeat = MakeLoop("Heartbeat");
            helicopter = MakeLoop("Helicopter");
            underwater = MakeLoop("Underwater");
        }

        AudioSource MakeLoop(string name)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = 0;
            return source;
        }

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            exposure = FindFirstObjectByType<ExposureMeter>();
            breath = FindFirstObjectByType<LightEscape.Gimmicks.BreathMeter>();
            if (player) lastState = player.State;
            foreach (var dog in FindObjectsByType<PatrolDog>(FindObjectsSortMode.None)) dogs[dog] = dog.State;
            foreach (var officer in FindObjectsByType<PoliceSearcher>(FindObjectsSortMode.None)) police[officer] = officer.Alarmed;
            helicopters = FindObjectsByType<Helicopter>(FindObjectsSortMode.None);
            AttachFootsteps();
        }

        // 걷는 사람마다 딱딱한 바닥 발소리(숲 밖에서만). 플레이어는 작게.
        void AttachFootsteps()
        {
            if (!catalog) return;
            var clip = catalog.concreteSteps.clip;
            float v = catalog.concreteSteps.volume;
            FootstepLoop.Attach(player, clip, v * catalog.playerSteps, true);
            foreach (var who in FindObjectsByType<GuardPatrol>(FindObjectsSortMode.None)) FootstepLoop.Attach(who, clip, v, false);
            foreach (var who in FindObjectsByType<PoliceSearcher>(FindObjectsSortMode.None)) FootstepLoop.Attach(who, clip, v, false);
            foreach (var who in FindObjectsByType<CitizenWalker>(FindObjectsSortMode.None)) FootstepLoop.Attach(who, clip, v * .7f, false);
            foreach (var who in FindObjectsByType<RoofWatcher>(FindObjectsSortMode.None)) FootstepLoop.Attach(who, clip, v, false);
            FootstepLoop.Attach(player, catalog.climb.clip, catalog.climb.volume, true, FootstepLoop.Kind.Climb);
            FootstepLoop.Attach(player, catalog.climb.clip, catalog.climb.volume, true, FootstepLoop.Kind.LadderDown);
            foreach (var box in FindObjectsByType<LightEscape.Gimmicks.MirrorStand>(FindObjectsSortMode.None))
                FootstepLoop.Attach(box, catalog.mirrorPush.clip, catalog.mirrorPush.volume, true, FootstepLoop.Kind.Push);
            foreach (var boat in FindObjectsByType<LightEscape.Gimmicks.MovingBoat>(FindObjectsSortMode.None))
                FootstepLoop.Attach(boat, catalog.boatMotor.clip, catalog.boatMotor.volume, false, FootstepLoop.Kind.Push, 45);
            foreach (var boat in FindObjectsByType<PatrolBoat>(FindObjectsSortMode.None))
                FootstepLoop.Attach(boat, catalog.boatMotor.clip, catalog.boatMotor.volume, false, FootstepLoop.Kind.Push, 50);
            foreach (var squad in FindObjectsByType<EscapeSquad>(FindObjectsSortMode.None))
                foreach (var guard in squad.Guards) FootstepLoop.Attach(guard, clip, v, false);
        }

        void OnEnable()
        {
            GameAudio.Played += Play;
            GameEvents.OnPlayerCaught += OnCaught;
            GameEvents.OnRespawn += OnRespawn;
        }

        void OnDisable()
        {
            GameAudio.Played -= Play;
            GameEvents.OnPlayerCaught -= OnCaught;
            GameEvents.OnRespawn -= OnRespawn;
        }

        void OnCaught(PlayerController who) => Play(Cue.Caught, who.transform.position);
        void OnRespawn(PlayerController who) => Play(Cue.Respawn, who.transform.position);

        void Play(Cue cue, Vector3 at)
        {
            if (!catalog) return;
            var slot = catalog.Find(cue);
            if (slot == null || slot.clips == null || slot.clips.Length == 0) return;
            var clip = slot.clips[Random.Range(0, slot.clips.Length)];
            if (!clip) return;
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Count;
            voice.Stop();
            voice.transform.position = at;
            voice.spatialBlend = slot.positional ? 1 : 0;
            voice.pitch = 1 + Random.Range(-slot.pitchJitter, slot.pitchJitter);
            voice.volume = slot.volume * (cue is Cue.StepSnow or Cue.StepHard or Cue.Land ? catalog.playerSteps * 1.6f : 1);
            voice.clip = clip;
            voice.Play();
            if (slot.maxSeconds > 0) StartCoroutine(Cut(voice, clip, slot.maxSeconds));
        }

        // 긴 녹음의 앞부분만: 정한 길이가 지나면 짧게 줄여 끊는다.
        System.Collections.IEnumerator Cut(AudioSource voice, AudioClip clip, float seconds)
        {
            float fade = Mathf.Min(.08f, seconds * .3f);
            yield return new WaitForSeconds(seconds - fade);
            float start = voice.volume;
            for (float t = 0; t < fade; t += Time.deltaTime)
            {
                if (voice.clip != clip || !voice.isPlaying) yield break;
                voice.volume = start * (1 - t / fade);
                yield return null;
            }
            if (voice.clip == clip) voice.Stop();
        }

        void Update()
        {
            if (!player) return;
            WatchPlayer();
            WatchEnemies();
            UpdateLoops();
        }

        // 플레이어 상태가 바뀌는 순간의 소리(잠수, 부상, 파묻힘, 매달리기, 숨기)
        void WatchPlayer()
        {
            var state = player.State;
            if (state == lastState) return;
            var at = player.transform.position;
            switch (state)
            {
                case PlayerState.Underwater: Play(Cue.Dive, at); break;
                case PlayerState.Hang when lastState == PlayerState.Underwater: Play(Cue.Surface, at); break;
                case PlayerState.Hang:
                case PlayerState.Climb:
                case PlayerState.Rope: Play(Cue.Grab, at); break;
                case PlayerState.Buried: Play(Cue.BuryIn, at); break;
                case PlayerState.Hide: Play(Cue.Hide, at); break;
            }
            if (lastState == PlayerState.Buried && state != PlayerState.Dead) Play(Cue.BuryOut, at);
            lastState = state;
        }

        // 개: 의심하면 으르렁, 내려오면 짖음, 고기를 먹으면 먹는 소리. 경찰: 수색 시작.
        void WatchEnemies()
        {
            foreach (var dog in new List<PatrolDog>(dogs.Keys))
            {
                if (!dog) continue;
                var before = dogs[dog];
                var now = dog.State;
                if (now == before) continue;
                dogs[dog] = now;
                var at = dog.transform.position;
                if (now == PatrolDog.Mode.Alert) Play(Cue.DogGrowl, at);
                else if (now == PatrolDog.Mode.Investigate && before != PatrolDog.Mode.Search) Play(Cue.DogBark, at);
                // 던진 고기를 보고 달려갈 때 짖는다.
                else if (now == PatrolDog.Mode.Lured) Play(Cue.DogBark, at);
                // 고기를 먹기 시작하면 쩝쩝(2초). 여러 마리가 같이 먹어도 한 번만.
                else if (now == PatrolDog.Mode.Eating && Time.time - lastEat > 1.5f) { lastEat = Time.time; Play(Cue.DogEat, at); }
            }
            foreach (var officer in new List<PoliceSearcher>(police.Keys))
            {
                if (!officer) continue;
                bool alarmed = officer.Alarmed;
                if (alarmed && !police[officer]) Play(Cue.PoliceAlert, officer.transform.position);
                police[officer] = alarmed;
            }
        }

        void UpdateLoops()
        {
            if (!catalog) return;
            float danger = exposure ? exposure.Value : 0;
            bool searching = EscapeSquad.Alarmed;
            foreach (var officer in police.Keys)
                if (officer && officer.Alarmed) searching = true;
            float chopper = 0;
            foreach (var heli in helicopters)
                if (heli && heli.isActiveAndEnabled)
                    chopper = Mathf.Max(chopper, 1 - Vector3.Distance(heli.transform.position, player.transform.position) / helicopterRange);

            Blend(music, catalog.music, 1);
            // 도시 지상(항구 부두 ~ 옥상 소방 사다리 앞)에서만. 옥상(공장 위)으로 오르면 줄어든다.
            var at = player.transform.position;
            // 옥상·공장 위를 걷는 동안은 헬기가 늘 머리 위에서 돈다(가까우면 더 크게).
            if (at.x > rooftops.x && at.x < rooftops.y && at.y > streetCeiling + 3) chopper = Mathf.Max(chopper, .85f);
            bool street = at.x > cityStreet.x && at.x < cityStreet.y && at.y < streetCeiling;
            Blend(crowd, catalog.cityCrowd, street ? 1 : 0);
            Blend(shiver, catalog.shiver, player.State == PlayerState.Buried ? 1 : 0);
            // 숨이 다 떨어지는 순간 숨을 헐떡인다.
            // 숨 게이지가 빨갛게 되면(남은 숨 1/3 미만) 헐떡이기 시작해, 빨간 게 풀린 뒤 2초 더 헐떡인다.
            if (breath && player.Boat && breath.Value / breath.Cells < .34f) lastBreathless = Time.time;
            var gaspSlot = catalog.Find(Cue.Gasp);
            var gaspClip = gaspSlot != null && gaspSlot.clips != null && gaspSlot.clips.Length > 0 ? gaspSlot.clips[0] : null;
            gaspLoop.clip = gaspClip;
            gaspLoop.volume = gaspSlot != null ? gaspSlot.volume : 0;
            Blend(gasp, gaspLoop,
                Time.time - lastBreathless < 2 ? 1 : 0);
            Blend(ambience, catalog.ambience, 1);
            Blend(wind, catalog.wind, NoiseSystem.WindScale < 1 ? 1 : 0);
            Blend(siren, catalog.siren, searching ? 1 : 0);
            Blend(lightTone, catalog.lightTone, Mathf.Clamp01(danger * 1.4f));
            Blend(heartbeat, catalog.heartbeat, Mathf.InverseLerp(.35f, .8f, danger));
            Blend(helicopter, catalog.helicopter, Mathf.Clamp01(chopper));
            Blend(underwater, catalog.underwater, player.State == PlayerState.Underwater ? 1 : 0);
        }

        void Blend(AudioSource source, AudioCatalog.Loop loop, float amount)
        {
            if (!source) return;
            if (loop == null || !loop.clip)
            {
                if (source.isPlaying) source.Stop();
                return;
            }
            if (source.clip != loop.clip) { source.clip = loop.clip; source.Stop(); }
            float target = loop.volume * amount;
            source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * Time.deltaTime);
            if (source.volume > .001f && !source.isPlaying) source.Play();
            else if (source.volume <= .001f && source.isPlaying) source.Stop();
        }
    }
}
