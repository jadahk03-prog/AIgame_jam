using System.Collections;
using LightEscape.Detection;
using LightEscape.Player;
using LightEscape.UI;
using UnityEngine;

namespace LightEscape.Core
{
    [RequireComponent(typeof(ExposureMeter))]
    public sealed class CheckpointManager : MonoBehaviour
    {
        [SerializeField, Range(.05f, .45f)] float fadeSeconds = .4f;
        Vector3 spawn;
        PlayerController player;
        ExposureMeter meter;
        CharacterController motor;
        ScreenFade fade;
        bool restarting;
        public Vector3 Spawn => spawn;

        void Awake()
        {
            spawn = transform.position;
            player = GetComponent<PlayerController>();
            meter = GetComponent<ExposureMeter>();
            motor = GetComponent<CharacterController>();
        }

        void Start() => fade = HudController.Create(meter);
        void OnEnable() => GameEvents.OnPlayerCaught += OnCaught;
        void OnDisable() => GameEvents.OnPlayerCaught -= OnCaught;

        public void Activate(Vector3 point)
        {
            if (restarting) return;
            if ((point - spawn).sqrMagnitude > .01f)
                LightEscape.Audio.GameAudio.Play(LightEscape.Audio.Cue.Checkpoint, point);
            spawn = point;
        }

        void OnCaught(PlayerController target)
        {
            if (target == player && !restarting) StartCoroutine(Restart());
        }

        IEnumerator Restart()
        {
            restarting = true;
            player.SetDead(true);
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < fadeSeconds)
            {
                fade.SetOpacity((Time.unscaledTime - start) / fadeSeconds);
                yield return null;
            }

            fade.SetOpacity(1);
            motor.enabled = false;
            transform.position = spawn;
            motor.enabled = true;
            player.SetRailDirection(player.RailDirection);
            meter.Clear();
            GameEvents.Respawn(player);
            yield return null;

            while (Time.unscaledTime - start < fadeSeconds * 2)
            {
                fade.SetOpacity(2 - (Time.unscaledTime - start) / fadeSeconds);
                yield return null;
            }
            fade.SetOpacity(0);
            player.SetDead(false);
            restarting = false;
        }
    }
}
