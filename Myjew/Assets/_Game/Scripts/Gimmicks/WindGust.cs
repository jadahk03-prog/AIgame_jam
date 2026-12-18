using LightEscape.Detection;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class WindGust : MonoBehaviour
    {
        [SerializeField] float period = 8, duration = 3, sideways = 4;
        [SerializeField, Range(0,1)] float multiplier = .3f;
        [SerializeField] Transform outdoorPlayer;
        [SerializeField] float doorX;
        ParticleSystem flakes;
        float time;
        bool blowing;

        void Awake() => flakes = GetComponent<ParticleSystem>();

        public void SetOutdoorArea(Transform player,float door)
        {
            outdoorPlayer = player;
            doorX = door;
        }

        void Update()
        {
            if (outdoorPlayer)
            {
                var x = outdoorPlayer.position.x;
                if (x < doorX)
                {
                    if (blowing) SetWind(false);
                    if (flakes.isPlaying) flakes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    return;
                }
                if (!flakes.isPlaying) flakes.Play();
            }
            time = Mathf.Repeat(time + Time.deltaTime, Mathf.Max(.1f, period));
            bool active = time >= period - duration;
            if (active != blowing) SetWind(active);
        }

        void SetWind(bool active)
        {
            blowing = active;
            NoiseSystem.WindScale = active ? multiplier : 1;
            var velocity = flakes.velocityOverLifetime;
            velocity.x = active ? -sideways : -.14f;
        }

        void OnDisable()
        {
            if (flakes) SetWind(false);
            else NoiseSystem.WindScale = 1;
        }
    }
}
