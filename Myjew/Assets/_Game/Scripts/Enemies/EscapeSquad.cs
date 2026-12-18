using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Enemies
{
    // 탈옥 직후 연출: 담장 밖으로 나가면 사이렌이 울리고, 잠시 뒤 경비대가 손전등을 들고 숲 쪽으로 달려 나온다.
    // 플레이어는 숲 초입의 눈 더미에 파묻혀 그들이 지나가길 기다린다. 경비대는 숲 안쪽으로 사라진다.
    public sealed class EscapeSquad : MonoBehaviour
    {
        enum Phase { Waiting, Siren, Running, Leaving, Gone }

        [SerializeField] float triggerX = 164, startX = 155, endX = 206;
        // 경보는 담장 바로 밖(triggerX~windowEndX)에서만 울린다. 경비대가 한 번 지나가고 나면 다시는 울리지 않는다.
        [SerializeField] float windowEndX = 182;
        [SerializeField] float speed = 5.5f, delay = 1.1f, spacing = 2.4f, depth = 8;
        [SerializeField] Transform[] guards;
        [SerializeField] Light[] beams;
        [SerializeField] Light[] sirens;
        [SerializeField] SearchLight fenceLight;
        [SerializeField] float sirenBrightness = 26, sirenPeriod = .9f;

        public static bool Alarmed { get; private set; }
        public Transform[] Guards => guards;
        PlayerController player;
        Phase phase;
        float timer, front;

        public void Configure(Transform[] squad, Light[] flashlights, Light[] alarmLights, SearchLight tower)
        {
            guards = squad;
            beams = flashlights;
            sirens = alarmLights;
            fenceLight = tower;
        }

        void OnEnable() => GameEvents.OnPlayerCaught += ResetSquad;
        void OnDisable()
        {
            GameEvents.OnPlayerCaught -= ResetSquad;
            Alarmed = false;
        }

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            ResetSquad(null);
        }

        void ResetSquad(PlayerController caught)
        {
            if (phase == Phase.Gone) return;
            phase = Phase.Waiting;
            Alarmed = false;
            Show(false);
            foreach (var siren in sirens) if (siren) siren.enabled = false;
            if (fenceLight) fenceLight.SweepSpeed = 1;
        }

        void Show(bool visible)
        {
            foreach (var guard in guards) if (guard) guard.gameObject.SetActive(visible);
            foreach (var beam in beams) if (beam) beam.gameObject.SetActive(visible);
        }

        void Update()
        {
            if (!player) return;
            timer += Time.deltaTime;
            switch (phase)
            {
                case Phase.Waiting:
                    float px = player.transform.position.x;
                    if (player.State == PlayerState.Dead || px < triggerX) return;
                    if (px > windowEndX)
                    {
                        phase = Phase.Gone;
                        return;
                    }
                    phase = Phase.Siren;
                    timer = 0;
                    Alarmed = true;
                    if (fenceLight) fenceLight.SweepSpeed = 2;
                    foreach (var siren in sirens) if (siren) siren.enabled = true;
                    break;
                case Phase.Siren:
                    if (timer < delay) break;
                    phase = Phase.Running;
                    timer = 0;
                    front = startX;
                    Show(true);
                    break;
                case Phase.Running:
                    front += speed * Time.deltaTime;
                    if (front >= endX)
                    {
                        phase = Phase.Leaving;
                        timer = 0;
                        foreach (var beam in beams) if (beam) beam.gameObject.SetActive(false);
                    }
                    break;
                case Phase.Leaving:
                    // 숲 안쪽(화면 깊은 곳)으로 걸어 들어가 안개 속에 사라진다.
                    if (timer > 2.4f)
                    {
                        phase = Phase.Gone;
                        Show(false);
                        Alarmed = false;
                        foreach (var siren in sirens) if (siren) siren.enabled = false;
                        if (fenceLight) fenceLight.SweepSpeed = 1;
                    }
                    break;
            }
            if (phase == Phase.Running || phase == Phase.Leaving) Place();
            // 사이렌: 붉은 빛이 천천히 밝아졌다 어두워진다.
            float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI / sirenPeriod)),3);
            foreach (var siren in sirens) if (siren && siren.enabled) siren.intensity = sirenBrightness * pulse;
        }

        void Place()
        {
            float away = phase == Phase.Leaving ? timer * 6 : 0;
            for (int i = 0; i < guards.Length; i++)
            {
                if (!guards[i]) continue;
                float x = front - i * spacing;
                var body = new Vector3(x,0,depth + away);
                guards[i].position = body;
                guards[i].forward = phase == Phase.Leaving ? Vector3.forward : Vector3.right;
                if (i >= beams.Length || !beams[i] || !beams[i].gameObject.activeSelf) continue;
                // 손전등은 뒤쪽 높은 곳에서 카메라 쪽 레인을 낮게 비춘다(역광 규칙).
                var lamp = new Vector3(x,8,26);
                beams[i].transform.position = lamp;
                beams[i].transform.forward = new Vector3(x - .6f,.8f,0) - lamp;
            }
        }
    }
}
