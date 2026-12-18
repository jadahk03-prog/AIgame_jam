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
            if (landed)
            {
                NoiseSystem.Emit(p, landing * Mathf.Sqrt((peak - p.y) / 1.2f) * (low ? .5f : 1));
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
            else if (distance >= stride)
            {
                distance %= stride;
                NoiseSystem.Emit(p, low ? quiet : walk);
                // 발자국이 안 남는 바닥(바위·제설된 길)은 딱딱한 발소리
                bool hard = Physics.CheckSphere(p + Vector3.up * .06f, .1f, 1 << LightEscape.Core.GameLayers.NoFootprint, QueryTriggerInteraction.Collide);
                LightEscape.Audio.GameAudio.Play(hard ? LightEscape.Audio.Cue.StepHard : LightEscape.Audio.Cue.StepSnow, p);
            }
        }
    }
}
