using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Audio
{
    // 걷는 동안만 이어서 나는 딱딱한 바닥(콘크리트) 발소리. 숲(눈) 구간에서는 나지 않는다.
    // 플레이어는 작게(화면 전체), 경찰·교도관·시민은 그 자리에서(멀면 작게) 들린다.
    // 소리만 낸다: 감지(소리 파동)에는 영향이 없다.
    public sealed class FootstepLoop : MonoBehaviour
    {
        public static Vector2 SnowStretch = new(30, 330);   // 감옥 마당~해변: 눈 발소리 구간
        AudioSource source;
        PlayerController player;
        Vector3 last;
        float speed, volume;
        bool isPlayer;
        Kind kind;
        // 팀원이 만든 다른 오르기(배관 사슬, 바닥 구멍 사다리)도 사다리 소리를 낸다.
        static LightEscape.Gimmicks.ClimbChain[] chains;
        static LightEscape.Gimmicks.LadderDown[] ladders;
        static bool OtherClimb()
        {
            chains ??= FindObjectsByType<LightEscape.Gimmicks.ClimbChain>(FindObjectsSortMode.None);
            ladders ??= FindObjectsByType<LightEscape.Gimmicks.LadderDown>(FindObjectsSortMode.None);
            foreach (var c in chains) if (c && c.Holding) return true;
            foreach (var l in ladders) if (l && l.Holding) return true;
            return false;
        }
        static LightEscape.Core.UpperFloorZone[] floors;
        static bool Indoors(Vector3 p)
        {
            if (p.x < 30 && p.y < 2) return true;   // 감방동 실내(쪽문 전)
            floors ??= FindObjectsByType<LightEscape.Core.UpperFloorZone>(FindObjectsSortMode.None);
            foreach (var f in floors) if (f && f.Inside) return true;
            return false;
        }
        void OnDestroy() { chains = null; ladders = null; floors = null; }

        // Walk: 걷는 발소리(숲·마당 눈밭 밖), Push: 밀리는 물건(거울 수레), Climb: 사다리·배관 오르기(플레이어)
        public enum Kind { Walk, Push, Climb, LadderDown }

        public static FootstepLoop Attach(Component who, AudioClip clip, float volume, bool isPlayer, Kind kind = Kind.Walk, float range = 22)
        {
            if (!who || !clip) return null;
            var loop = who.gameObject.AddComponent<FootstepLoop>();
            loop.volume = volume;
            loop.isPlayer = isPlayer;
            loop.kind = kind;
            loop.player = who as PlayerController;
            loop.source = who.gameObject.AddComponent<AudioSource>();
            loop.source.clip = clip;
            loop.source.loop = true;
            loop.source.playOnAwake = false;
            loop.source.volume = 0;
            loop.source.dopplerLevel = 0;
            loop.source.spatialBlend = isPlayer ? 0 : 1;
            loop.source.rolloffMode = AudioRolloffMode.Linear;
            loop.source.minDistance = range * .15f;
            loop.source.maxDistance = range;
            loop.last = who.transform.position;
            return loop;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || !source) return;
            var p = transform.position;
            float moved = kind is Kind.Climb or Kind.LadderDown ? (p - last).magnitude : new Vector2(p.x - last.x, p.z - last.z).magnitude;
            last = p;
            // 순간이동(재시작)은 걸음으로 치지 않는다.
            speed = Mathf.Lerp(speed, moved > 2 ? 0 : moved / dt, 1 - Mathf.Exp(-dt * 10));

            float target = speed > (kind == Kind.Walk ? .4f : .2f) ? volume : 0;
            if (kind == Kind.Walk && p.x >= SnowStretch.x && p.x <= SnowStretch.y) target = 0;
            if (!gameObject.activeInHierarchy) target = 0;
            if (kind == Kind.LadderDown)
            {
                // 건물 안 바닥 구멍 사다리: 사다리 소리를 한 겹 더 얹어 크게 들리게 한다.
                OtherClimb();
                bool down = false;
                foreach (var l in ladders) if (l && l.Holding) down = true;
                if (!down) target = 0;
            }
            else if (player && kind == Kind.Climb)
            {
                if (player.State != PlayerState.Climb && !OtherClimb()) target = 0;
            }
            else if (player)
            {
                var state = player.State;
                bool walking = state == PlayerState.Normal || state == PlayerState.Crouch;
                var motor = player.GetComponent<CharacterController>();
                if (!walking || !player.enabled || player.Boat || (motor && motor.enabled && !motor.isGrounded)) target = 0;
                // 실내(감방동, 위층 건물 안)에서는 발소리가 울려 두 배로 크게.
                // 실내(감방동, 위층 건물 안)와 옥상에서는 발소리를 더 크게.
                if (Indoors(p)) target = Mathf.Min(1, target * 2.4f);
                else if (p.x > 522 && p.x < 640 && p.y > 2) target = Mathf.Min(1, target * 2);
                if (state == PlayerState.Crouch) target *= .5f;
                source.pitch = state == PlayerState.Crouch ? .85f : 1;
            }

            source.volume = Mathf.MoveTowards(source.volume, target, dt * 4);
            if (source.volume > .001f && !source.isPlaying)
            {
                // 같은 녹음이 여러 사람에게서 똑같이 겹치지 않게 시작 위치를 흩는다.
                source.time = Random.Range(0, source.clip.length * .9f);
                source.Play();
            }
            else if (source.volume <= .001f && source.isPlaying) source.Pause();
        }
    }
}
