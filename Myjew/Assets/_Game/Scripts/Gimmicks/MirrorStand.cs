using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    [DefaultExecutionOrder(60)]
    [RequireComponent(typeof(PushableBox))]
    public sealed class MirrorStand : MonoBehaviour
    {
        [SerializeField] SearchLight tower;
        [SerializeField] LineRenderer reflected;
        [SerializeField] Light flash, glint;
        [SerializeField, Min(.1f)] float blindSeconds = 4.4f;
        [SerializeField] float flashSeconds = .45f;
        PushableBox stand;
        Collider panel;
        float flashLeft;
        public bool Released { get; private set; }

        public void Configure(LineRenderer beam, Light white, Light sparkle)
        {
            reflected = beam;
            flash = white;
            glint = sparkle;
        }

        public void Link(SearchLight light) => tower = light;

        void Awake()
        {
            stand = GetComponent<PushableBox>();
            panel = GetComponent<BoxCollider>();
        }

        void OnEnable() => GameEvents.OnPlayerCaught += ResetMirror;
        void OnDisable() => GameEvents.OnPlayerCaught -= ResetMirror;

        void ResetMirror(PlayerController player)
        {
            Released = false;
            flashLeft = 0;
            flash.enabled = reflected.enabled = glint.enabled = false;
            tower.ResetTower();
        }

        void Update()
        {
            var point = transform.position + Vector3.up * 1.45f;
            bool lit = !Released && tower.Illuminates(point,panel);
            glint.enabled = lit && (stand.Moving || stand.Docked);
            if (stand.Docked && lit)
            {
                Released = true;
                tower.Blind(blindSeconds);
                LightEscape.Audio.GameAudio.Play(LightEscape.Audio.Cue.MirrorFlash,point);
                flashLeft = flashSeconds;
                flash.transform.position = tower.transform.position + Vector3.back;
                reflected.SetPosition(0,point);
                reflected.SetPosition(1,tower.transform.position);
            }
            flash.enabled = reflected.enabled = flashLeft > 0;
            if (flashLeft <= 0) return;
            float t = flashLeft / flashSeconds;
            flash.intensity = 120 * t;
            reflected.widthMultiplier = .06f + .22f*t;
            flashLeft -= Time.deltaTime;
        }
    }
}
