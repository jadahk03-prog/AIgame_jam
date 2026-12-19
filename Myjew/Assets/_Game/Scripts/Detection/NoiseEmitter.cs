using LightEscape.Gimmicks;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Detection
{
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(PlayerController))]
    public sealed class NoiseEmitter : MonoBehaviour
    {
        [SerializeField] float walk = 2, quiet = .8f, landing = 4, stride = .8f;
        // 걸음·착지마다 나는 소리(발소리와 바닥 파동)는 끈다. 나뭇가지 같은 밟는 물건에서만 소리가 난다.
        [SerializeField] bool footsteps;
        // 눈 덮인 숲(감옥 담장 밖 ~ 해변)에서는 걸음 소리와 파동을 남긴다.
        [SerializeField] Vector2 snowSteps = new(174,330);
        // 눈 밟는 발소리(소리만, 파동 없음)는 감옥 마당(쪽문 밖)부터 해변까지. 그 밖은 콘크리트 발소리(FootstepLoop).
        [SerializeField] Vector2 snowSound = new(30,330);
        PlayerController player;
        CharacterController motor;
        Vector3 last;
        float distance, peak;
        bool airborne;
        NoiseSurface standingOn;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            motor = GetComponent<CharacterController>();
            last = transform.position;
        }

        void Update()
        {
            var p = transform.position;
            float moved = new Vector2(p.x - last.x, p.z - last.z).magnitude;
            last = p;
            if (player.State == PlayerState.Dead || player.SnowProtected || player.Boat ||
                player.State == PlayerState.Climb || player.State == PlayerState.Rope)
            {
                airborne = false;
                standingOn = null;
                distance = 0;
                return;
            }
            if (!motor.isGrounded)
            {
                peak = airborne ? Mathf.Max(peak,p.y) : p.y;
                airborne = true;
                standingOn = null;
                return;
            }

            bool low = player.State != PlayerState.Normal;
            bool landed = airborne && peak - p.y > .15f;
            airborne = false;
            var surface = player.Zone<NoiseSurface>();
            bool stepped = surface && surface != standingOn;
            standingOn = surface;
            distance += moved;
            bool steps = footsteps || (p.x >= snowSteps.x && p.x <= snowSteps.y);
            bool snowy = p.x >= snowSound.x && p.x <= snowSound.y;
            if (landed && (steps || snowy))
            {
                if (steps) NoiseSystem.Emit(p, landing * Mathf.Sqrt((peak - p.y) / 1.2f) * (low ? .5f : 1));
                LightEscape.Audio.GameAudio.Play(LightEscape.Audio.Cue.Land, p);
            }
            if (stepped)
            {
                NoiseSystem.Emit(p, surface.Radius(low));
                LightEscape.Audio.GameAudio.Play(surface.Kind switch
                {
                    SurfaceKind.Twig => LightEscape.Audio.Cue.Twig,
                    SurfaceKind.FrozenPuddle => LightEscape.Audio.Cue.IceCrack,
                    _ => LightEscape.Audio.Cue.MetalCan
                }, p);
            }
            if (landed || stepped) distance = 0;
            else if (distance >= stride && (steps || snowy))
            {
                distance %= stride;
                if (steps) NoiseSystem.Emit(p, low ? quiet : walk);
                // 발자국이 안 남는 바닥(바위·제설된 길)은 딱딱한 발소리
                bool hard = Physics.CheckSphere(p + Vector3.up * .06f, .1f, 1 << LightEscape.Core.GameLayers.NoFootprint, QueryTriggerInteraction.Collide);
                LightEscape.Audio.GameAudio.Play(hard ? LightEscape.Audio.Cue.StepHard : LightEscape.Audio.Cue.StepSnow, p);
            }
        }
    }
}
